using Games.Domain.Postcards;

namespace Games.Application.Postcards;

public sealed record PostcardDto(
    Guid Id,
    Guid SessionId,
    Guid TourId,
    string TourName,
    DateTime CompletedAt,
    Guid? PhotoId,
    double HorizontalOffset,
    double VerticalOffset,
    double Zoom,
    string Message,
    PostcardFrame? FrameDesign);
