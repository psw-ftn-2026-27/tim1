namespace Games.Application.ChallengeSearching;

/// <param name="Type">Quiz, LocationChallenge, or SocialChallenge.</param>
/// <param name="Description">The quiz instructions; null for challenges without a description.</param>
public sealed record ChallengeSearchHitDto(Guid Id, string Type, string Name, string? Description);
