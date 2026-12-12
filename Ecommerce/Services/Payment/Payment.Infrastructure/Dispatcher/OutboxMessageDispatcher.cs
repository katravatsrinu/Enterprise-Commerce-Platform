using EventBus.Messages.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Payment.Application.Extensions;
using Payment.Core.Entities;
using Payment.Infrastructure.Data;
using Payment.Infrastructure.Settings;
using System.Text.Json;

namespace Payment.Infrastructure.Dispatcher
{
    public class OutboxMessageDispatcher : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;

        private readonly ILogger<OutboxMessageDispatcher>
            _logger;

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
                "Payment Outbox Dispatcher started.");

            // Continue processing until the application
            // receives a shutdown signal.
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessMessagesAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    // Gracefully stop the background worker.
                    break;
                }
                catch (Exception ex)
                {
                    // Prevent unexpected processing errors
                    // from permanently stopping the worker.
                    _logger.LogError(
                        ex,
                        "Error processing Payment Outbox messages.");
                }

                try
                {
                    // Wait before starting the next polling cycle.
                    await Task.Delay(
                        TimeSpan.FromSeconds(
                            _settings.IntervalInSeconds),
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }

            _logger.LogInformation(
                "Payment Outbox Dispatcher stopped.");
        }

        private async Task ProcessMessagesAsync(
            CancellationToken cancellationToken)
        {
            // BackgroundService is registered as a singleton.
            // Create a scope to safely resolve scoped services
            // such as DbContext and IPublishEndpoint.
            using var scope = _scopeFactory.CreateScope();

            var context =
                scope.ServiceProvider
                    .GetRequiredService<PaymentContext>();

            var publishEndpoint =
                scope.ServiceProvider
                    .GetRequiredService<IPublishEndpoint>();

            var currentTime = DateTime.UtcNow;

            // Retrieve unpublished messages that are
            // eligible for processing or retrying.
            var messages = await context.OutboxMessages
                .Where(x =>
                    x.ProcessedAt == null &&
                    (x.NextRetryAt == null ||
                     x.NextRetryAt <= currentTime))
                .OrderBy(x => x.CreatedAt)
                .ThenBy(x => x.Id)
                .Take(_settings.BatchSize)
                .ToListAsync(cancellationToken);

            foreach (var message in messages)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    // Combine application shutdown cancellation
                    // with a timeout for the publishing attempt.
                    using var publishTimeout =
                        CancellationTokenSource
                            .CreateLinkedTokenSource(
                                cancellationToken);

                    publishTimeout.CancelAfter(
                        TimeSpan.FromSeconds(
                            _settings.PublishTimeoutInSeconds));

                    // Publish the stored integration event.
                    await PublishMessageAsync(
                        message,
                        publishEndpoint,
                        publishTimeout.Token);

                    // Mark the message as processed only
                    // after publishing completes successfully.
                    message.ProcessedAt = DateTime.UtcNow;

                    message.Error = null;
                    message.NextRetryAt = null;

                    _logger.LogInformation(
                        "Payment Outbox message published. " +
                        "Id: {MessageId}, Type: {MessageType}",
                        message.Id,
                        message.Type);
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    // Do not record application shutdown
                    // as a publishing failure.
                    throw;
                }
                catch (Exception ex)
                {
                    // Keep the event pending so that
                    // it can be retried later.
                    message.RetryCount++;

                    // Match the maximum length configured
                    // for the Error database column.
                    message.Error = ex.Message.Length > 2000
                        ? ex.Message[..2000]
                        : ex.Message;

                    // Schedule the next retry using
                    // exponential backoff.
                    var retryDelay = CalculateRetryDelay(
                        message.RetryCount);

                    message.NextRetryAt =
                        DateTime.UtcNow.AddSeconds(retryDelay);

                    _logger.LogError(
                        ex,
                        "Payment Outbox publishing failed. " +
                        "Id: {MessageId}, Retry: {RetryCount}, " +
                        "NextRetryAt: {NextRetryAt}",
                        message.Id,
                        message.RetryCount,
                        message.NextRetryAt);
                }

                // Persist the publishing result for each message.
                await context.SaveChangesAsync(
                    cancellationToken);
            }
        }

        private static async Task PublishMessageAsync(
            OutboxMessage message,
            IPublishEndpoint publishEndpoint,
            CancellationToken cancellationToken)
        {
            // Deserialize the JSON into its original
            // integration event type before publishing.
            switch (message.Type)
            {
                case OutboxMessageFactory.PaymentCompleted:
                    {
                        var integrationEvent =
                            JsonSerializer.Deserialize
                                <PaymentCompletedEvent>(
                                    message.Content)
                            ?? throw new InvalidOperationException(
                                "Invalid PaymentCompletedEvent content.");

                        ValidateEventId(
                            message.EventId,
                            integrationEvent.EventId);

                        // Reuse the original EventId for every
                        // publishing attempt to support deduplication.
                        await publishEndpoint.Publish(
                            integrationEvent,
                            publishContext =>
                            {
                                publishContext.MessageId =
                                    message.EventId;
                            },
                            cancellationToken);

                        break;
                    }

                case OutboxMessageFactory.PaymentFailed:
                    {
                        var integrationEvent =
                            JsonSerializer.Deserialize
                                <PaymentFailedEvent>(
                                    message.Content)
                            ?? throw new InvalidOperationException(
                                "Invalid PaymentFailedEvent content.");

                        ValidateEventId(
                            message.EventId,
                            integrationEvent.EventId);

                        await publishEndpoint.Publish(
                            integrationEvent,
                            publishContext =>
                            {
                                publishContext.MessageId =
                                    message.EventId;
                            },
                            cancellationToken);

                        break;
                    }

                default:
                    throw new InvalidOperationException(
                        $"Unsupported event type: {message.Type}");
            }
        }

        private static void ValidateEventId(
            Guid storedEventId,
            Guid serializedEventId)
        {
            // The database and serialized event must
            // contain the same stable event identifier.
            if (storedEventId == Guid.Empty ||
                storedEventId != serializedEventId)
            {
                throw new InvalidOperationException(
                    "Outbox event identifiers do not match.");
            }
        }

        private double CalculateRetryDelay(int retryCount)
        {
            // Increase the retry delay after every failure.
            // Limit the exponent to avoid excessively large values.
            var exponent = Math.Min(
                Math.Max(retryCount - 1, 0),
                20);

            var delay =
                _settings.RetryDelayInSeconds *
                Math.Pow(2, exponent);

            // Cap the delay at the configured maximum.
            return Math.Min(
                delay,
                _settings.MaxRetryDelayInSeconds);
        }
    }
}