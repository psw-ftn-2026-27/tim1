using Shared.Infrastructure.Email;

namespace Shared.Tests;

/// <summary>
/// Takes the place of the real mail queue in every integration test: it keeps the mails a test
/// caused instead of sending them, so the tests never need a mail server. A test reads the mails
/// of one recipient and compares their count with the count read in Arrange.
/// </summary>
public sealed class RecordingEmailSender : IEmailSender
{
    private readonly List<EmailMessage> _messages = [];
    private readonly Lock _lock = new();

    public void Send(EmailMessage message)
    {
        lock (_lock)
        {
            _messages.Add(message);
        }
    }

    public List<EmailMessage> SentTo(string recipient)
    {
        lock (_lock)
        {
            return _messages.Where(message => message.To == recipient).ToList();
        }
    }
}
