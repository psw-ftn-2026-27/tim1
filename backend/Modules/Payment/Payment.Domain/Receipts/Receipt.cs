using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Payment.Domain.Receipts;

/// <summary>
/// The proof of one payment that the buyer gets by mail, for a cart checkout or a bought gift
/// card: what was bought, what the coupon took off, and how the total was paid between the gift
/// card and the wallet. The receipt keeps
/// names and prices of the moment of payment and never changes afterwards.
/// The number is made from the day of the checkout and the start of the ID, so it exists before
/// the receipt is saved and needs no counter in the database.
/// </summary>
public sealed class Receipt : AggregateRoot
{
    private readonly List<ReceiptLine> _lines = [];

    public string Number { get; private set; }
    public Guid BuyerId { get; private set; }
    public DateTime IssuedAt { get; private set; }
    public IReadOnlyList<ReceiptLine> Lines => _lines;
    public string? CouponCode { get; private set; }
    public decimal CouponDiscount { get; private set; }
    public decimal GiftCardAmount { get; private set; }
    public decimal WalletAmount { get; private set; }

    /// <summary>What the products cost once the coupon is counted: the sum of the paid prices.</summary>
    public decimal Total { get; private set; }

    private Receipt()
    {
        Number = null!;
    }

    public Receipt(
        Guid buyerId,
        DateTime issuedAt,
        IReadOnlyList<ReceiptLine> lines,
        string? couponCode,
        decimal couponDiscount,
        decimal giftCardAmount,
        decimal walletAmount) : base(Guid.NewGuid())
    {
        if (lines.Count == 0)
        {
            throw new DomainException("A receipt needs at least one bought product.");
        }

        if (couponDiscount < 0 || giftCardAmount < 0 || walletAmount < 0
            || lines.Any(line => line.RegularPrice < 0 || line.PaidPrice < 0))
        {
            throw new DomainException("A receipt cannot hold a negative amount.");
        }

        var total = lines.Sum(line => line.PaidPrice);
        if (giftCardAmount + walletAmount != total)
        {
            throw new DomainException("The gift card and the wallet must together pay the total of the receipt.");
        }

        Number = $"R-{issuedAt:yyyyMMdd}-{Id.ToString("N")[..8].ToUpperInvariant()}";
        BuyerId = buyerId;
        IssuedAt = issuedAt;
        _lines.AddRange(lines);
        CouponCode = couponCode;
        CouponDiscount = couponDiscount;
        GiftCardAmount = giftCardAmount;
        WalletAmount = walletAmount;
        Total = total;
    }
}
