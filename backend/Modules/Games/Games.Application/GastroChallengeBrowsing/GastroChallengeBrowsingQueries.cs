using Games.Application.GastroChallenges;
using Games.Application.Images;
using Games.Application.LocationChallenges;
using Hospitality.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.GastroChallengeBrowsing;

public sealed class GastroChallengeBrowsingQueries
{
    private readonly IGastroChallengeReadRepository _challengeReadRepository;
    private readonly IGastroChallengeRepository _challengeRepository;
    private readonly IImageReadRepository _imageReadRepository;
    private readonly IImageStorage _imageStorage;
    private readonly IHospitalityApi _hospitalityApi;

    public GastroChallengeBrowsingQueries(
        IGastroChallengeReadRepository challengeReadRepository,
        IGastroChallengeRepository challengeRepository,
        IImageReadRepository imageReadRepository,
        IImageStorage imageStorage,
        IHospitalityApi hospitalityApi)
    {
        _challengeReadRepository = challengeReadRepository;
        _challengeRepository = challengeRepository;
        _imageReadRepository = imageReadRepository;
        _imageStorage = imageStorage;
        _hospitalityApi = hospitalityApi;
    }

    // Only administrators publish challenges and ended ones are left out, so the list stays small and is not paged.
    public Task<IReadOnlyList<OngoingGastroChallengeDto>> GetOngoingAsync()
    {
        return _challengeReadRepository.GetOngoingAsync(DateTime.UtcNow);
    }

    // The number of finished challenges keeps growing, so they are paged.
    public Task<PageResult<FinishedGastroChallengeDto>> GetFinishedAsync(int page, int pageSize)
    {
        return _challengeReadRepository.GetFinishedAsync(
            DateTime.UtcNow, Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
    }

    // Loads the aggregate, because it decides whether the challenge is ongoing.
    public async Task<GastroChallengeDto> GetByIdAsync(Guid id)
    {
        var challenge = await _challengeRepository.GetByIdAsync(id);
        if (challenge is null)
        {
            throw new NotFoundException("Izazov ne postoji.");
        }

        return new GastroChallengeDto(
            challenge.Name,
            challenge.Dish,
            challenge.City,
            challenge.Period.StartsAt,
            challenge.Period.EndsAt,
            new LocationDto(challenge.Area.Center.Latitude, challenge.Area.Center.Longitude),
            challenge.Area.RadiusMeters,
            challenge.IsOngoingAt(DateTime.UtcNow));
    }

    // Names belong to Hospitality, so the entries can be sorted by them only here.
    public async Task<IReadOnlyList<GastroChallengeEntryDto>> GetEntriesAsync(Guid challengeId)
    {
        var entries = await _challengeReadRepository.GetEntriesAsync(challengeId);
        if (entries is null)
        {
            throw new NotFoundException("Izazov ne postoji.");
        }

        var venues = await _hospitalityApi.GetVenuesAsync(entries.Select(entry => entry.VenueId).ToList());

        return entries
            .Join(venues, entry => entry.VenueId, venue => venue.Id, (entry, venue) => new GastroChallengeEntryDto(
                entry.Id,
                entry.DishName,
                entry.Description,
                entry.Price,
                entry.ImageId,
                venue.Name,
                venue.Address,
                new LocationDto(venue.Latitude, venue.Longitude)))
            .OrderBy(entry => entry.VenueName)
            .ToList();
    }

    public async Task<ImageContentDto> GetEntryImageAsync(Guid challengeId, Guid imageId)
    {
        var file = await _imageReadRepository.GetGastroChallengeEntryImageAsync(challengeId, imageId);
        if (file is null)
        {
            throw new NotFoundException("Slika ne postoji.");
        }

        var content = await _imageStorage.ReadAsync(file.StoredFileName);
        if (content is null)
        {
            throw new NotFoundException("Slika ne postoji.");
        }

        return content;
    }
}
