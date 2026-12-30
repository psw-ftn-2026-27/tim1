using Games.Application.ChallengeCompletions;
using Games.Application.PostcardPhotos;
using Games.Application.Postcards;
using Games.Contracts;
using Shared.Domain.Exceptions;
using ContractChallengeType = Games.Contracts.ChallengeType;
using ContractPostcardDto = Games.Contracts.PostcardDto;
using ContractPostcardFrame = Games.Contracts.PostcardFrame;
using DomainChallengeType = Games.Domain.ChallengeCompletions.ChallengeType;
using DomainPostcardFrame = Games.Domain.Postcards.PostcardFrame;

namespace Games.Application;

public sealed class GamesApi : IGamesApi
{
    private readonly IChallengeCompletionReadRepository _completionReadRepository;
    private readonly IPostcardReadRepository _postcardReadRepository;
    private readonly PostcardPhotosQueries _postcardPhotosQueries;

    public GamesApi(
        IChallengeCompletionReadRepository completionReadRepository,
        IPostcardReadRepository postcardReadRepository,
        PostcardPhotosQueries postcardPhotosQueries)
    {
        _completionReadRepository = completionReadRepository;
        _postcardReadRepository = postcardReadRepository;
        _postcardPhotosQueries = postcardPhotosQueries;
    }

    public Task<int> GetTotalExperiencePointsAsync(Guid userId)
    {
        return _completionReadRepository.GetTotalExperiencePointsAsync(userId);
    }

    public async Task<List<CompletedChallengeDto>> GetCompletedChallengesAsync(Guid userId)
    {
        var completions = await _completionReadRepository.GetByPlayerAsync(userId);

        return completions
            .Select(completion => new CompletedChallengeDto(
                ToContractType(completion.Type), completion.CompletedAt, completion.ExperiencePoints))
            .ToList();
    }

    public async Task<List<ContractPostcardDto>> GetPostcardsAsync(Guid ownerId)
    {
        var postcards = await _postcardReadRepository.GetAllOwnedAsync(ownerId);

        return postcards
            .Select(postcard => new ContractPostcardDto(
                postcard.Id, postcard.SessionId, postcard.TourId, postcard.TourName, postcard.CompletedAt,
                postcard.PhotoId is not null, postcard.HorizontalOffset, postcard.VerticalOffset, postcard.Zoom,
                postcard.Message, ToContractFrame(postcard.FrameDesign)))
            .ToList();
    }

    public async Task<PostcardPhotoDto?> GetPostcardPhotoAsync(Guid ownerId, Guid postcardId)
    {
        if (await _postcardReadRepository.GetPhotoIdAsync(ownerId, postcardId) is not Guid photoId)
        {
            return null;
        }

        var photo = await _postcardPhotosQueries.GetAsync(ownerId, photoId);
        return new PostcardPhotoDto(photo.Content, photo.ContentType);
    }

    private static ContractPostcardFrame? ToContractFrame(DomainPostcardFrame? frame)
    {
        return frame switch
        {
            null => null,
            DomainPostcardFrame.Gilded => ContractPostcardFrame.Gilded,
            DomainPostcardFrame.Botanical => ContractPostcardFrame.Botanical,
            DomainPostcardFrame.Copper => ContractPostcardFrame.Copper,
            DomainPostcardFrame.Walnut => ContractPostcardFrame.Walnut,
            DomainPostcardFrame.Porcelain => ContractPostcardFrame.Porcelain,
            DomainPostcardFrame.Airmail => ContractPostcardFrame.Airmail,
            _ => throw new DomainException($"Postcard frame {frame} is not known to other modules.")
        };
    }

    private static ContractChallengeType ToContractType(DomainChallengeType type)
    {
        return type switch
        {
            DomainChallengeType.Quiz => ContractChallengeType.Quiz,
            DomainChallengeType.Social => ContractChallengeType.Social,
            DomainChallengeType.Location => ContractChallengeType.Location,
            DomainChallengeType.Quest => ContractChallengeType.Quest,
            _ => throw new DomainException($"Challenge type {type} is not known to other modules.")
        };
    }
}
