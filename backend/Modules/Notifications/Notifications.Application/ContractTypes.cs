using Shared.Domain.Exceptions;
using ContractNotificationPriority = Notifications.Contracts.NotificationPriority;
using ContractNotificationType = Notifications.Contracts.NotificationType;
using DomainNotificationPriority = Notifications.Domain.Notifications.NotificationPriority;
using DomainNotificationType = Notifications.Domain.Notifications.NotificationType;

namespace Notifications.Application;

/// <summary>
/// Translates the contract's enums into the domain's and back, so the domain never depends
/// on Contracts. Used where the contract meets the module: NotificationsApi and the handlers.
/// </summary>
public static class ContractTypes
{
    public static DomainNotificationType ToDomain(ContractNotificationType type)
    {
        return type switch
        {
            ContractNotificationType.Payment => DomainNotificationType.Payment,
            ContractNotificationType.Club => DomainNotificationType.Club,
            ContractNotificationType.Announcement => DomainNotificationType.Announcement,
            ContractNotificationType.Challenge => DomainNotificationType.Challenge,
            ContractNotificationType.Follow => DomainNotificationType.Follow,
            ContractNotificationType.Partnership => DomainNotificationType.Partnership,
            _ => throw new DomainException($"Notification type {type} does not exist.")
        };
    }

    public static ContractNotificationType ToContract(DomainNotificationType type)
    {
        return type switch
        {
            DomainNotificationType.Payment => ContractNotificationType.Payment,
            DomainNotificationType.Club => ContractNotificationType.Club,
            DomainNotificationType.Announcement => ContractNotificationType.Announcement,
            DomainNotificationType.Challenge => ContractNotificationType.Challenge,
            DomainNotificationType.Follow => ContractNotificationType.Follow,
            DomainNotificationType.Partnership => ContractNotificationType.Partnership,
            _ => throw new DomainException($"Notification type {type} does not exist.")
        };
    }

    public static DomainNotificationPriority ToDomain(ContractNotificationPriority priority)
    {
        return priority switch
        {
            ContractNotificationPriority.Normal => DomainNotificationPriority.Normal,
            ContractNotificationPriority.High => DomainNotificationPriority.High,
            _ => throw new DomainException($"Notification priority {priority} does not exist.")
        };
    }
}
