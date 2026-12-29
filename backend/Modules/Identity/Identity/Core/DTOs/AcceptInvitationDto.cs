namespace Identity.Core.DTOs;

public sealed record AcceptInvitationDto(Guid UserId, string Token, string Password);
