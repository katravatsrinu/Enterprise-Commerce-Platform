namespace EventBus.Messages.Events
{
    public class PaymentCompletedEvent : IntegrationBaseEvent
    {
        public int OrderId { get; set; }
        public string PaymentId { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
    }
}