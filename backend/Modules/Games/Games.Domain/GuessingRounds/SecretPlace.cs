using Shared.Domain.Exceptions;

namespace Games.Domain.GuessingRounds;

/// <summary>
/// The place a player has to discover in one round. The frame says which part of the dish's
/// photo the round starts from, so a place can return without showing the same picture.
/// </summary>
public sealed record SecretPlace
{
    /// <summary>The step at which the whole photo is open.</summary>
    public const int LastPhotoStep = 5;

    private static readonly (double X, double Y)[] FrameCenters = [(0.5, 0.5), (0.35, 0.4), (0.65, 0.6)];
    private static readonly double[] ShareAtStep = [0.2, 0.32, 0.46, 0.62, 0.8, 1];

    public static int FrameCount => FrameCenters.Length;

    public Guid FoodPlaceId { get; private init; }
    public int Frame { get; private init; }

    public SecretPlace(Guid foodPlaceId, int frame)
    {
        if (frame < 0 || frame >= FrameCount)
        {
            throw new DomainException($"A secret place requires a frame between 0 and {FrameCount - 1}.");
        }

        FoodPlaceId = foodPlaceId;
        Frame = frame;
    }

    public PhotoCrop CropAt(int step)
    {
        if (step is < 0 or > LastPhotoStep)
        {
            throw new DomainException($"A photo has steps from 0 to {LastPhotoStep}.");
        }

        var center = FrameCenters[Frame];
        return new PhotoCrop(center.X, center.Y, ShareAtStep[step]);
    }
}
