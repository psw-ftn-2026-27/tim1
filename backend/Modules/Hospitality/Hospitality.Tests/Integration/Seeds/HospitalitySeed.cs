namespace Hospitality.Tests.Integration.Seeds;

internal static class HospitalitySeed
{
    public static object[] All => [.. PartnershipApplicationSeed.All, .. VenueSeed.All];
}
