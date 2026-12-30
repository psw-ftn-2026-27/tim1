using Hospitality.Domain.PartnershipApplications;
using Hospitality.Domain.Venues;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hospitality.Infrastructure.Persistence.Venues;

internal static class VenueConfiguration
{
    public static void ConfigureVenues(this ModelBuilder modelBuilder)
    {
        ConfigureVenue(modelBuilder.Entity<Venue>());
    }

    // The lengths are those of the application the venue is copied from.
    private static void ConfigureVenue(EntityTypeBuilder<Venue> builder)
    {
        builder.Property(venue => venue.Name).HasMaxLength(PartnershipApplication.NameMaxLength);
        builder.Property(venue => venue.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(venue => venue.Address).HasMaxLength(PartnershipApplication.AddressMaxLength);
        builder.ComplexProperty(venue => venue.Location);
        builder.Property(venue => venue.Phone).HasMaxLength(PartnershipApplication.PhoneMaxLength);

        builder.HasIndex(venue => venue.OwnerId).IsUnique();
    }
}
