namespace Social.Tests.Integration.Seeds;

internal static class SocialSeed
{
    public static object[] All => [.. BlogSeed.All, .. ImageSeed.All, .. FollowRequestSeed.All, .. ClubSeed.All, .. UserProfileSeed.All, .. ScrapbookSeed.All];
}
