namespace Games.Tests.Integration.Seeds;

/// <summary>
/// The owners of the demo venues that Hospitality adds in development. Games cannot seed
/// Hospitality, so its tests rely on those venues.
/// </summary>
internal static class DemoVenueOwners
{
    /// <summary>A restaurant in Beograd.</summary>
    public static readonly Guid SkadarskaKuca = Guid.Parse("30000000-0000-0000-0000-000000000001");

    /// <summary>An accommodation in Sremska Mitrovica.</summary>
    public static readonly Guid KonakSirmijum = Guid.Parse("30000000-0000-0000-0000-000000000002");

    /// <summary>A cafe in Ruma.</summary>
    public static readonly Guid KafeterijaGradskiTrg = Guid.Parse("30000000-0000-0000-0000-000000000003");
}
