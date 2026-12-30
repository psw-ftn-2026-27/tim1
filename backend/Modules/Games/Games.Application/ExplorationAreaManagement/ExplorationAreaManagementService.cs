using Games.Application.ExplorableChallenges;
using Games.Application.ExplorationAreas;
using Games.Application.LocationChallenges;
using Games.Domain.ExplorationAreas;
using Games.Domain.LocationChallenges;
using Games.Domain.PlayerExplorations;
using Shared.Domain.Exceptions;

namespace Games.Application.ExplorationAreaManagement;

public sealed class ExplorationAreaManagementService
{
    private readonly IExplorationAreaRepository _areaRepository;
    private readonly IExplorableChallengeReadRepository _challengeReadRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ExplorationAreaManagementService(
        IExplorationAreaRepository areaRepository,
        IExplorableChallengeReadRepository challengeReadRepository,
        IUnitOfWork unitOfWork)
    {
        _areaRepository = areaRepository;
        _challengeReadRepository = challengeReadRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateAsync(SaveExplorationAreaDto dto)
    {
        var area = new ExplorationArea(dto.Name, dto.Description, ToBoundary(dto));

        _areaRepository.Add(area);
        await _unitOfWork.SaveChangesAsync();

        return area.Id;
    }

    public async Task UpdateAsync(Guid areaId, SaveExplorationAreaDto dto)
    {
        var area = await GetAreaAsync(areaId);

        area.Update(dto.Name, dto.Description, ToBoundary(dto));
        await _unitOfWork.SaveChangesAsync();
    }

    // Reads the published challenges and the other published areas, so the area can check that
    // it holds enough challenges and overlaps none of them.
    public async Task PublishAsync(Guid areaId)
    {
        var area = await GetAreaAsync(areaId);
        var publishedAreas = await _areaRepository.GetPublishedAsync();
        var publishedChallenges = await _challengeReadRepository.GetPublishedAsync();

        area.Publish(
            publishedChallenges.Select(ToExplorable),
            publishedAreas.Select(publishedArea => publishedArea.Boundary));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ArchiveAsync(Guid areaId)
    {
        var area = await GetAreaAsync(areaId);
        var publishedChallenges = await _challengeReadRepository.GetPublishedAsync();

        area.Archive(publishedChallenges.Select(ToExplorable), DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid areaId)
    {
        var area = await GetAreaAsync(areaId);

        area.Delete();

        _areaRepository.Remove(area);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<ExplorationArea> GetAreaAsync(Guid areaId)
    {
        var area = await _areaRepository.GetByIdAsync(areaId);
        if (area is null)
        {
            throw new NotFoundException($"Exploration area {areaId} does not exist.");
        }

        return area;
    }

    private static AreaBoundary ToBoundary(SaveExplorationAreaDto dto)
    {
        return new AreaBoundary(ToLocation(dto.Center), dto.RadiusMeters);
    }

    private static ExplorableChallenge ToExplorable(ExplorableChallengeDto challenge)
    {
        return new ExplorableChallenge(challenge.Id, challenge.Type, ToLocation(challenge.Location));
    }

    private static Location ToLocation(LocationDto location)
    {
        return new Location(location.Latitude, location.Longitude);
    }
}
