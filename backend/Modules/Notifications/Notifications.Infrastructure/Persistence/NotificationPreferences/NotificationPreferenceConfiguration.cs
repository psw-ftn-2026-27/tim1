using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notifications.Domain.NotificationPreferences;

namespace Notifications.Infrastructure.Persistence.NotificationPreferences;

internal static class NotificationPreferenceConfiguration
{
    public static void ConfigureNotificationPreferences(this ModelBuilder modelBuilder)
    {
        ConfigureNotificationPreference(modelBuilder.Entity<NotificationPreference>());
    }

    private static void ConfigureNotificationPreference(EntityTypeBuilder<NotificationPreference> builder)
    {
        builder.HasIndex(preference => preference.UserId).IsUnique();
        builder.PrimitiveCollection(preference => preference.DisabledTypes)
            .ElementType(type => type.HasConversion<string>());
    }
}
