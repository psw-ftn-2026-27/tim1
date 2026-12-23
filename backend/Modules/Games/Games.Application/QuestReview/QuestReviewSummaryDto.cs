namespace Games.Application.QuestReview;

public sealed record QuestReviewSummaryDto(Guid Id, string Name, string Description, Guid AuthorId);
