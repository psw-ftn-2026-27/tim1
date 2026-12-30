namespace Social.Application.ProfileViewing;

public sealed record ProfileDto(
    Guid UserId,
    string DisplayName,
    string? FirstName,
    string? LastName,
    string Biography,
    Guid? PictureId,
    int FollowerCount,
    int FollowingCount,
    int ExperiencePoints,
    FollowRelation Relation,
    Guid? FollowRequestId);
