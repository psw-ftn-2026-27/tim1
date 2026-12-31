namespace Exploration.Tests.Integration.Seeds;

internal static class ExplorationSeed
{
    public static object[] All => [.. TourSeed.All, .. TourPreferenceSeed.All, .. ImageSeed.All, UserPositionSeed.ExplorersPosition, .. TourExecutionSeed.All, .. TourReviewSeed.All, .. TourSurveySeed.All, .. AvailabilityScheduleSeed.All, .. TourBookingSeed.All];
}
