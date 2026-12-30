namespace Social.Tests.Integration.Seeds;

/// <summary>
/// Users that exist in the identity schema of the test database: the Identity module creates
/// them at startup in Development and Reseed never touches that schema. Tests that need real
/// Identity users (search, display names) use these instead of <c>WellKnownUsers</c>.
/// A changed username therefore stays for the tests that run later: only SecondExplorer may be
/// renamed, because tests expect "explorer1" and "explorer3".
/// </summary>
internal static class DemoUsers
{
    public static readonly Guid Administrator = Guid.Parse("10000000-0000-0000-0000-000000000001");
    public static readonly Guid SecondAdministrator = Guid.Parse("10000000-0000-0000-0000-000000000002");
    public static readonly Guid Explorer = Guid.Parse("20000000-0000-0000-0000-000000000001");
    public static readonly Guid SecondExplorer = Guid.Parse("20000000-0000-0000-0000-000000000002");
    public static readonly Guid ThirdExplorer = Guid.Parse("20000000-0000-0000-0000-000000000003");
}
