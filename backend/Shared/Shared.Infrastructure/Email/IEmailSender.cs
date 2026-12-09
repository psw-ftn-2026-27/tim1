namespace Shared.Infrastructure.Email;

/// <summary>
/// Hands a mail over for sending and returns at once; the mail leaves in the background, so the
/// caller never waits for the mail server and a failed send never reaches it.
/// The interface exists because its callers live in other modules (Identity, Payment) and because
/// the integration tests replace the real sender with one that only records the mails: the mail
/// server is an out-of-process dependency without a test instance in CI.
/// </summary>
public interface IEmailSender
{
    void Send(EmailMessage message);
}
