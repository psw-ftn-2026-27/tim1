using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Identity.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Social.Application.ProfileEditing;
using Social.Domain.Images;
using Social.Domain.UserProfiles;
using Social.Infrastructure.Persistence;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration.ProfileEditing;

public class ProfileEditingCommandTests : BaseIntegrationTest
{
    public ProfileEditingCommandTests(SocialApiFactory factory) : base(factory) { }

    [Fact]
    public async Task First_save_creates_the_profile()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");
        var request = new EditProfileDto("explorer2", "Ana", "Anić", "Obilazim muzeje.", null);
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var profileCountBefore = arrangeContext.UserProfiles.Count();

        var response = await client.PutAsJsonAsync("/api/social/profiles/mine", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.UserProfiles.Count().Should().Be(profileCountBefore + 1);
        var stored = assertContext.UserProfiles.Single(profile => profile.UserId == DemoUsers.SecondExplorer);
        stored.Name!.FirstName.Should().Be("Ana");
        stored.Name.LastName.Should().Be("Anić");
        stored.Biography.Should().Be("Obilazim muzeje.");
        stored.PictureId.Should().BeNull();
    }

    [Fact]
    public async Task Next_save_changes_the_same_profile_and_keeps_the_same_picture()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var picture = ImageSeed.DemoExplorersProfilePicture;
        var request = new EditProfileDto("explorer1", "Ana", "Anić", "Obilazim muzeje.", picture.Id);

        var response = await client.PutAsJsonAsync("/api/social/profiles/mine", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.UserProfiles.Single(profile => profile.UserId == DemoUsers.Explorer);
        stored.Id.Should().Be(UserProfileSeed.DemoExplorerWithPicture.Id);
        stored.Name!.FirstName.Should().Be("Ana");
        stored.Name.LastName.Should().Be("Anić");
        stored.Biography.Should().Be("Obilazim muzeje.");
        stored.PictureId.Should().Be(picture.Id);
        assertContext.Images.Any(image => image.Id == picture.Id).Should().BeTrue();
        File.Exists(Factory.StoredImagePath(picture.StoredFileName)).Should().BeTrue();
    }

    [Fact]
    public async Task New_picture_is_attached_and_the_previous_one_is_deleted_with_its_file()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var previousPicture = ImageSeed.DemoExplorersProfilePicture;
        var newPicture = ImageSeed.DemoExplorersUnattachedImage;
        var request = new EditProfileDto("explorer1", "Mila", "Petrović", "", newPicture.Id);

        var response = await client.PutAsJsonAsync("/api/social/profiles/mine", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.UserProfiles.Single(profile => profile.UserId == DemoUsers.Explorer)
            .PictureId.Should().Be(newPicture.Id);
        assertContext.Images.Single(image => image.Id == newPicture.Id).Status.Should().Be(ImageStatus.Attached);
        assertContext.Images.Any(image => image.Id == previousPicture.Id).Should().BeFalse();
        File.Exists(Factory.StoredImagePath(previousPicture.StoredFileName)).Should().BeFalse();
    }

    [Fact]
    public async Task Emptied_profile_loses_its_name_and_its_picture_with_the_file()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var picture = ImageSeed.DemoExplorersProfilePicture;
        var request = new EditProfileDto("explorer1", null, null, null, null);

        var response = await client.PutAsJsonAsync("/api/social/profiles/mine", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.UserProfiles.Single(profile => profile.UserId == DemoUsers.Explorer);
        stored.Name.Should().BeNull();
        stored.Biography.Should().BeEmpty();
        stored.PictureId.Should().BeNull();
        assertContext.Images.Any(image => image.Id == picture.Id).Should().BeFalse();
        File.Exists(Factory.StoredImagePath(picture.StoredFileName)).Should().BeFalse();
    }

    [Fact]
    public async Task Profile_with_a_picture_uploaded_by_someone_else_is_not_saved()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var previousPicture = ImageSeed.DemoExplorersProfilePicture;
        var request = new EditProfileDto("tudja.slika", "Ana", "Anić", "", ImageSeed.SecondExplorersUnattachedImage.Id);

        var response = await client.PutAsJsonAsync("/api/social/profiles/mine", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.UserProfiles.Single(profile => profile.UserId == DemoUsers.Explorer);
        stored.Name.Should().Be(UserProfileSeed.DemoExplorerWithPicture.Name);
        stored.PictureId.Should().Be(previousPicture.Id);
        File.Exists(Factory.StoredImagePath(previousPicture.StoredFileName)).Should().BeTrue();
        (await UsernameOfAsync(DemoUsers.Explorer)).Should().Be("explorer1");
    }

    [Fact]
    public async Task Profile_with_a_picture_that_does_not_exist_is_not_saved()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");
        var request = new EditProfileDto("explorer2", "Ana", "Anić", "", Guid.NewGuid());

        var response = await client.PutAsJsonAsync("/api/social/profiles/mine", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.UserProfiles.Any(profile => profile.UserId == DemoUsers.SecondExplorer).Should().BeFalse();
    }

    [Fact]
    public async Task Saving_changes_both_the_profile_and_the_username()
    {
        var client = Factory.CreateClientFor(DemoUsers.SecondExplorer, "explorer");
        var request = new EditProfileDto("ana.putuje", "Ana", "Anić", "Obilazim muzeje.", null);

        var response = await client.PutAsJsonAsync("/api/social/profiles/mine", request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.UserProfiles.Single(profile => profile.UserId == DemoUsers.SecondExplorer)
            .Biography.Should().Be("Obilazim muzeje.");
        (await UsernameOfAsync(DemoUsers.SecondExplorer)).Should().Be("ana.putuje");
    }

    [Fact]
    public async Task Profile_with_a_taken_username_is_not_saved()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var previousPicture = ImageSeed.DemoExplorersProfilePicture;
        var newPicture = ImageSeed.DemoExplorersUnattachedImage;
        var request = new EditProfileDto("explorer3", "Ana", "Anić", "Obilazim muzeje.", newPicture.Id);

        var response = await client.PutAsJsonAsync("/api/social/profiles/mine", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.UserProfiles.Single(profile => profile.UserId == DemoUsers.Explorer);
        stored.Name.Should().Be(UserProfileSeed.DemoExplorerWithPicture.Name);
        stored.Biography.Should().Be(UserProfileSeed.DemoExplorerWithPicture.Biography);
        stored.PictureId.Should().Be(previousPicture.Id);
        assertContext.Images.Single(image => image.Id == newPicture.Id).Status.Should().Be(ImageStatus.Unattached);
        File.Exists(Factory.StoredImagePath(previousPicture.StoredFileName)).Should().BeTrue();
        (await UsernameOfAsync(DemoUsers.Explorer)).Should().Be("explorer1");
    }

    [Fact]
    public async Task Username_stays_the_same_when_the_profile_data_is_invalid()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        var tooLongBiography = new string('a', UserProfile.BiographyMaxLength + 1);
        var request = new EditProfileDto("duga.biografija", "Ana", "Anić", tooLongBiography, null);

        var response = await client.PutAsJsonAsync("/api/social/profiles/mine", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.UserProfiles.Single(profile => profile.UserId == DemoUsers.Explorer)
            .Biography.Should().Be(UserProfileSeed.DemoExplorerWithPicture.Biography);
        (await UsernameOfAsync(DemoUsers.Explorer)).Should().Be("explorer1");
    }

    [Fact]
    public async Task Anonymous_user_cannot_edit_a_profile()
    {
        var client = Factory.CreateClient();
        var request = new EditProfileDto("explorer1", "Ana", "Anić", "", null);

        var response = await client.PutAsJsonAsync("/api/social/profiles/mine", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_edit_a_profile()
    {
        var client = Factory.CreateClientFor(DemoUsers.Administrator, "administrator");
        var request = new EditProfileDto("admin.putuje", "Ana", "Anić", "", null);

        var response = await client.PutAsJsonAsync("/api/social/profiles/mine", request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Uploaded_picture_is_stored_unattached_and_expired_unattached_images_are_deleted()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        using var form = PictureForm(TestImages.Png(300, 200));

        var response = await client.PostAsync("/api/social/profiles/mine/pictures", form);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var imageId = await response.Content.ReadFromJsonAsync<Guid>(JsonOptions);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        var stored = assertContext.Images.Single(image => image.Id == imageId);
        stored.UploaderId.Should().Be(DemoUsers.Explorer);
        stored.Status.Should().Be(ImageStatus.Unattached);
        File.Exists(Factory.StoredImagePath(stored.StoredFileName)).Should().BeTrue();
        assertContext.Images.Any(image => image.Id == ImageSeed.ExpiredUnattachedImage.Id).Should().BeFalse();
        File.Exists(Factory.StoredImagePath(ImageSeed.ExpiredUnattachedImage.StoredFileName)).Should().BeFalse();
        assertContext.Images.Any(image => image.Id == ImageSeed.DemoExplorersUnattachedImage.Id).Should().BeTrue();
    }

    [Fact]
    public async Task Invalid_picture_leaves_neither_a_record_nor_a_file()
    {
        var client = Factory.CreateClientFor(DemoUsers.Explorer, "explorer");
        using var form = PictureForm("not an image"u8.ToArray());
        using var arrangeContext = Factory.CreateContext<SocialDbContext>();
        var imageCountBefore = arrangeContext.Images.Count();
        var fileCountBefore = Factory.StoredImageFileCount();

        var response = await client.PostAsync("/api/social/profiles/mine/pictures", form);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var assertContext = Factory.CreateContext<SocialDbContext>();
        assertContext.Images.Count().Should().Be(imageCountBefore);
        Factory.StoredImageFileCount().Should().Be(fileCountBefore);
    }

    [Fact]
    public async Task Anonymous_user_cannot_upload_a_picture()
    {
        var client = Factory.CreateClient();
        using var form = PictureForm(TestImages.Png(300, 200));

        var response = await client.PostAsync("/api/social/profiles/mine/pictures", form);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Administrator_cannot_upload_a_picture()
    {
        var client = Factory.CreateClientFor(DemoUsers.Administrator, "administrator");
        using var form = PictureForm(TestImages.Png(300, 200));

        var response = await client.PostAsync("/api/social/profiles/mine/pictures", form);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // Identity's DbContext is internal, so the username is read through its contract.
    private async Task<string> UsernameOfAsync(Guid userId)
    {
        using var scope = Factory.Services.CreateScope();
        var users = await scope.ServiceProvider.GetRequiredService<IIdentityApi>().GetUsersAsync([userId]);
        return users.Single().DisplayName;
    }

    private static MultipartFormDataContent PictureForm(byte[] content)
    {
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(content), "file", "picture.png");
        return form;
    }
}
