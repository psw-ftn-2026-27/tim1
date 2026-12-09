using Games.Application.Images;
using Games.Application.QuestAttempts;
using Games.Application.Quests;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.QuestPlaying;

public sealed class QuestPlayingQueries
{
    private readonly IQuestReadRepository _quests;
    private readonly IQuestAttemptReadRepository _attempts;
    private readonly IImageReadRepository _images;
    private readonly IImageStorage _storage;

    public QuestPlayingQueries(
        IQuestReadRepository quests, IQuestAttemptReadRepository attempts,
        IImageReadRepository images, IImageStorage storage)
    {
        _quests = quests;
        _attempts = attempts;
        _images = images;
        _storage = storage;
    }

    public Task<PageResult<PublishedQuestDto>> GetPublishedAsync(int page, int pageSize)
    {
        return _quests.GetPublishedAsync(Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
    }

    public async Task<QuestPlayStateDto> GetPlayStateAsync(Guid questId, Guid playerId)
    {
        var quest = await _quests.GetPublishedByIdAsync(questId)
            ?? throw new NotFoundException($"Published quest {questId} does not exist.");
        var attempt = await _attempts.GetPlayStateAsync(quest.Id, playerId);

        return new QuestPlayStateDto(quest, attempt);
    }

    public async Task<ImageContentDto> GetStepPhotoAsync(Guid attemptId, Guid stepId, Guid photoId, Guid playerId)
    {
        var photo = await _images.GetQuestStepPhotoAsync(attemptId, stepId, photoId, playerId)
            ?? throw new NotFoundException($"Photo {photoId} does not exist.");

        return await _storage.ReadAsync(photo.StoredFileName)
            ?? throw new NotFoundException($"Photo {photoId} does not exist.");
    }
}
