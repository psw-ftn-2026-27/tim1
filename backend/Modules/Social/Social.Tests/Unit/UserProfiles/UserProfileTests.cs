using FluentAssertions;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Social.Domain.UserProfiles;
using Xunit;

namespace Social.Tests.Unit.UserProfiles;

public class UserProfileTests
{
    [Theory]
    [InlineData("Ana", null)]
    [InlineData("Ana", "  ")]
    [InlineData(null, "Anić")]
    public void First_and_last_name_are_entered_together(string? firstName, string? lastName)
    {
        var naming = () => PersonName.FromOptional(firstName, lastName);

        naming.Should().Throw<DomainException>();
    }

    [Fact]
    public void Name_is_optional()
    {
        var name = PersonName.FromOptional("", "");

        name.Should().BeNull();
    }

    [Theory]
    [InlineData(51, 50)]
    [InlineData(50, 51)]
    public void First_or_last_name_longer_than_50_characters_is_rejected(int firstNameLength, int lastNameLength)
    {
        var naming = () => PersonName.FromOptional(new string('a', firstNameLength), new string('b', lastNameLength));

        naming.Should().Throw<DomainException>();
    }

    [Fact]
    public void Name_and_biography_of_the_greatest_length_are_accepted()
    {
        var profile = new UserProfile(WellKnownUsers.Explorer);
        var name = new PersonName(new string('a', 50), new string('b', 50));
        var biography = new string('c', 150);

        profile.Edit(name, biography, null);

        profile.Name.Should().Be(name);
        profile.Biography.Should().Be(biography);
    }

    [Fact]
    public void Biography_longer_than_150_characters_is_rejected()
    {
        var profile = new UserProfile(WellKnownUsers.Explorer);

        var editing = () => profile.Edit(null, new string('a', 151), null);

        editing.Should().Throw<DomainException>();
    }
}
