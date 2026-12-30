using Social.Application.Postcards;

namespace Social.Application.PostcardViewing;

/// <summary>
/// One postcard in its owner's album. CompletedAt is in UTC. FrameDesign is null for older
/// postcards saved without a frame; their frame follows from TourId.
/// </summary>
public sealed record MyPostcardDto(
    Guid Id,
    Guid SessionId,
    Guid TourId,
    string TourName,
    DateTime CompletedAt,
    bool HasPhoto,
    double HorizontalOffset,
    double VerticalOffset,
    double Zoom,
    string Message,
    PostcardFrame? FrameDesign);
