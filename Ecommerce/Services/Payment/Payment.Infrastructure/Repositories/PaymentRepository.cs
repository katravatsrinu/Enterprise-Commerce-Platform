using Microsoft.EntityFrameworkCore;
using Payment.Core.Entities;
using Payment.Core.Repositories;
using Payment.Infrastructure.Data;
using PaymentEntity = Payment.Core.Entities.Payment;

namespace Payment.Infrastructure.Repositories
{
    public class PaymentRepository : IPaymentRepository
    {
        private readonly PaymentContext _context;

        public PaymentRepository(PaymentContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<PaymentEntity>> GetPaymentsAsync(CancellationToken cancellationToken = default)
        {
            // Disable change tracking for read-only queries
            // to reduce unnecessary memory usage.
            return await _context.Payments
                .AsNoTracking()
                .OrderByDescending(x => x.CreatedDate)
                .ToListAsync(cancellationToken);
        }

        public async Task<PaymentEntity?> GetPaymentByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Payments
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);
        }

        public async Task<PaymentEntity?> GetPaymentByOrderIdAsync(int orderId, CancellationToken cancellationToken = default)
        {
            return await _context.Payments
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.OrderId == orderId,
                    cancellationToken);
        }

        public async Task<PaymentEntity?> GetPaymentByEventIdAsync(Guid eventId, CancellationToken cancellationToken = default)
        {
            // Used by the payment handler to check whether
            // an incoming integration event was already handled.
            return await _context.Payments
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.SourceEventId == eventId,
                    cancellationToken);
        }

        public async Task<PaymentEntity> CreatePaymentAsync(PaymentEntity payment, CancellationToken cancellationToken = default)
        {
            payment.CreatedDate = DateTime.UtcNow;

            _context.Payments.Add(payment);

            await _context.SaveChangesAsync(
                cancellationToken);

            return payment;
        }

        public async Task UpdatePaymentAsync(PaymentEntity payment, CancellationToken cancellationToken = default)
        {
            payment.UpdatedDate = DateTime.UtcNow;

            _context.Payments.Update(payment);

            await _context.SaveChangesAsync(
                cancellationToken);
        }

        public async Task<PaymentEntity> CreatePaymentWithOutboxAsync(PaymentEntity payment, OutboxMessage outboxMessage, CancellationToken cancellationToken = default)
        {
            // Start a database transaction to guarantee
            // atomic persistence of payment and event.
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                payment.CreatedDate = DateTime.UtcNow;

                _context.Payments.Add(payment);

                // Store the outgoing event in the same database.
                _context.OutboxMessages.Add(outboxMessage);

                // Both inserts participate in the transaction.
                await _context.SaveChangesAsync(
                    cancellationToken);

                await transaction.CommitAsync(
                    cancellationToken);

                return payment;
            }
            catch
            {
                // If either insert fails, neither record
                // should remain committed in the database.
                await transaction.RollbackAsync(
                    CancellationToken.None);

                throw;
            }
        }

        public async Task UpdatePaymentWithOutboxAsync(PaymentEntity payment, OutboxMessage outboxMessage, CancellationToken cancellationToken = default)
        {
            // Use this method when a payment changes state
            // and other microservices must be notified.
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            try
            {
                payment.UpdatedDate = DateTime.UtcNow;

                _context.Payments.Update(payment);

                _context.OutboxMessages.Add(outboxMessage);

                await _context.SaveChangesAsync(
                    cancellationToken);

                await transaction.CommitAsync(
                    cancellationToken);
            }
            catch
            {
                // Roll back both the payment status change
                // and the outgoing integration event.
                await transaction.RollbackAsync(
                    CancellationToken.None);

                throw;
            }
        }
    }
}