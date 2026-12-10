using Exploration.Domain.Tours;

namespace Exploration.Domain.TourSurveys;

/// <summary>A circle around the location of one response, with the number of responses inside it.</summary>
public sealed record DemandedArea(Coordinate Center, int ResponseCount);
