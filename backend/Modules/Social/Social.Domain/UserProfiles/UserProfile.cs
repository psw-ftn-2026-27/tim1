using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Social.Domain.UserProfiles;

/// <summary>
/// What an explorer tells others about themselves. It is created when the user first saves it;
/// the username belongs to Identity and is not copied here.
/// </summary>
public sealed class UserProfile : AggregateRoot
{
    public const int BiographyMaxLength = 150;

    public Guid UserId { get; private set; }
    public PersonName? Name { get; private set; }
    public string Biography { get; private set; }
    public Guid? PictureId { get; private set; }

    private UserProfile()
    {
        Biography = null!;
    }

    public UserProfile(Guid userId)
        : base(Guid.NewGuid())
    {
        UserId = userId;
        Biography = "";
    }

    // P4; P3 is checked by PersonName.
    public void Edit(PersonName? name, string biography, Guid? pictureId)
    {
        if (biography.Length > BiographyMaxLength)
        {
            throw new DomainException($"A biography can have at most {BiographyMaxLength} characters.");
        }

        Name = name;
        Biography = biography;
        PictureId = pictureId;
    }
}
