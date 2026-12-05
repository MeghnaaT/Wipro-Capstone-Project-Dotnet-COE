using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using XYZEvents.Domain.Entities;

namespace XYZEvents.Infrastructure.Data.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint("CK_Bookings_TicketQuantity", "[TicketQuantity] > 0");
            tableBuilder.HasCheckConstraint("CK_Bookings_TotalAmount", "[TotalAmount] >= 0");
        });

        builder.HasKey(b => b.Id);

        builder.Property(b => b.BookingReference)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(b => b.TicketQuantity)
            .IsRequired()
            .HasDefaultValue(1);

        builder.Property(b => b.TotalAmount)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(b => b.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(b => b.BookingDate)
            .IsRequired();

        builder.Property(b => b.Notes)
            .HasMaxLength(500);

        builder.HasIndex(b => b.BookingReference)
            .IsUnique();

        // Enforce duplicate active registration prevention at the database level
        // Active statuses: Confirmed (1), Waitlisted (2), Attended (4)
        builder.HasIndex(b => new { b.EventId, b.ParticipantId })
            .IsUnique()
            .HasFilter("[Status] IN (1, 2, 4)")
            .HasDatabaseName("IX_Bookings_EventId_ParticipantId_Active");

        builder.HasIndex(b => new { b.EventId, b.Status, b.BookingDate });
        builder.HasIndex(b => b.ParticipantId);

        builder.HasOne(b => b.Event)
            .WithMany(e => e.Bookings)
            .HasForeignKey(b => b.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Participant)
            .WithMany(u => u.Bookings)
            .HasForeignKey(b => b.ParticipantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
