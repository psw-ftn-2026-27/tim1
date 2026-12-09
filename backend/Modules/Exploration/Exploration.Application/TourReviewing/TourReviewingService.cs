using Exploration.Application.TourExecutions;
using Exploration.Application.TourReviews;
using Exploration.Domain.TourReviews;
using Payment.Contracts;

namespace Exploration.Application.TourReviewing;

public sealed class TourReviewingService
{
    private readonly ITourReviewRepository _reviewRepository;
    private readonly ITourExecutionRepository _executionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentApi _paymentApi;
    private readonly TourReviewWriter _writer;

    public TourReviewingService(
        ITourReviewRepository reviewRepository,
        ITourExecutionRepository executionRepository,
        IUnitOfWork unitOfWork,
        IPaymentApi paymentApi,
        TourReviewWriter writer)
    {
        _reviewRepository = reviewRepository;
        _executionRepository = executionRepository;
        _unitOfWork = unitOfWork;
        _paymentApi = paymentApi;
        _writer = writer;
    }

    public async Task<Guid> CreateAsync(Guid touristId, CreateTourReviewDto dto)
    {
        var purchased = await _paymentApi.HasPurchasedAsync(touristId, ProductType.Tour, dto.TourId);
        var executions = await _executionRepository.GetByTouristAndTourAsync(touristId, dto.TourId);
        var existingReview = await _reviewRepository.GetByTouristAndTourAsync(touristId, dto.TourId);

        var review = _writer.Write(dto.Rating, dto.Comment, purchased, executions, existingReview, DateTime.UtcNow);

        _reviewRepository.Add(review);
        await _unitOfWork.SaveChangesAsync();
        return review.Id;
    }
}
