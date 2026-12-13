using MediatR;
using Ordering.Application.Commands;
using Ordering.Core.Repositories;

namespace Ordering.Application.Handlers
{
    public class DeleteOrderHandler
        : IRequestHandler<DeleteOrderCommand, bool>
    {
        private readonly IOrderRepository _orderRepository;

        public DeleteOrderHandler(
            IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public async Task<bool> Handle(
            DeleteOrderCommand request,
            CancellationToken cancellationToken)
        {
            // The repository protects persisted orders
            // from physical deletion.
            //
            // Existing order:
            // Throws OrderWorkflowException.
            //
            // Non-existing order:
            // Returns false.
            return await _orderRepository
                .DeleteOrder(request.Id);
        }
    }
}