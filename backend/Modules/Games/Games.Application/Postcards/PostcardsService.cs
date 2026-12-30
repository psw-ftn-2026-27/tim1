using Exploration.Contracts;
using Games.Application.FrameCollections;
using Games.Application.Images;
using Games.Domain.Postcards;
using Shared.Domain.Exceptions;

namespace Games.Application.Postcards;

public sealed class PostcardsService
{
    private readonly IExplorationApi _explorationApi;
    private readonly IFrameCollectionRepository _frameCollections;
    private readonly IImageReadRepository _images;
    private readonly IPostcardRepository _postcards;
    private readonly IUnitOfWork _unitOfWork;

    public PostcardsService(
        IExplorationApi explorationApi,
        IFrameCollectionRepository frameCollections,
        IImageReadRepository images,
        IPostcardRepository postcards,
        IUnitOfWork unitOfWork)
    {
        _explorationApi = explorationApi;
        _frameCollections = frameCollections;
        _images = images;
        _postcards = postcards;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> SaveAsync(Guid ownerId, Guid sessionId, SavePostcardDto dto)
    {
        var session = await _explorationApi.GetCompletedTourSessionAsync(ownerId, sessionId)
            ?? throw new NotFoundException("Završena sesija ture nije dostupna.");

        var frames = await _frameCollections.GetByPlayerAsync(ownerId)
            ?? throw new DomainException("Preuzmi nagradu za turu da otključaš ram.");
        frames.EnsureTourFrameUnlocked(session.TourId);

        if (dto.PhotoId is Guid photoId && await _images.GetPostcardPhotoAsync(photoId, ownerId) is null)
        {
            throw new NotFoundException("Fotografija nije dostupna.");
        }

        var crop = new PhotoCrop(dto.HorizontalOffset, dto.VerticalOffset, dto.Zoom);
        var message = new PostcardMessage(dto.Message);

        return await _postcards.WithSessionLockAsync(sessionId, async () =>
        {
            var postcard = await _postcards.GetOwnedAsync(ownerId, sessionId);
            if (postcard is null)
            {
                postcard = new Postcard(ownerId, sessionId, session.TourId, session.TourName, session.CompletedAt,
                    dto.PhotoId, crop, message, dto.FrameDesign);
                _postcards.Add(postcard);
            }
            else
            {
                postcard.UpdateDesign(dto.PhotoId, crop, message, dto.FrameDesign);
            }

            await _unitOfWork.SaveChangesAsync();
            return postcard.Id;
        });
    }
}
