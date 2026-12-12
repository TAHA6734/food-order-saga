var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

var app = builder.Build();

// shortcut: /health checks only that the process answers; DB and RabbitMQ checks come in later stages.
app.MapHealthChecks("/health");
app.MapGet("/", () => "Notification.Api");

app.Run();
