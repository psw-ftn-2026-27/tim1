using System.Threading.Channels;

namespace Shared.Infrastructure.Email;

/// <summary>
/// The mails waiting to be sent, kept in memory. Send only puts a mail in the queue, so it never
/// fails because of the mail server; EmailDispatcher takes the mails out and sends them.
/// A mail still in the queue when the server stops is lost: the user asks for it again.
/// </summary>
internal sealed class EmailQueue : IEmailSender
{
    private readonly Channel<EmailMessage> _channel = Channel.CreateUnbounded<EmailMessage>();

    public void Send(EmailMessage message)
    {
        _channel.Writer.TryWrite(message);
    }

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken stoppingToken)
    {
        return _channel.Reader.ReadAllAsync(stoppingToken);
    }
}
