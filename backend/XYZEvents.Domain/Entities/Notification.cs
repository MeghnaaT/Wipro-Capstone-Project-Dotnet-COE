using XYZEvents.Domain.Common;
using XYZEvents.Domain.Enums;

namespace XYZEvents.Domain.Entities;

public class Notification : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType Type { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }

    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public Guid? EventId { get; set; }
    public Event? Event { get; set; }
}
