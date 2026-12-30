using Social.Domain.Scrapbooks;

namespace Social.Application.Scrapbooks;

public interface IScrapbookRepository
{
    Task<Scrapbook?> GetByUserIdAsync(Guid userId);
    void Add(Scrapbook scrapbook);
}
