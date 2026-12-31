using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.Images;

/// <summary>
/// The record of an uploaded Games image. The file itself lives in image storage under
/// StoredFileName, which the system chooses. Width and Height describe the stored image and
/// are plain data: the shared image processor already checked the limits.
/// </summary>
public sealed class Image : AggregateRoot
{
    public Guid? QuestId { get; private set; }
    public Guid? PostcardOwnerId { get; private set; }

    /// <summary>Who uploaded a challenge image. Null for quest and postcard images and for those uploaded before this was recorded.</summary>
    public Guid? UploadedBy { get; private set; }

    public string StoredFileName { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }
    public long SizeBytes { get; private set; }

    private Image()
    {
        StoredFileName = null!;
    }

    public Image(int width, int height, long sizeBytes, Guid? questId = null)
        : base(Guid.NewGuid())
    {
        StoredFileName = $"{Id:N}.webp";
        QuestId = questId;
        Width = width;
        Height = height;
        SizeBytes = sizeBytes;
    }

    public static Image ForPostcard(Guid ownerId, int width, int height, long sizeBytes)
        => new Image(width, height, sizeBytes) { PostcardOwnerId = ownerId };

    public static Image ForChallenge(Guid uploadedBy, int width, int height, long sizeBytes)
        => new Image(width, height, sizeBytes) { UploadedBy = uploadedBy };

    public void EnsureUploadedBy(Guid userId)
    {
        if (UploadedBy != userId)
        {
            throw new DomainException("Možeš da priložiš samo svoju sliku.");
        }
    }
}
