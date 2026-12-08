using FluentAssertions;
using Notifications.Domain.Notifications;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Notifications.Tests.Unit.Notifications;

public class NotificationTests
{
    private static readonly Guid FollowRequestId = Guid.Parse("40000000-0000-0000-0000-000000000001");

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Notification_without_a_title_is_refused(string title)
    {
        var making = () => Make(title: title);

        making.Should().Throw<DomainException>();
    }

    [Fact]
    public void Notification_with_a_text_longer_than_five_hundred_characters_is_refused()
    {
        var making = () => Make(text: new string('a', Notification.MaxTextLength + 1));

        making.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("social/clubs")]
    [InlineData("https://example.com/social/clubs")]
    public void Notification_with_a_link_that_is_not_a_frontend_route_is_refused(string link)
    {
        var making = () => Make(link: link);

        making.Should().Throw<DomainException>();
    }

    [Fact]
    public void Notification_with_more_than_two_actions_is_refused()
    {
        var actions = new List<NotificationAction>
        {
            new("accept", "Accept"),
            new("reject", "Reject"),
            new("ignore", "Ignore")
        };

        var making = () => Make(referenceId: FollowRequestId, actions: actions);

        making.Should().Throw<DomainException>();
    }

    [Fact]
    public void Notification_with_a_repeated_action_key_is_refused()
    {
        var actions = new List<NotificationAction> { new("accept", "Accept"), new("accept", "Yes") };

        var making = () => Make(referenceId: FollowRequestId, actions: actions);

        making.Should().Throw<DomainException>();
    }

    [Fact]
    public void Notification_with_actions_but_without_the_thing_they_act_on_is_refused()
    {
        var making = () => Make(referenceId: null, actions: FollowRequestActions());

        making.Should().Throw<DomainException>();
    }

    [Fact]
    public void Notification_with_actions_and_a_group_key_is_refused()
    {
        var making = () => Make(groupKey: "follow-requests", referenceId: FollowRequestId, actions: FollowRequestActions());

        making.Should().Throw<DomainException>();
    }

    [Fact]
    public void Request_without_recipients_is_refused()
    {
        var checking = () => Notification.EnsureRecipients([]);

        checking.Should().Throw<DomainException>();
    }

    [Fact]
    public void Regrouping_takes_the_newest_content_counts_one_more_and_moves_the_time()
    {
        var sentAt = DateTime.UtcNow.AddHours(-1);
        var notification = Make(groupKey: "blog-1-comments", now: sentAt);
        var regroupedAt = DateTime.UtcNow;

        notification.Regroup("New comment", "Ana commented again.", NotificationPriority.High, regroupedAt);

        notification.Title.Should().Be("New comment");
        notification.Text.Should().Be("Ana commented again.");
        notification.Priority.Should().Be(NotificationPriority.High);
        notification.Count.Should().Be(2);
        notification.CreatedAt.Should().Be(regroupedAt);
    }

    [Fact]
    public void Normal_notification_merged_into_an_unread_high_one_keeps_it_high()
    {
        var notification = Make(groupKey: "blog-1-comments", priority: NotificationPriority.High);

        notification.Regroup("New comment", "Ana commented again.", NotificationPriority.Normal, DateTime.UtcNow);

        notification.Priority.Should().Be(NotificationPriority.High);
    }

    [Fact]
    public void Resolved_notification_keeps_the_chosen_action_and_is_read()
    {
        var notification = Make(referenceId: FollowRequestId, actions: FollowRequestActions());

        notification.Resolve("accept", DateTime.UtcNow);

        notification.ResolvedActionKey.Should().Be("accept");
        notification.ReadAt.Should().NotBeNull();
    }

    [Fact]
    public void Resolved_notification_cannot_be_resolved_again()
    {
        var notification = Make(referenceId: FollowRequestId, actions: FollowRequestActions());
        notification.Resolve("accept", DateTime.UtcNow);

        var resolving = () => notification.Resolve("reject", DateTime.UtcNow);

        resolving.Should().Throw<DomainException>();
        notification.ResolvedActionKey.Should().Be("accept");
    }

    [Fact]
    public void Action_the_notification_does_not_offer_is_refused()
    {
        var notification = Make(referenceId: FollowRequestId, actions: FollowRequestActions());

        var resolving = () => notification.Resolve("ignore", DateTime.UtcNow);

        resolving.Should().Throw<DomainException>();
        notification.ResolvedActionKey.Should().BeNull();
        notification.ReadAt.Should().BeNull();
    }

    private static List<NotificationAction> FollowRequestActions() =>
        [new("accept", "Accept"), new("reject", "Reject")];

    private static Notification Make(
        string title = "New follower request",
        string text = "Ana wants to follow you.",
        string? link = null,
        string? groupKey = null,
        Guid? referenceId = null,
        List<NotificationAction>? actions = null,
        DateTime? now = null,
        NotificationPriority priority = NotificationPriority.Normal)
    {
        return new Notification(
            WellKnownUsers.Explorer,
            NotificationType.Follow,
            title,
            text,
            link,
            priority,
            groupKey,
            referenceId,
            actions ?? [],
            now ?? DateTime.UtcNow);
    }
}
