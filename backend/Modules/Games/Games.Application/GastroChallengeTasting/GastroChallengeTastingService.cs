using Games.Application.GastroChallenges;
using Games.Application.TastingLogs;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Games.Domain.TastingLogs;
using Hospitality.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.GastroChallengeTasting;

public sealed class GastroChallengeTastingService
{
    private readonly IGastroChallengeRepository _challengeRepository;
    private readonly ITastingLogRepository _tastingLogRepository;
    private readonly IHospitalityApi _hospitalityApi;
    private readonly IUnitOfWork _unitOfWork;

    public GastroChallengeTastingService(
        IGastroChallengeRepository challengeRepository,
        ITastingLogRepository tastingLogRepository,
        IHospitalityApi hospitalityApi,
        IUnitOfWork unitOfWork)
    {
        _challengeRepository = challengeRepository;
        _tastingLogRepository = tastingLogRepository;
        _hospitalityApi = hospitalityApi;
        _unitOfWork = unitOfWork;
    }

    // Returns the ID of the comparison the tasting has led to, or null after the first tasting.
    public async Task<Guid?> RecordTastingAsync(Guid userId, Guid challengeId, RecordTastingDto dto)
    {
        var challenge = await GetChallengeAsync(challengeId);
        var venueLocation = await GetVenueLocationAsync(challenge.GetEntry(dto.EntryId).VenueId);

        var now = DateTime.UtcNow;
        var position = new Location(dto.Position.Latitude, dto.Position.Longitude);
        challenge.EnsureCanTaste(dto.EntryId, position, venueLocation, now);

        var tastingLog = await _tastingLogRepository.GetByExplorerAsync(challengeId, userId);
        if (tastingLog is null)
        {
            tastingLog = new TastingLog(challengeId, userId);
            _tastingLogRepository.Add(tastingLog);
        }
        var comparisonCounts = await _tastingLogRepository.CountFinishedComparisonsAsync(challengeId);
        tastingLog.RecordTasting(dto.EntryId, comparisonCounts, now);

        await _unitOfWork.SaveChangesAsync();

        return tastingLog.PendingComparison?.Id;
    }

    public async Task ChooseBetterDishAsync(Guid userId, Guid challengeId, ChooseBetterDishDto dto)
    {
        var challenge = await GetChallengeAsync(challengeId);
        var tastingLog = await _tastingLogRepository.GetByExplorerAsync(challengeId, userId);
        if (tastingLog is null)
        {
            throw new NotFoundException("Još nemaš nijednu probu u ovom izazovu.");
        }

        var now = DateTime.UtcNow;
        challenge.EnsureOngoing(now);
        tastingLog.ChooseBetterDish(dto.EntryId, now);

        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<GastroChallenge> GetChallengeAsync(Guid challengeId)
    {
        var challenge = await _challengeRepository.GetByIdAsync(challengeId);
        if (challenge is null)
        {
            throw new NotFoundException("Izazov ne postoji.");
        }

        return challenge;
    }

    private async Task<Location> GetVenueLocationAsync(Guid venueId)
    {
        var venue = (await _hospitalityApi.GetVenuesAsync([venueId])).SingleOrDefault();
        if (venue is null)
        {
            throw new NotFoundException("Objekat ne postoji.");
        }

        return new Location(venue.Latitude, venue.Longitude);
    }
}
