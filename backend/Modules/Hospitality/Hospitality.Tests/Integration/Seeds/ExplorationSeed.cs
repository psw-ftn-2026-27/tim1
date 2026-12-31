namespace Hospitality.Tests.Integration.Seeds;

// What Exploration holds for Hospitality's tests: the notices belong to Exploration's bookings.
internal static class ExplorationSeed
{
    public static object[] All => [.. TourSeed.All, .. TourBookingSeed.All];
}
