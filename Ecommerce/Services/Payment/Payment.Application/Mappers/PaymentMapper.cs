using Payment.Application.DTOs;
using PaymentEntity = Payment.Core.Entities.Payment;

namespace Payment.Application.Mappers
{
    public static class PaymentMapper
    {
        // Converts a domain entity into an API response DTO.
        public static PaymentDto ToDto(
            this PaymentEntity payment)
        {
            return new PaymentDto
            {
                Id = payment.Id,
                OrderId = payment.OrderId,
                UserName = payment.UserName,
                PaymentId = payment.PaymentId,
                Amount = payment.Amount,

                // Convert the enum into a readable string.
                Status = payment.Status.ToString(),

                TransactionId = payment.TransactionId,
                PaymentDate = payment.PaymentDate,
                FailureReason = payment.FailureReason,
                CreatedDate = payment.CreatedDate,
                UpdatedDate = payment.UpdatedDate
            };
        }

        // Reuse the single-entity mapper when converting
        // a collection of payment records.
        public static IReadOnlyList<PaymentDto> ToDtoList(
            this IEnumerable<PaymentEntity> payments)
        {
            return payments
                .Select(payment => payment.ToDto())
                .ToList();
        }
    }
}