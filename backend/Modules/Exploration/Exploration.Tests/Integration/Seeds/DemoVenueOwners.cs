namespace Exploration.Tests.Integration.Seeds;

/// <summary>
/// The owners of the demo venues that Hospitality adds in development. Their accounts stay as the
/// host creates them; the venues themselves are replaced by <see cref="VenueSeed"/> before every test.
/// </summary>
internal static class DemoVenueOwners
{
    /// <summary>A restaurant in Beograd, premium through <see cref="PremiumSubscriptionSeed"/>.</summary>
    public static readonly Guid SkadarskaKuca = Guid.Parse("30000000-0000-0000-0000-000000000001");

    /// <summary>An accommodation in Sremska Mitrovica, without premium.</summary>
    public static readonly Guid KonakSirmijum = Guid.Parse("30000000-0000-0000-0000-000000000002");

    /// <summary>A cafe in Ruma, premium through <see cref="PremiumSubscriptionSeed"/>.</summary>
    public static readonly Guid KafeterijaTrg = Guid.Parse("30000000-0000-0000-0000-000000000003");
}
