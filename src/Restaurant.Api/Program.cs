using MassTransit;
using Microsoft.EntityFrameworkCore;
using RestaurantService.Application;
using RestaurantService.Endpoints;
using RestaurantService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<RestaurantDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddHealthChecks().AddDbContextCheck<RestaurantDbContext>();

builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();
    x.AddConsumer<OrderCreatedConsumer>(); // kuyruk adı sınıf adından: "order-created"
    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host(builder.Configuration["RabbitMq:Host"], "/", h =>
        {
            h.Username(builder.Configuration["RabbitMq:Username"]!);
            h.Password(builder.Configuration["RabbitMq:Password"]!);
        });
        cfg.ConfigureEndpoints(ctx);
    });
});

var app = builder.Build();

// shortcut: migrate on startup is safe with one instance; run migrations as a separate deploy step once there are replicas.
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<RestaurantDbContext>().Database.Migrate();

app.MapHealthChecks("/health");
app.MapRestaurantEndpoints();

app.Run();
