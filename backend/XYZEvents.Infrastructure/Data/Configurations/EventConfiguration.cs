using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using XYZEvents.Domain.Entities;

namespace XYZEvents.Infrastructure.Data.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.ToTable("Events", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint("CK_Events_Times", "[EndTime] > [StartTime]");
            tableBuilder.HasCheckConstraint("CK_Events_RegistrationDates", "[RegistrationEndDate] >= [RegistrationStartDate]");
            tableBuilder.HasCheckConstraint("CK_Events_TicketPrice", "[TicketPrice] >= 0");
            tableBuilder.HasCheckConstraint("CK_Events_TotalCapacity", "[TotalCapacity] > 0");
        });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(e => e.Description)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(e => e.Location)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(e => e.VenueName)
            .HasMaxLength(200);

        builder.Property(e => e.BannerImageUrl)
            .HasMaxLength(500);

        builder.Property(e => e.EventDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(e => e.StartTime)
            .IsRequired();

        builder.Property(e => e.EndTime)
            .IsRequired();

        builder.Property(e => e.RegistrationStartDate)
            .IsRequired();

        builder.Property(e => e.RegistrationEndDate)
            .IsRequired();

        builder.Property(e => e.TicketPrice)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(e => e.TotalCapacity)
            .IsRequired();

        builder.Property(e => e.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(e => e.RowVersion)
            .IsRowVersion();

        builder.HasOne(e => e.Category)
            .WithMany(c => c.Events)
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Organizer)
            .WithMany(u => u.OrganizedEvents)
            .HasForeignKey(e => e.OrganizerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.EventDate);
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => new { e.CategoryId, e.Status });
        builder.HasIndex(e => e.Title);
    }
}
