namespace Social.Application.ProfileEditing;

public sealed record EditProfileDto(
    string Username,
    string? FirstName,
    string? LastName,
    string? Biography,
    Guid? PictureId);
