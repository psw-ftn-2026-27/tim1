namespace Social.Application.ProfileViewing;

/// <summary>The part of a profile that its owner edits.</summary>
public sealed record ProfileContentDto(string? FirstName, string? LastName, string Biography, Guid? PictureId);
