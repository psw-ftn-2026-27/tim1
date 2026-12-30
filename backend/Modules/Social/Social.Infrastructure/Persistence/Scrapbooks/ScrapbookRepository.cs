using Microsoft.EntityFrameworkCore;
using Social.Application.Scrapbooks;
using Social.Domain.Scrapbooks;

namespace Social.Infrastructure.Persistence.Scrapbooks;

internal sealed class ScrapbookRepository : IScrapbookRepository
{
    private readonly SocialDbContext _dbContext;

    public ScrapbookRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Scrapbook?> GetByUserIdAsync(Guid userId)
    {
        return _dbContext.Scrapbooks.FirstOrDefaultAsync(scrapbook => scrapbook.UserId == userId);
    }

    public void Add(Scrapbook scrapbook)
    {
        _dbContext.Scrapbooks.Add(scrapbook);
    }
}
