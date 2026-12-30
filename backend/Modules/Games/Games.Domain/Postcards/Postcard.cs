using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.Postcards;

public sealed class Postcard : AggregateRoot
{
    public Guid OwnerId { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid TourId { get; private set; }
    public string TourName { get; private set; }
    public DateTime CompletedAt { get; private set; }
    public Guid? PhotoId { get; private set; }
    public PhotoCrop Crop { get; private set; }
    public PostcardMessage Message { get; private set; }
    public PostcardFrame? FrameDesign { get; private set; }

    private Postcard()
    {
        TourName = null!;
        Crop = null!;
        Message = null!;
    }

    public Postcard(Guid ownerId, Guid sessionId, Guid tourId, string tourName, DateTime completedAt,
        Guid? photoId, PhotoCrop crop, PostcardMessage message, PostcardFrame? frameDesign = null) : base(Guid.NewGuid())
    {
        EnsureFrameExists(frameDesign);
        OwnerId = ownerId;
        SessionId = sessionId;
        TourId = tourId;
        TourName = tourName;
        CompletedAt = completedAt;
        PhotoId = photoId;
        Crop = crop;
        Message = message;
        FrameDesign = frameDesign;
    }

    public void UpdateDesign(Guid? photoId, PhotoCrop crop, PostcardMessage message, PostcardFrame? frameDesign = null)
    {
        EnsureFrameExists(frameDesign);
        PhotoId = photoId;
        Crop = crop;
        Message = message;
        FrameDesign = frameDesign ?? FrameDesign;
    }

    private static void EnsureFrameExists(PostcardFrame? frameDesign)
    {
        if (frameDesign is { } selectedFrame && !Enum.IsDefined(selectedFrame))
        {
            throw new DomainException("Izabrani dizajn rama ne postoji.");
        }
    }
}
