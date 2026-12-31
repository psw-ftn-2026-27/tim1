namespace Games.Domain.GuessingRounds;

/// <summary>
/// The part of a photo that is shown. The center is given from 0 to 1 along each side, and
/// Share is how much of each side is visible; 1 is the whole photo.
/// </summary>
public sealed record PhotoCrop(double CenterX, double CenterY, double Share);
