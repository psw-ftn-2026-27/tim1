using Shared.Domain.Exceptions;

namespace Games.Domain.PlayerProgresses;

public sealed class TourReward
{
    private const int ExperiencePointsPerKeypoint = 10;

    public Guid TourId { get; private set; }
    public Guid FirstCompletedSessionId { get; private set; }
    public int ExperiencePointsAwarded { get; private set; }

    private TourReward() { }

    internal TourReward(Guid tourId, Guid firstCompletedSessionId, int? requiredKeypointCount)
    {
        TourId = tourId;
        FirstCompletedSessionId = firstCompletedSessionId;
        ExperiencePointsAwarded = requiredKeypointCount is int count
            ? ExperiencePointsFor(count)
            : throw new DomainException("Nagrada nije dostupna jer broj obaveznih tačaka iz prve završene sesije nije poznat.");
    }

    public static int ExperiencePointsFor(int requiredKeypointCount)
    {
        if (requiredKeypointCount < 0 || requiredKeypointCount > int.MaxValue / ExperiencePointsPerKeypoint)
        {
            throw new DomainException("Broj obaveznih tačaka za nagradu je nevažeći.");
        }

        return requiredKeypointCount * ExperiencePointsPerKeypoint;
    }
}
