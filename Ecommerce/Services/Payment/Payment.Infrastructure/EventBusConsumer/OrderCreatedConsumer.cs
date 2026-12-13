using EventBus.Messages.Events;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using Payment.Application.Commands;

namespace Payment.Infrastructure.EventBusConsumer
{
    public class OrderCreatedConsumer
        : IConsumer<OrderCreatedEvent>
    {
        private readonly IMediator _mediator;

        private readonly ILogger<OrderCreatedConsumer>
            _logger;

        public OrderCreatedConsumer(
            IMediator mediator,
            ILogger<OrderCreatedConsumer> logger)
        {
            _mediator = mediator;
            _logger = logger;
        }

        public async Task Consume(ConsumeContext<OrderCreatedEvent> context)
        {
            // Retrieve the integration event received
            // from Ordering Service through RabbitMQ.
            var message = context.Message;

            _logger.LogInformation(
                "OrderCreatedEvent received. " +
                "OrderId: {OrderId}, EventId: {EventId}",
                message.OrderId,
                message.EventId);

            // Convert the integration event into an
            // application-level CQRS command.
            var command = new ProcessPaymentCommand(
                message.OrderId,
                message.UserName,
                message.TotalPrice,
                message.EventId);

            // Delegate business logic to MediatR.
            // The consumer should only handle communication,
            // not payment processing or database operations.
            var result = await _mediator.Send(
                command,
                context.CancellationToken);

            _logger.LogInformation(
                "Payment processing finished. " +
                "OrderId: {OrderId}, PaymentId: {PaymentId}, " +
                "Status: {Status}",
                result.OrderId,
                result.PaymentId,
                result.Status);

            // Do not swallow unexpected exceptions.
            // MassTransit must detect failures so that
            // its retry and error-queue policies can execute.
        }
    }
}