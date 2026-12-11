using System.Globalization;
using Payment.Application.Receipts;
using Payment.Domain.Receipts;
using Shared.Infrastructure.Email;

namespace Payment.Infrastructure.Receipts;

/// <summary>
/// Implements Payment's receipt port with the shared mail service: fills the receipt template,
/// one table row per bought product, and hands the mail to the queue. The coupon and the gift card
/// get a summary row only when they took something off, so a receipt without them shows no zeros.
/// </summary>
internal sealed class ReceiptEmailSender : IReceiptSender
{
    private static readonly EmailTemplate ReceiptTemplate =
        EmailTemplate.FromResource(typeof(ReceiptEmailSender).Assembly, "Payment.Infrastructure.Receipts.Emails.Receipt.html");
    private static readonly EmailTemplate LineTemplate =
        EmailTemplate.FromResource(typeof(ReceiptEmailSender).Assembly, "Payment.Infrastructure.Receipts.Emails.ReceiptLine.html");
    private static readonly EmailTemplate SummaryLineTemplate =
        EmailTemplate.FromResource(typeof(ReceiptEmailSender).Assembly, "Payment.Infrastructure.Receipts.Emails.ReceiptSummaryLine.html");

    private static readonly CultureInfo Serbian = CultureInfo.GetCultureInfo("sr-Latn-RS");

    /// <summary>
    /// The receipt is stored in UTC and shown in Serbian time, winter and summer time included,
    /// because the mail cannot know where the buyer reads it.
    /// </summary>
    private static readonly TimeZoneInfo SerbianTime = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");

    private readonly IEmailSender _emailSender;

    public ReceiptEmailSender(IEmailSender emailSender)
    {
        _emailSender = emailSender;
    }

    public void Send(Receipt receipt, string email)
    {
        var lines = string.Concat(receipt.Lines.Select(line => LineTemplate.Render(new Dictionary<string, string>
        {
            ["Name"] = line.Name,
            ["RegularPrice"] = Amount(line.RegularPrice),
            ["PaidPrice"] = Amount(line.PaidPrice)
        })));

        var discounts = "";
        if (receipt.CouponDiscount > 0)
        {
            discounts += SummaryLine($"Kupon ({receipt.CouponCode})", "−" + Amount(receipt.CouponDiscount));
        }
        if (receipt.GiftCardAmount > 0)
        {
            discounts += SummaryLine("Plaćeno poklon karticom", Amount(receipt.GiftCardAmount));
        }

        var body = ReceiptTemplate.Render(
            new Dictionary<string, string>
            {
                ["Number"] = receipt.Number,
                ["IssuedAt"] = LocalTime(receipt.IssuedAt).ToString("dd.MM.yyyy. HH:mm", Serbian),
                ["WalletAmount"] = Amount(receipt.WalletAmount),
                ["Total"] = Amount(receipt.Total)
            },
            new Dictionary<string, string> { ["Lines"] = lines, ["Discounts"] = discounts });

        _emailSender.Send(new EmailMessage(email, $"Račun {receipt.Number}", body));
    }

    private static string SummaryLine(string label, string amount)
    {
        return SummaryLineTemplate.Render(new Dictionary<string, string> { ["Label"] = label, ["Amount"] = amount });
    }

    private static DateTime LocalTime(DateTime utc)
    {
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), SerbianTime);
    }

    private static string Amount(decimal value) => value.ToString("N2", Serbian) + " EC";
}
