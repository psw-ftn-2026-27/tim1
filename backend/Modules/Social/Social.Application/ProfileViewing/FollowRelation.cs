namespace Social.Application.ProfileViewing;

/// <summary>How a visitor of a profile stands towards its owner.</summary>
public enum FollowRelation
{
    /// <summary>Neither follows the other; also after a rejected request and on one's own profile.</summary>
    None,

    /// <summary>The owner follows the visitor, but not the other way around.</summary>
    FollowsVisitor,

    /// <summary>The visitor's request waits for the owner's answer.</summary>
    Requested,

    /// <summary>The visitor follows the owner.</summary>
    Following
}
