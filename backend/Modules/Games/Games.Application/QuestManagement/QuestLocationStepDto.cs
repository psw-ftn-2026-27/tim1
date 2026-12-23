namespace Games.Application.QuestManagement;

public sealed record QuestLocationStepDto(
    Guid Id, int Position, double Latitude, double Longitude, string Task, string? TextClue, Guid? PhotoId);
