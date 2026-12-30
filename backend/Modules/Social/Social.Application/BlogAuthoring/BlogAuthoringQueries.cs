using Identity.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Blogs;
using Social.Application.Images;

namespace Social.Application.BlogAuthoring;

public sealed class BlogAuthoringQueries
{
    private readonly IBlogReadRepository _blogReadRepository;
    private readonly IImageReadRepository _imageReadRepository;
    private readonly IImageStorage _imageStorage;
    private readonly IIdentityApi _identityApi;

    public BlogAuthoringQueries(
        IBlogReadRepository blogReadRepository,
        IImageReadRepository imageReadRepository,
        IImageStorage imageStorage,
        IIdentityApi identityApi)
    {
        _blogReadRepository = blogReadRepository;
        _imageReadRepository = imageReadRepository;
        _imageStorage = imageStorage;
        _identityApi = identityApi;
    }

    public async Task<List<BlogDto>> GetByAuthorAsync(Guid authorId)
    {
        var blogs = await _blogReadRepository.GetByAuthorAsync(authorId);
        var authorName = await GetAuthorNameAsync(authorId);

        return blogs.Select(blog => blog with { AuthorName = authorName }).ToList();
    }

    public async Task<BlogDto> GetOwnBlogByIdAsync(Guid blogId, Guid authorId)
    {
        var blog = await _blogReadRepository.GetByIdAsync(blogId);
        if (blog is null || blog.AuthorId != authorId)
        {
            throw new NotFoundException($"Blog {blogId} does not exist.");
        }

        return blog with { AuthorName = await GetAuthorNameAsync(authorId) };
    }

    public async Task<ImageContentDto> GetOwnBlogImageAsync(Guid blogId, Guid imageId, Guid userId)
    {
        var file = await _imageReadRepository.GetOfAuthorsBlogAsync(blogId, imageId, userId);
        if (file is null)
        {
            throw new NotFoundException($"Image {imageId} does not exist.");
        }

        var content = await _imageStorage.ReadAsync(file.StoredFileName);
        if (content is null)
        {
            throw new NotFoundException($"Image {imageId} does not exist.");
        }
        return content;
    }

    private async Task<string?> GetAuthorNameAsync(Guid authorId)
    {
        var authors = await _identityApi.GetUsersAsync([authorId]);
        return authors.FirstOrDefault()?.DisplayName;
    }
}
