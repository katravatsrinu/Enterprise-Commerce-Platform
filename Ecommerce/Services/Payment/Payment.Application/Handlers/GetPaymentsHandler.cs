using MediatR;
using Payment.Application.DTOs;
using Payment.Application.Mappers;
using Payment.Application.Queries;
using Payment.Core.Repositories;

namespace Payment.Application.Handlers
{
    public class GetPaymentsHandler
        : IRequestHandler<
            GetPaymentsQuery,
            IReadOnlyList<PaymentDto>>
    {
        private readonly IPaymentRepository _paymentRepository;

        public GetPaymentsHandler(
            IPaymentRepository paymentRepository)
        {
            _paymentRepository = paymentRepository;
        }

        public async Task<IReadOnlyList<PaymentDto>> Handle(
            GetPaymentsQuery request,
            CancellationToken cancellationToken)
        {
            // Retrieve payment records through the repository
            // instead of directly accessing the database.
            var payments =
                await _paymentRepository.GetPaymentsAsync(
                    cancellationToken);

            // Convert database entities into response DTOs.
            return payments.ToDtoList();
        }
    }
}