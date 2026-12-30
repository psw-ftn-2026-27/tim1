using Shared.Domain.Exceptions;

namespace Social.Domain.UserProfiles;

/// <summary>The first and last name of a user, always entered together (P3).</summary>
public sealed record PersonName
{
    public const int MaxLength = 50;

    public string FirstName { get; private init; }
    public string LastName { get; private init; }

    private PersonName()
    {
        FirstName = null!;
        LastName = null!;
    }

    public PersonName(string? firstName, string? lastName)
    {
        FirstName = Validate(firstName);
        LastName = Validate(lastName);
    }

    /// <summary>Returns null when neither name is entered, because the name is optional.</summary>
    public static PersonName? FromOptional(string? firstName, string? lastName)
    {
        if (string.IsNullOrWhiteSpace(firstName) && string.IsNullOrWhiteSpace(lastName))
        {
            return null;
        }
        return new PersonName(firstName, lastName);
    }

    private static string Validate(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("First and last name must be entered together.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > MaxLength)
        {
            throw new DomainException($"First and last name can have at most {MaxLength} characters each.");
        }
        return trimmed;
    }
}
