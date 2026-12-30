using Games.Domain.Postcards;

namespace Games.Application.Postcards;

public sealed record SavePostcardDto(
    Guid? PhotoId,
    double HorizontalOffset,
    double VerticalOffset,
    double Zoom,
    string? Message,
    PostcardFrame? FrameDesign = null);
