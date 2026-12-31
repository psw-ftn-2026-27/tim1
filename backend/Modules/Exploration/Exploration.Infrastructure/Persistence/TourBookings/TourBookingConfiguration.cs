using Exploration.Domain.TourBookings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exploration.Infrastructure.Persistence.TourBookings;

internal static class TourBookingConfiguration
{
    public static void ConfigureTourBookings(this ModelBuilder modelBuilder)
    {
        ConfigureTourBooking(modelBuilder.Entity<TourBooking>());
    }

    private static void ConfigureTourBooking(EntityTypeBuilder<TourBooking> builder)
    {
        builder.Property(booking => booking.Transport).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(booking => booking.Departure);
        builder.HasIndex(booking => new { booking.TouristId, booking.TourId });

        builder.OwnsMany(booking => booking.Notices, notices =>
        {
            notices.ToJson();
            notices.Property(notice => notice.Id).ValueGeneratedNever();
            notices.Property(notice => notice.Status).HasConversion<string>();
        });
    }
}
