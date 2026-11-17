using System.Net;
using System.Text.RegularExpressions;

namespace Static.Application.Backoffice.Moderation;

/// <summary>Turns stored content into plain text an administrator can read safely.</summary>
internal static partial class ModerationText
{
    /// <summary>Longest preview block sent to the browser; anything longer is cut with a marker.</summary>
    private const int MaxLength = 20_000;

    /// <summary>
    /// Rich-text HTML to plain text. The preview deliberately does not render the
    /// author's markup: the content under review is exactly the content that might be
    /// hostile.
    /// </summary>
    public static string FromHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return string.Empty;

        // Script and style bodies are not content; drop them whole rather than show their text.
        var text = NonContent().Replace(html, string.Empty);
        // Table cells would otherwise run together into one word. An editor may wrap each
        // cell's text in a paragraph, which must not break the row across lines.
        text = CellParagraphEnd().Replace(text, string.Empty);
        text = CellEnd().Replace(text, "  |  ");
        text = BlockEnd().Replace(text, "\n");
        text = TrailingCellSeparator().Replace(text, string.Empty);
        text = Tag().Replace(text, string.Empty);
        text = WebUtility.HtmlDecode(text);
        text = BlankLines().Replace(text, "\n\n");

        return Clip(text.Trim());
    }

    public static string Clip(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        return text.Length <= MaxLength ? text : text[..MaxLength] + "\n… (truncated)";
    }

    [GeneratedRegex(@"<(script|style)\b[^>]*>.*?</\1\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex NonContent();

    [GeneratedRegex(@"<br\s*/?>|</(p|div|li|tr|h[1-6]|blockquote|pre)>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockEnd();

    [GeneratedRegex(@"</p>\s*(?=</(td|th)>)", RegexOptions.IgnoreCase)]
    private static partial Regex CellParagraphEnd();

    [GeneratedRegex(@"</(td|th)>\s*(?=<(td|th)\b)", RegexOptions.IgnoreCase)]
    private static partial Regex CellEnd();

    [GeneratedRegex(@"[ \t]*\|[ \t]*(?=\n|$)")]
    private static partial Regex TrailingCellSeparator();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"\n\s*\n\s*")]
    private static partial Regex BlankLines();
}
