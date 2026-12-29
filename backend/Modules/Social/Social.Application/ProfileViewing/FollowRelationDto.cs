namespace Social.Application.ProfileViewing;

/// <summary>
/// RequestId is the visitor's own follow request, with which they withdraw it (Requested) or
/// stop following (Following); it is null in the other states.
/// </summary>
public sealed record FollowRelationDto(FollowRelation Relation, Guid? RequestId);
