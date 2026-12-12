namespace Payment.Infrastructure.Settings
{
    public class OutboxSettings
    {
        // How frequently the background worker
        // checks for unpublished events.
        public int IntervalInSeconds { get; set; } = 5;

        // Maximum number of messages processed
        // during a single polling cycle.
        public int BatchSize { get; set; } = 20;

        // Initial delay before retrying a failed event.
        public int RetryDelayInSeconds { get; set; } = 10;

        // Maximum delay allowed between retry attempts.
        public int MaxRetryDelayInSeconds { get; set; } = 300;

        // Prevent a single publishing attempt from
        // blocking the dispatcher indefinitely.
        public int PublishTimeoutInSeconds { get; set; } = 15;
    }
}