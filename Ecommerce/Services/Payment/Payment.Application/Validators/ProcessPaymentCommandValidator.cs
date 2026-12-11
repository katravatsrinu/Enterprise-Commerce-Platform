using FluentValidation;
using Payment.Application.Commands;

namespace Payment.Application.Validators
{
    public class ProcessPaymentCommandValidator
        : AbstractValidator<ProcessPaymentCommand>
    {
        public ProcessPaymentCommandValidator()
        {
            // Every payment must belong to a valid order.
            RuleFor(x => x.OrderId)
                .GreaterThan(0)
                .WithMessage("Order ID must be greater than zero.");

            RuleFor(x => x.UserName)
                .NotEmpty()
                .WithMessage("Username is required.")
                .MaximumLength(100)
                .WithMessage(
                    "Username cannot exceed 100 characters.");

            // Prevent invalid monetary values from
            // reaching the payment processor.
            RuleFor(x => x.Amount)
                .GreaterThan(0)
                .WithMessage(
                    "Payment amount must be greater than zero.")
                .PrecisionScale(18, 2, true)
                .WithMessage(
                    "Payment amount must have valid precision.");

            // A stable source event ID is required
            // for duplicate-event detection.
            RuleFor(x => x.SourceEventId)
                .NotEmpty()
                .WithMessage("Source event ID is required.");
        }
    }
}