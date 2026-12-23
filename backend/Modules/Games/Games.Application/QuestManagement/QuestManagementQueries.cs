using Games.Application.Quests;
using Shared.Domain.Exceptions;

namespace Games.Application.QuestManagement;

public sealed class QuestManagementQueries
{
    private readonly IQuestReadRepository _quests;

    public QuestManagementQueries(IQuestReadRepository quests)
    {
        _quests = quests;
    }

    public Task<IReadOnlyList<QuestSummaryDto>> GetMyQuestsAsync(Guid authorId)
    {
        return _quests.GetMyQuestsAsync(authorId);
    }

    public async Task<QuestDetailDto> GetByIdAsync(Guid questId, Guid authorId)
    {
        return await _quests.GetByIdAsync(questId, authorId)
            ?? throw new NotFoundException($"Quest {questId} does not exist.");
    }
}
