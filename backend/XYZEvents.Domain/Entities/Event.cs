using XYZEvents.Domain.Common;
using XYZEvents.Domain.Enums;

namespace XYZEvents.Domain.Entities;

public class Event : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string VenueName { get; set; } = string.Empty;
    public string? BannerImageUrl { get; set; }

    public DateTime EventDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public DateTime RegistrationStartDate { get; set; }
    public DateTime RegistrationEndDate { get; set; }

    public decimal TicketPrice { get; set; }
    public int TotalCapacity { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Draft;

    public Guid CategoryId { get; set; }
    public EventCategory Category { get; set; } = null!;

    public Guid OrganizerId { get; set; }
    public ApplicationUser Organizer { get; set; } = null!;

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<EventAttendance> Attendances { get; set; } = new List<EventAttendance>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public DateTime GetEventEndDateTimeUtc() => EventDate.Date.Add(EndTime);

    public bool CanAcceptRegistrations(DateTime utcNow)
    {
        if (Status != EventStatus.Published)
        {
            return false;
        }

        if (GetEventEndDateTimeUtc() <= utcNow)
        {
            return false;
        }

        return utcNow >= RegistrationStartDate && utcNow <= RegistrationEndDate;
    }
}
