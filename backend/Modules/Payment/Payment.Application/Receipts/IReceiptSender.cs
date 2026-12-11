using Payment.Domain.Receipts;

namespace Payment.Application.Receipts;

/// <summary>
/// Sends a receipt to the buyer. Declared here and implemented in Infrastructure with the shared
/// mail service, so the application layer knows nothing about templates or SMTP. Sending only puts
/// the mail in a queue and never fails the checkout.
/// </summary>
public interface IReceiptSender
{
    void Send(Receipt receipt, string email);
}
