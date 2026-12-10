using Payment.Domain.Products;

namespace Payment.Domain.Receipts;

/// <summary>
/// One bought item on a receipt: its name and regular price as the cart held them, and the
/// price paid for it once the coupon is counted. The gift card is not split over the lines; the
/// receipt shows it as one amount.
/// A bought gift card is not a product of the catalog, so its line has no product reference.
/// </summary>
public sealed record ReceiptLine
{
    public ProductReference? Reference { get; private init; }
    public string Name { get; private init; }
    public decimal RegularPrice { get; private init; }
    public decimal PaidPrice { get; private init; }

    private ReceiptLine()
    {
        Name = null!;
    }

    public ReceiptLine(ProductReference? reference, string name, decimal regularPrice, decimal paidPrice)
    {
        Reference = reference;
        Name = name;
        RegularPrice = regularPrice;
        PaidPrice = paidPrice;
    }
}
