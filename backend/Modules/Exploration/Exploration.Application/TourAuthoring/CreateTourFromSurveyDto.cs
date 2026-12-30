using Exploration.Application.KeypointAuthoring;

namespace Exploration.Application.TourAuthoring;

public sealed record CreateTourFromSurveyDto(CreateTourDto Tour, AddKeypointDto Keypoint);
