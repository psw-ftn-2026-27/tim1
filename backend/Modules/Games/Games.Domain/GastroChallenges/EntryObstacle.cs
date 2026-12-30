namespace Games.Domain.GastroChallenges;

/// <summary>Why a venue cannot enter a gastro challenge.</summary>
public enum EntryObstacle
{
    AlreadyEntered,
    Ended,
    OutsideArea
}
