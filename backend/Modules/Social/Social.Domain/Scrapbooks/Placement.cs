using Shared.Domain.Exceptions;

namespace Social.Domain.Scrapbooks;

/// <summary>
/// Where an item lies in a scrapbook. X and Y are the center of the item, in percent of the
/// width and height of the page. Tilt is in degrees. An item with a higher Layer lies over
/// the items with a lower one (P8).
/// </summary>
public sealed record Placement
{
    public const int PageCount = 8;
    public const double MaxTilt = 15;

    public int Page { get; private init; }
    public double X { get; private init; }
    public double Y { get; private init; }
    public double Tilt { get; private init; }
    public int Layer { get; private init; }

    private Placement() { }

    // P3, P7
    public Placement(int page, double x, double y, double tilt, int layer)
    {
        if (page is < 1 or > PageCount)
        {
            throw new DomainException($"A scrapbook has pages from 1 to {PageCount}.");
        }
        if (x is not (>= 0 and <= 100) || y is not (>= 0 and <= 100))
        {
            throw new DomainException("The position of an item must be between 0 and 100 percent of the page.");
        }
        if (tilt is not (>= -MaxTilt and <= MaxTilt))
        {
            throw new DomainException($"The tilt of an item must be between -{MaxTilt} and {MaxTilt} degrees.");
        }

        Page = page;
        X = x;
        Y = y;
        Tilt = tilt;
        Layer = layer;
    }
}
