namespace Hospitality.Contracts;

/// <summary>
/// What Hospitality offers the modules that involve the venues the platform cooperates with.
/// </summary>
public interface IHospitalityApi
{
    /// <summary>
    /// Returns the venue of the given owner, or null when the user has no venue.
    /// </summary>
    Task<VenueInfoDto?> GetVenueByOwnerAsync(Guid ownerId);

    /// <summary>
    /// Returns the venues with the given IDs, in no particular order. An ID that belongs to no
    /// venue is left out, so the result may be shorter than the list of IDs.
    /// </summary>
    Task<List<VenueInfoDto>> GetVenuesAsync(IReadOnlyCollection<Guid> venueIds);

    /// <summary>
    /// Returns every venue the platform cooperates with, ordered by name. The platform has few
    /// venues, so the list is not paged.
    /// </summary>
    Task<List<VenueInfoDto>> GetAllVenuesAsync();
}
