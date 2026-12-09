using Games.Domain.Quests;

namespace Games.Application.QuestManagement;

public sealed record QuestSummaryDto(Guid Id, string Name, string Description, QuestStatus Status);
