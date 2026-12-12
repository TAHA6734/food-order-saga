using Microsoft.EntityFrameworkCore;
using OrderService.Endpoints;
using OrderService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<OrderDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddHealthChecks().AddDbContextCheck<OrderDbContext>();

var app = builder.Build();

// shortcut: migrate on startup is safe with one instance; run migrations as a separate deploy step once there are replicas.
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<OrderDbContext>().Database.Migrate();

app.MapHealthChecks("/health");
app.MapOrderEndpoints();

app.Run();
