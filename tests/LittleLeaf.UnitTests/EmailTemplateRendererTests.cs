using FluentAssertions;
using LittleLeaf.Application.Email;

namespace LittleLeaf.UnitTests;

public class EmailTemplateRendererTests
{
    [Fact]
    public void Render_ReplacesPlaceholders_AndHtmlEncodesWhenRequested()
    {
        var values = new Dictionary<string, string?> { ["Name"] = "Ravi <Script> & Co" };

        var html = EmailTemplateRenderer.Render("<p>Hi {{Name}}</p>", values, htmlEncode: true);
        var text = EmailTemplateRenderer.Render("Hi {{Name}}", values, htmlEncode: false);

        html.Should().Be("<p>Hi Ravi &lt;Script&gt; &amp; Co</p>");
        text.Should().Be("Hi Ravi <Script> & Co");
    }

    [Fact]
    public void Render_MissingOrNullValue_BecomesEmpty()
    {
        var values = new Dictionary<string, string?> { ["Name"] = null };

        var result = EmailTemplateRenderer.Render("[{{Name}}][{{Unknown}}]", values, htmlEncode: false);

        result.Should().Be("[][]");
    }

    [Fact]
    public void Render_Section_IsKeptOnlyWhenValueIsPresent()
    {
        const string template = "Start{{#Remarks}} Note: {{Remarks}}{{/Remarks}} End";

        var withRemarks = EmailTemplateRenderer.Render(template,
            new Dictionary<string, string?> { ["Remarks"] = "Pickup at 5pm" }, htmlEncode: false);
        var withoutRemarks = EmailTemplateRenderer.Render(template,
            new Dictionary<string, string?> { ["Remarks"] = "   " }, htmlEncode: false);

        withRemarks.Should().Be("Start Note: Pickup at 5pm End");
        withoutRemarks.Should().Be("Start End");
    }

    [Fact]
    public void Render_ValueContainingTemplateSyntax_IsNotExpanded()
    {
        var values = new Dictionary<string, string?>
        {
            ["Name"] = "{{Secret}}",
            ["Secret"] = "leaked"
        };

        var result = EmailTemplateRenderer.Render("Hi {{Name}}", values, htmlEncode: false);

        result.Should().Be("Hi {{Secret}}");
    }

    [Fact]
    public void RenderSubject_RemovesLineBreaks()
    {
        var values = new Dictionary<string, string?> { ["Title"] = "Atlas\r\nBcc: evil@example.com" };

        var subject = EmailTemplateRenderer.RenderSubject("New request: {{Title}}", values);

        subject.Should().NotContain("\r").And.NotContain("\n");
        subject.Should().StartWith("New request: Atlas");
    }

    [Fact]
    public void HtmlToText_KeepsLineBreaksAndDecodesEntities()
    {
        const string html = "<p>Hello &amp; welcome</p><p>Line two<br/>Line three</p>";

        var text = EmailTemplateRenderer.HtmlToText(html);

        text.Should().Be("Hello & welcome\nLine two\nLine three");
    }
}
