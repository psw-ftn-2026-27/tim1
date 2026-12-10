using FluentAssertions;
using Shared.Infrastructure.Email;
using Xunit;

namespace Identity.Tests.Unit.Email;

// The template is shared platform code; Identity is its first user, so its tests live here,
// the same way the shared image processor is tested in Social.Tests.
public sealed class EmailTemplateTests
{
    [Fact]
    public void Every_marker_gets_its_value()
    {
        var template = EmailTemplate.FromText("<p>{{Name}} je kupio {{Count}} ture.</p>");

        var html = template.Render(new Dictionary<string, string> { ["Name"] = "Nikola", ["Count"] = "3" });

        html.Should().Be("<p>Nikola je kupio 3 ture.</p>");
    }

    [Fact]
    public void Value_is_inserted_as_text_and_not_as_markup()
    {
        var template = EmailTemplate.FromText("<p>{{Name}}</p>");

        var html = template.Render(new Dictionary<string, string> { ["Name"] = "<script>alert(1)</script>" });

        html.Should().Be("<p>&lt;script&gt;alert(1)&lt;/script&gt;</p>");
    }

    [Fact]
    public void Rendered_part_is_inserted_as_is_while_values_stay_encoded()
    {
        var row = EmailTemplate.FromText("<tr><td>{{Name}}</td></tr>");
        var table = EmailTemplate.FromText("<h1>{{Title}}</h1><table>{{Rows}}</table>");
        var rows = row.Render(new Dictionary<string, string> { ["Name"] = "Tura & šetnja" });

        var html = table.Render(
            new Dictionary<string, string> { ["Title"] = "<b>Račun</b>" },
            new Dictionary<string, string> { ["Rows"] = rows });

        html.Should().Be("<h1>&lt;b&gt;Račun&lt;/b&gt;</h1><table><tr><td>Tura &amp; šetnja</td></tr></table>");
    }
}
