namespace Social.Application.ProfileEditing;

public sealed record EditProfileDto(string? FirstName, string? LastName, string? Biography, Guid? PictureId);
