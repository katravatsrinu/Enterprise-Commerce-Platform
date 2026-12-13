using MediatR;

namespace Ordering.Application.Commands
{
    // Represents a successful payment notification
    // received from Payment Service.
    public record CompleteOrderPaymentCommand(
        int OrderId,
        string PaymentId,
        decimal Amount,
        DateTime PaymentDate,
        Guid EventId
    ) : IRequest<bool>;
}