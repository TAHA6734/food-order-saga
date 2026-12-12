using MassTransit;
using Microsoft.EntityFrameworkCore;
using OrderService.Endpoints;
using OrderService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<OrderDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddHealthChecks().AddDbContextCheck<OrderDbContext>();

// MassTransit /health'e kendi kontrolünü ekler, ama sadece dinlenen kuyruklara bakar (broker kapalıysa "Degraded").
// Order henüz hiçbir kuyruğu dinlemediği için Aşama 3'e kadar RabbitMQ kapalıyken de "Healthy" der.
builder.Services.AddMassTransit(x =>
{
    x.SetKebabCaseEndpointNameFormatter();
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
    scope.ServiceProvider.GetRequiredService<OrderDbContext>().Database.Migrate();

app.MapHealthChecks("/health");
app.MapOrderEndpoints();

app.Run();
