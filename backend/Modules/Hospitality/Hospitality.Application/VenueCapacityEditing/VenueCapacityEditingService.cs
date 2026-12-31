using Hospitality.Application.Venues;
using Shared.Domain.Exceptions;

namespace Hospitality.Application.VenueCapacityEditing;

public sealed class VenueCapacityEditingService
{
    private readonly IVenueRepository _venueRepository;
    private readonly IUnitOfWork _unitOfWork;

    public VenueCapacityEditingService(IVenueRepository venueRepository, IUnitOfWork unitOfWork)
    {
        _venueRepository = venueRepository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// The venue is loaded by the signed-in owner, so an owner can change only their own venue.
    /// </summary>
    public async Task ChangeHourlyCapacityAsync(Guid ownerId, ChangeHourlyCapacityDto dto)
    {
        var venue = await _venueRepository.GetByOwnerAsync(ownerId)
            ?? throw new NotFoundException("You have no venue.");

        venue.ChangeHourlyCapacity(dto.HourlyCapacity);
        await _unitOfWork.SaveChangesAsync();
    }
}
