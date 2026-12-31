using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Hospitality.Contracts;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.KeypointVenueLinking;

public sealed class KeypointVenueLinkingService
{
    private readonly ITourRepository _tourRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IHospitalityApi _hospitalityApi;
    private readonly IPaymentApi _paymentApi;

    public KeypointVenueLinkingService(
        ITourRepository tourRepository,
        IUnitOfWork unitOfWork,
        IHospitalityApi hospitalityApi,
        IPaymentApi paymentApi)
    {
        _tourRepository = tourRepository;
        _unitOfWork = unitOfWork;
        _hospitalityApi = hospitalityApi;
        _paymentApi = paymentApi;
    }

    // Premium belongs to the venue's owner, so Payment is asked about the owner Hospitality names.
    public async Task LinkKeypointToVenueAsync(Guid tourId, Guid authorId, Guid keypointId, LinkKeypointToVenueDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);
        var venues = await _hospitalityApi.GetVenuesAsync([dto.VenueId]);
        var venue = venues.FirstOrDefault();
        if (venue is null)
        {
            throw new NotFoundException($"Venue {dto.VenueId} does not exist.");
        }
        var venueIsPremium = await _paymentApi.IsPremiumAsync(venue.OwnerId);

        tour.LinkKeypointToVenue(keypointId, venue.Id, venueIsPremium);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task UnlinkKeypointFromVenueAsync(Guid tourId, Guid authorId, Guid keypointId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.UnlinkKeypointFromVenue(keypointId);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Tour> GetOwnedTourAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour;
    }
}
