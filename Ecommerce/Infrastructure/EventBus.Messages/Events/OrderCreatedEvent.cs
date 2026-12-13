namespace EventBus.Messages.Events
{
    public class OrderCreatedEvent : IntegrationBaseEvent
    {
        public int OrderId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public decimal TotalPrice { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}