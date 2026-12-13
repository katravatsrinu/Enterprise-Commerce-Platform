using Ordering.Core.Entities;

namespace Ordering.Core.Repositories
{
    public interface IOrderRepository
    {
        Task<IEnumerable<Order>> GetOrders(string userName);

        Task<Order> GetOrderById(int id);

        Task<Order> CreateOrder(Order order);

        Task<bool> UpdateOrder(Order order);

        Task<bool> DeleteOrder(int id);

        Task<Order> CreateOrderWithOutbox(
            Order order,
            OutboxMessage outboxMessage);

        // Move a Pending order to Processing only when
        // the paid amount matches the order total.
        Task<bool> CompleteOrderPaymentAsync(
            int orderId,
            decimal amount,
            CancellationToken cancellationToken = default);

        // Cancel an order only if it is still Pending.
        Task<bool> FailOrderPaymentAsync(
            int orderId,
            CancellationToken cancellationToken = default);
    }
}