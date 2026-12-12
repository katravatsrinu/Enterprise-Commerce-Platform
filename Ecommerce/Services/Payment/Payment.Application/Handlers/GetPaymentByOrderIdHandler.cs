using MediatR;
using Payment.Application.DTOs;
using Payment.Application.Mappers;
using Payment.Application.Queries;
using Payment.Core.Repositories;

namespace Payment.Application.Handlers
{
    public class GetPaymentByOrderIdHandler
        : IRequestHandler<
            GetPaymentByOrderIdQuery,
            PaymentDto?>
    {
        private readonly IPaymentRepository _paymentRepository;

        public GetPaymentByOrderIdHandler(
            IPaymentRepository paymentRepository)
        {
            _paymentRepository = paymentRepository;
        }

        public async Task<PaymentDto?> Handle(
            GetPaymentByOrderIdQuery request,
            CancellationToken cancellationToken)
        {
            // OrderId belongs to Ordering Service and is used
            // to identify its corresponding payment record.
            var payment =
                await _paymentRepository.GetPaymentByOrderIdAsync(
                    request.OrderId,
                    cancellationToken);

            // Return null when no payment exists.
            // The API controller will convert this into HTTP 404.
            return payment?.ToDto();
        }
    }
}   