using Shared.Domain.Exceptions;

namespace Games.Domain.Postcards;

public sealed record PhotoCrop
{
    public double HorizontalOffset { get; private init; }
    public double VerticalOffset { get; private init; }
    public double Zoom { get; private init; }

    private PhotoCrop() { }

    // Offsets are the normalized pan in each direction within the fixed postcard template.
    public PhotoCrop(double horizontalOffset, double verticalOffset, double zoom)
    {
        if (horizontalOffset is not (>= -1 and <= 1) || verticalOffset is not (>= -1 and <= 1))
        {
            throw new DomainException("Horizontalni i vertikalni pomeraj moraju biti između -1 i 1.");
        }

        if (zoom is not (>= 1 and <= 3))
        {
            throw new DomainException("Zum mora biti između 1 i 3.");
        }

        HorizontalOffset = horizontalOffset;
        VerticalOffset = verticalOffset;
        Zoom = zoom;
    }
}
