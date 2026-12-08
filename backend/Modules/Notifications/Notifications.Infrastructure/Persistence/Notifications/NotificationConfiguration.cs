using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notifications.Domain.Notifications;

namespace Notifications.Infrastructure.Persistence.Notifications;

internal static class NotificationConfiguration
{
    public static void ConfigureNotifications(this ModelBuilder modelBuilder)
    {
        ConfigureNotification(modelBuilder.Entity<Notification>());
    }

    private static void ConfigureNotification(EntityTypeBuilder<Notification> builder)
    {
        builder.Property(notification => notification.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(notification => notification.Priority).HasConversion<string>().HasMaxLength(20);
        builder.Property(notification => notification.Title).HasMaxLength(Notification.MaxTitleLength);
        builder.Property(notification => notification.Text).HasMaxLength(Notification.MaxTextLength);
        builder.HasIndex(notification => notification.RecipientId);

        builder.OwnsMany(notification => notification.Actions, actions => actions.ToJson());
    }
}
