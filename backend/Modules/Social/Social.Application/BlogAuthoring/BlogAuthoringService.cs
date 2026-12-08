using Identity.Contracts;
using Notifications.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Blogs;
using Social.Application.FollowRequests;
using Social.Application.Images;
using Social.Domain.Blogs;
using Social.Domain.Images;

namespace Social.Application.BlogAuthoring;

public sealed class BlogAuthoringService
{
    private readonly IBlogRepository _blogRepository;
    private readonly IImageRepository _imageRepository;
    private readonly IImageProcessor _imageProcessor;
    private readonly IImageStorage _imageStorage;
    private readonly IFollowRequestRepository _followRequestRepository;
    private readonly IIdentityApi _identityApi;
    private readonly INotificationsApi _notificationsApi;
    private readonly IUnitOfWork _unitOfWork;

    public BlogAuthoringService(
        IBlogRepository blogRepository,
        IImageRepository imageRepository,
        IImageProcessor imageProcessor,
        IImageStorage imageStorage,
        IFollowRequestRepository followRequestRepository,
        IIdentityApi identityApi,
        INotificationsApi notificationsApi,
        IUnitOfWork unitOfWork)
    {
        _blogRepository = blogRepository;
        _imageRepository = imageRepository;
        _imageProcessor = imageProcessor;
        _imageStorage = imageStorage;
        _followRequestRepository = followRequestRepository;
        _identityApi = identityApi;
        _notificationsApi = notificationsApi;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateAsync(Guid authorId, CreateBlogDto dto)
    {
        var imageIds = dto.Images ?? [];
        var blog = new Blog(authorId, dto.Title, dto.Description, imageIds);
        var images = await _imageRepository.GetByIdsAsync(imageIds);
        foreach (var imageId in imageIds)
        {
            FindImage(images, imageId).AttachToBlog(authorId);
        }

        _blogRepository.Add(blog);
        await _unitOfWork.SaveChangesAsync();

        return blog.Id;
    }

    // The record is saved before the file is written, so a failure can leave a record
    // without a file, which the cleanup below removes later, but never a file without a
    // record (P19). An expired image loses its file before its record, for the same reason (P20).
    public async Task<Guid> UploadImageAsync(Guid userId, Stream content)
    {
        var processed = _imageProcessor.Process(content);
        var image = new Image(userId, processed.Width, processed.Height, processed.Content.Length);
        var expiredImages = (await _imageRepository.GetUnattachedAsync())
            .Where(unattached => unattached.IsExpired(DateTime.UtcNow))
            .ToList();

        foreach (var expired in expiredImages)
        {
            _imageStorage.Delete(expired.StoredFileName);
            _imageRepository.Remove(expired);
        }
        _imageRepository.Add(image);
        await _unitOfWork.SaveChangesAsync();

        await _imageStorage.SaveAsync(image.StoredFileName, processed.Content);

        return image.Id;
    }

    public async Task PublishAsync(Guid blogId, Guid authorId)
    {
        var blog = await GetOwnedBlogAsync(blogId, authorId);

        blog.Publish();
        await _unitOfWork.SaveChangesAsync();

        await NotifyFollowersAsync(blog);
    }

    public async Task ArchiveAsync(Guid blogId, Guid authorId)
    {
        var blog = await GetOwnedBlogAsync(blogId, authorId);

        blog.Archive();
        await _unitOfWork.SaveChangesAsync();
    }

    // Kept images are already attached, so only the images the blog does not have yet get attached.
    public async Task UpdateAsync(Guid blogId, Guid authorId, UpdateBlogDto dto)
    {
        var blog = await GetOwnedBlogAsync(blogId, authorId);
        var imageIds = dto.Images ?? [];
        var newImageIds = imageIds.Where(imageId => !blog.Images.Contains(imageId)).ToList();
        var newImages = await _imageRepository.GetByIdsAsync(newImageIds);
        foreach (var imageId in newImageIds)
        {
            FindImage(newImages, imageId).AttachToBlog(authorId);
        }

        blog.UpdateContent(dto.Title, dto.Description, imageIds);
        await _unitOfWork.SaveChangesAsync();
    }

    // One announcement to all of the author's followers in a single call; an author without followers sends nothing.
    private async Task NotifyFollowersAsync(Blog blog)
    {
        var follows = await _followRequestRepository.GetAcceptedByRecipientAsync(blog.AuthorId);
        if (follows.Count == 0)
        {
            return;
        }

        var authors = await _identityApi.GetUsersAsync([blog.AuthorId]);
        var authorName = authors.FirstOrDefault()?.DisplayName ?? "Korisnik";

        await _notificationsApi.SendAsync(new NotificationRequest(
            follows.Select(follow => follow.SenderId).ToList(),
            NotificationType.Announcement,
            "Novi blog",
            $"{authorName} je objavio blog „{blog.Title}“.",
            Link: $"/social/{blog.Id}",
            ReferenceId: blog.Id));
    }

    private async Task<Blog> GetOwnedBlogAsync(Guid blogId, Guid authorId)
    {
        var blog = await _blogRepository.GetByIdAsync(blogId);
        if (blog is null || blog.AuthorId != authorId)
        {
            throw new NotFoundException($"Blog {blogId} does not exist.");
        }
        return blog;
    }

    private static Image FindImage(List<Image> images, Guid imageId)
    {
        var image = images.FirstOrDefault(image => image.Id == imageId);
        if (image is null)
        {
            throw new NotFoundException($"Image {imageId} does not exist.");
        }
        return image;
    }
}
