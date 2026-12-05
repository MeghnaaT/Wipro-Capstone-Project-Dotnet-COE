using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using XYZEvents.Domain.Entities;

namespace XYZEvents.Infrastructure.Data.Configurations;

public class EventAttendanceConfiguration : IEntityTypeConfiguration<EventAttendance>
{
    public void Configure(EntityTypeBuilder<EventAttendance> builder)
    {
        builder.ToTable("EventAttendances");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.CheckInCode)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(a => a.IsCheckedIn)
            .HasDefaultValue(false);

        builder.HasIndex(a => a.CheckInCode)
            .IsUnique();

        builder.HasIndex(a => a.BookingId)
            .IsUnique();

        builder.HasIndex(a => new { a.EventId, a.IsCheckedIn });

        builder.HasOne(a => a.Event)
            .WithMany(e => e.Attendances)
            .HasForeignKey(a => a.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.User)
            .WithMany(u => u.Attendances)
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Booking)
            .WithOne(b => b.Attendance)
            .HasForeignKey<EventAttendance>(a => a.BookingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.VerifiedByUser)
            .WithMany(u => u.VerifiedAttendances)
            .HasForeignKey(a => a.VerifiedByUserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
