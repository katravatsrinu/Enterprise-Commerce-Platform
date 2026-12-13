using FluentValidation;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Payment.Infrastructure.Dispatcher;
using Payment.Infrastructure.EventBusConsumer;
using Payment.Infrastructure.Settings;

namespace Payment.Infrastructure.Extensions
{
    public static class MessagingServices
    {
        public static IServiceCollection AddMessagingServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // Bind RabbitMQ configuration to a
            // strongly typed settings object.
            var rabbitMqSettings =
                configuration
                    .GetSection("RabbitMqSettings")
                    .Get<RabbitMqSettings>()
                ?? throw new InvalidOperationException(
                    "RabbitMQ configuration is missing.");

            // Load Outbox settings or use default values.
            var outboxSettings =
                configuration
                    .GetSection("OutboxSettings")
                    .Get<OutboxSettings>()
                ?? new OutboxSettings();

            // Validate settings during application startup.
            if (outboxSettings.IntervalInSeconds <= 0 ||
                outboxSettings.BatchSize <= 0 ||
                outboxSettings.RetryDelayInSeconds <= 0 ||
                outboxSettings.MaxRetryDelayInSeconds <
                    outboxSettings.RetryDelayInSeconds ||
                outboxSettings.PublishTimeoutInSeconds <= 0)
            {
                throw new InvalidOperationException(
                    "Invalid Payment Outbox configuration.");
            }

            services.AddSingleton(outboxSettings);

            // Register MassTransit messaging services.
            services.AddMassTransit(x =>
            {
                // Use consistent queue naming conventions.
                x.SetKebabCaseEndpointNameFormatter();

                // Register the consumer responsible for
                // receiving OrderCreatedEvent.
                x.AddConsumer<OrderCreatedConsumer>();

                x.UsingRabbitMq((context, cfg) =>
                {
                    // Configure the RabbitMQ connection.
                    cfg.Host(
                        rabbitMqSettings.Host,
                        rabbitMqSettings.Port,
                        rabbitMqSettings.VirtualHost,
                        host =>
                        {
                            host.Username(
                                rabbitMqSettings.UserName);

                            host.Password(
                                rabbitMqSettings.Password);
                        });

                    // Explicitly configure a durable queue
                    // dedicated to Payment Service.
                    cfg.ReceiveEndpoint(
                        "payment-order-created",
                        endpoint =>
                        {
                            endpoint.Durable = true;
                            endpoint.AutoDelete = false;

                            // Limit the number of messages
                            // delivered ahead of processing.
                            endpoint.PrefetchCount = 10;

                            // Limit concurrent processing
                            // for our local implementation.
                            endpoint.ConcurrentMessageLimit = 1;

                            endpoint.UseMessageRetry(retry =>
                            {
                                // Invalid business requests
                                // should not be retried.
                                retry.Ignore<ValidationException>();

                                // Retry transient processing errors.
                                retry.Interval(
                                    3,
                                    TimeSpan.FromSeconds(5));
                            });

                            // Connect the consumer to this queue.
                            endpoint.ConfigureConsumer
                                <OrderCreatedConsumer>(context);
                        });

                    // The consumer is explicitly configured above,
                    // so no automatic endpoint configuration is needed.
                });
            });

            // Start the Outbox Dispatcher automatically
            // when Payment Service starts.
            services.AddHostedService
                <OutboxMessageDispatcher>();

            return services;
        }
    }
}