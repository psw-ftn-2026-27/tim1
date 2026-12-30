using Games.Application.Images;
using Games.Application.Quests;
using Identity.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.QuestReview;

public sealed class QuestReviewQueries
{
    private readonly IQuestReadRepository _quests;
    private readonly IImageReadRepository _images;
    private readonly IImageStorage _storage;
    private readonly IIdentityApi _identityApi;

    public QuestReviewQueries(
        IQuestReadRepository quests, IImageReadRepository images, IImageStorage storage, IIdentityApi identityApi)
    {
        _quests = quests;
        _images = images;
        _storage = storage;
        _identityApi = identityApi;
    }

    public async Task<PageResult<QuestReviewSummaryDto>> GetPendingAsync(int page, int pageSize)
    {
        var pending = await _quests.GetPendingAsync(Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
        var authors = await _identityApi.GetUsersAsync(pending.Items.Select(quest => quest.AuthorId).Distinct().ToList());
        var displayNames = authors.ToDictionary(author => author.Id, author => author.DisplayName);

        var items = pending.Items
            .Select(quest => quest with { AuthorName = displayNames.GetValueOrDefault(quest.AuthorId, "") })
            .ToList();
        return new PageResult<QuestReviewSummaryDto>(items, pending.TotalCount);
    }

    public async Task<QuestReviewDetailDto> GetByIdAsync(Guid questId)
    {
        var quest = await _quests.GetForReviewAsync(questId)
            ?? throw new NotFoundException($"Quest {questId} does not exist.");
        var authors = await _identityApi.GetUsersAsync([quest.AuthorId]);

        return quest with { AuthorName = authors.SingleOrDefault()?.DisplayName ?? "" };
    }

    public async Task<ImageContentDto> GetPhotoAsync(Guid questId, Guid photoId)
    {
        var photo = await _images.GetQuestReviewPhotoAsync(questId, photoId)
            ?? throw new NotFoundException($"Photo {photoId} does not exist.");

        return await _storage.ReadAsync(photo.StoredFileName)
            ?? throw new NotFoundException($"Photo {photoId} does not exist.");
    }
}
