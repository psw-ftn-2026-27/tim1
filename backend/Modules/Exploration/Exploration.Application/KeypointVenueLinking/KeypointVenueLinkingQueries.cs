using Exploration.Application.Tours;
using Hospitality.Contracts;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.KeypointVenueLinking;

public sealed class KeypointVenueLinkingQueries
{
    private readonly ITourReadRepository _tourReadRepository;
    private readonly IHospitalityApi _hospitalityApi;
    private readonly IPaymentApi _paymentApi;

    public KeypointVenueLinkingQueries(
        ITourReadRepository tourReadRepository,
        IHospitalityApi hospitalityApi,
        IPaymentApi paymentApi)
    {
        _tourReadRepository = tourReadRepository;
        _hospitalityApi = hospitalityApi;
        _paymentApi = paymentApi;
    }

    // Returns null when the keypoint is not linked, or when Hospitality no longer has the venue.
    public async Task<LinkedVenueDto?> GetLinkedVenueAsync(Guid tourId, Guid authorId, Guid keypointId)
    {
        var keypoint = await _tourReadRepository.GetKeypointVenueAsync(tourId, authorId, keypointId);
        if (keypoint is null)
        {
            throw new NotFoundException($"Keypoint {keypointId} does not exist.");
        }
        if (keypoint.VenueId is null)
        {
            return null;
        }

        var venues = await _hospitalityApi.GetVenuesAsync([keypoint.VenueId.Value]);
        return venues
            .Select(venue => new LinkedVenueDto(venue.Name, venue.Type.ToString(), venue.Address))
            .FirstOrDefault();
    }

    // The platform has few venues, so Payment is asked about each owner in turn.
    public async Task<List<PremiumVenueDto>> GetPremiumVenuesAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourReadRepository.GetByIdAsync(tourId, authorId);
        if (tour is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }

        var premiumVenues = new List<PremiumVenueDto>();
        foreach (var venue in await _hospitalityApi.GetAllVenuesAsync())
        {
            if (await _paymentApi.IsPremiumAsync(venue.OwnerId))
            {
                premiumVenues.Add(new PremiumVenueDto(venue.Id, venue.Name, venue.Type.ToString(), venue.Address));
            }
        }
        return premiumVenues;
    }
}
