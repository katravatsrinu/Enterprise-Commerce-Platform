using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Infrastructure.Dispatcher;
using Ordering.Infrastructure.Settings;

namespace Ordering.Infrastructure.Extensions
{
    public static class MessagingServices
    {
        public static IServiceCollection AddMessagingServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var settings = configuration
                .GetSection("RabbitMqSettings")
                .Get<RabbitMqSettings>()
                ?? throw new InvalidOperationException(
                    "RabbitMQ configuration is missing.");

            var outboxSettings = configuration
                .GetSection("OutboxSettings")
                .Get<OutboxSettings>()
                ?? new OutboxSettings();

            if (outboxSettings.IntervalInSeconds <= 0
                || outboxSettings.BatchSize <= 0)
            {
                throw new InvalidOperationException(
                    "Invalid Outbox settings.");
            }

            services.AddSingleton(outboxSettings);

            services.AddMassTransit(x =>
            {
                x.SetKebabCaseEndpointNameFormatter();

                x.UsingRabbitMq((context, cfg) =>
                {
                    cfg.Host(
                        settings.Host,
                        settings.Port,
                        settings.VirtualHost,
                        host =>
                        {
                            host.Username(settings.UserName);
                            host.Password(settings.Password);
                        });

                    cfg.UseMessageRetry(retry =>
                    {
                        retry.Interval(
                            3,
                            TimeSpan.FromSeconds(5));
                    });

                    cfg.ConfigureEndpoints(context);
                });
            });

            // Register background worker
            services.AddHostedService<OutboxMessageDispatcher>();

            return services;
        }
    }
}