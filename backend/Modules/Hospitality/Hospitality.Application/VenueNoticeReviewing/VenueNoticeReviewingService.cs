using Exploration.Contracts;
using Hospitality.Application.Venues;
using Shared.Domain.Exceptions;

namespace Hospitality.Application.VenueNoticeReviewing;

/// <summary>
/// The notices belong to Exploration, so Hospitality stores nothing: it loads the venue of the
/// signed-in owner (P1) and hands only its ID to Exploration, which decides and saves.
/// </summary>
public sealed class VenueNoticeReviewingService
{
    private readonly IVenueRepository _venueRepository;
    private readonly IExplorationApi _explorationApi;

    public VenueNoticeReviewingService(IVenueRepository venueRepository, IExplorationApi explorationApi)
    {
        _venueRepository = venueRepository;
        _explorationApi = explorationApi;
    }

    public async Task ConfirmNoticeAsync(Guid ownerId, Guid noticeId)
    {
        var venue = await _venueRepository.GetByOwnerAsync(ownerId)
            ?? throw new NotFoundException("You have no venue.");

        await _explorationApi.ConfirmVenueNoticeAsync(noticeId, venue.Id);
    }

    public async Task RejectNoticeAsync(Guid ownerId, Guid noticeId)
    {
        var venue = await _venueRepository.GetByOwnerAsync(ownerId)
            ?? throw new NotFoundException("You have no venue.");

        await _explorationApi.RejectVenueNoticeAsync(noticeId, venue.Id);
    }
}
