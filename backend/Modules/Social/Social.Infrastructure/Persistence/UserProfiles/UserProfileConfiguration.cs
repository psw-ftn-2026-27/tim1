using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Social.Domain.UserProfiles;

namespace Social.Infrastructure.Persistence.UserProfiles;

internal static class UserProfileConfiguration
{
    public static void ConfigureUserProfiles(this ModelBuilder modelBuilder)
    {
        ConfigureUserProfile(modelBuilder.Entity<UserProfile>());
    }

    private static void ConfigureUserProfile(EntityTypeBuilder<UserProfile> builder)
    {
        builder.Property(profile => profile.Id).ValueGeneratedNever();
        builder.Property(profile => profile.Biography).HasMaxLength(UserProfile.BiographyMaxLength);
        builder.OwnsOne(profile => profile.Name, name =>
        {
            name.Property(personName => personName.FirstName).HasMaxLength(PersonName.MaxLength);
            name.Property(personName => personName.LastName).HasMaxLength(PersonName.MaxLength);
        });

        builder.HasIndex(profile => profile.UserId).IsUnique();
    }
}
