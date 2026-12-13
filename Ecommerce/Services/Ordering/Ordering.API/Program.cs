using Ordering.API.Exceptions;
using Ordering.Application.Extensions;
using Ordering.Infrastructure.Data;
using Ordering.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen();

// Register centralized exception handling.
builder.Services.AddProblemDetails();

builder.Services.AddExceptionHandler<OrderExceptionHandler>();

// Register MediatR, handlers and validators.
builder.Services.AddApplicationServices();

// Register EF Core and repositories.
builder.Services.AddInfrastructureServices(
    builder.Configuration);

// Register RabbitMQ consumers and Outbox Dispatcher.
builder.Services.AddMessagingServices(
    builder.Configuration);

var app = builder.Build();

// Convert application exceptions into HTTP responses.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI();

    // Automatically apply migrations during local development.
    await app.Services
        .MigrateDatabaseAsync<OrderContext>();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();