using System.Text;

namespace Snip.Bat.Syntax.Definitions;

/// <summary>Reads a literal (<c>|</c>) or folded (<c>&gt;</c>) block scalar and applies its chomping indicator.</summary>
internal static class YamlBlockScalarReader
{
    /// <summary>Reads the block scalar whose header is on the line before <paramref name="index"/>.</summary>
    /// <param name="header">The header: <c>|</c> or <c>&gt;</c>, an optional <c>-</c> or <c>+</c>, an optional comment.</param>
    /// <param name="lines">The document's lines.</param>
    /// <param name="index">The first line after the header; moved past the scalar's body.</param>
    /// <param name="parentIndent">The indentation of the key or dash the scalar belongs to.</param>
    /// <param name="line">The header's one-based line number, for errors.</param>
    /// <returns>The scalar's text.</returns>
    public static string Read(string header, IReadOnlyList<string> lines, ref int index, int parentIndent, int line)
    {
        char chomping = ReadChomping(header, line);
        List<string> body = ReadBody(lines, ref index, parentIndent);
        int trailing = CountTrailingEmpty(body);
        List<string> content = body.GetRange(0, body.Count - trailing);
        string text = header[0] == '|' ? string.Join('\n', content) : Fold(content);
        string finalBreak = content.Count > 0 ? "\n" : "";
        return chomping switch
        {
            '-' => text,
            '+' => text + finalBreak + new string('\n', trailing),
            _ => text + finalBreak,
        };
    }

    private static char ReadChomping(string header, int line)
    {
        string indicators = header[1..];
        int comment = indicators.IndexOf('#', StringComparison.Ordinal);
        string trimmed = (comment < 0 ? indicators : indicators[..comment]).Trim();
        return trimmed switch
        {
            "" => ' ',
            "-" or "+" => trimmed[0],
            _ => throw new SyntaxDefinitionException(line, $"unsupported block scalar header '{header}'"),
        };
    }

    private static List<string> ReadBody(IReadOnlyList<string> lines, ref int index, int parentIndent)
    {
        List<string> body = [];
        int contentIndent = -1;
        for (; index < lines.Count; index++)
        {
            string raw = lines[index];
            if (raw.Trim().Length == 0)
            {
                body.Add("");
                continue;
            }

            int indent = raw.Length - raw.TrimStart(' ').Length;
            contentIndent = contentIndent < 0 ? indent : contentIndent;
            if (indent < contentIndent || indent <= parentIndent)
            {
                break;
            }

            body.Add(raw[contentIndent..]);
        }

        return body;
    }

    private static int CountTrailingEmpty(List<string> body)
    {
        int count = 0;
        while (count < body.Count && body[body.Count - 1 - count].Length == 0)
        {
            count++;
        }

        return count;
    }

    private static string Fold(List<string> content)
    {
        if (content.Count == 0)
        {
            return "";
        }

        StringBuilder builder = new(content[0]);
        string previous = content[0];
        int empties = 0;
        foreach (string current in content.Skip(1))
        {
            if (current.Length == 0)
            {
                empties++;
                continue;
            }

            builder.Append(FoldSeparator(previous, current, empties)).Append(current);
            previous = current;
            empties = 0;
        }

        return builder.ToString();
    }

    private static string FoldSeparator(string previous, string current, int empties)
    {
        bool keepsBreak = IsMoreIndented(previous) || IsMoreIndented(current);
        if (empties == 0)
        {
            return keepsBreak ? "\n" : " ";
        }

        return new string('\n', keepsBreak ? empties + 1 : empties);
    }

    private static bool IsMoreIndented(string line) => line[0] is ' ' or '\t';
}
