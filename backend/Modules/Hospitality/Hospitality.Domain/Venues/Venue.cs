using Hospitality.Domain.PartnershipApplications;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Hospitality.Domain.Venues;

/// <summary>
/// A venue the platform cooperates with. It comes only from an accepted application and copies
/// its data, because the application stays as it was decided while the venue will change.
/// </summary>
public sealed class Venue : AggregateRoot
{
    public Guid OwnerId { get; private set; }
    public string Name { get; private set; }
    public VenueType Type { get; private set; }
    public string Address { get; private set; }
    public GeoLocation Location { get; private set; }
    public string Phone { get; private set; }

    /// <summary>
    /// How many tour guests the venue takes per hour. Null means the owner has not entered it,
    /// zero that the venue currently takes no tour guests.
    /// </summary>
    public int? HourlyCapacity { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private Venue()
    {
        Name = null!;
        Address = null!;
        Location = null!;
        Phone = null!;
    }

    public Venue(PartnershipApplication application, Guid ownerId) : base(Guid.NewGuid())
    {
        if (application.Status != ApplicationStatus.Accepted)
        {
            throw new DomainException("A venue can be opened only from an accepted application.");
        }

        OwnerId = ownerId;
        Name = application.VenueName;
        Type = application.VenueType;
        Address = application.Address;
        Location = new GeoLocation(application.Location.Latitude, application.Location.Longitude);
        Phone = application.Phone;
        CreatedAt = DateTime.UtcNow;
    }

    public void ChangeHourlyCapacity(int hourlyCapacity)
    {
        if (hourlyCapacity < 0)
        {
            throw new DomainException("The hourly capacity cannot be negative.");
        }

        HourlyCapacity = hourlyCapacity;
    }
}
