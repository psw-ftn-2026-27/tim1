using Shared.Domain;

namespace Games.Domain.GuessingRounds;

public sealed class Guess : Entity
{
    public int Number { get; private set; }
    public Guid FoodPlaceId { get; private set; }
    public bool IsCorrect { get; private set; }
    public RevealedHint Hint { get; private set; }

    private Guess()
    {
        Hint = null!;
    }

    internal Guess(int number, Guid foodPlaceId, bool isCorrect, RevealedHint hint)
        : base(Guid.NewGuid())
    {
        Number = number;
        FoodPlaceId = foodPlaceId;
        IsCorrect = isCorrect;
        Hint = hint;
    }
}
