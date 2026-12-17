using System.Text;

namespace Snip.Ripgrep.Printer.Standard;

/// <summary>Writes the content of one printed line: <c>--trim</c>, <c>-M</c> and <c>--max-columns-preview</c>, then the line terminator.</summary>
/// <param name="output">The output written to.</param>
/// <param name="options">The printer options.</param>
internal sealed class LineContentWriter(CountingOutput output, StandardPrinterOptions options)
{
    private const byte LineTerminator = (byte)'\n';

    /// <summary>Writes a whole line.</summary>
    /// <param name="line">The line's bytes, with its terminator when it has one.</param>
    /// <param name="isContext">Whether the line is a context line.</param>
    public void WriteLine(ReadOnlySpan<byte> line, bool isContext) =>
        Write(line, isContext ? "context" : "matching", " [... omitted end of long line]");

    /// <summary>Writes the matched part of a line, for <c>-o</c>.</summary>
    /// <param name="match">The matched bytes.</param>
    public void WriteMatch(ReadOnlySpan<byte> match) => Write(match, "matching", " [... 0 more matches]");

    private void Write(ReadOnlySpan<byte> content, string kind, string previewSuffix)
    {
        if (options.Trim)
        {
            content = TrimLeadingAsciiWhitespace(content);
        }

        if (content.Length > options.MaxColumns)
        {
            WriteExceeded(content, kind, previewSuffix);
            return;
        }

        output.Write(content);
        if (content.IsEmpty || content[^1] != LineTerminator)
        {
            output.Write(LineTerminator);
        }
    }

    private void WriteExceeded(ReadOnlySpan<byte> content, string kind, string previewSuffix)
    {
        if (options.MaxColumnsPreview)
        {
            output.Write(Preview(content, options.MaxColumns!.Value));
            output.Write(previewSuffix);
        }
        else
        {
            output.Write($"[Omitted long {kind} line]");
        }

        output.Write(LineTerminator);
    }

    private static ReadOnlySpan<byte> Preview(ReadOnlySpan<byte> content, long characters)
    {
        int length = 0;
        for (long taken = 0; taken < characters && length < content.Length && content[length] != LineTerminator; taken++)
        {
            Rune.DecodeFromUtf8(content[length..], out _, out int consumed);
            length += consumed;
        }

        return content[..length];
    }

    private static ReadOnlySpan<byte> TrimLeadingAsciiWhitespace(ReadOnlySpan<byte> content)
    {
        int start = 0;
        while (start < content.Length && IsAsciiWhitespace(content[start]))
        {
            start++;
        }

        return content[start..];
    }

    private static bool IsAsciiWhitespace(byte value) => value is (byte)' ' or (byte)'\t' or (byte)'\n' or 0x0B or 0x0C or (byte)'\r';
}
