using AutoMapper;
using Exploration.Contracts;
using Games.Contracts;
using Shared.Domain.Exceptions;
using Social.Domain.Travels;
using ContractChallengeType = Games.Contracts.ChallengeType;
using DomainChallengeType = Social.Domain.Travels.ChallengeType;

namespace Social.Application.TravelViewing;

public sealed class TravelViewingQueries
{
    private readonly IExplorationApi _explorationApi;
    private readonly IGamesApi _gamesApi;
    private readonly IMapper _mapper;

    public TravelViewingQueries(IExplorationApi explorationApi, IGamesApi gamesApi, IMapper mapper)
    {
        _explorationApi = explorationApi;
        _gamesApi = gamesApi;
        _mapper = mapper;
    }

    public async Task<TravelStatisticsDto> GetMyTravelsAsync(Guid userId)
    {
        var travelHistory = await _explorationApi.GetTravelHistoryAsync(userId);
        var completedChallenges = await _gamesApi.GetCompletedChallengesAsync(userId);

        var statistics = TravelStatisticsCalculator.Calculate(
            travelHistory.Select(ToTourVisit).ToList(),
            completedChallenges.Select(ToSolvedChallenge).ToList(),
            DateTime.UtcNow);

        return _mapper.Map<TravelStatisticsDto>(statistics);
    }

    private static TourVisit ToTourVisit(TourVisitDto visit)
    {
        return new TourVisit(
            visit.TourId,
            visit.CompletedAt,
            visit.ReachedKeypoints
                .Select(keypoint => new ReachedKeypoint(keypoint.KeypointId, keypoint.ReachedAt))
                .ToList());
    }

    private static SolvedChallenge ToSolvedChallenge(CompletedChallengeDto challenge)
    {
        return new SolvedChallenge(ToDomainType(challenge.Type), challenge.CompletedAt, challenge.ExperiencePoints);
    }

    private static DomainChallengeType ToDomainType(ContractChallengeType type)
    {
        return type switch
        {
            ContractChallengeType.Quiz => DomainChallengeType.Quiz,
            ContractChallengeType.Social => DomainChallengeType.Social,
            ContractChallengeType.Location => DomainChallengeType.Location,
            ContractChallengeType.Quest => DomainChallengeType.Quest,
            _ => throw new DomainException($"Challenge type {type} is not known to Social.")
        };
    }
}
