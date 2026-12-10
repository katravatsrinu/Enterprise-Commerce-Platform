namespace EventBus.Messages.Events
{
    public abstract class IntegrationBaseEvent
    {
        public Guid EventId { get; set; } = Guid.NewGuid();
        public DateTime CreationDate { get; set; } = DateTime.UtcNow;
        
    }
}
