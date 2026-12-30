using Hospitality.Domain.PartnershipApplications;

namespace Hospitality.Application.PartnershipApplications;

/// <summary>
/// Mails the applicant. Declared here and implemented in Infrastructure with the shared mail
/// service, so the application layer knows nothing about templates or SMTP. Sending only puts the
/// mail in a queue and never fails the use case.
/// </summary>
public interface IApplicationMailer
{
    void SendReceived(PartnershipApplication application);

    void SendRejected(PartnershipApplication application);
}
