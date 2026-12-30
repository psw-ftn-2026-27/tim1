using Payment.Domain.Receipts;

namespace Payment.Domain.Purchases;

/// <summary>What a checkout leaves behind for the command to save: one purchase per item and the receipt.</summary>
public sealed record CheckoutResult(IReadOnlyList<Purchase> Purchases, Receipt Receipt);
