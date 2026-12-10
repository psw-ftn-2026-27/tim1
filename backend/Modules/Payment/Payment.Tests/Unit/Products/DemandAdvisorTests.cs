using FluentAssertions;
using Payment.Domain.Products;
using Xunit;

namespace Payment.Tests.Unit.Products;

public class DemandAdvisorTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private static readonly CatalogPrices SmallCatalog = new([900m, 1000m, 1100m]);

    /// <summary>Five tours with an average price of 1000.</summary>
    private static readonly CatalogPrices FullCatalog = new([800m, 900m, 1000m, 1100m, 1200m]);

    /// <summary>A tour listed ten days ago that nobody has added or bought yet.</summary>
    private static TourDemand CreateNewTour() =>
        new(0, 0, 0, 0, 0, 0, 0, 0, 1000m, Now.AddDays(-10));

    /// <summary>
    /// Exactly at the discount threshold: 20 settled adders, of whom 1 bought from the list (5%),
    /// and 10 tourists waiting.
    /// </summary>
    private static TourDemand CreateTourAtTheDiscountThreshold() =>
        new(10, 25, 1, 20, 1, 0, 0, 1, 1000m, Now.AddDays(-100));

    /// <summary>
    /// Exactly at the price review threshold against the full catalog: 25% above its average, and
    /// 7 purchases now against 10 before (70%).
    /// </summary>
    private static TourDemand CreateTourAtThePriceReviewThreshold() =>
        new(0, 0, 0, 0, 0, 7, 10, 17, 1250m, Now.AddDays(-100));

    private static IEnumerable<SuggestionKind> KindsOf(DemandAssessment assessment) =>
        assessment.Suggestions.Select(suggestion => suggestion.Kind);

    [Fact]
    public void Tour_at_the_discount_threshold_gets_a_discount_suggestion()
    {
        var demand = CreateTourAtTheDiscountThreshold();

        var assessment = new DemandAdvisor().Evaluate(demand, SmallCatalog, Now);

        assessment.Kind.Should().Be(DemandAssessmentKind.Suggestions);
        KindsOf(assessment).Should().Contain(SuggestionKind.Discount);
    }

    [Theory]
    [InlineData(19, 1, 10)]
    [InlineData(20, 2, 10)]
    [InlineData(20, 1, 9)]
    public void Tour_just_below_the_discount_threshold_gets_no_discount_suggestion(
        int settledAdders, int settledAddersPurchasedFromWishlist, int waiting)
    {
        var demand = CreateTourAtTheDiscountThreshold() with
        {
            SettledAdders = settledAdders,
            SettledAddersPurchasedFromWishlist = settledAddersPurchasedFromWishlist,
            Waiting = waiting
        };

        var assessment = new DemandAdvisor().Evaluate(demand, SmallCatalog, Now);

        KindsOf(assessment).Should().NotContain(SuggestionKind.Discount);
    }

    [Theory]
    [InlineData(10, 7)]
    [InlineData(5, 3)]
    public void Tour_at_the_price_review_threshold_gets_a_price_review_suggestion(int earlierPurchases, int recentPurchases)
    {
        var demand = CreateTourAtThePriceReviewThreshold() with
        {
            EarlierPurchases = earlierPurchases,
            RecentPurchases = recentPurchases
        };

        var assessment = new DemandAdvisor().Evaluate(demand, FullCatalog, Now);

        assessment.Kind.Should().Be(DemandAssessmentKind.Suggestions);
        KindsOf(assessment).Should().Contain(SuggestionKind.PriceReview);
    }

    [Theory]
    [InlineData(1249.99, 7, 10)]
    [InlineData(1250, 8, 10)]
    [InlineData(1250, 2, 4)]
    public void Tour_just_below_the_price_review_threshold_gets_no_price_review_suggestion(
        decimal price, int recentPurchases, int earlierPurchases)
    {
        var demand = CreateTourAtThePriceReviewThreshold() with
        {
            CurrentPrice = price,
            RecentPurchases = recentPurchases,
            EarlierPurchases = earlierPurchases
        };

        var assessment = new DemandAdvisor().Evaluate(demand, FullCatalog, Now);

        KindsOf(assessment).Should().NotContain(SuggestionKind.PriceReview);
    }

    [Fact]
    public void Tour_in_a_catalog_of_fewer_than_five_tours_gets_no_price_review_suggestion()
    {
        var demand = CreateTourAtThePriceReviewThreshold();
        var catalog = new CatalogPrices([900m, 1000m, 1000m, 1100m]);

        var assessment = new DemandAdvisor().Evaluate(demand, catalog, Now);

        KindsOf(assessment).Should().NotContain(SuggestionKind.PriceReview);
    }

    [Fact]
    public void Tour_priced_above_the_catalog_median_but_not_above_its_average_gets_no_price_review_suggestion()
    {
        var demand = CreateTourAtThePriceReviewThreshold();
        var catalog = new CatalogPrices([800m, 900m, 1000m, 1100m, 2200m]);

        var assessment = new DemandAdvisor().Evaluate(demand, catalog, Now);

        KindsOf(assessment).Should().NotContain(SuggestionKind.PriceReview);
    }

    [Fact]
    public void Tour_nobody_added_or_bought_for_thirty_days_gets_a_bundle_suggestion()
    {
        var demand = CreateNewTour() with { ListedAt = Now.AddDays(-30) };

        var assessment = new DemandAdvisor().Evaluate(demand, SmallCatalog, Now);

        assessment.Kind.Should().Be(DemandAssessmentKind.Suggestions);
        KindsOf(assessment).Should().Equal(SuggestionKind.Bundle);
    }

    [Fact]
    public void Tour_nobody_added_or_bought_for_twenty_nine_days_does_not_have_enough_data()
    {
        var demand = CreateNewTour() with { ListedAt = Now.AddDays(-29) };

        var assessment = new DemandAdvisor().Evaluate(demand, SmallCatalog, Now);

        assessment.Kind.Should().Be(DemandAssessmentKind.NotEnoughData);
    }

    [Fact]
    public void Tour_with_twenty_percent_conversion_and_steady_sales_sells_well_without_suggestions()
    {
        var demand = new TourDemand(10, 25, 5, 20, 4, 5, 5, 10, 1250m, Now.AddDays(-100));

        var assessment = new DemandAdvisor().Evaluate(demand, FullCatalog, Now);

        assessment.Kind.Should().Be(DemandAssessmentKind.SellingWell);
        assessment.Suggestions.Should().BeEmpty();
    }

    [Fact]
    public void Tour_without_enough_data_names_every_missing_minimum_with_what_it_has_and_what_it_needs()
    {
        var demand = CreateNewTour() with { EverAdded = 14, Waiting = 12, SettledAdders = 12, EarlierPurchases = 2, AllPurchases = 2 };

        var assessment = new DemandAdvisor().Evaluate(demand, SmallCatalog, Now);

        assessment.Kind.Should().Be(DemandAssessmentKind.NotEnoughData);
        assessment.MissingMinimums.Should().BeEquivalentTo(new[]
        {
            new MissingMinimum(DemandMinimum.SettledAdders, 12, 20),
            new MissingMinimum(DemandMinimum.CatalogTours, 3, 5),
            new MissingMinimum(DemandMinimum.EarlierPurchases, 2, 5)
        });
    }

    [Fact]
    public void Bundle_suggestion_comes_before_the_lack_of_data()
    {
        var demand = CreateNewTour() with { ListedAt = Now.AddDays(-200) };

        var assessment = new DemandAdvisor().Evaluate(demand, SmallCatalog, Now);

        assessment.Kind.Should().Be(DemandAssessmentKind.Suggestions);
        assessment.MissingMinimums.Should().BeEmpty();
    }

    [Fact]
    public void Tour_with_enough_data_and_fifteen_percent_conversion_gets_a_neutral_assessment()
    {
        var demand = new TourDemand(5, 25, 3, 20, 3, 1, 2, 3, 1000m, Now.AddDays(-100));

        var assessment = new DemandAdvisor().Evaluate(demand, SmallCatalog, Now);

        assessment.Kind.Should().Be(DemandAssessmentKind.Neutral);
    }

    [Fact]
    public void Tour_that_meets_the_discount_and_the_price_review_thresholds_gets_both_suggestions()
    {
        var demand = CreateTourAtTheDiscountThreshold() with
        {
            CurrentPrice = 1250m,
            RecentPurchases = 7,
            EarlierPurchases = 10,
            AllPurchases = 17
        };

        var assessment = new DemandAdvisor().Evaluate(demand, FullCatalog, Now);

        KindsOf(assessment).Should().BeEquivalentTo(new[] { SuggestionKind.Discount, SuggestionKind.PriceReview });
    }

    [Fact]
    public void Every_suggestion_carries_the_numbers_it_rests_on()
    {
        var demand = CreateTourAtTheDiscountThreshold() with
        {
            CurrentPrice = 1250m,
            RecentPurchases = 7,
            EarlierPurchases = 10,
            AllPurchases = 17
        };

        var assessment = new DemandAdvisor().Evaluate(demand, FullCatalog, Now);

        FiguresOf(assessment, SuggestionKind.Discount).Should().Contain(new[] { 20m, 1m, 10m });
        FiguresOf(assessment, SuggestionKind.PriceReview).Should().Contain(new[] { 1250m, 1000m, 5m, 7m, 10m });
    }

    [Fact]
    public void Bundle_suggestion_carries_the_days_the_tour_has_been_in_the_catalog()
    {
        var demand = CreateNewTour() with { ListedAt = Now.AddDays(-45) };

        var assessment = new DemandAdvisor().Evaluate(demand, SmallCatalog, Now);

        FiguresOf(assessment, SuggestionKind.Bundle).Should().Contain(45m);
    }

    private static IEnumerable<decimal> FiguresOf(DemandAssessment assessment, SuggestionKind kind) =>
        assessment.Suggestions.Single(suggestion => suggestion.Kind == kind).Figures.Select(figure => figure.Value);
}
