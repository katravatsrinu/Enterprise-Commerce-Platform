using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Ordering.Application.Commands;
using IMediator = MediatR.IMediator;

namespace Ordering.Infrastructure.EventBusConsumer
{
    public class PaymentFailedConsumer
        : IConsumer<PaymentFailedEvent>
    {
        private readonly IMediator _mediator;

        private readonly ILogger<PaymentFailedConsumer>
            _logger;

        public PaymentFailedConsumer(
            IMediator mediator,
            ILogger<PaymentFailedConsumer> logger)
        {
            _mediator = mediator;
            _logger = logger;
        }

        public async Task Consume(
            ConsumeContext<PaymentFailedEvent> context)
        {
            // Extract the failed payment integration event.
            var message = context.Message;

            _logger.LogWarning(
                "PaymentFailedEvent received. " +
                "OrderId: {OrderId}, PaymentId: {PaymentId}, " +
                "Reason: {Reason}, EventId: {EventId}",
                message.OrderId,
                message.PaymentId,
                message.Reason,
                message.EventId);

            // Convert the integration event into
            // an internal compensating command.
            var command = new FailOrderPaymentCommand(
                message.OrderId,
                message.PaymentId,
                message.Reason,
                message.EventId);

            // Execute the compensating business operation.
            var updated = await _mediator.Send(
                command,
                context.CancellationToken);

            _logger.LogInformation(
                "PaymentFailedEvent handled. " +
                "OrderId: {OrderId}, StatusUpdated: {Updated}",
                message.OrderId,
                updated);

            // Successful execution acknowledges the event.
            // Unexpected exceptions propagate to MassTransit
            // for retry and error queue handling.
        }
    }
}