namespace Search.Contracts;

/// <param name="Word">An existing word from the content's titles, as it is written there.</param>
/// <param name="Similarity">From 0 to 1; 1 means the query already is this word, so there is nothing to suggest.</param>
public sealed record SearchSuggestion(string Word, double Similarity);
