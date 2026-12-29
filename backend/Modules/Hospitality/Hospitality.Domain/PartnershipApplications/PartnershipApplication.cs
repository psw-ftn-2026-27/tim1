using System.Net.Mail;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Hospitality.Domain.PartnershipApplications;

/// <summary>
/// A venue owner's request to cooperate with the platform. The applicant has no account, so the
/// application carries their contact details. An administrator decides it once: it is accepted or
/// rejected, and after that it never changes. That an address has at most one pending application
/// is the database's guarantee, because no aggregate sees the others.
/// </summary>
public sealed class PartnershipApplication : AggregateRoot
{
    public const int NameMaxLength = 100;
    public const int AddressMaxLength = 200;
    public const int EmailMaxLength = 254;
    public const int PhoneMaxLength = 30;
    public const int MessageMaxLength = 1000;
    public const int ReasonMaxLength = 1000;

    public string VenueName { get; private set; }
    public VenueType VenueType { get; private set; }
    public string Address { get; private set; }
    public GeoLocation Location { get; private set; }
    public string ContactName { get; private set; }
    public string Email { get; private set; }
    public string Phone { get; private set; }
    public string? Message { get; private set; }
    public DateTime SubmittedAt { get; private set; }
    public ApplicationStatus Status { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public Guid? DecidedBy { get; private set; }
    public string? RejectionReason { get; private set; }

    private PartnershipApplication()
    {
        VenueName = null!;
        Address = null!;
        Location = null!;
        ContactName = null!;
        Email = null!;
        Phone = null!;
    }

    public PartnershipApplication(
        string venueName, VenueType venueType, string address, GeoLocation location,
        string contactName, string email, string phone, string? message) : base(Guid.NewGuid())
    {
        if (!Enum.IsDefined(venueType))
        {
            throw new DomainException("An application requires a known type of venue.");
        }

        VenueName = Required(venueName, NameMaxLength, "the name of the venue");
        VenueType = venueType;
        Address = Required(address, AddressMaxLength, "the address of the venue");
        Location = location;
        ContactName = Required(contactName, NameMaxLength, "the name of a contact person");
        Email = NormalizeEmail(Required(email, EmailMaxLength, "an email address"));
        Phone = Required(phone, PhoneMaxLength, "a phone number");
        Message = string.IsNullOrWhiteSpace(message) ? null : Required(message, MessageMaxLength, "a message");
        SubmittedAt = DateTime.UtcNow;
        Status = ApplicationStatus.Pending;
    }

    /// <summary>
    /// The form in which addresses are stored and compared, so the same address written with
    /// other letter case does not count as another one.
    /// </summary>
    public static string NormalizeEmail(string email)
    {
        var trimmed = email.Trim();
        if (!MailAddress.TryCreate(trimmed, out var parsed) || parsed.Address != trimmed)
        {
            throw new DomainException("The email address is not valid.");
        }

        return trimmed.ToLowerInvariant();
    }

    public void Accept(Guid administratorId, DateTime now)
    {
        Decide(ApplicationStatus.Accepted, administratorId, now);
    }

    public void Reject(Guid administratorId, string reason, DateTime now)
    {
        var givenReason = Required(reason, ReasonMaxLength, "a reason for the rejection");

        Decide(ApplicationStatus.Rejected, administratorId, now);
        RejectionReason = givenReason;
    }

    private void Decide(ApplicationStatus decision, Guid administratorId, DateTime now)
    {
        if (Status != ApplicationStatus.Pending)
        {
            throw new DomainException("An application that has been decided cannot be decided again.");
        }

        Status = decision;
        DecidedBy = administratorId;
        DecidedAt = now;
    }

    private static string Required(string value, int maxLength, string what)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"An application requires {what}.");
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"An application accepts at most {maxLength} characters for {what}.");
        }

        return trimmed;
    }
}
