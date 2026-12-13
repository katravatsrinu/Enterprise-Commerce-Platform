using MediatR;

namespace Ordering.Application.Commands
{
    // Represents a failed payment notification.
    // The order will be cancelled as a compensating action.
    public record FailOrderPaymentCommand(
        int OrderId,
        string PaymentId,
        string Reason,
        Guid EventId
    ) : IRequest<bool>;
}