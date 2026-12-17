namespace BlindSystem.Domain.Entities.ActionEntity
{
    public class AlertNotificationOutbox : BaseEntity
    {
        public Guid AlertId { get; set; }
        public Alert Alert { get; set; } = null!;
        public DateTime EnqueuedAt { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = "Pending";
    }
}
