using EventBus.Messages.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ordering.Core.Entities;
using Ordering.Infrastructure.Data;
using Ordering.Infrastructure.Settings;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Ordering.Infrastructure.Dispatcher
{
    public class OutboxMessageDispatcher : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<OutboxMessageDispatcher> _logger;
        private readonly OutboxSettings _settings;

        public OutboxMessageDispatcher(
            IServiceScopeFactory scopeFactory,
            ILogger<OutboxMessageDispatcher> logger,
            OutboxSettings settings)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _settings = settings;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            _logger.LogInformation(
                "Outbox Message Dispatcher started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessMessagesAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Error processing outbox messages.");
                }

                await Task.Delay(
                    TimeSpan.FromSeconds(
                        _settings.IntervalInSeconds),
                    stoppingToken);
            }
        }

        private async Task ProcessMessagesAsync(
            CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<OrderContext>();

            var publishEndpoint = scope.ServiceProvider
                .GetRequiredService<IPublishEndpoint>();

            var messages = await context.OutboxMessages
                .Where(x => x.ProcessedAt == null)
                .OrderBy(x => x.CreatedAt)
                .ThenBy(x => x.Id)
                .Take(_settings.BatchSize)
                .ToListAsync(cancellationToken);

            foreach (var message in messages)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    switch (message.Type)
                    {
                        case "OrderCreated":

                            var integrationEvent =
                                DeserializeOrderCreated(message);

                            await publishEndpoint.Publish(
                                integrationEvent,
                                publishContext =>
                                {
                                    publishContext.MessageId =
                                        integrationEvent.EventId;
                                },
                                cancellationToken);

                            break;

                        default:
                            throw new InvalidOperationException(
                                $"Unsupported event: {message.Type}");
                    }

                    message.ProcessedAt = DateTime.UtcNow;
                    message.Error = null;

                    _logger.LogInformation(
                        "Outbox message {MessageId} published.",
                        message.Id);
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    message.Error = ex.Message;

                    _logger.LogError(
                        ex,
                        "Failed to publish outbox message {MessageId}.",
                        message.Id);
                }

                await context.SaveChangesAsync(
                    cancellationToken);
            }
        }

        private static OrderCreatedEvent DeserializeOrderCreated(
            OutboxMessage message)
        {
            using var document =
                JsonDocument.Parse(message.Content);

            var root = document.RootElement;

            // Current event contract
            if (root.TryGetProperty("OrderId", out _)
                && root.TryGetProperty("EventId", out _))
            {
                var integrationEvent =
                    JsonSerializer.Deserialize<OrderCreatedEvent>(
                        message.Content)
                    ?? throw new InvalidOperationException(
                        "Invalid event content.");

                if (integrationEvent.OrderId <= 0
                    || integrationEvent.EventId == Guid.Empty)
                {
                    throw new InvalidOperationException(
                        "Invalid event identifiers.");
                }

                return integrationEvent;
            }

            // Support previously stored outbox records
            var status = root.GetProperty("Status");

            var statusValue =
                status.ValueKind == JsonValueKind.Number
                    ? ((OrderStatus)status.GetInt32()).ToString()
                    : status.GetString() ?? string.Empty;

            var orderId = root.GetProperty("Id").GetInt32();

            if (orderId <= 0)
            {
                throw new InvalidOperationException(
                    "Invalid legacy order ID.");
            }

            // Generate a stable event ID for legacy messages
            var hash = SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    $"Ordering:Outbox:{message.Id}"));

            return new OrderCreatedEvent
            {
                EventId = new Guid(hash.AsSpan(0, 16)),
                CreationDate = message.CreatedAt,
                OrderId = orderId,
                UserName = root.GetProperty("UserName")
                    .GetString() ?? string.Empty,
                TotalPrice = root.GetProperty("TotalPrice")
                    .GetDecimal(),
                OrderDate = root.GetProperty("OrderDate")
                    .GetDateTime(),
                Status = statusValue
            };
        }
    }
}