using Exploration.Application.Tours;

namespace Exploration.Application.TourBrowsing;

public sealed record TourPreviewDto(
    TourDto Tour,
    decimal? Price,
    bool IsAuthor,
    bool HasPurchased,
    int KeypointCount,
    List<KeypointPreviewDto> Keypoints);
