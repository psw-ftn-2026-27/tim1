using FluentAssertions;
using Shared.Infrastructure.Search;
using Xunit;

namespace Search.Tests.Unit.SearchRanking;

public sealed class SearchRankingTests
{
    [Fact]
    public void Title_that_starts_with_the_query_ranks_above_a_more_similar_title_that_does_not()
    {
        var startsWithQuery = Candidate("Novi Sad tura", titleSimilarity: 0.4);
        var moreSimilar = Candidate("Tura kroz Novi Sad", titleSimilarity: 1);

        var outcome = Shared.Infrastructure.Search.SearchRanking.Rank("novi", [moreSimilar, startsWithQuery]);

        outcome.Hits.Select(hit => hit.Title).Should().Equal("Novi Sad tura", "Tura kroz Novi Sad");
    }

    [Fact]
    public void Title_match_ranks_above_description_match_with_the_same_similarity()
    {
        var inTitle = Candidate("Tvrđava", titleSimilarity: 0.6);
        var inDescription = Candidate("Šetnja", descriptionSimilarity: 0.6);

        var outcome = Shared.Infrastructure.Search.SearchRanking.Rank("zzz", [inDescription, inTitle]);

        outcome.Hits.Select(hit => hit.Title).Should().Equal("Tvrđava", "Šetnja");
    }

    [Fact]
    public void Row_below_the_match_threshold_is_not_a_hit_but_can_still_supply_the_suggestion()
    {
        var close = Candidate("Tvrdjava", titleSimilarity: 0.25);

        var outcome = Shared.Infrastructure.Search.SearchRanking.Rank("tvrdava", [close]);

        outcome.Hits.Should().BeEmpty();
        outcome.SuggestedWord.Should().Be("Tvrdjava");
    }

    [Fact]
    public void Query_of_more_than_one_word_gets_no_suggestion()
    {
        var candidate = Candidate("Tvrdjava Petrovaradin", titleSimilarity: 0.5);

        var outcome = Shared.Infrastructure.Search.SearchRanking.Rank("tvrdava petrovaradin", [candidate]);

        outcome.SuggestedWord.Should().BeNull();
    }

    [Fact]
    public void Existing_word_is_its_own_suggestion_with_similarity_one()
    {
        var candidate = Candidate("Fruška gora", titleSimilarity: 1);

        var outcome = Shared.Infrastructure.Search.SearchRanking.Rank("fruska", [candidate]);

        outcome.SuggestedWord.Should().Be("Fruška");
        outcome.SuggestionSimilarity.Should().Be(1);
    }

    [Fact]
    public void Suggestion_is_the_word_closest_to_the_query_among_all_candidates()
    {
        var far = Candidate("Fruska gora", titleSimilarity: 0.3);
        var near = Candidate("Tvrdjava", titleSimilarity: 0.3);
        var farther = Candidate("Tvrdi orah", titleSimilarity: 0.3);

        var outcome = Shared.Infrastructure.Search.SearchRanking.Rank("tvrdav", [far, farther, near]);

        outcome.SuggestedWord.Should().Be("Tvrdjava");
    }

    private static SearchCandidate Candidate(
        string title, double titleSimilarity = 0, double secondarySimilarity = 0, double descriptionSimilarity = 0)
    {
        return new SearchCandidate
        {
            Id = Guid.NewGuid(),
            Type = "tour",
            Title = title,
            TitleSimilarity = titleSimilarity,
            SecondarySimilarity = secondarySimilarity,
            DescriptionSimilarity = descriptionSimilarity,
        };
    }
}
