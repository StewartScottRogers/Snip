using System.Text;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Json.Writing;

/// <summary>
/// Dumps a value as JSON text as jq-1.8.2 does (<c>jv_dump_term</c> in <c>src/jv_print.c</c>): compact
/// or pretty with spaces or tabs, <c>-a</c>, <c>-S</c> and <c>-C</c>. A value nested deeper than
/// <see cref="MaximumDepth"/> levels is written as <c>&lt;skipped: too deep&gt;</c>. jq recurses; this
/// keeps its own stack of pieces still to write, so a deep value cannot overflow the thread's stack.
/// </summary>
public static class JqValueDumper
{
    /// <summary>The deepest level jq writes; the top-level value is level 0.</summary>
    public const int MaximumDepth = 10000;

    private const string TooDeep = "<skipped: too deep>";

    /// <summary>Dumps <paramref name="value"/> as JSON text, with no line feed after it.</summary>
    /// <param name="value">The value.</param>
    /// <param name="options">How to dump it.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <param name="enough">A length after which the rest is left out, for a caller that shows only the beginning.</param>
    /// <returns>The JSON text.</returns>
    public static string Dump(JqValue value, JqDumpOptions options, CancellationToken cancellation = default, int enough = int.MaxValue)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(options);
        StringBuilder output = new();
        Stack<Piece> pending = new();
        pending.Push(new Piece(value, 0, null));
        while (output.Length < enough && pending.TryPop(out Piece? piece))
        {
            cancellation.ThrowIfCancellationRequested();
            if (piece.Text is not null)
            {
                output.Append(piece.Text);
            }
            else
            {
                DumpTerm(piece.Value!, options, piece.Depth, output, pending);
            }
        }

        return output.ToString();
    }

    private static void DumpTerm(JqValue value, JqDumpOptions options, int depth, StringBuilder output, Stack<Piece> pending)
    {
        string? colour = options.Colours?.For(value);
        if (depth > MaximumDepth)
        {
            output.Append(Coloured(colour, TooDeep));
            return;
        }

        if (value is JqArray array)
        {
            DumpArray(array, options, depth, colour, output, pending);
        }
        else if (value is JqObject jqObject)
        {
            DumpObject(jqObject, options, depth, colour, output, pending);
        }
        else
        {
            output.Append(Coloured(colour, ScalarText(value, options)));
        }
    }

    private static string ScalarText(JqValue value, JqDumpOptions options)
    {
        switch (value)
        {
            case JqBoolean boolean:
                return boolean.Value ? "true" : "false";
            case JqNumber number:
                return NumberText(number, options);
            case JqString text:
                StringBuilder quoted = new();
                JqStringText.AppendQuoted(text.Value, options.Ascii, quoted);
                return quoted.ToString();
            default:
                return "null";
        }
    }

    private static string NumberText(JqNumber number, JqDumpOptions options)
    {
        // jq dumps a NaN as null, in null's colour inside the number's.
        return number.Literal is null && double.IsNaN(number.Value)
            ? Coloured(options.Colours?.Null, "null")
            : JqNumberText.Format(number);
    }

    private static void DumpArray(JqArray array, JqDumpOptions options, int depth, string? colour, StringBuilder output, Stack<Piece> pending)
    {
        if (array.Elements.Count == 0)
        {
            output.Append(Coloured(colour, "[]"));
            return;
        }

        output.Append(Coloured(colour, "["));
        pending.Push(new Piece(null, depth, LineAndIndent(options, depth) + Coloured(colour, "]")));
        for (int index = array.Elements.Count - 1; index >= 0; index--)
        {
            pending.Push(new Piece(array.Elements[index], depth + 1, null));
            pending.Push(new Piece(null, depth, Separator(index, colour) + LineAndIndent(options, depth + 1)));
        }
    }

    private static void DumpObject(JqObject jqObject, JqDumpOptions options, int depth, string? colour, StringBuilder output, Stack<Piece> pending)
    {
        if (jqObject.Count == 0)
        {
            output.Append(Coloured(colour, "{}"));
            return;
        }

        IReadOnlyList<string> keys = options.SortKeys ? SortedKeys(jqObject.Keys) : jqObject.Keys;
        output.Append(Coloured(colour, "{"));
        pending.Push(new Piece(null, depth, LineAndIndent(options, depth) + Coloured(colour, "}")));
        for (int index = keys.Count - 1; index >= 0; index--)
        {
            jqObject.TryGetValue(keys[index], out JqValue? member);
            pending.Push(new Piece(member, depth + 1, null));
            pending.Push(new Piece(null, depth, MemberPrefix(keys[index], index, options, depth, colour)));
        }
    }

    private static string MemberPrefix(string key, int index, JqDumpOptions options, int depth, string? colour)
    {
        StringBuilder quoted = new();
        JqStringText.AppendQuoted(key, options.Ascii, quoted);
        return Separator(index, colour)
            + LineAndIndent(options, depth + 1)
            + Coloured(options.Colours?.ObjectKey, quoted.ToString())
            + Coloured(colour, ":")
            + (options.Pretty ? " " : string.Empty);
    }

    private static string[] SortedKeys(IReadOnlyList<string> keys)
    {
        string[] sorted = [.. keys];
        Array.Sort(sorted, CompareCodePoints);
        return sorted;
    }

    private static int CompareCodePoints(string left, string right)
    {
        return Encoding.UTF8.GetBytes(left).AsSpan().SequenceCompareTo(Encoding.UTF8.GetBytes(right));
    }

    private static string Separator(int index, string? colour)
    {
        return index > 0 ? Coloured(colour, ",") : string.Empty;
    }

    private static string LineAndIndent(JqDumpOptions options, int depth)
    {
        if (!options.Pretty)
        {
            return string.Empty;
        }

        return "\n" + new string(options.UseTab ? '\t' : ' ', options.UseTab ? depth : depth * options.IndentWidth);
    }

    private static string Coloured(string? colour, string text)
    {
        return colour is null ? text : colour + text + JqColours.Reset;
    }

    private sealed record Piece(JqValue? Value, int Depth, string? Text);
}
