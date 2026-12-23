using Games.Application.Images;
using Games.Application.Quests;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.QuestReview;

public sealed class QuestReviewQueries
{
    private readonly IQuestReadRepository _quests;
    private readonly IImageReadRepository _images;
    private readonly IImageStorage _storage;

    public QuestReviewQueries(IQuestReadRepository quests, IImageReadRepository images, IImageStorage storage)
    {
        _quests = quests;
        _images = images;
        _storage = storage;
    }

    public Task<PageResult<QuestReviewSummaryDto>> GetPendingAsync(int page, int pageSize)
    {
        return _quests.GetPendingAsync(Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
    }

    public async Task<QuestReviewDetailDto> GetByIdAsync(Guid questId)
    {
        return await _quests.GetForReviewAsync(questId)
            ?? throw new NotFoundException($"Quest {questId} does not exist.");
    }

    public async Task<ImageContentDto> GetPhotoAsync(Guid questId, Guid photoId)
    {
        var photo = await _images.GetQuestReviewPhotoAsync(questId, photoId)
            ?? throw new NotFoundException($"Photo {photoId} does not exist.");

        return await _storage.ReadAsync(photo.StoredFileName)
            ?? throw new NotFoundException($"Photo {photoId} does not exist.");
    }
}
