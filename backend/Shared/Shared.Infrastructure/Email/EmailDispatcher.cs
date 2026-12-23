using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Shared.Infrastructure.Email;

/// <summary>
/// Takes the mails out of the queue one by one and sends them through SMTP, with the server
/// from EmailSettings. A failed send is logged and the dispatcher goes on with the next mail.
/// The stopping token is forwarded to the queue only, so stopping the host does not wait for
/// a mail that will never come.
/// </summary>
internal sealed class EmailDispatcher : BackgroundService
{
    private readonly EmailQueue _queue;
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailDispatcher> _logger;

    public EmailDispatcher(EmailQueue queue, EmailSettings settings, ILogger<EmailDispatcher> logger)
    {
        _queue = queue;
        _settings = settings;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var message in _queue.ReadAllAsync(stoppingToken))
            {
                await SendAsync(message);
            }
        }
        catch (OperationCanceledException)
        {
            // The host is stopping; the mails still in the queue are lost.
        }
    }

    // An unhandled exception in a BackgroundService stops the whole host, so a mail server that
    // is down must not take the application with it.
    private async Task SendAsync(EmailMessage message)
    {
        try
        {
            using var client = new SmtpClient(_settings.Host, _settings.Port);
            client.EnableSsl = _settings.EnableSsl;
            if (_settings.Username != "")
            {
                client.Credentials = new NetworkCredential(_settings.Username, _settings.Password);
            }

            using var mail = new MailMessage(_settings.From, message.To, message.Subject, message.HtmlBody);
            mail.IsBodyHtml = true;
            await client.SendMailAsync(mail);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Sending the mail \"{Subject}\" failed.", message.Subject);
        }
    }
}
