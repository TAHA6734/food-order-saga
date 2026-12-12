using Microsoft.EntityFrameworkCore;
using RestaurantService.Domain;
using RestaurantService.Infrastructure;

namespace RestaurantService.Endpoints;

public record CreateRestaurantRequest(string Name);
public record MenuItemRequest(string Name, decimal Price, int Stock);

public static class RestaurantEndpoints
{
    public static void MapRestaurantEndpoints(this IEndpointRouteBuilder app)
    {
        var restaurants = app.MapGroup("/restaurants");

        restaurants.MapGet("/", (RestaurantDbContext db) =>
            db.Restaurants.AsNoTracking().OrderBy(r => r.Id).Select(r => new { r.Id, r.Name }).ToListAsync());

        restaurants.MapGet("/{id:int}", async (int id, RestaurantDbContext db) =>
            await db.Restaurants.AsNoTracking()
                .Include(r => r.MenuItems.OrderBy(m => m.Id))
                .FirstOrDefaultAsync(r => r.Id == id) is { } r
                ? Results.Ok(r)
                : Results.NotFound());

        restaurants.MapPost("/", async (CreateRestaurantRequest req, RestaurantDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(req.Name))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = ["Name is required."] });

            var restaurant = new Restaurant { Name = req.Name.Trim() };
            db.Restaurants.Add(restaurant);
            await db.SaveChangesAsync();
            return Results.Created($"/restaurants/{restaurant.Id}", restaurant);
        });

        var items = restaurants.MapGroup("/{restaurantId:int}/menu-items");

        items.MapPost("/", async (int restaurantId, MenuItemRequest req, RestaurantDbContext db) =>
        {
            if (Validate(req) is { } problem) return problem;
            if (!await db.Restaurants.AnyAsync(r => r.Id == restaurantId)) return Results.NotFound();

            var item = new MenuItem { RestaurantId = restaurantId, Name = req.Name.Trim(), Price = req.Price, Stock = req.Stock };
            db.MenuItems.Add(item);
            await db.SaveChangesAsync();
            return Results.Created($"/restaurants/{restaurantId}/menu-items/{item.Id}", item);
        });

        items.MapPut("/{itemId:int}", async (int restaurantId, int itemId, MenuItemRequest req, RestaurantDbContext db) =>
        {
            if (Validate(req) is { } problem) return problem;
            var item = await db.MenuItems.FirstOrDefaultAsync(m => m.Id == itemId && m.RestaurantId == restaurantId);
            if (item is null) return Results.NotFound();

            item.Name = req.Name.Trim();
            item.Price = req.Price;
            item.Stock = req.Stock;
            await db.SaveChangesAsync();
            return Results.Ok(item);
        });

        items.MapDelete("/{itemId:int}", async (int restaurantId, int itemId, RestaurantDbContext db) =>
            await db.MenuItems.Where(m => m.Id == itemId && m.RestaurantId == restaurantId).ExecuteDeleteAsync() == 1
                ? Results.NoContent()
                : Results.NotFound());
    }

    private static IResult? Validate(MenuItemRequest req)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(req.Name)) errors["name"] = ["Name is required."];
        if (req.Price <= 0) errors["price"] = ["Price must be greater than 0."];
        if (req.Stock < 0) errors["stock"] = ["Stock cannot be negative."];
        return errors.Count > 0 ? Results.ValidationProblem(errors) : null;
    }
}
