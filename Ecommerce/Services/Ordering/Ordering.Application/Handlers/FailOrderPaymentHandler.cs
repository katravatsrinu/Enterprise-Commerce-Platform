using MediatR;
using Microsoft.Extensions.Logging;
using Ordering.Application.Commands;
using Ordering.Core.Entities;
using Ordering.Core.Repositories;

namespace Ordering.Application.Handlers
{
    public class FailOrderPaymentHandler
        : IRequestHandler<FailOrderPaymentCommand, bool>
    {
        private readonly IOrderRepository _orderRepository;

        private readonly ILogger<FailOrderPaymentHandler>
            _logger;

        public FailOrderPaymentHandler(
            IOrderRepository orderRepository,
            ILogger<FailOrderPaymentHandler> logger)
        {
            _orderRepository = orderRepository;
            _logger = logger;
        }

        public async Task<bool> Handle(
            FailOrderPaymentCommand request,
            CancellationToken cancellationToken)
        {
            // Validate the incoming payment failure event.
            if (request.OrderId <= 0 ||
                request.EventId == Guid.Empty ||
                string.IsNullOrWhiteSpace(request.PaymentId) ||
                string.IsNullOrWhiteSpace(request.Reason))
            {
                throw new ArgumentException(
                    "Invalid payment failed event.");
            }

            // Perform the compensating action.
            // Only a Pending order can be cancelled
            // by this payment failure event.
            var updated = await _orderRepository
                .FailOrderPaymentAsync(
                    request.OrderId,
                    cancellationToken);

            if (updated)
            {
                _logger.LogWarning(
                    "Order {OrderId} cancelled due to payment " +
                    "failure. PaymentId: {PaymentId}, " +
                    "Reason: {Reason}, EventId: {EventId}",
                    request.OrderId,
                    request.PaymentId,
                    request.Reason,
                    request.EventId);

                return true;
            }

            var order = await _orderRepository
                .GetOrderById(request.OrderId);

            if (order == null)
            {
                throw new InvalidOperationException(
                    $"Order {request.OrderId} was not found.");
            }

            // The order is already cancelled.
            // Repeated failure events must not change it again.
            if (order.Status == OrderStatus.Cancelled)
            {
                _logger.LogInformation(
                    "Payment failure caused no status change. " +
                    "Order {OrderId} is already cancelled. " +
                    "EventId: {EventId}",
                    request.OrderId,
                    request.EventId);

                return false;
            }

            // A failure notification for an order that has
            // already progressed is a conflicting event.
            // Do not cancel the order automatically.
            throw new InvalidOperationException(
                $"Cannot apply payment failure to order " +
                $"{request.OrderId} with status {order.Status}.");
        }
    }
}