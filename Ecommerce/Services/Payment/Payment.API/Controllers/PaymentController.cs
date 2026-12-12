using MediatR;
using Microsoft.AspNetCore.Mvc;
using Payment.Application.DTOs;
using Payment.Application.Queries;

namespace Payment.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentController : ControllerBase
    {
        private readonly IMediator _mediator;

        public PaymentController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [ProducesResponseType(
            typeof(IReadOnlyList<PaymentDto>),
            StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<PaymentDto>>>
            GetPayments(CancellationToken cancellationToken)
        {
            // Delegate the read operation to the
            // corresponding MediatR query handler.
            var payments = await _mediator.Send(
                new GetPaymentsQuery(),
                cancellationToken);

            return Ok(payments);
        }

        [HttpGet("order/{orderId:int}")]
        [ProducesResponseType(
            typeof(PaymentDto),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            StatusCodes.Status404NotFound)]
        [ProducesResponseType(
            StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PaymentDto>>
            GetPaymentByOrderId(
                int orderId,
                CancellationToken cancellationToken)
        {
            // Reject invalid order identifiers.
            if (orderId <= 0)
            {
                return BadRequest(
                    "Order ID must be greater than zero.");
            }

            var payment = await _mediator.Send(
                new GetPaymentByOrderIdQuery(orderId),
                cancellationToken);

            // Return HTTP 404 if the payment does not exist.
            if (payment == null)
            {
                return NotFound(
                    $"Payment not found for order {orderId}.");
            }

            return Ok(payment);
        }
    }
}