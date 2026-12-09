using Games.Application.QuestManagement;

namespace Games.Application.Quests;

public interface IQuestReadRepository
{
    Task<IReadOnlyList<QuestSummaryDto>> GetMyQuestsAsync(Guid authorId);
    Task<QuestDetailDto?> GetByIdAsync(Guid questId, Guid authorId);
}
