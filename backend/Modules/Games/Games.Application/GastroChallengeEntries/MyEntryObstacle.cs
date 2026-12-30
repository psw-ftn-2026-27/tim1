namespace Games.Application.GastroChallengeEntries;

/// <summary>Why the venue owner cannot enter the challenge, so the page can explain it.</summary>
public enum MyEntryObstacle
{
    NoVenue,
    AlreadyEntered,
    Ended,
    OutsideArea,
    FreeAccountLimit
}
