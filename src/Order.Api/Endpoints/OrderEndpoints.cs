using System.Net.Mail;
using Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OrderService.Domain;
using OrderService.Infrastructure;

namespace OrderService.Endpoints;

public record OrderLineRequest(int MenuItemId, int Quantity);
public record CreateOrderRequest(int RestaurantId, string CustomerEmail, List<OrderLineRequest> Lines);

public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/orders");

        orders.MapPost("/", async (CreateOrderRequest req, OrderDbContext db, IPublishEndpoint publish) =>
        {
            if (Validate(req) is { } problem) return problem;

            var order = new Order
            {
                Id = Guid.NewGuid(),
                RestaurantId = req.RestaurantId,
                CustomerEmail = req.CustomerEmail.Trim(),
                CreatedAt = DateTime.UtcNow,
                Lines = req.Lines.Select(l => new OrderLine { MenuItemId = l.MenuItemId, Quantity = l.Quantity }).ToList(),
            };
            db.Orders.Add(order);
            await db.SaveChangesAsync();

            // shortcut: save and publish are not atomic; if RabbitMQ is down after SaveChanges the event is lost. Aşama 4 fixes this with the outbox.
            await publish.Publish(new OrderCreated(
                order.Id,
                order.RestaurantId,
                order.CustomerEmail,
                order.Lines.Select(l => new OrderedItem(l.MenuItemId, l.Quantity)).ToList()));

            // 202: sipariş alındı ama henüz işlenmedi; sonucu GET /orders/{id} ile takip et.
            return Results.Accepted($"/orders/{order.Id}", new { orderId = order.Id });
        });

        orders.MapGet("/{id:guid}", async (Guid id, OrderDbContext db) =>
            await db.Orders.AsNoTracking().Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id) is { } order
                ? Results.Ok(new
                {
                    order.Id,
                    order.RestaurantId,
                    order.CustomerEmail,
                    Status = order.Status.ToString(),
                    order.TotalAmount,
                    order.CreatedAt,
                    Lines = order.Lines.Select(l => new { l.MenuItemId, l.Quantity }),
                })
                : Results.NotFound());
    }

    private static IResult? Validate(CreateOrderRequest req)
    {
        var errors = new Dictionary<string, string[]>();
        if (req.RestaurantId <= 0) errors["restaurantId"] = ["RestaurantId is required."];
        if (string.IsNullOrWhiteSpace(req.CustomerEmail) || !MailAddress.TryCreate(req.CustomerEmail.Trim(), out _))
            errors["customerEmail"] = ["A valid email is required."];
        if (req.Lines is not { Count: > 0 })
            errors["lines"] = ["At least one line is required."];
        else if (req.Lines.Any(l => l.MenuItemId <= 0 || l.Quantity is < 1 or > 50))
            errors["lines"] = ["Each line needs a menuItemId and a quantity between 1 and 50."];
        return errors.Count > 0 ? Results.ValidationProblem(errors) : null;
    }
}
