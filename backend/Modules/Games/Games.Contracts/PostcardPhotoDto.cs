namespace Games.Contracts;

/// <summary>The whole photo of a postcard, before the postcard's crop is applied.</summary>
public sealed record PostcardPhotoDto(byte[] Content, string ContentType);
