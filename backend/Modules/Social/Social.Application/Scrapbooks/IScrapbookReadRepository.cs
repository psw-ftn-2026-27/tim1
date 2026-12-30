namespace Social.Application.Scrapbooks;

public interface IScrapbookReadRepository
{
    /// <summary>Returns null when the user has not saved a scrapbook yet.</summary>
    Task<ScrapbookDto?> GetLayoutAsync(Guid userId);

    /// <summary>Whether the postcard is in the saved scrapbook of the user.</summary>
    Task<bool> ContainsPostcardAsync(Guid userId, Guid postcardId);
}
