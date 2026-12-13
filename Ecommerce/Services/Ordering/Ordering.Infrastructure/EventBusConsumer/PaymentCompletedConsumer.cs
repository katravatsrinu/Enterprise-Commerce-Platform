using EventBus.Messages.Events;
using MassTransit;
using Microsoft.Extensions.Logging;
using Ordering.Application.Commands;
using IMediator = MediatR.IMediator;

namespace Ordering.Infrastructure.EventBusConsumer
{
    public class PaymentCompletedConsumer
        : IConsumer<PaymentCompletedEvent>
    {
        private readonly IMediator _mediator;

        private readonly ILogger<PaymentCompletedConsumer>
            _logger;

        public PaymentCompletedConsumer(
            IMediator mediator,
            ILogger<PaymentCompletedConsumer> logger)
        {
            _mediator = mediator;
            _logger = logger;
        }

        public async Task Consume(
            ConsumeContext<PaymentCompletedEvent> context)
        {
            // Extract the integration event received
            // from RabbitMQ through MassTransit.
            var message = context.Message;

            _logger.LogInformation(
                "PaymentCompletedEvent received. " +
                "OrderId: {OrderId}, PaymentId: {PaymentId}, " +
                "EventId: {EventId}",
                message.OrderId,
                message.PaymentId,
                message.EventId);

            // Convert the external integration event into
            // an internal application command.
            var command = new CompleteOrderPaymentCommand(
                message.OrderId,
                message.PaymentId,
                message.Amount,
                message.PaymentDate,
                message.EventId);

            // Execute the business logic through MediatR.
            var updated = await _mediator.Send(
                command,
                context.CancellationToken);

            _logger.LogInformation(
                "PaymentCompletedEvent handled. " +
                "OrderId: {OrderId}, StatusUpdated: {Updated}",
                message.OrderId,
                updated);

            // When this method completes successfully,
            // MassTransit acknowledges the message.
            // Exceptions are allowed to propagate so that
            // MassTransit can apply its retry policy.
        }
    }
}