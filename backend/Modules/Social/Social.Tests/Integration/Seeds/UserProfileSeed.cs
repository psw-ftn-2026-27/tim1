using Social.Domain.UserProfiles;

namespace Social.Tests.Integration.Seeds;

/// <summary>The second and third demo explorer have no profile, because they have never saved one.</summary>
internal static class UserProfileSeed
{
    public static readonly UserProfile DemoExplorerWithPicture = new(DemoUsers.Explorer);

    static UserProfileSeed()
    {
        DemoExplorerWithPicture.Edit(
            new PersonName("Mila", "Petrović"),
            "Volim planine i stare gradove.",
            ImageSeed.DemoExplorersProfilePicture.Id);
    }

    public static UserProfile[] All => [DemoExplorerWithPicture];
}
