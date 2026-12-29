using Hospitality.Application.PartnershipApplications;
using Hospitality.Domain.PartnershipApplications;
using Shared.Infrastructure.Email;

namespace Hospitality.Infrastructure.Emails;

/// <summary>
/// Implements the module's mail port with the shared mail service. The confirmation repeats
/// nothing the applicant typed: anyone can enter someone else's address in the public form, and
/// the form must not carry their text to that person.
/// </summary>
internal sealed class ApplicationMailer : IApplicationMailer
{
    private static readonly EmailTemplate ReceivedTemplate =
        EmailTemplate.FromResource(typeof(ApplicationMailer).Assembly, "Hospitality.Infrastructure.Emails.ApplicationReceived.html");
    private static readonly EmailTemplate RejectedTemplate =
        EmailTemplate.FromResource(typeof(ApplicationMailer).Assembly, "Hospitality.Infrastructure.Emails.ApplicationRejected.html");

    private readonly IEmailSender _emailSender;

    public ApplicationMailer(IEmailSender emailSender)
    {
        _emailSender = emailSender;
    }

    public void SendReceived(PartnershipApplication application)
    {
        var body = ReceivedTemplate.Render(new Dictionary<string, string>());
        _emailSender.Send(new EmailMessage(application.Email, "Primili smo vašu prijavu za saradnju", body));
    }

    public void SendRejected(PartnershipApplication application)
    {
        var body = RejectedTemplate.Render(new Dictionary<string, string>
        {
            ["VenueName"] = application.VenueName,
            ["Reason"] = application.RejectionReason!
        });
        _emailSender.Send(new EmailMessage(application.Email, "Odgovor na vašu prijavu za saradnju", body));
    }
}
