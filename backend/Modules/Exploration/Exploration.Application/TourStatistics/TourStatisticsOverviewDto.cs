namespace Exploration.Application.TourStatistics;

// CompletedPercentage is 0 to 100, and 0 when the author's tours have no sessions.
public sealed record TourStatisticsOverviewDto(
    int SessionCount,
    double CompletedPercentage,
    List<StatisticsTourDto> Tours);
