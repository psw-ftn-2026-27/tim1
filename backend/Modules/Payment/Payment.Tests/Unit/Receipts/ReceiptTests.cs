using FluentAssertions;
using Payment.Domain.Products;
using Payment.Domain.Receipts;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.Receipts;

public class ReceiptTests
{
    private static readonly Guid Buyer = Guid.Parse("20000000-0000-0000-0000-000000000002");
    private static readonly DateTime IssuedAt = new(2026, 12, 9, 14, 30, 0, DateTimeKind.Utc);

    private static ReceiptLine Line(decimal regularPrice, decimal paidPrice) =>
        new(new ProductReference(ProductType.Tour, Guid.NewGuid()), "Walk around the fortress", regularPrice, paidPrice);

    [Fact]
    public void Receipt_totals_the_paid_prices_and_takes_its_number_from_the_day_and_its_id()
    {
        var receipt = new Receipt(Buyer, IssuedAt, [Line(1200m, 900m), Line(900m, 900m)], "ABCD2345", 300m, 1000m, 800m);

        receipt.Total.Should().Be(1800m);
        receipt.Number.Should().Be($"R-20261209-{receipt.Id.ToString("N")[..8].ToUpperInvariant()}");
    }

    [Fact]
    public void Receipt_without_products_is_refused()
    {
        var issuing = () => new Receipt(Buyer, IssuedAt, [], null, 0m, 0m, 0m);

        issuing.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(-1, 0, 900)]
    [InlineData(0, -100, 1000)]
    [InlineData(0, 1000, -100)]
    public void Receipt_with_a_negative_amount_is_refused(decimal couponDiscount, decimal giftCardAmount, decimal walletAmount)
    {
        var issuing = () => new Receipt(Buyer, IssuedAt, [Line(900m, 900m)], null, couponDiscount, giftCardAmount, walletAmount);

        issuing.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(0, 800)]
    [InlineData(500, 500)]
    public void Receipt_whose_card_and_wallet_do_not_pay_the_total_is_refused(decimal giftCardAmount, decimal walletAmount)
    {
        var issuing = () => new Receipt(Buyer, IssuedAt, [Line(900m, 900m)], null, 0m, giftCardAmount, walletAmount);

        issuing.Should().Throw<DomainException>();
    }
}
