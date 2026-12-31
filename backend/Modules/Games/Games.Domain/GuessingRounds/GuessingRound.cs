using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.GuessingRounds;

/// <summary>
/// One player's guessing of their secret place for one day, and the visit that can follow it.
/// </summary>
public sealed class GuessingRound : AggregateRoot
{
    public const int MaxGuesses = 5;
    public const int FirstGuessWithRing = 3;
    public const double MaxArrivalDistanceMeters = 50;
    public static readonly TimeSpan VisitWindow = TimeSpan.FromDays(7);

    private static readonly TimeZoneInfo Belgrade = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");

    private readonly List<Guess> _guesses = [];

    public Guid PlayerId { get; private set; }
    public DateOnly Date { get; private set; }
    public SecretPlace Secret { get; private set; } = null!;
    public DateTime StartedAt { get; private set; }
    public DateTime? FinishedAt { get; private set; }
    public int DirectionsCount { get; private set; }
    public Arrival? Arrival { get; private set; }
    public IReadOnlyList<Guess> Guesses => _guesses.AsReadOnly();

    public bool IsFinished => FinishedAt is not null;
    public bool IsSolved => _guesses.Any(guess => guess.IsCorrect);

    /// <summary>The first guess is worth 5 points and the fifth 1; an unsolved round is worth none.</summary>
    public int Points => IsSolved ? MaxGuesses + 1 - _guesses.Count : 0;

    /// <summary>Every miss opens the photo by one step, and the end of the round opens all of it.</summary>
    public int OpenedPhotoStep => IsFinished ? SecretPlace.LastPhotoStep : _guesses.Count;

    private GuessingRound() { }

    public GuessingRound(Guid playerId, SecretPlace secret, DateTime startedAt)
        : base(Guid.NewGuid())
    {
        PlayerId = playerId;
        Date = DateAt(startedAt);
        Secret = secret;
        StartedAt = startedAt;
    }

    /// <summary>The date in Belgrade at the given moment, so a new round opens at local midnight.</summary>
    public static DateOnly DateAt(DateTime utcMoment)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcMoment, Belgrade));
    }

    public void Guess(Guid foodPlaceId, RevealedHint hint, DateTime now)
    {
        if (IsFinished)
        {
            throw new DomainException("This round is finished. A new secret restaurant comes tomorrow.");
        }
        if (_guesses.Any(guess => guess.FoodPlaceId == foodPlaceId))
        {
            throw new DomainException("You have already tried this place.");
        }

        var number = _guesses.Count + 1;
        var isCorrect = foodPlaceId == Secret.FoodPlaceId;
        var revealed = number >= FirstGuessWithRing ? hint : hint with { Ring = null };
        _guesses.Add(new Guess(number, foodPlaceId, isCorrect, revealed));

        if (isCorrect || number == MaxGuesses)
        {
            FinishedAt = now;
        }
    }

    public void RequestDirections()
    {
        EnsureSolved();
        DirectionsCount++;
    }

    public void Arrive(double distanceMeters, DateTime now)
    {
        EnsureSolved();
        if (Arrival is not null)
        {
            throw new DomainException("You have already collected the stamp of this place.");
        }
        if (now > FinishedAt + VisitWindow)
        {
            throw new DomainException($"The stamp can be collected within {VisitWindow.Days} days of the discovery.");
        }
        if (distanceMeters > MaxArrivalDistanceMeters)
        {
            throw new DomainException(
                $"You are {Math.Round(distanceMeters)} m away. Get within {MaxArrivalDistanceMeters} m of the place.");
        }

        Arrival = new Arrival(now, distanceMeters);
    }

    private void EnsureSolved()
    {
        if (!IsSolved)
        {
            throw new DomainException("Only a discovered place can be visited.");
        }
    }
}
