using Exploration.Domain.Tours;

namespace Exploration.Application.TourStatistics;

public sealed record StatisticsTourDto(Guid Id, string Name, TourStatus Status);
