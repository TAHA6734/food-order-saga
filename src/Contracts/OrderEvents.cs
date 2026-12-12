namespace Contracts;

// Sadece mesajların şekli; iş mantığı yok. Tüm event'ler OrderId ile korele.

public record OrderedItem(int MenuItemId, int Quantity);

// Order → herkes: yeni sipariş kaydedildi.
public record OrderCreated(Guid OrderId, int RestaurantId, string CustomerEmail, IReadOnlyList<OrderedItem> Items);

// Restaurant → herkes: stok ayrıldı; toplamı fiyatların sahibi Restaurant hesaplar.
public record ItemsReserved(Guid OrderId, decimal TotalAmount);

// Restaurant → herkes: stok yetersiz ya da ürün yok; hiçbir stok düşülmedi.
public record ItemsUnavailable(Guid OrderId, string Reason);
