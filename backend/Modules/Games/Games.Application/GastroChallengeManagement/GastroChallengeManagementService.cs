using Games.Application.GastroChallenges;
using Games.Domain.GastroChallenges;
using Games.Domain.LocationChallenges;

namespace Games.Application.GastroChallengeManagement;

public sealed class GastroChallengeManagementService
{
    private readonly IGastroChallengeRepository _challengeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public GastroChallengeManagementService(IGastroChallengeRepository challengeRepository, IUnitOfWork unitOfWork)
    {
        _challengeRepository = challengeRepository;
        _unitOfWork = unitOfWork;
    }

    // An end sent with an offset is bound as local time, while the database accepts only UTC.
    public async Task<Guid> PublishAsync(PublishGastroChallengeDto dto)
    {
        var area = new ChallengeArea(new Location(dto.Center.Latitude, dto.Center.Longitude), dto.RadiusMeters);
        var period = new ChallengePeriod(DateTime.UtcNow, dto.EndsAt.ToUniversalTime());
        var challenge = new GastroChallenge(dto.Name, dto.Dish, dto.City, area, period);

        _challengeRepository.Add(challenge);
        await _unitOfWork.SaveChangesAsync();

        return challenge.Id;
    }
}
