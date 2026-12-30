namespace Exploration.Application.TourExecuting;

public sealed record CompletedTourExecutionDto(Guid Id, string TourName, DateTime CompletedAt);
