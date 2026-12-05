namespace XYZEvents.Domain.Common;

public static class RoleNames
{
    public const string SuperAdmin = "Super Admin";
    public const string EventOrganiser = "Event Organiser";
    public const string Participant = "Participant";

    public static readonly string[] All =
    [
        SuperAdmin,
        EventOrganiser,
        Participant
    ];
}
