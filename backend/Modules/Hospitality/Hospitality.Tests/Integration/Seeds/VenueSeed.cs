using Hospitality.Domain.Venues;

namespace Hospitality.Tests.Integration.Seeds;

internal static class VenueSeed
{
    public static readonly Guid VidikovacOwner = PartnershipApplicationSeed.AcceptedVidikovac.Id;

    public static readonly Venue Vidikovac = new(PartnershipApplicationSeed.AcceptedVidikovac, VidikovacOwner);

    public static readonly Guid PodrumOwner = PartnershipApplicationSeed.AcceptedPodrum.Id;

    public static readonly Venue PodrumWithoutCapacity = new(PartnershipApplicationSeed.AcceptedPodrum, PodrumOwner);

    public static object[] All => [Vidikovac, PodrumWithoutCapacity];

    static VenueSeed()
    {
        Vidikovac.ChangeHourlyCapacity(20);
    }
}
