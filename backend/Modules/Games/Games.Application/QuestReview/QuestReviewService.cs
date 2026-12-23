using Games.Application.Quests;
using Games.Domain.Quests;
using Shared.Domain.Exceptions;

namespace Games.Application.QuestReview;

public sealed class QuestReviewService
{
    private readonly IQuestRepository _quests;
    private readonly IUnitOfWork _unitOfWork;

    public QuestReviewService(IQuestRepository quests, IUnitOfWork unitOfWork)
    {
        _quests = quests;
        _unitOfWork = unitOfWork;
    }

    public Task PublishAsync(Guid questId)
    {
        return DecideAsync(questId, quest => quest.Publish());
    }

    public Task ReturnForRevisionAsync(Guid questId, ReturnQuestForRevisionDto dto)
    {
        return DecideAsync(questId, quest => quest.ReturnForRevision(dto.Reason));
    }

    private Task DecideAsync(Guid questId, Action<Quest> decide)
    {
        return _quests.WithQuestLockAsync(questId, async () =>
        {
            var quest = await _quests.GetByIdAsync(questId)
                ?? throw new NotFoundException($"Quest {questId} does not exist.");
            decide(quest);
            return await _unitOfWork.SaveChangesAsync();
        });
    }
}
