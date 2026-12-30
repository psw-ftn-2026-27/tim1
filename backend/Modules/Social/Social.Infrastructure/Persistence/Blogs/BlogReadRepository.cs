using Microsoft.EntityFrameworkCore;
using Shared.Domain;
using Shared.Infrastructure.Search;
using Social.Application.BlogReading;
using Social.Application.Blogs;
using Social.Application.BlogSearching;
using Social.Domain.Blogs;

namespace Social.Infrastructure.Persistence.Blogs;

internal sealed class BlogReadRepository : IBlogReadRepository
{
    private readonly SocialDbContext _dbContext;

    public BlogReadRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<BlogSearchResultDto> SearchPublishedAsync(string text, int limit)
    {
        var query = SearchText.Normalize(text.Trim());
        var candidates = await _dbContext.Blogs
            .Where(blog => blog.Status == BlogStatus.Published)
            .Select(blog => new SearchCandidate
            {
                Id = blog.Id,
                Type = nameof(Blog),
                Title = blog.Title,
                Description = blog.Description,
                TitleSimilarity = EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(blog.Title)),
                SecondarySimilarity = 0,
                DescriptionSimilarity = EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(blog.Description))
            })
            .Where(SearchRanking.IsCandidate)
            .ToListAsync();

        var outcome = SearchRanking.Rank(text, candidates);
        var hits = outcome.Hits
            .Take(limit)
            .Select(hit => new BlogSearchHitDto(hit.Id, hit.Title, hit.Description!))
            .ToList();
        return new BlogSearchResultDto(hits, outcome.Hits.Count, outcome.SuggestedWord, outcome.SuggestionSimilarity);
    }

    public Task<BlogDto?> GetByIdAsync(Guid id)
    {
        return ProjectToDtos(_dbContext.Blogs.Where(blog => blog.Id == id)).FirstOrDefaultAsync();
    }

    // Comments that existed before Comment.LastModifiedAt was added carry 0001-01-01; they
    // show their creation date as the last modification date. The author names of the blog and
    // its comments come from the Identity module, so the projection leaves them empty for the
    // queries class to fill.
    public Task<BlogDetailDto?> GetDetailByIdAsync(Guid id, Guid userId, DateTime now)
    {
        var editableSince = now - Comment.EditWindow;

        return _dbContext.Blogs
            .Where(blog => blog.Id == id)
            .Select(blog => new BlogDetailDto(
                blog.Id,
                blog.AuthorId,
                null,
                blog.Title,
                blog.Description,
                blog.CreatedAt,
                blog.LastModifiedAt == DateTime.MinValue ? blog.CreatedAt : blog.LastModifiedAt,
                blog.Images,
                blog.Status,
                blog.Comments
                    .Select(comment => new BlogCommentDetailDto(
                        comment.Id,
                        comment.UserId,
                        comment.Text,
                        comment.CreatedAt,
                        comment.LastModifiedAt == DateTime.MinValue ? comment.CreatedAt : comment.LastModifiedAt,
                        null,
                        comment.UserId == userId
                            && blog.Status == BlogStatus.Published
                            && comment.CreatedAt > editableSince))
                    .ToList(),
                blog.Votes.Count(vote => vote.Type == VoteType.Upvote)
                    - blog.Votes.Count(vote => vote.Type == VoteType.Downvote),
                blog.Votes
                    .Where(vote => vote.UserId == userId)
                    .Select(vote => (VoteType?)vote.Type)
                    .FirstOrDefault()))
            .FirstOrDefaultAsync();
    }

    public Task<List<BlogDto>> GetByAuthorAsync(Guid authorId)
    {
        return ProjectToDtos(_dbContext.Blogs.Where(blog => blog.AuthorId == authorId)).ToListAsync();
    }

    public async Task<PageResult<BlogDto>> GetVisibleAsync(string? text, int page, int pageSize)
    {
        var blogs = _dbContext.Blogs
            .Where(blog => blog.Status == BlogStatus.Published || blog.Status == BlogStatus.Archived);
        if (text is not null)
        {
            var query = SearchText.Normalize(text);
            blogs = blogs.Where(blog =>
                EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(blog.Title)) >= SearchRanking.MatchThreshold
                || EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(blog.Description)) >= SearchRanking.MatchThreshold);
        }

        var visible = blogs.OrderByDescending(blog => blog.CreatedAt);

        var totalCount = await visible.CountAsync();
        var items = await ProjectToDtos(visible)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<BlogDto>(items, totalCount);
    }

    // Blogs that existed before LastModifiedAt was added carry 0001-01-01; they show their
    // creation date as the last modification date, without changing the stored data.
    // The score is the number of upvotes minus the number of downvotes, so a blog without
    // votes scores 0 (P6). The author name is left empty for the queries classes to fill.
    private static IQueryable<BlogDto> ProjectToDtos(IQueryable<Blog> blogs)
    {
        return blogs
            .Select(blog => new BlogDto(
                blog.Id,
                blog.AuthorId,
                null,
                blog.Title,
                blog.Description,
                blog.CreatedAt,
                blog.LastModifiedAt == DateTime.MinValue ? blog.CreatedAt : blog.LastModifiedAt,
                blog.Images,
                blog.Status,
                blog.Comments
                    .Select(comment => new CommentDto(comment.Id, comment.UserId, comment.Text, comment.CreatedAt))
                    .ToList(),
                blog.Votes.Count(vote => vote.Type == VoteType.Upvote)
                    - blog.Votes.Count(vote => vote.Type == VoteType.Downvote)));
    }
}
