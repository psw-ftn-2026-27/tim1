using Shared.Domain.Exceptions;

namespace Games.Domain.Postcards;

public sealed record PostcardMessage
{
    public const int MaxLength = 160;

    public string Text { get; private init; }

    private PostcardMessage()
    {
        Text = null!;
    }

    public PostcardMessage(string? text)
    {
        Text = text?.Trim() ?? string.Empty;
        if (Text.Length > MaxLength)
        {
            throw new DomainException($"Poruka razglednice može imati najviše {MaxLength} znakova.");
        }
    }
}
