namespace Payment.Application.DTOs
{
    public class PaymentDto
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public string UserName { get; set; } = string.Empty;

        public string PaymentId { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        // Return a readable status instead of an enum value.
        public string Status { get; set; } = string.Empty;

        public string? TransactionId { get; set; }

        public DateTime? PaymentDate { get; set; }

        public string? FailureReason { get; set; }

        public DateTime CreatedDate { get; set; }

        public DateTime? UpdatedDate { get; set; }
    }
}