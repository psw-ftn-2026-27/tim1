using Exploration.Application.Tours;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourSurveyResults;

public sealed record DifficultyVotesDto(TourDifficulty Difficulty, int Votes);

public sealed record TagVotesDto(string Tag, int Votes);

public sealed record TransportCountDto(TransportMode Transport, int Count);

public sealed record DemandedAreaDto(CoordinateDto Center, int ResponseCount);

public sealed record TourSurveyResultsDto(
    string Name,
    string Description,
    List<DifficultyVotesDto> DifficultyVotes,
    List<TagVotesDto> TagVotes,
    List<TransportCountDto> TransportDistribution,
    List<CoordinateDto> Locations,
    DemandedAreaDto? MostDemandedArea);
