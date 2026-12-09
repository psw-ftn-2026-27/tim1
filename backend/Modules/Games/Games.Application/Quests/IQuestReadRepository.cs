using Games.Application.QuestManagement;
using Games.Application.QuestReview;
using Shared.Domain;

namespace Games.Application.Quests;

public interface IQuestReadRepository
{
    Task<IReadOnlyList<QuestSummaryDto>> GetMyQuestsAsync(Guid authorId);
    Task<QuestDetailDto?> GetByIdAsync(Guid questId, Guid authorId);
    Task<PageResult<QuestReviewSummaryDto>> GetPendingAsync(int page, int pageSize);
    Task<QuestReviewDetailDto?> GetForReviewAsync(Guid questId);
}
