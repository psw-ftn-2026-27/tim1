using Hospitality.Domain.Venues;

namespace Hospitality.Tests.Integration.Seeds;

internal static class VenueSeed
{
    public static readonly Guid VidikovacOwner = PartnershipApplicationSeed.AcceptedVidikovac.Id;

    public static readonly Venue Vidikovac = new(PartnershipApplicationSeed.AcceptedVidikovac, VidikovacOwner);

    public static object[] All => [Vidikovac];
}
