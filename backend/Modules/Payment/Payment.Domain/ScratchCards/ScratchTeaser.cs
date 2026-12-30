namespace Payment.Domain.ScratchCards;

/// <summary>
/// All a user is told before scratching: the largest discount they can get, and whether every
/// reward they can get has that same discount. The tours stay a surprise.
/// </summary>
public sealed record ScratchTeaser(int MaxPercent, bool SamePercent)
{
    /// <summary>The teaser for the discounts the user can get; none when there is nothing to get.</summary>
    public static ScratchTeaser? Of(IReadOnlyList<int> percents)
    {
        if (percents.Count == 0)
        {
            return null;
        }

        var max = percents.Max();
        return new ScratchTeaser(max, percents.All(percent => percent == max));
    }
}
