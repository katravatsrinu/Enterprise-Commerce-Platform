using Payment.Application.Interfaces;

namespace Payment.Infrastructure.Services
{
    public class MockPaymentProcessor : IPaymentProcessor
    {
        public async Task<PaymentProcessingResult>
            ProcessPaymentAsync(
                string paymentId,
                decimal amount,
                CancellationToken cancellationToken = default)
        {
            // Simulate the network delay normally involved
            // when communicating with a payment gateway.
            await Task.Delay(
                TimeSpan.FromSeconds(1),
                cancellationToken);

            // Reject invalid payment amounts.
            if (amount <= 0)
            {
                return new PaymentProcessingResult
                {
                    IsSuccess = false,
                    FailureReason = "Invalid payment amount."
                };
            }

            // Simulate a declined payment for amounts
            // greater than 10,000 to test the failure workflow.
            if (amount > 10000m)
            {
                return new PaymentProcessingResult
                {
                    IsSuccess = false,

                    FailureReason =
                        "Payment declined: simulated payment limit exceeded."
                };
            }

            // Generate a deterministic transaction reference.
            // Retrying the same simulated payment produces
            // the same transaction identifier.
            var transactionId = $"TXN-{paymentId}";

            // Simulate successful payment processing.
            return new PaymentProcessingResult
            {
                IsSuccess = true,
                TransactionId = transactionId
            };
        }
    }
}