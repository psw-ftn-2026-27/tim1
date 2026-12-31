using Hospitality.Application.Venues;
using Hospitality.Contracts;
using ContractVenueType = Hospitality.Contracts.VenueType;
using DomainVenueType = Hospitality.Domain.VenueType;

namespace Hospitality.Application;

public sealed class HospitalityApi : IHospitalityApi
{
    private readonly IVenueReadRepository _venueReadRepository;

    public HospitalityApi(IVenueReadRepository venueReadRepository)
    {
        _venueReadRepository = venueReadRepository;
    }

    public async Task<VenueInfoDto?> GetVenueByOwnerAsync(Guid ownerId)
    {
        var venue = await _venueReadRepository.GetByOwnerAsync(ownerId);
        return venue is null ? null : ToContract(venue);
    }

    public async Task<List<VenueInfoDto>> GetVenuesAsync(IReadOnlyCollection<Guid> venueIds)
    {
        var venues = await _venueReadRepository.GetByIdsAsync(venueIds);
        return venues.Select(ToContract).ToList();
    }

    public async Task<List<VenueInfoDto>> GetAllVenuesAsync()
    {
        var venues = await _venueReadRepository.GetAllAsync();
        return venues.Select(ToContract).ToList();
    }

    private static VenueInfoDto ToContract(VenueDto venue)
    {
        return new VenueInfoDto(
            venue.Id, venue.OwnerId, venue.Name, ToContractType(venue.Type), venue.Address, venue.Latitude, venue.Longitude,
            venue.HourlyCapacity);
    }

    private static ContractVenueType ToContractType(DomainVenueType type)
    {
        return type switch
        {
            DomainVenueType.Restaurant => ContractVenueType.Restaurant,
            DomainVenueType.Cafe => ContractVenueType.Cafe,
            DomainVenueType.Accommodation => ContractVenueType.Accommodation,
            _ => ContractVenueType.Other
        };
    }
}
