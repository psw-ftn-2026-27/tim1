using AutoMapper;
using Notifications.Application.Notifications;
using Notifications.Domain.Notifications;

namespace Notifications.Application;

public sealed class NotificationsMapperProfile : Profile
{
    public NotificationsMapperProfile()
    {
        CreateMap<Notification, NotificationDto>();
        CreateMap<NotificationAction, NotificationActionDto>();
    }
}
