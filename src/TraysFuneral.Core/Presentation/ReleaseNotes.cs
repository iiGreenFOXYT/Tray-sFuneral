using System.Text;
using System.Text.RegularExpressions;

namespace TraysFuneral.Core.Presentation;

/// <summary>
/// Turns a release's Markdown notes (the text of its GitHub release and its CHANGELOG.md section) into plain text for
/// the settings page: headings and list items stay on their own lines, emphasis and link syntax go, link text stays.
/// </summary>
public static partial class ReleaseNotes
{
    /// <summary>The most characters shown; longer notes end with an ellipsis, and the full text is on GitHub.</summary>
    public const int MaxLength = 4000;

    /// <summary>Returns <paramref name="markdown"/> as plain text, or an empty string for empty notes.</summary>
    public static string ToPlainText(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
            return "";

        var lines = new List<string>();
        var inCode = false;
        foreach (var raw in markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            var line = raw.TrimEnd();

            // Code blocks are for GitHub readers; the settings page leaves them out.
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inCode = !inCode;
                continue;
            }

            if (inCode)
                continue;

            var heading = Heading().Match(line);
            if (heading.Success)
            {
                if (lines.Count > 0 && lines[^1].Length > 0)
                    lines.Add("");
                lines.Add(Inline(heading.Groups["text"].Value));
                continue;
            }

            var item = ListItem().Match(line);
            if (item.Success)
            {
                lines.Add(item.Groups["indent"].Value + "\u2022 " + Inline(item.Groups["text"].Value));
                continue;
            }

            // A wrapped line of a list item or paragraph joins the line before it.
            var text = Inline(line.Trim());
            if (text.Length > 0 && lines.Count > 0 && lines[^1].Length > 0 && raw.StartsWith(' '))
                lines[^1] += " " + text;
            else if (text.Length > 0 || (lines.Count > 0 && lines[^1].Length > 0))
                lines.Add(text);
        }

        var result = string.Join("\n", lines).Trim();
        return result.Length <= MaxLength ? result : result[..MaxLength].TrimEnd() + "\u2026";
    }

    private static string Inline(string text)
    {
        text = Image().Replace(text, "${alt}");
        text = Link().Replace(text, "${text}");
        text = Emphasis().Replace(text, "${text}");
        text = text.Replace("`", "", StringComparison.Ordinal);
        var builder = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            // A backslash escapes the next Markdown character; drop it.
            if (c != '\\')
                builder.Append(c);
        }

        return builder.ToString().Trim();
    }

    [GeneratedRegex(@"^\s{0,3}#{1,6}\s+(?<text>.*?)\s*#*\s*$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^(?<indent>\s*)(?:[-*+]|\d+[.)])\s+(?<text>.*)$")]
    private static partial Regex ListItem();

    [GeneratedRegex(@"!\[(?<alt>[^\]]*)\]\([^)]*\)")]
    private static partial Regex Image();

    [GeneratedRegex(@"\[(?<text>[^\]]+)\]\([^)]*\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"(\*\*|__|\*|_)(?<text>\S(?:.*?\S)?)\1")]
    private static partial Regex Emphasis();
}
