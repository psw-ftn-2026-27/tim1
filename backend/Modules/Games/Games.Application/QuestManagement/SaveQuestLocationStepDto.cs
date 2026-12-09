namespace Games.Application.QuestManagement;

public sealed record SaveQuestLocationStepDto(
    double Latitude, double Longitude, string? Task, string? TextClue, Guid? PhotoId);
