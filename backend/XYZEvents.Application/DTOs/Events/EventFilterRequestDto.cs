using XYZEvents.Domain.Enums;

namespace XYZEvents.Application.DTOs.Events;

public class EventFilterRequestDto
{
    public Guid? CategoryId { get; set; }
    public string? Search { get; set; }
    public DateTime? EventDate { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public EventStatus? Status { get; set; }
    public string SortBy { get; set; } = "eventDate";
    public string SortOrder { get; set; } = "asc";
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
