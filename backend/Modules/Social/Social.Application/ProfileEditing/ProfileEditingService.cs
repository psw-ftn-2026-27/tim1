using Identity.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Images;
using Social.Application.UserProfiles;
using Social.Domain.Images;
using Social.Domain.UserProfiles;

namespace Social.Application.ProfileEditing;

public sealed class ProfileEditingService
{
    private readonly IUserProfileRepository _userProfileRepository;
    private readonly IImageRepository _imageRepository;
    private readonly IImageProcessor _imageProcessor;
    private readonly IImageStorage _imageStorage;
    private readonly IIdentityApi _identityApi;
    private readonly IUnitOfWork _unitOfWork;

    public ProfileEditingService(
        IUserProfileRepository userProfileRepository,
        IImageRepository imageRepository,
        IImageProcessor imageProcessor,
        IImageStorage imageStorage,
        IIdentityApi identityApi,
        IUnitOfWork unitOfWork)
    {
        _userProfileRepository = userProfileRepository;
        _imageRepository = imageRepository;
        _imageProcessor = imageProcessor;
        _imageStorage = imageStorage;
        _identityApi = identityApi;
        _unitOfWork = unitOfWork;
    }

    // The same order as for blog images: the record is saved before the file is written, and an
    // expired image loses its file before its record, so a file never stays without a record.
    public async Task<Guid> UploadPictureAsync(Guid userId, Stream content)
    {
        var processed = _imageProcessor.Process(content);
        var image = new Image(userId, processed.Width, processed.Height, processed.Content.Length);
        var expiredImages = (await _imageRepository.GetUnattachedAsync())
            .Where(unattached => unattached.IsExpired(DateTime.UtcNow))
            .ToList();

        foreach (var expired in expiredImages)
        {
            DeleteImage(expired);
        }
        _imageRepository.Add(image);
        await _unitOfWork.SaveChangesAsync();

        await _imageStorage.SaveAsync(image.StoredFileName, processed.Content);

        return image.Id;
    }

    // The first save creates the profile (P2). Identity saves the username in its own transaction, so
    // it is asked only after the profile data and the new picture were accepted in memory; when it
    // refuses the name, nothing here is saved. The previous picture is deleted last, once
    // nothing can reject the change any more.
    public async Task EditProfileAsync(Guid userId, EditProfileDto dto)
    {
        var profile = await _userProfileRepository.GetByUserIdAsync(userId);
        if (profile is null)
        {
            profile = new UserProfile(userId);
            _userProfileRepository.Add(profile);
        }

        var previousPictureId = profile.PictureId;
        profile.Edit(PersonName.FromOptional(dto.FirstName, dto.LastName), dto.Biography ?? "", dto.PictureId);
        var pictureChanged = dto.PictureId != previousPictureId;
        if (pictureChanged)
        {
            await AttachPictureAsync(userId, dto.PictureId);
        }

        await _identityApi.ChangeUsernameAsync(userId, dto.Username);

        if (pictureChanged)
        {
            await DeletePictureAsync(previousPictureId);
        }
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task AttachPictureAsync(Guid userId, Guid? pictureId)
    {
        if (pictureId is null)
        {
            return;
        }

        var images = await _imageRepository.GetByIdsAsync([pictureId.Value]);
        var picture = images.FirstOrDefault();
        if (picture is null)
        {
            throw new NotFoundException($"Image {pictureId} does not exist.");
        }
        picture.AttachToProfile(userId);
    }

    private async Task DeletePictureAsync(Guid? pictureId)
    {
        if (pictureId is null)
        {
            return;
        }

        foreach (var picture in await _imageRepository.GetByIdsAsync([pictureId.Value]))
        {
            DeleteImage(picture);
        }
    }

    private void DeleteImage(Image image)
    {
        _imageStorage.Delete(image.StoredFileName);
        _imageRepository.Remove(image);
    }
}
