using Exploration.Application.Images;
using Exploration.Application.TourExecutions;
using Exploration.Application.TourReviews;
using Exploration.Domain.TourReviews;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourReviewing;

public sealed class TourReviewingService
{
    private readonly ITourReviewRepository _reviewRepository;
    private readonly ITourExecutionRepository _executionRepository;
    private readonly IImageRepository _imageRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentApi _paymentApi;
    private readonly TourReviewWriter _writer;

    public TourReviewingService(
        ITourReviewRepository reviewRepository,
        ITourExecutionRepository executionRepository,
        IImageRepository imageRepository,
        IUnitOfWork unitOfWork,
        IPaymentApi paymentApi,
        TourReviewWriter writer)
    {
        _reviewRepository = reviewRepository;
        _executionRepository = executionRepository;
        _imageRepository = imageRepository;
        _unitOfWork = unitOfWork;
        _paymentApi = paymentApi;
        _writer = writer;
    }

    public async Task<Guid> CreateAsync(Guid touristId, CreateTourReviewDto dto)
    {
        var purchased = await _paymentApi.HasPurchasedAsync(touristId, ProductType.Tour, dto.TourId);
        var executions = await _executionRepository.GetByTouristAndTourAsync(touristId, dto.TourId);
        var existingReview = await _reviewRepository.GetByTouristAndTourAsync(touristId, dto.TourId);
        var content = new TourReviewContent(dto.Rating, dto.Comment, dto.ImageIds);

        var review = _writer.Write(content, purchased, executions, existingReview, DateTime.UtcNow);
        await AttachImagesAsync(touristId, dto.ImageIds);

        _reviewRepository.Add(review);
        await _unitOfWork.SaveChangesAsync();
        return review.Id;
    }

    public async Task UpdateAsync(Guid touristId, Guid reviewId, UpdateTourReviewDto dto)
    {
        var review = await GetOwnReviewAsync(touristId, reviewId);
        var purchased = await _paymentApi.HasPurchasedAsync(touristId, ProductType.Tour, review.TourId);
        var executions = await _executionRepository.GetByTouristAndTourAsync(touristId, review.TourId);
        var content = new TourReviewContent(dto.Rating, dto.Comment, dto.ImageIds);
        var addedImageIds = dto.ImageIds.Except(review.ImageIds).ToList();

        var removedImageIds = _writer.Edit(review, content, purchased, executions, DateTime.UtcNow);
        await AttachImagesAsync(touristId, addedImageIds);
        await DetachImagesAsync(removedImageIds);

        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<TourReview> GetOwnReviewAsync(Guid touristId, Guid reviewId)
    {
        var review = await _reviewRepository.GetByIdAsync(reviewId);
        if (review is null || review.TouristId != touristId)
        {
            throw new NotFoundException($"Tour review {reviewId} does not exist.");
        }
        return review;
    }

    private async Task AttachImagesAsync(Guid touristId, List<Guid> imageIds)
    {
        var images = await _imageRepository.GetByIdsAsync(imageIds);
        var missingImageId = imageIds.FirstOrDefault(id => images.All(image => image.Id != id));
        if (missingImageId != Guid.Empty)
        {
            throw new NotFoundException($"Image {missingImageId} does not exist.");
        }

        foreach (var image in images)
        {
            image.Attach(touristId);
        }
    }

    private async Task DetachImagesAsync(List<Guid> imageIds)
    {
        var images = await _imageRepository.GetByIdsAsync(imageIds);
        foreach (var image in images)
        {
            image.Detach();
        }
    }
}
