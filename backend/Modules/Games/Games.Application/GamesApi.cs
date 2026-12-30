using Games.Application.ChallengeCompletions;
using Games.Contracts;
using Shared.Domain.Exceptions;
using ContractChallengeType = Games.Contracts.ChallengeType;
using DomainChallengeType = Games.Domain.ChallengeCompletions.ChallengeType;

namespace Games.Application;

public sealed class GamesApi : IGamesApi
{
    private readonly IChallengeCompletionReadRepository _completionReadRepository;

    public GamesApi(IChallengeCompletionReadRepository completionReadRepository)
    {
        _completionReadRepository = completionReadRepository;
    }

    public Task<int> GetTotalExperiencePointsAsync(Guid userId)
    {
        return _completionReadRepository.GetTotalExperiencePointsAsync(userId);
    }

    public async Task<List<CompletedChallengeDto>> GetCompletedChallengesAsync(Guid userId)
    {
        var completions = await _completionReadRepository.GetByPlayerAsync(userId);

        return completions
            .Select(completion => new CompletedChallengeDto(
                ToContractType(completion.Type), completion.CompletedAt, completion.ExperiencePoints))
            .ToList();
    }

    private static ContractChallengeType ToContractType(DomainChallengeType type)
    {
        return type switch
        {
            DomainChallengeType.Quiz => ContractChallengeType.Quiz,
            DomainChallengeType.Social => ContractChallengeType.Social,
            DomainChallengeType.Location => ContractChallengeType.Location,
            DomainChallengeType.Quest => ContractChallengeType.Quest,
            _ => throw new DomainException($"Challenge type {type} is not known to other modules.")
        };
    }
}
