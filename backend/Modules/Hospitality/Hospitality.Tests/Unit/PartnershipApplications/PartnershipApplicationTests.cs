using FluentAssertions;
using Hospitality.Domain;
using Hospitality.Domain.PartnershipApplications;
using Shared.Domain.Exceptions;
using Xunit;

namespace Hospitality.Tests.Unit.PartnershipApplications;

public class PartnershipApplicationTests
{
    private static readonly Guid AdministratorId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void New_application_waits_for_a_decision_and_keeps_the_address_in_lower_case()
    {
        var application = Create(email: " Dunav@Test.com ");

        application.Status.Should().Be(ApplicationStatus.Pending);
        application.Email.Should().Be("dunav@test.com");
        application.DecidedAt.Should().BeNull();
    }

    [Theory]
    [InlineData("", "Dunavska 5", "Mira", "a@test.com", "021")]
    [InlineData("Dunav", " ", "Mira", "a@test.com", "021")]
    [InlineData("Dunav", "Dunavska 5", "", "a@test.com", "021")]
    [InlineData("Dunav", "Dunavska 5", "Mira", "", "021")]
    [InlineData("Dunav", "Dunavska 5", "Mira", "a@test.com", " ")]
    public void Required_data_cannot_be_left_out(string name, string address, string contact, string email, string phone)
    {
        var create = () => Create(name, address, contact, email, phone);

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("dunav")]
    [InlineData("Mira <dunav@test.com>")]
    [InlineData("dunav@test.com, drugi@test.com")]
    public void Text_that_is_not_one_plain_address_is_refused(string email)
    {
        var create = () => Create(email: email);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Too_long_name_is_refused()
    {
        var create = () => Create(name: new string('a', PartnershipApplication.NameMaxLength + 1));

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(91, 0)]
    [InlineData(0, -181)]
    [InlineData(double.NaN, 0)]
    public void Location_outside_the_earth_is_refused(double latitude, double longitude)
    {
        var create = () => new GeoLocation(latitude, longitude);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Accepted_application_remembers_who_decided_and_when()
    {
        var application = Create();

        application.Accept(AdministratorId, Now);

        application.Status.Should().Be(ApplicationStatus.Accepted);
        application.DecidedBy.Should().Be(AdministratorId);
        application.DecidedAt.Should().Be(Now);
    }

    [Fact]
    public void Rejection_requires_a_reason_and_without_one_the_application_still_waits()
    {
        var application = Create();

        var reject = () => application.Reject(AdministratorId, " ", Now);

        reject.Should().Throw<DomainException>();
        application.Status.Should().Be(ApplicationStatus.Pending);
    }

    [Fact]
    public void Decided_application_cannot_be_decided_again()
    {
        var accepted = Create();
        accepted.Accept(AdministratorId, Now);
        var rejected = Create();
        rejected.Reject(AdministratorId, "Razlog", Now);

        var rejectAccepted = () => accepted.Reject(AdministratorId, "Razlog", Now);
        var acceptRejected = () => rejected.Accept(AdministratorId, Now);

        rejectAccepted.Should().Throw<DomainException>();
        acceptRejected.Should().Throw<DomainException>();
        accepted.Status.Should().Be(ApplicationStatus.Accepted);
        accepted.RejectionReason.Should().BeNull();
        rejected.Status.Should().Be(ApplicationStatus.Rejected);
    }

    private static PartnershipApplication Create(
        string name = "Dunav", string address = "Dunavska 5", string contact = "Mira",
        string email = "dunav@test.com", string phone = "021")
    {
        return new PartnershipApplication(
            name, VenueType.Restaurant, address, new GeoLocation(45, 19), contact, email, phone, null);
    }
}
