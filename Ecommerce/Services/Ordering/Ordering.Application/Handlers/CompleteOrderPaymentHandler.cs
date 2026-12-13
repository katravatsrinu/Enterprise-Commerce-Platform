using MediatR;
using Microsoft.Extensions.Logging;
using Ordering.Application.Commands;
using Ordering.Core.Entities;
using Ordering.Core.Repositories;

namespace Ordering.Application.Handlers
{
    public class CompleteOrderPaymentHandler
        : IRequestHandler<CompleteOrderPaymentCommand, bool>
    {
        private readonly IOrderRepository _orderRepository;

        private readonly ILogger<CompleteOrderPaymentHandler>
            _logger;

        public CompleteOrderPaymentHandler(
            IOrderRepository orderRepository,
            ILogger<CompleteOrderPaymentHandler> logger)
        {
            _orderRepository = orderRepository;
            _logger = logger;
        }

        public async Task<bool> Handle(
            CompleteOrderPaymentCommand request,
            CancellationToken cancellationToken)
        {
            // Reject invalid integration event data.
            if (request.OrderId <= 0 ||
                request.Amount <= 0 ||
                request.EventId == Guid.Empty ||
                string.IsNullOrWhiteSpace(request.PaymentId))
            {
                throw new ArgumentException(
                    "Invalid payment completed event.");
            }

            // Attempt the status transition atomically.
            var updated = await _orderRepository
                .CompleteOrderPaymentAsync(
                    request.OrderId,
                    request.Amount,
                    cancellationToken);

            if (updated)
            {
                _logger.LogInformation(
                    "Order {OrderId} moved to Processing. " +
                    "PaymentId: {PaymentId}, Amount: {Amount}, " +
                    "PaymentDate: {PaymentDate}, EventId: {EventId}",
                    request.OrderId,
                    request.PaymentId,
                    request.Amount,
                    request.PaymentDate,
                    request.EventId);

                return true;
            }

            // If the update did not happen, inspect the order
            // to distinguish a duplicate from invalid data.
            var order = await _orderRepository
                .GetOrderById(request.OrderId);

            if (order == null)
            {
                throw new InvalidOperationException(
                    $"Order {request.OrderId} was not found.");
            }

            // Never accept a successful payment result when
            // its amount differs from the order total.
            if (order.TotalPrice != request.Amount)
            {
                throw new InvalidOperationException(
                    $"Payment amount mismatch for order " +
                    $"{request.OrderId}.");
            }

            // These states indicate the order has already
            // progressed beyond the Pending payment stage.
            if (order.Status == OrderStatus.Processing ||
                order.Status == OrderStatus.Shipped ||
                order.Status == OrderStatus.Delivered)
            {
                _logger.LogInformation(
                    "Payment completion caused no status change. " +
                    "OrderId: {OrderId}, Status: {Status}, " +
                    "EventId: {EventId}",
                    order.Id,
                    order.Status,
                    request.EventId);

                return false;
            }

            // A successful payment for a cancelled order
            // requires investigation or a refund workflow.
            // Do not silently reopen the cancelled order.
            if (order.Status == OrderStatus.Cancelled)
            {
                throw new InvalidOperationException(
                    $"Successful payment received for cancelled " +
                    $"order {request.OrderId}.");
            }

            throw new InvalidOperationException(
                $"Unable to complete payment for order " +
                $"{request.OrderId}.");
        }
    }
}