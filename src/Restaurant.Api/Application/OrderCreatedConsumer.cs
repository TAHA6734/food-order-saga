using Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using RestaurantService.Infrastructure;

namespace RestaurantService.Application;

// OrderCreated gelince stoğu düşmeyi dener: ya hepsi ayrılır (ItemsReserved) ya hiçbiri (ItemsUnavailable).
public class OrderCreatedConsumer(RestaurantDbContext db, ILogger<OrderCreatedConsumer> logger) : IConsumer<OrderCreated>
{
    public async Task Consume(ConsumeContext<OrderCreated> context)
    {
        var order = context.Message;
        var ct = context.CancellationToken;

        // Aynı ürün siparişte iki satırda olabilir: topla. Id sırasıyla kilitle ki iki sipariş birbirini beklerken kilitlenmesin (deadlock).
        var wanted = order.Items
            .GroupBy(i => i.MenuItemId)
            .Select(g => (MenuItemId: g.Key, Quantity: g.Sum(i => i.Quantity)))
            .OrderBy(i => i.MenuItemId)
            .ToList();

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        foreach (var (menuItemId, quantity) in wanted)
        {
            // "Stok yeterliyse düş" tek SQL cümlesi: aynı anda gelen iki sipariş stoğu eksiye düşüremez.
            var updated = await db.MenuItems
                .Where(m => m.Id == menuItemId && m.RestaurantId == order.RestaurantId && m.Stock >= quantity)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.Stock, m => m.Stock - quantity), ct);

            if (updated == 0)
            {
                await tx.RollbackAsync(ct); // önceki satırlarda düşülen stok da geri alınır
                var reason = $"Menu item {menuItemId} does not exist in restaurant {order.RestaurantId} or has less than {quantity} portions.";
                logger.LogWarning("Order {OrderId}: items unavailable. {Reason}", order.OrderId, reason);
                await context.Publish(new ItemsUnavailable(order.OrderId, reason), ct);
                return;
            }
        }

        var ids = wanted.Select(i => i.MenuItemId).ToList();
        var prices = await db.MenuItems.Where(m => ids.Contains(m.Id)).ToDictionaryAsync(m => m.Id, m => m.Price, ct);
        var total = wanted.Sum(i => prices[i.MenuItemId] * i.Quantity);

        await tx.CommitAsync(ct);

        // shortcut: commit and publish are not atomic, and a redelivered message would reduce stock twice. Aşama 4 adds outbox + idempotency.
        logger.LogInformation("Order {OrderId}: items reserved, total {Total}", order.OrderId, total);
        await context.Publish(new ItemsReserved(order.OrderId, total), ct);
    }
}
