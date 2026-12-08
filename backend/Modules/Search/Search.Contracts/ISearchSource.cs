namespace Search.Contracts;

/// <summary>
/// One kind of public content a module offers to the global search. Search declares this
/// interface and never references the modules: each module implements it in its own
/// Application layer and registers it in its AddXxxModule, and Search receives every
/// registered source. How to add a source: backend/Modules/Search/README.md.
/// </summary>
public interface ISearchSource
{
    /// <summary>The group the results appear under, such as "tours"; the frontend shows the group's label and link.</summary>
    string Group { get; }

    /// <summary>The role a user needs to see this group, or null when every signed-in user sees it.</summary>
    string? RequiredRole { get; }

    /// <summary>
    /// Searches the module's published content: the best <paramref name="limit"/> hits, how
    /// many there are in total, and the closest existing word for "Did you mean".
    /// </summary>
    Task<SearchSourceResult> SearchAsync(string text, int limit);
}
