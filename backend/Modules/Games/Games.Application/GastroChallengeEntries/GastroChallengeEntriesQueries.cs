using Games.Application.GastroChallenges;
using Games.Application.TastingLogs;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Hospitality.Contracts;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.GastroChallengeEntries;

public sealed class GastroChallengeEntriesQueries
{
    private readonly IGastroChallengeRepository _challengeRepository;
    private readonly ITastingLogRepository _tastingLogRepository;
    private readonly ChallengeEntryPolicy _entryPolicy;
    private readonly IHospitalityApi _hospitalityApi;
    private readonly IPaymentApi _paymentApi;

    public GastroChallengeEntriesQueries(
        IGastroChallengeRepository challengeRepository,
        ITastingLogRepository tastingLogRepository,
        ChallengeEntryPolicy entryPolicy,
        IHospitalityApi hospitalityApi,
        IPaymentApi paymentApi)
    {
        _challengeRepository = challengeRepository;
        _tastingLogRepository = tastingLogRepository;
        _entryPolicy = entryPolicy;
        _hospitalityApi = hospitalityApi;
        _paymentApi = paymentApi;
    }

    // Loads the aggregate, because it decides whether the venue can enter and whether an entry can be changed.
    public async Task<MyEntryDto> GetMyEntryAsync(Guid userId, Guid challengeId)
    {
        var challenge = await _challengeRepository.GetByIdAsync(challengeId);
        if (challenge is null)
        {
            throw new NotFoundException("Izazov ne postoji.");
        }

        var now = DateTime.UtcNow;
        var venue = await _hospitalityApi.GetVenueByOwnerAsync(userId);
        var entry = challenge.Entries.SingleOrDefault(entry => entry.OwnerId == userId);
        if (entry is not null)
        {
            var canBeChanged = challenge.IsOngoingAt(now) && !await _tastingLogRepository.HasTastingAsync(entry.Id);
            var dish = new EnteredDishDto(
                entry.Dish.Name, entry.Dish.Description, entry.Dish.Price, entry.ImageId, canBeChanged);
            return new MyEntryDto(venue?.Name, venue?.Address, dish, Obstacle: null);
        }

        var obstacle = await FindObstacleAsync(userId, challenge, venue, now);
        return new MyEntryDto(venue?.Name, venue?.Address, Entry: null, obstacle);
    }

    private async Task<MyEntryObstacle?> FindObstacleAsync(
        Guid userId, GastroChallenge challenge, VenueInfoDto? venue, DateTime now)
    {
        if (venue is null)
        {
            return MyEntryObstacle.NoVenue;
        }

        var obstacle = challenge.FindEntryObstacle(venue.Id, new Location(venue.Latitude, venue.Longitude), now);
        if (obstacle is not null)
        {
            return ToMyEntryObstacle(obstacle.Value);
        }

        var otherChallenges = await _challengeRepository.GetOthersEnteredByAsync(venue.Id, challenge.Id);
        var isPremium = await _paymentApi.IsPremiumAsync(userId);
        return _entryPolicy.AllowsEntry(otherChallenges, isPremium, now) ? null : MyEntryObstacle.FreeAccountLimit;
    }

    private static MyEntryObstacle ToMyEntryObstacle(EntryObstacle obstacle)
    {
        return obstacle switch
        {
            EntryObstacle.AlreadyEntered => MyEntryObstacle.AlreadyEntered,
            EntryObstacle.Ended => MyEntryObstacle.Ended,
            _ => MyEntryObstacle.OutsideArea
        };
    }
}
