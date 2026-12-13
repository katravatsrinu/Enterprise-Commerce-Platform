using MediatR;
using Payment.Application.Commands;
using Payment.Application.DTOs;
using Payment.Application.Extensions;
using Payment.Application.Interfaces;
using Payment.Application.Mappers;
using Payment.Core.Entities;
using Payment.Core.Repositories;
using PaymentEntity = Payment.Core.Entities.Payment;

namespace Payment.Application.Handlers
{
    public class ProcessPaymentHandler
        : IRequestHandler<ProcessPaymentCommand, PaymentDto>
    {
        private readonly IPaymentRepository _paymentRepository;
        private readonly IPaymentProcessor _paymentProcessor;

        public ProcessPaymentHandler(
            IPaymentRepository paymentRepository,
            IPaymentProcessor paymentProcessor)
        {
            _paymentRepository = paymentRepository;
            _paymentProcessor = paymentProcessor;
        }

        public async Task<PaymentDto> Handle(
            ProcessPaymentCommand request,
            CancellationToken cancellationToken)
        {
            // RabbitMQ may deliver the same event multiple times.
            // Check whether this event has already been processed.
            var existingPayment =
                await _paymentRepository.GetPaymentByEventIdAsync(
                    request.SourceEventId,
                    cancellationToken);

            // Also check the OrderId because our current design
            // allows only one payment per order.
            existingPayment ??=
                await _paymentRepository.GetPaymentByOrderIdAsync(
                    request.OrderId,
                    cancellationToken);

            if (existingPayment != null)
            {
                // Reject conflicting payment requests instead of
                // silently accepting a different order or amount.
                if (existingPayment.OrderId != request.OrderId
                    || existingPayment.Amount != request.Amount
                    || existingPayment.UserName != request.UserName)
                {
                    throw new InvalidOperationException(
                        "Conflicting payment request.");
                }

                // Return the existing result without processing
                // the same payment again.
                return existingPayment.ToDto();
            }

            var payment = new PaymentEntity
            {
                OrderId = request.OrderId,
                UserName = request.UserName,
                Amount = request.Amount,
                SourceEventId = request.SourceEventId,

                // Use a stable payment identifier for the order.
                // Retries must reuse the same provider reference.
                PaymentId = $"PAY-{request.OrderId}",

                Status = PaymentStatus.Processing
            };

            // Delegate payment processing to the provider abstraction.
            // The handler does not depend on a specific payment gateway.
            var result =
                await _paymentProcessor.ProcessPaymentAsync(
                    payment.PaymentId,
                    payment.Amount,
                    cancellationToken);

            OutboxMessage outboxMessage;

            if (result.IsSuccess)
            {
                payment.Status = PaymentStatus.Completed;
                payment.TransactionId = result.TransactionId;
                payment.PaymentDate = DateTime.UtcNow;

                // Notify Ordering Service about successful payment.
                outboxMessage =
                    OutboxMessageFactory.CreatePaymentCompleted(
                        payment);
            }
            else
            {
                payment.Status = PaymentStatus.Failed;

                payment.FailureReason =
                    result.FailureReason
                    ?? "Payment processing failed.";

                // Notify Ordering Service about failed payment.
                outboxMessage =
                    OutboxMessageFactory.CreatePaymentFailed(
                        payment);
            }

            // Save the payment result and outgoing event together.
            // If either insert fails, the transaction is rolled back.
            var createdPayment =
                await _paymentRepository.CreatePaymentWithOutboxAsync(
                    payment,
                    outboxMessage,
                    cancellationToken);

            return createdPayment.ToDto();
        }
    }
}