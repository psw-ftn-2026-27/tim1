namespace Games.Contracts;

/// <summary>
/// A postcard a user made for a completed tour session, with everything needed to draw it.
/// CompletedAt is in UTC. FrameDesign is null for older postcards saved without a frame; their
/// frame follows from TourId.
/// </summary>
public sealed record PostcardDto(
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
