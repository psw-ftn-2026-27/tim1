using Exploration.Application.Images;
using Exploration.Application.TourReviews;
using Exploration.Domain.TourReviews;
using Identity.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourReviewing;

public sealed class TourReviewingQueries
{
    private readonly ITourReviewReadRepository _reviewReadRepository;
    private readonly ITourReviewRepository _reviewRepository;
    private readonly IImageReadRepository _imageReadRepository;
    private readonly IImageStorage _imageStorage;
    private readonly IIdentityApi _identityApi;
    private readonly TourRatingCalculator _ratingCalculator;

    public TourReviewingQueries(
        ITourReviewReadRepository reviewReadRepository,
        ITourReviewRepository reviewRepository,
        IImageReadRepository imageReadRepository,
        IImageStorage imageStorage,
        IIdentityApi identityApi,
        TourRatingCalculator ratingCalculator)
    {
        _reviewReadRepository = reviewReadRepository;
        _reviewRepository = reviewRepository;
        _imageReadRepository = imageReadRepository;
        _imageStorage = imageStorage;
        _identityApi = identityApi;
        _ratingCalculator = ratingCalculator;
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

    // The rating is derived by the domain from all the tour's reviews, so this read loads them.
    public async Task<TourReviewOverviewDto> GetOverviewAsync(Guid tourId)
    {
        var tour = await GetReviewedTourAsync(tourId);
        var reviews = await _reviewRepository.GetByTourAsync(tourId);

        var summary = _ratingCalculator.Summarize(tourId, reviews);

        var rating = new TourRatingDto(summary.AverageRating, summary.ReviewCount, [.. summary.RatingCounts]);
        return new TourReviewOverviewDto(tour, rating);
    }

    public async Task<PageResult<TourReviewListItemDto>> GetTourReviewsAsync(Guid tourId, TourReviewSortOrder sort, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);
        await GetReviewedTourAsync(tourId);

        var reviews = await _reviewReadRepository.GetByTourAsync(tourId, sort, page, pageSize);
        return await WithAuthorNamesAsync(reviews);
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

    private async Task<ReviewedTourDto> GetReviewedTourAsync(Guid tourId)
    {
        var tour = await _reviewReadRepository.GetReviewedTourAsync(tourId);
        if (tour is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour;
    }

    private async Task<PageResult<TourReviewListItemDto>> WithAuthorNamesAsync(PageResult<TourReviewListItemDto> reviews)
    {
        var authorIds = reviews.Items.Select(review => review.AuthorId).Distinct().ToList();
        var users = await _identityApi.GetUsersAsync(authorIds);
        var displayNames = users.ToDictionary(user => user.Id, user => user.DisplayName);

        var items = reviews.Items
            .Select(review => review with { AuthorName = displayNames.GetValueOrDefault(review.AuthorId, "") })
            .ToList();
        return new PageResult<TourReviewListItemDto>(items, reviews.TotalCount);
    }
}
