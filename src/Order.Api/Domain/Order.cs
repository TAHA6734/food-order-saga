namespace OrderService.Domain;

public enum OrderStatus { Pending, ItemsReserved, Confirmed, Preparing, OnTheWay, Delivered, Cancelled }

public class Order
{
    public Guid Id { get; set; }
    public int RestaurantId { get; set; }
    public required string CustomerEmail { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    // Fiyatların sahibi Restaurant servisi; toplam, stok ayrılınca event ile gelir (Aşama 2-3).
    public decimal? TotalAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<OrderLine> Lines { get; set; } = [];
}

public class OrderLine
{
    public int Id { get; set; }
    public Guid OrderId { get; set; }
    public int MenuItemId { get; set; }
    public int Quantity { get; set; }
}
