using MediatR;
using Ordering.Application.Commands;
using Ordering.Application.DTOs;
using Ordering.Application.Exceptions;
using Ordering.Core.Entities;
using Ordering.Core.Exceptions;
using Ordering.Core.Repositories;

namespace Ordering.Application.Handlers
{
    public class UpdateOrderHandler
        : IRequestHandler<UpdateOrderCommand, OrderingDto>
    {
        private readonly IOrderRepository _orderRepository;

        public UpdateOrderHandler(
            IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public async Task<OrderingDto> Handle(
            UpdateOrderCommand request,
            CancellationToken cancellationToken)
        {
            // Retrieve the existing order.
            var existingOrder = await _orderRepository
                .GetOrderById(request.Id);

            if (existingOrder == null)
            {
                throw new OrderNotFoundException(request.Id);
            }

            // Convert the requested status into our enum.
            // IsDefined prevents undefined numeric values.
            if (!Enum.TryParse<OrderStatus>(
                    request.Status,
                    true,
                    out var newStatus) ||
                !Enum.IsDefined(newStatus))
            {
                throw new OrderWorkflowException(
                    $"Invalid order status: {request.Status}.");
            }

            // Create a separate entity containing the
            // requested values instead of modifying the
            // currently tracked entity directly.
            var requestedOrder = new Order
            {
                Id = existingOrder.Id,
                UserName = request.UserName,
                TotalPrice = request.TotalPrice,
                OrderDate = existingOrder.OrderDate,
                Status = newStatus
            };

            // The repository validates the workflow and
            // performs the conditional database update.
            var updated = await _orderRepository
                .UpdateOrder(requestedOrder);

            if (!updated)
            {
                throw new OrderNotFoundException(request.Id);
            }

            // Return the successfully accepted order state.
            return new OrderingDto
            {
                Id = requestedOrder.Id,
                UserName = requestedOrder.UserName,
                TotalPrice = requestedOrder.TotalPrice,
                OrderDate = requestedOrder.OrderDate,
                Status = requestedOrder.Status.ToString()
            };
        }
    }
}