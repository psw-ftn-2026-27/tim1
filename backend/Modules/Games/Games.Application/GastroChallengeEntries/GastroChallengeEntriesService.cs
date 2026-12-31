using Games.Application.GastroChallenges;
using Games.Application.Images;
using Games.Application.TastingLogs;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;
using Hospitality.Contracts;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.GastroChallengeEntries;

public sealed class GastroChallengeEntriesService
{
    private readonly IGastroChallengeRepository _challengeRepository;
    private readonly IImageRepository _imageRepository;
    private readonly ITastingLogRepository _tastingLogRepository;
    private readonly ChallengeEntryPolicy _entryPolicy;
    private readonly IHospitalityApi _hospitalityApi;
    private readonly IPaymentApi _paymentApi;
    private readonly IUnitOfWork _unitOfWork;

    public GastroChallengeEntriesService(
        IGastroChallengeRepository challengeRepository,
        IImageRepository imageRepository,
        ITastingLogRepository tastingLogRepository,
        ChallengeEntryPolicy entryPolicy,
        IHospitalityApi hospitalityApi,
        IPaymentApi paymentApi,
        IUnitOfWork unitOfWork)
    {
        _challengeRepository = challengeRepository;
        _imageRepository = imageRepository;
        _tastingLogRepository = tastingLogRepository;
        _entryPolicy = entryPolicy;
        _hospitalityApi = hospitalityApi;
        _paymentApi = paymentApi;
        _unitOfWork = unitOfWork;
    }

    // The venue and its location come from Hospitality, never from the client.
    public async Task EnterAsync(Guid userId, Guid challengeId, SaveEntryDto dto)
    {
        var challenge = await GetChallengeAsync(challengeId);
        var venue = await _hospitalityApi.GetVenueByOwnerAsync(userId);
        if (venue is null)
        {
            throw new NotFoundException("Nemaš objekat koji može da se prijavi.");
        }
        await EnsureOwnImageAsync(userId, dto.ImageId);

        var now = DateTime.UtcNow;
        var otherChallenges = await _challengeRepository.GetOthersEnteredByAsync(venue.Id, challengeId);
        var isPremium = await _paymentApi.IsPremiumAsync(userId);
        _entryPolicy.EnsureAllowsEntry(otherChallenges, isPremium, now);
        challenge.Enter(
            userId, venue.Id, new Location(venue.Latitude, venue.Longitude), ToDish(dto), dto.ImageId, now);

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ChangeEntryAsync(Guid userId, Guid challengeId, SaveEntryDto dto)
    {
        var challenge = await GetChallengeAsync(challengeId);
        await EnsureOwnImageAsync(userId, dto.ImageId);
        var hasTasting = await HasTastingAsync(challenge, userId);

        challenge.ChangeEntry(userId, ToDish(dto), dto.ImageId, hasTasting, DateTime.UtcNow);

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task WithdrawEntryAsync(Guid userId, Guid challengeId)
    {
        var challenge = await GetChallengeAsync(challengeId);
        var hasTasting = await HasTastingAsync(challenge, userId);

        challenge.WithdrawEntry(userId, hasTasting, DateTime.UtcNow);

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

    // An owner without an entry has no tasting; the challenge itself refuses to change a missing entry.
    private async Task<bool> HasTastingAsync(GastroChallenge challenge, Guid ownerId)
    {
        var entry = challenge.Entries.SingleOrDefault(entry => entry.OwnerId == ownerId);
        return entry is not null && await _tastingLogRepository.HasTastingAsync(entry.Id);
    }

    private async Task EnsureOwnImageAsync(Guid userId, Guid imageId)
    {
        var image = await _imageRepository.GetByIdAsync(imageId);
        if (image is null)
        {
            throw new NotFoundException("Slika ne postoji.");
        }

        image.EnsureUploadedBy(userId);
    }

    private static DishOffer ToDish(SaveEntryDto dto)
    {
        return new DishOffer(dto.DishName, dto.Description, dto.Price);
    }
}
