namespace Ordering.Infrastructure.Settings
{
    public class RabbitMqSettings
    {
        public string Host { get; set; } = "localhost";

        public ushort Port { get; set; } = 5672;

        public string VirtualHost { get; set; } = "/";

        public string UserName { get; set; } = "guest";

        public string Password { get; set; } = "guest";

        // Number of retry attempts after the initial failure.
        public int RetryCount { get; set; } = 3;

        // Delay between consumer retry attempts.
        public int RetryIntervalInSeconds { get; set; } = 5;

        // Maximum number of prefetched messages.
        public ushort PrefetchCount { get; set; } = 10;

        // Process one message at a time per endpoint instance
        // for our initial local implementation.
        public int ConcurrentMessageLimit { get; set; } = 1;
    }
}