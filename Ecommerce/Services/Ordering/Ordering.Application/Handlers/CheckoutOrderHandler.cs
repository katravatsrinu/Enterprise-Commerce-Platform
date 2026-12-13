using MediatR;
using Ordering.Application.Commands;
using Ordering.Application.DTOs;
using Ordering.Application.Extensions;
using Ordering.Core.Entities;
using Ordering.Core.Repositories;

namespace Ordering.Application.Handlers
{
    public class CheckoutOrderHandler
        : IRequestHandler<CheckoutOrderCommand, OrderingDto>
    {
        private readonly IOrderRepository _orderRepository;

        public CheckoutOrderHandler(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public async Task<OrderingDto> Handle(
            CheckoutOrderCommand request,
            CancellationToken cancellationToken)
        {
            // Create a new order with Pending status.
            var order = new Order
            {
                UserName = request.UserName,
                TotalPrice = request.TotalPrice,
                OrderDate = DateTime.UtcNow,
                Status = OrderStatus.Pending
            };

            // Create the OrderCreated integration event
            // and serialize it into an OutboxMessage.
            var outboxMessage =
                OutboxMessageFactory.CreateOrderCreated(order);

            // Save both the order and outbox message
            // within the same database transaction.
            var createdOrder = await _orderRepository
                .CreateOrderWithOutbox(order, outboxMessage);

            // Return the newly created order.
            return new OrderingDto
            {
                Id = createdOrder.Id,
                UserName = createdOrder.UserName,
                TotalPrice = createdOrder.TotalPrice,
                OrderDate = createdOrder.OrderDate,
                Status = createdOrder.Status.ToString()
            };
        }
    }
}