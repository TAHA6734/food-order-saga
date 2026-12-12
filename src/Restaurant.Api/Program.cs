using Microsoft.EntityFrameworkCore;
using RestaurantService.Endpoints;
using RestaurantService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<RestaurantDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddHealthChecks().AddDbContextCheck<RestaurantDbContext>();

var app = builder.Build();

// shortcut: migrate on startup is safe with one instance; run migrations as a separate deploy step once there are replicas.
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<RestaurantDbContext>().Database.Migrate();

app.MapHealthChecks("/health");
app.MapRestaurantEndpoints();

app.Run();
