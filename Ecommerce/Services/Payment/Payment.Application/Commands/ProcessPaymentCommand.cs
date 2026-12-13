using MediatR;
using Payment.Application.DTOs;

namespace Payment.Application.Commands
{
    public record ProcessPaymentCommand(int OrderId, string UserName, decimal Amount, Guid SourceEventId ) : IRequest<PaymentDto>;

}
