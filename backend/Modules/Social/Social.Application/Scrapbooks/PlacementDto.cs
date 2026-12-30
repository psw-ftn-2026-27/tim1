namespace Social.Application.Scrapbooks;

/// <summary>X and Y are the center of the item in percent of the page, Tilt is in degrees.</summary>
public sealed record PlacementDto(int Page, double X, double Y, double Tilt, int Layer);
