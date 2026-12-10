namespace EventBus.Messages.Events
{
    public class PaymentFailedEvent : IntegrationBaseEvent
    {
        public int OrderId { get; set; }
        public string PaymentId { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
    }
}