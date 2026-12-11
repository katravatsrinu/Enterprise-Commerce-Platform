using EventBus.Messages.Events;
using Payment.Core.Entities;
using PaymentEntity = Payment.Core.Entities.Payment;
using System.Text.Json;

namespace Payment.Application.Extensions
{
    public static class OutboxMessageFactory
    {
        // Centralize event type names to avoid inconsistent
        // string values between the factory and dispatcher.
        public const string PaymentCompleted = "PaymentCompleted";

        public const string PaymentFailed = "PaymentFailed";

        public static OutboxMessage CreatePaymentCompleted(
            PaymentEntity payment)
        {
            // Only successfully completed payments
            // should generate a completion event.
            if (payment.Status != PaymentStatus.Completed
                || !payment.PaymentDate.HasValue)
            {
                throw new InvalidOperationException(
                    "Payment has not been completed.");
            }

            // Create the shared integration event that
            // Ordering Service will consume.
            var integrationEvent = new PaymentCompletedEvent
            {
                OrderId = payment.OrderId,
                PaymentId = payment.PaymentId,
                Amount = payment.Amount,
                PaymentDate = payment.PaymentDate.Value
            };

            return new OutboxMessage
            {
                // Preserve the same event ID in the database
                // and the serialized integration event.
                EventId = integrationEvent.EventId,

                Type = PaymentCompleted,

                Content = JsonSerializer.Serialize(
                    integrationEvent),

                CreatedAt = DateTime.UtcNow,

                RetryCount = 0
            };
        }

        public static OutboxMessage CreatePaymentFailed(
            PaymentEntity payment)
        {
            // Prevent publishing a failure event for
            // a payment that has not actually failed.
            if (payment.Status != PaymentStatus.Failed)
            {
                throw new InvalidOperationException(
                    "Payment is not in a failed state.");
            }

            var integrationEvent = new PaymentFailedEvent
            {
                OrderId = payment.OrderId,
                PaymentId = payment.PaymentId,

                Reason = payment.FailureReason
                    ?? "Payment processing failed."
            };

            return new OutboxMessage
            {
                EventId = integrationEvent.EventId,

                Type = PaymentFailed,

                Content = JsonSerializer.Serialize(
                    integrationEvent),

                CreatedAt = DateTime.UtcNow,

                RetryCount = 0
            };
        }
    }
}