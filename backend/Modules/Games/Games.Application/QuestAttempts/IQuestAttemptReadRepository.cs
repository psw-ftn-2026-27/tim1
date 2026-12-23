using Games.Application.QuestPlaying;

namespace Games.Application.QuestAttempts;

public interface IQuestAttemptReadRepository
{
    Task<QuestAttemptStateDto?> GetPlayStateAsync(Guid questId, Guid playerId);
}
