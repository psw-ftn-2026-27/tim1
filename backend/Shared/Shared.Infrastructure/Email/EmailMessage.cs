namespace Shared.Infrastructure.Email;

/// <summary>One mail to one recipient. The body is HTML, already filled in from a template.</summary>
public sealed record EmailMessage(string To, string Subject, string HtmlBody);
