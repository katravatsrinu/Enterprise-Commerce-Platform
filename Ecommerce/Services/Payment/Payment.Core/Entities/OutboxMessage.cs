namespace Payment.Core.Entities
{
    public class OutboxMessage
    {
        public int Id { get; set; }

        // Stable identifier used when publishing or retrying
        // the same integration event.
        public Guid EventId { get; set; }
            = Guid.NewGuid();

        // Identifies the integration event type.
        // Example: PaymentCompleted or PaymentFailed.
        public string Type { get; set; } = string.Empty;

        // Serialized integration event stored as JSON.
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        // NULL indicates that the event has not yet
        // been successfully published.
        public DateTime? ProcessedAt { get; set; }

        // Stores the latest publishing error.
        public string? Error { get; set; }

        // Tracks unsuccessful publishing attempts.
        public int RetryCount { get; set; }

        // Determines when a failed message can be retried.
        public DateTime? NextRetryAt { get; set; }
    }
}