using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Infrastructure.Dispatcher;
using Ordering.Infrastructure.EventBusConsumer;
using Ordering.Infrastructure.Settings;

namespace Ordering.Infrastructure.Extensions
{
    public static class MessagingServices
    {
        public static IServiceCollection AddMessagingServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var rabbitMqSettings = configuration
                .GetSection("RabbitMqSettings")
                .Get<RabbitMqSettings>()
                ?? throw new InvalidOperationException(
                    "RabbitMQ configuration is missing.");

            var outboxSettings = configuration
                .GetSection("OutboxSettings")
                .Get<OutboxSettings>()
                ?? new OutboxSettings();

            // Validate the background dispatcher configuration.
            if (outboxSettings.IntervalInSeconds <= 0 ||
                outboxSettings.BatchSize <= 0)
            {
                throw new InvalidOperationException(
                    "Invalid Outbox configuration.");
            }

            // Validate consumer retry and concurrency settings.
            if (rabbitMqSettings.RetryCount < 0 ||
                rabbitMqSettings.RetryIntervalInSeconds <= 0 ||
                rabbitMqSettings.PrefetchCount == 0 ||
                rabbitMqSettings.ConcurrentMessageLimit <= 0)
            {
                throw new InvalidOperationException(
                    "Invalid RabbitMQ consumer configuration.");
            }

            services.AddSingleton(outboxSettings);

            services.AddMassTransit(x =>
            {
                x.SetKebabCaseEndpointNameFormatter();

                // Register both payment result consumers.
                x.AddConsumer<PaymentCompletedConsumer>();
                x.AddConsumer<PaymentFailedConsumer>();

                x.UsingRabbitMq((context, cfg) =>
                {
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

                    // Dedicated queue for successful payments.
                    cfg.ReceiveEndpoint(
                        "ordering-payment-completed",
                        endpoint =>
                        {
                            endpoint.Durable = true;
                            endpoint.AutoDelete = false;

                            endpoint.PrefetchCount =
                                rabbitMqSettings.PrefetchCount;

                            endpoint.ConcurrentMessageLimit =
                                rabbitMqSettings
                                    .ConcurrentMessageLimit;

                            endpoint.UseMessageRetry(retry =>
                            {
                                // Invalid event data will not
                                // become valid by retrying.
                                retry.Ignore<ArgumentException>();

                                retry.Interval(
                                    rabbitMqSettings.RetryCount,
                                    TimeSpan.FromSeconds(
                                        rabbitMqSettings
                                            .RetryIntervalInSeconds));
                            });

                            endpoint.ConfigureConsumer
                                <PaymentCompletedConsumer>(
                                    context);
                        });

                    // Dedicated queue for failed payments.
                    cfg.ReceiveEndpoint(
                        "ordering-payment-failed",
                        endpoint =>
                        {
                            endpoint.Durable = true;
                            endpoint.AutoDelete = false;

                            endpoint.PrefetchCount =
                                rabbitMqSettings.PrefetchCount;

                            endpoint.ConcurrentMessageLimit =
                                rabbitMqSettings
                                    .ConcurrentMessageLimit;

                            endpoint.UseMessageRetry(retry =>
                            {
                                retry.Ignore<ArgumentException>();

                                retry.Interval(
                                    rabbitMqSettings.RetryCount,
                                    TimeSpan.FromSeconds(
                                        rabbitMqSettings
                                            .RetryIntervalInSeconds));
                            });

                            endpoint.ConfigureConsumer
                                <PaymentFailedConsumer>(
                                    context);
                        });
                });
            });

            // Continue publishing Ordering integration events
            // using the existing Transactional Outbox.
            services.AddHostedService<OutboxMessageDispatcher>();

            return services;
        }
    }
}