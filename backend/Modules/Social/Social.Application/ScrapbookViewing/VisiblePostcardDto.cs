using Social.Application.Postcards;

namespace Social.Application.ScrapbookViewing;

/// <summary>
/// How a postcard from a scrapbook looks, for everyone who may see the scrapbook. It has no
/// session ID, because that one serves only the owner. CompletedAt is in UTC. FrameDesign is null
/// for older postcards saved without a frame; their frame follows from TourId.
/// </summary>
public sealed record VisiblePostcardDto(
    Guid Id,
    Guid TourId,
    string TourName,
    DateTime CompletedAt,
    bool HasPhoto,
    double HorizontalOffset,
    double VerticalOffset,
    double Zoom,
    string Message,
    PostcardFrame? FrameDesign);
