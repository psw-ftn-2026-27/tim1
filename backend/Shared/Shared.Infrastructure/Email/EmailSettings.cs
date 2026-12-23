using Microsoft.Extensions.Configuration;

namespace Shared.Infrastructure.Email;

/// <summary>
/// The "Email" section of the configuration: where mail goes out and who sends it. Locally it
/// points at Mailpit (localhost:1025, no TLS, no login); a real SMTP server needs only other
/// values here, never a change of code. ClientBaseUrl is the address of the Angular application,
/// so a link in a mail opens a page of the client.
/// </summary>
public sealed class EmailSettings
{
    public required string Host { get; init; }
    public required int Port { get; init; }
    public required bool EnableSsl { get; init; }
    public required string Username { get; init; }
    public required string Password { get; init; }
    public required string From { get; init; }
    public required string ClientBaseUrl { get; init; }

    public static EmailSettings Read(IConfiguration configuration)
    {
        var section = configuration.GetSection("Email");
        return new EmailSettings
        {
            Host = section["Host"] ?? "",
            Port = int.TryParse(section["Port"], out var port) ? port : 25,
            EnableSsl = bool.TryParse(section["EnableSsl"], out var enableSsl) && enableSsl,
            Username = section["Username"] ?? "",
            Password = section["Password"] ?? "",
            From = section["From"] ?? "",
            ClientBaseUrl = (section["ClientBaseUrl"] ?? "").TrimEnd('/')
        };
    }
}
