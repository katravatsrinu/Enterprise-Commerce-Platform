using PaymentEntity = Payment.Core.Entities.Payment;
using Payment.Core.Entities;

namespace Payment.Core.Repositories
{
    public interface IPaymentRepository
    {
        Task<IReadOnlyList<PaymentEntity>> GetPaymentsAsync(CancellationToken cancellationToken = default);

        Task<PaymentEntity?> GetPaymentByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<PaymentEntity?> GetPaymentByOrderIdAsync(int orderId,CancellationToken cancellationToken = default);

        Task<PaymentEntity?> GetPaymentByEventIdAsync(Guid eventId, CancellationToken cancellationToken = default);

        Task<PaymentEntity> CreatePaymentAsync(PaymentEntity payment, CancellationToken cancellationToken = default);

        Task UpdatePaymentAsync(PaymentEntity payment, CancellationToken cancellationToken = default);

        // Persist the payment and its integration event
        // together to prevent inconsistent database state.
        Task<PaymentEntity> CreatePaymentWithOutboxAsync(PaymentEntity payment, OutboxMessage outboxMessage, CancellationToken cancellationToken = default);

        Task UpdatePaymentWithOutboxAsync(PaymentEntity payment, OutboxMessage outboxMessage, CancellationToken cancellationToken = default);
    }
}