namespace Payment.Application.Interfaces
{
    public interface IPaymentProcessor
    {
        // Defines how a payment provider processes a payment.
        // The application layer does not need to know
        // which external payment provider is being used.
        Task<PaymentProcessingResult> ProcessPaymentAsync(
            string paymentId,
            decimal amount,
            CancellationToken cancellationToken = default);
    }

    // Represents the result returned by a payment provider.
    public class PaymentProcessingResult
    {
        public bool IsSuccess { get; init; }

        // Reference returned by the payment provider
        // after successful payment processing.
        public string? TransactionId { get; init; }

        public string? FailureReason { get; init; }
    }
}