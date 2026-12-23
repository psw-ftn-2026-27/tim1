using FluentAssertions;
using Notifications.Domain.NotificationPreferences;
using Notifications.Domain.Notifications;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Unit.NotificationPreferences;

public class NotificationPreferenceTests
{
    [Fact]
    public void Payment_notifications_cannot_be_turned_off()
    {
        var preference = new NotificationPreference(WellKnownUsers.Explorer);

        var disabling = () => preference.Disable(NotificationType.Payment);

        disabling.Should().Throw<DomainException>();
        preference.IsEnabled(NotificationType.Payment).Should().BeTrue();
    }
}
