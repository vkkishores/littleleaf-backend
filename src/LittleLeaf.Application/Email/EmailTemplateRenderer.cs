using System.Net;
using System.Text.RegularExpressions;

namespace LittleLeaf.Application.Email;

/// <summary>
/// Renders database templates.
/// - {{Name}} is replaced with the value (HTML-encoded for HTML bodies; missing values become empty).
/// - {{#Name}}...{{/Name}} renders its content only when Name has a non-blank value.
/// Replacement is single-pass, so values are never re-interpreted as template syntax.
/// </summary>
public static class EmailTemplateRenderer
{
    private static readonly Regex SectionPattern =
        new(@"\{\{#(\w+)\}\}([\s\S]*?)\{\{/\1\}\}", RegexOptions.Compiled);

    private static readonly Regex PlaceholderPattern =
        new(@"\{\{(\w+)\}\}", RegexOptions.Compiled);

    private static readonly Regex BlockBreakPattern =
        new(@"<br\s*/?>|</p>|</tr>|</h\d>", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex TagPattern =
        new(@"<[^>]+>", RegexOptions.Compiled);

    private static readonly Regex ExtraBlankLinesPattern =
        new(@"\n{3,}", RegexOptions.Compiled);

    public static string Render(string template, IReadOnlyDictionary<string, string?> values, bool htmlEncode)
    {
        var withSections = SectionPattern.Replace(template, match =>
            HasValue(values, match.Groups[1].Value) ? match.Groups[2].Value : string.Empty);

        return PlaceholderPattern.Replace(withSections, match =>
        {
            var value = GetValue(values, match.Groups[1].Value);
            return htmlEncode ? WebUtility.HtmlEncode(value) : value;
        });
    }

    /// <summary>Subjects are plain text; line breaks are removed to prevent header injection.</summary>
    public static string RenderSubject(string template, IReadOnlyDictionary<string, string?> values) =>
        Render(template, values, htmlEncode: false).ReplaceLineEndings(" ").Trim();

    /// <summary>Plain-text fallback for templates without a plain_text_body.</summary>
    public static string HtmlToText(string html)
    {
        var text = BlockBreakPattern.Replace(html, "\n");
        text = TagPattern.Replace(text, string.Empty);
        text = WebUtility.HtmlDecode(text);
        return ExtraBlankLinesPattern.Replace(text, "\n\n").Trim();
    }

    private static bool HasValue(IReadOnlyDictionary<string, string?> values, string key) =>
        !string.IsNullOrWhiteSpace(GetValue(values, key));

    private static string GetValue(IReadOnlyDictionary<string, string?> values, string key) =>
        values.TryGetValue(key, out var value) ? value ?? string.Empty : string.Empty;
}
