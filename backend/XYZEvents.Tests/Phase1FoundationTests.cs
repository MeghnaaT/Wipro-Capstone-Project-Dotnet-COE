using Microsoft.EntityFrameworkCore;
using XYZEvents.Domain.Entities;
using XYZEvents.Domain.Enums;
using XYZEvents.Infrastructure.Data;

namespace XYZEvents.Tests;

public class Phase1FoundationTests
{
    [Fact]
    public void DomainEnums_ShouldHaveExpectedValues()
    {
        Assert.Equal(1, (int)UserRole.SuperAdmin);
        Assert.Equal(2, (int)UserRole.EventOrganiser);
        Assert.Equal(3, (int)UserRole.Participant);

        Assert.Equal(1, (int)EventStatus.Draft);
        Assert.Equal(2, (int)EventStatus.Published);
        Assert.Equal(3, (int)EventStatus.Cancelled);
        Assert.Equal(4, (int)EventStatus.Completed);

        Assert.Equal(1, (int)BookingStatus.Confirmed);
        Assert.Equal(2, (int)BookingStatus.Waitlisted);
        Assert.Equal(3, (int)BookingStatus.Cancelled);
        Assert.Equal(4, (int)BookingStatus.Attended);
        Assert.Equal(5, (int)BookingStatus.NoShow);

        Assert.Equal(1, (int)NotificationType.BookingConfirmation);
    }

    [Fact]
    public void ApplicationDbContext_ShouldBuildModel_WithAllExpectedEntityTypes()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=XYZEventsDb;Trusted_Connection=True;TrustServerCertificate=True;")
            .Options;

        using var context = new ApplicationDbContext(options);
        var model = context.Model;

        Assert.NotNull(model.FindEntityType(typeof(ApplicationUser)));
        Assert.NotNull(model.FindEntityType(typeof(EventCategory)));
        Assert.NotNull(model.FindEntityType(typeof(Event)));
        Assert.NotNull(model.FindEntityType(typeof(Booking)));
        Assert.NotNull(model.FindEntityType(typeof(Notification)));
        Assert.NotNull(model.FindEntityType(typeof(EventAttendance)));
    }
}
