namespace Social.Application.ClubMembership;

public sealed record MembershipRequestDto(Guid UserId, string? DisplayName, DateTime CreatedAt);
