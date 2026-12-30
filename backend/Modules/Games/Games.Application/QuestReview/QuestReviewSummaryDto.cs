namespace Games.Application.QuestReview;

// AuthorName comes from Identity; the read repository leaves it empty and the queries class fills it in.
public sealed record QuestReviewSummaryDto(Guid Id, string Name, string Description, Guid AuthorId, string AuthorName);
