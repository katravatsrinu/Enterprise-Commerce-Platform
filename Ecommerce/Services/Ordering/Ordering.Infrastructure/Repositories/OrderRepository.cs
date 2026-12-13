using EventBus.Messages.Events;
using Microsoft.EntityFrameworkCore;
using Ordering.Core.Constants;
using Ordering.Core.Entities;
using Ordering.Core.Exceptions;
using Ordering.Core.Repositories;
using Ordering.Infrastructure.Data;
using System.Text.Json;

namespace Ordering.Infrastructure.Repositories
{
    public class OrderRepository : IOrderRepository
    {
        private readonly OrderContext _context;

        public OrderRepository(OrderContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Order>> GetOrders(
            string userName)
        {
            return await _context.Orders
                .Where(x => x.UserName == userName)
                .ToListAsync();
        }

        public async Task<Order> GetOrderById(int id)
        {
            return await _context.Orders
                .FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<Order> CreateOrder(Order order)
        {
            _context.Orders.Add(order);

            await _context.SaveChangesAsync();

            return order;
        }

        public async Task<bool> UpdateOrder(Order order)
        {
            // Retrieve the current persisted state without tracking.
            var existingOrder = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == order.Id);

            if (existingOrder == null)
            {
                return false;
            }

            // The payment event contains the original order amount.
            // Changing it after checkout could cause reconciliation
            // problems between Ordering and Payment services.
            if (existingOrder.TotalPrice != order.TotalPrice)
            {
                throw new OrderWorkflowException(
                    "Order amount cannot be modified after checkout.");
            }

            // Prevent reassignment of an order to another customer.
            if (!string.Equals(
                existingOrder.UserName,
                order.UserName,
                StringComparison.Ordinal))
            {
                throw new OrderWorkflowException(
                    "Order ownership cannot be modified.");
            }

            // Prevent invalid manual workflow transitions.
            if (!OrderStatusTransition.CanManuallyTransition(
                existingOrder.Status,
                order.Status))
            {
                throw new OrderWorkflowException(
                    $"Cannot manually change order status from " +
                    $"{existingOrder.Status} to {order.Status}.");
            }

            // Repeating the same status is a successful no-op.
            if (existingOrder.Status == order.Status)
            {
                return true;
            }

            // Update only when the persisted state still matches
            // the state that was previously validated.
            var affectedRows = await _context.Orders
                .Where(x =>
                    x.Id == order.Id &&
                    x.Status == existingOrder.Status &&
                    x.TotalPrice == existingOrder.TotalPrice &&
                    x.UserName == existingOrder.UserName)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        x => x.Status,
                        order.Status));

            // A payment event or another request may have changed
            // the order while this operation was in progress.
            if (affectedRows == 0)
            {
                throw new OrderWorkflowException(
                    "Order state changed during the update. " +
                    "Refresh the order and try again.");
            }

            return true;
        }

        public async Task<bool> DeleteOrder(int id)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (order == null)
            {
                return false;
            }

            // Orders may already have associated payment records
            // or unpublished integration events in another service.
            // Physical deletion would break business history.
            throw new OrderWorkflowException(
                "Orders cannot be physically deleted after checkout.");
        }

        public async Task<Order> CreateOrderWithOutbox(
            Order order,
            OutboxMessage outboxMessage)
        {
            // Both the order and its integration event must
            // be committed within the same local transaction.
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                _context.Orders.Add(order);

                await _context.SaveChangesAsync();

                var integrationEvent =
                    JsonSerializer.Deserialize<OrderCreatedEvent>(
                        outboxMessage.Content)
                    ?? throw new InvalidOperationException(
                        "Invalid OrderCreatedEvent content.");

                // Set the database-generated order ID.
                integrationEvent.OrderId = order.Id;

                outboxMessage.Content =
                    JsonSerializer.Serialize(integrationEvent);

                _context.OutboxMessages.Add(outboxMessage);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return order;
            }
            catch
            {
                await transaction.RollbackAsync();

                throw;
            }
        }

        public async Task<bool> CompleteOrderPaymentAsync(
            int orderId,
            decimal amount,
            CancellationToken cancellationToken = default)
        {
            // Perform an atomic conditional update.
            // The order must still be Pending, and the paid
            // amount must match the original order total.
            var affectedRows = await _context.Orders
                .Where(x =>
                    x.Id == orderId &&
                    x.Status == OrderStatus.Pending &&
                    x.TotalPrice == amount)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        x => x.Status,
                        OrderStatus.Processing),
                    cancellationToken);

            // Zero affected rows means the conditions were
            // not satisfied or the event was already applied.
            return affectedRows > 0;
        }

        public async Task<bool> FailOrderPaymentAsync(
            int orderId,
            CancellationToken cancellationToken = default)
        {
            // Cancel only Pending orders.
            // A delayed failure event must not cancel
            // an order that is already being fulfilled.
            var affectedRows = await _context.Orders
                .Where(x =>
                    x.Id == orderId &&
                    x.Status == OrderStatus.Pending)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        x => x.Status,
                        OrderStatus.Cancelled),
                    cancellationToken);

            return affectedRows > 0;
        }
    }
}