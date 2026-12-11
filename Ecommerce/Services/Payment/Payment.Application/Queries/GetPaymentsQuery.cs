using MediatR;
using Payment.Application.DTOs;

namespace Payment.Application.Queries
{
    public record GetPaymentsQuery() : IRequest<IReadOnlyList<PaymentDto>>;
}
