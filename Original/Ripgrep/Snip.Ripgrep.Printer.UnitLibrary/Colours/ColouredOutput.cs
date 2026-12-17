using System.Text;
using Snip.Ripgrep.Printer.Standard;

namespace Snip.Ripgrep.Printer.Colours;

/// <summary>Writes text in a <see cref="ColourSpec"/> with the escape sequences rg 16.0.0 writes around it.</summary>
public static class ColouredOutput
{
    /// <summary>Writes a path, line number or column number: the spec's set sequence, the text, then a reset, even for an empty spec.</summary>
    /// <param name="output">The stream to write to.</param>
    /// <param name="spec">The spec to write the text in.</param>
    /// <param name="text">The text.</param>
    public static void WriteSpec(Stream output, ColourSpec spec, ReadOnlySpan<byte> text)
    {
        WriteAscii(output, spec.SetSequence());
        output.Write(text);
        WriteAscii(output, ColourSpec.ResetSequence);
    }

    /// <summary>
    /// Writes a matching line's content, without its terminator, with each match in the match spec and the rest in the highlight spec.
    /// When the match spec is empty the line is written plain; when the highlight spec is empty the text between matches is plain.
    /// </summary>
    /// <param name="output">The stream to write to.</param>
    /// <param name="content">The line's bytes without its terminator.</param>
    /// <param name="matches">The matches in the line, in order and not overlapping.</param>
    /// <param name="specs">The specs to write in.</param>
    public static void WriteMatchedLine(Stream output, ReadOnlySpan<byte> content, IReadOnlyList<MatchSpan> matches, ColourSpecs specs)
    {
        if (specs.Match.IsNone)
        {
            output.Write(content);
            return;
        }

        string afterMatch = specs.Highlight.IsNone ? ColourSpec.ResetSequence : specs.Highlight.SetSequence();
        WriteAsciiWhen(output, !specs.Highlight.IsNone, afterMatch);
        int written = 0;
        foreach (MatchSpan match in matches)
        {
            output.Write(content[written..match.Start]);
            WriteAscii(output, specs.Match.SetSequence());
            output.Write(content[match.Start..match.End]);
            WriteAscii(output, afterMatch);
            written = match.End;
        }

        output.Write(content[written..]);
        WriteAsciiWhen(output, !specs.Highlight.IsNone, ColourSpec.ResetSequence);
    }

    private static void WriteAsciiWhen(Stream output, bool condition, string text)
    {
        if (condition)
        {
            WriteAscii(output, text);
        }
    }

    private static void WriteAscii(Stream output, string text) => output.Write(Encoding.ASCII.GetBytes(text));
}
