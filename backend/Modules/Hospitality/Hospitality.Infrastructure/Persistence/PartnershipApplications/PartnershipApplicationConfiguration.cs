using Hospitality.Domain.PartnershipApplications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hospitality.Infrastructure.Persistence.PartnershipApplications;

internal static class PartnershipApplicationConfiguration
{
    public static void ConfigurePartnershipApplications(this ModelBuilder modelBuilder)
    {
        ConfigurePartnershipApplication(modelBuilder.Entity<PartnershipApplication>());
    }

    private static void ConfigurePartnershipApplication(EntityTypeBuilder<PartnershipApplication> builder)
    {
        builder.Property(application => application.VenueName).HasMaxLength(PartnershipApplication.NameMaxLength);
        builder.Property(application => application.VenueType).HasConversion<string>().HasMaxLength(20);
        builder.Property(application => application.Address).HasMaxLength(PartnershipApplication.AddressMaxLength);
        builder.ComplexProperty(application => application.Location);
        builder.Property(application => application.ContactName).HasMaxLength(PartnershipApplication.NameMaxLength);
        builder.Property(application => application.Email).HasMaxLength(PartnershipApplication.EmailMaxLength);
        builder.Property(application => application.Phone).HasMaxLength(PartnershipApplication.PhoneMaxLength);
        builder.Property(application => application.Message).HasMaxLength(PartnershipApplication.MessageMaxLength);
        builder.Property(application => application.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(application => application.RejectionReason).HasMaxLength(PartnershipApplication.ReasonMaxLength);

        builder.HasIndex(application => application.Email).IsUnique().HasFilter("\"Status\" = 'Pending'");
        builder.HasIndex(application => application.SubmittedAt);
    }
}
