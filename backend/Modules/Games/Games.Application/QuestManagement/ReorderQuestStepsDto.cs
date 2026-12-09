namespace Games.Application.QuestManagement;

public sealed record ReorderQuestStepsDto(IReadOnlyList<Guid> StepIds);
