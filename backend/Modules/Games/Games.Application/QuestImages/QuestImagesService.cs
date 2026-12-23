using Games.Application.Images;
using Games.Application.Quests;
using Games.Domain.Images;
using Shared.Domain.Exceptions;

namespace Games.Application.QuestImages;

public sealed class QuestImagesService
{
    private readonly IQuestRepository _quests;
    private readonly IImageRepository _images;
    private readonly IImageProcessor _processor;
    private readonly IImageStorage _storage;
    private readonly IUnitOfWork _unitOfWork;

    public QuestImagesService(
        IQuestRepository quests, IImageRepository images, IImageProcessor processor,
        IImageStorage storage, IUnitOfWork unitOfWork)
    {
        _quests = quests;
        _images = images;
        _processor = processor;
        _storage = storage;
        _unitOfWork = unitOfWork;
    }

    public Task<Guid> UploadPhotoAsync(Guid questId, Guid authorId, Stream file)
    {
        return _quests.WithQuestLockAsync(questId, async () =>
        {
            var quest = await _quests.GetOwnedAsync(questId, authorId)
                ?? throw new NotFoundException($"Quest {questId} does not exist.");
            quest.EnsureEditable();

            var processed = _processor.Process(file);
            var image = new Image(processed.Width, processed.Height, processed.Content.Length, quest.Id);
            _images.Add(image);
            await _unitOfWork.SaveChangesAsync();

            await _storage.SaveAsync(image.StoredFileName, processed.Content);
            return image.Id;
        });
    }
}
