using Games.Contracts;
using Hospitality.Application.Venues;
using Shared.Domain.Exceptions;

namespace Hospitality.Application.VenueOverview;

public sealed class VenueOverviewQueries
{
    private readonly IVenueReadRepository _venueReadRepository;
    private readonly IGamesApi _gamesApi;

    public VenueOverviewQueries(IVenueReadRepository venueReadRepository, IGamesApi gamesApi)
    {
        _venueReadRepository = venueReadRepository;
        _gamesApi = gamesApi;
    }

    public async Task<VenueDto> GetVenueOfOwnerAsync(Guid ownerId)
    {
        return await _venueReadRepository.GetByOwnerAsync(ownerId)
            ?? throw new NotFoundException("You have no venue.");
    }

    public async Task<List<VenueAwardDto>> GetAwardsOfOwnerAsync(Guid ownerId)
    {
        var venue = await _venueReadRepository.GetByOwnerAsync(ownerId);
        if (venue is null)
        {
            return [];
        }

        var wonChallenges = await _gamesApi.GetWonGastroChallengesAsync(venue.Id);
        return wonChallenges
            .OrderByDescending(challenge => challenge.EndedAt)
            .Select(challenge => new VenueAwardDto(
                challenge.ChallengeId, challenge.Dish, challenge.City, challenge.EndedAt))
            .ToList();
    }
}
