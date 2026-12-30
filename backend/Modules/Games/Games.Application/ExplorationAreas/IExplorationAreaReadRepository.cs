namespace Games.Application.ExplorationAreas;

public interface IExplorationAreaReadRepository
{
    Task<IReadOnlyList<ExplorationAreaDto>> GetAllAsync();
    Task<IReadOnlyList<ExplorationAreaDto>> GetPublishedAsync();
    Task<ExplorationAreaDto?> GetByIdAsync(Guid id);

    /// <summary>A published or archived area; players never see a draft.</summary>
    Task<ExplorationAreaDto?> GetVisibleToPlayersAsync(Guid id);
}
