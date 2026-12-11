using System.Net;
using System.Reflection;

namespace Shared.Infrastructure.Email;

/// <summary>
/// An HTML template with markers such as {{Link}}. The module keeps the template as an embedded
/// resource next to its code and fills the markers with its own data. Every value is HTML-encoded,
/// so text a user typed (a name, a title) cannot become markup in someone's mailbox.
/// </summary>
public sealed class EmailTemplate
{
    private readonly string _html;

    private EmailTemplate(string html)
    {
        _html = html;
    }

    public static EmailTemplate FromText(string html) => new(html);

    /// <summary>Reads a template embedded in the given assembly, e.g. "Identity.Core.Emails.ConfirmEmail.html".</summary>
    public static EmailTemplate FromResource(Assembly assembly, string resourceName)
    {
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"The mail template {resourceName} is not embedded in {assembly.GetName().Name}.");
        using var reader = new StreamReader(stream);
        return new EmailTemplate(reader.ReadToEnd());
    }

    public string Render(IReadOnlyDictionary<string, string> values)
    {
        return Render(values, new Dictionary<string, string>());
    }

    /// <summary>
    /// Like <see cref="Render(IReadOnlyDictionary{string, string})"/>, but also puts parts that
    /// other templates already rendered (e.g. one table row per bought product) into their markers
    /// as they are. Only pass the output of Render here: it is not encoded a second time.
    /// </summary>
    public string Render(IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string> renderedParts)
    {
        var html = _html;
        foreach (var (marker, value) in values)
        {
            html = html.Replace("{{" + marker + "}}", WebUtility.HtmlEncode(value));
        }
        foreach (var (marker, part) in renderedParts)
        {
            html = html.Replace("{{" + marker + "}}", part);
        }
        return html;
    }
}
