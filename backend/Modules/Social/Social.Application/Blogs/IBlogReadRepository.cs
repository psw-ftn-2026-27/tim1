using Shared.Domain;
using Social.Application.BlogReading;
using Social.Application.BlogSearching;

namespace Social.Application.Blogs;

public interface IBlogReadRepository
{
    Task<BlogDto?> GetByIdAsync(Guid id);
    Task<BlogDetailDto?> GetDetailByIdAsync(Guid id, Guid userId, DateTime now);
    Task<List<BlogDto>> GetByAuthorAsync(Guid authorId);
    Task<PageResult<BlogDto>> GetVisibleAsync(string? text, int page, int pageSize);
    Task<BlogSearchResultDto> SearchPublishedAsync(string text, int limit);
}
