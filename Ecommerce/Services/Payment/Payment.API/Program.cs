using Payment.Application.Extensions;
using Payment.Infrastructure.Data;
using Payment.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Register ASP.NET Core controllers.
builder.Services.AddControllers();

// Register Swagger for API documentation and testing.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register standardized HTTP error responses.
builder.Services.AddProblemDetails();

// Register MediatR handlers, validators
// and application pipeline behaviours.
builder.Services.AddApplicationServices();

// Register SQL Server, repositories
// and the simulated payment processor.
builder.Services.AddInfrastructureServices(
    builder.Configuration);

// Register RabbitMQ, MassTransit consumers
// and the Payment Outbox background worker.
builder.Services.AddMessagingServices(
    builder.Configuration);

var app = builder.Build();

// Handle unexpected HTTP exceptions without
// exposing sensitive internal exception details.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    // Enable Swagger only in the development environment.
    app.UseSwagger();
    app.UseSwaggerUI();

    // Apply database migrations automatically
    // during local development startup.
    await app.Services
        .MigrateDatabaseAsync<PaymentContext>();
}

// Redirect HTTP requests to HTTPS when configured.
app.UseHttpsRedirection();

// Authorization middleware.
// Authentication and access policies will be added
// during Identity Service integration.
app.UseAuthorization();

// Map controller routes.
app.MapControllers();

// Start the API, RabbitMQ consumers
// and registered background services.
app.Run();