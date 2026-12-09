using Exploration.Application.Images;
using Exploration.Application.TourReviews;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourReviewing;

public sealed class TourReviewingQueries
{
    private readonly ITourReviewReadRepository _reviewReadRepository;
    private readonly IImageReadRepository _imageReadRepository;
    private readonly IImageStorage _imageStorage;

    public TourReviewingQueries(
        ITourReviewReadRepository reviewReadRepository,
        IImageReadRepository imageReadRepository,
        IImageStorage imageStorage)
    {
        _reviewReadRepository = reviewReadRepository;
        _imageReadRepository = imageReadRepository;
        _imageStorage = imageStorage;
    }

    // The tourist's own review of the tour, so the review screen can offer to change it.
    public async Task<TourReviewDto> GetMyReviewAsync(Guid touristId, Guid tourId)
    {
        var review = await _reviewReadRepository.GetByTouristAndTourAsync(touristId, tourId);
        if (review is null)
        {
            throw new NotFoundException($"The tourist has not reviewed tour {tourId}.");
        }
        return review;
    }

    // Reviews are public, so any explorer gets an image the review shows, and no other image.
    public async Task<ImageContentDto> GetReviewImageAsync(Guid reviewId, Guid imageId)
    {
        if (!await _reviewReadRepository.ShowsImageAsync(reviewId, imageId))
        {
            throw new NotFoundException($"Tour review {reviewId} has no image {imageId}.");
        }

        var storedFileName = await _imageReadRepository.GetStoredFileNameAsync(imageId);
        if (storedFileName is null)
        {
            throw new NotFoundException($"Image {imageId} does not exist.");
        }

        var content = await _imageStorage.ReadAsync(storedFileName);
        if (content is null)
        {
            throw new NotFoundException($"Image {imageId} does not exist.");
        }
        return content;
    }
}
