namespace RestaurantService.Domain;

public class Restaurant
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<MenuItem> MenuItems { get; set; } = [];
}

public class MenuItem
{
    public int Id { get; set; }
    public int RestaurantId { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }

    // Günlük porsiyon stoğu; sipariş gelince düşer (Aşama 2).
    public int Stock { get; set; }
}
