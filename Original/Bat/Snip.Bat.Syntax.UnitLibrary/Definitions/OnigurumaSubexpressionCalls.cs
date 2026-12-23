using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Bat.Syntax.Definitions;

/// <summary>Writes out the subexpression calls of an Oniguruma pattern (<c>\g&lt;1&gt;</c>, <c>\g&lt;-1&gt;</c>, <c>\g&lt;name&gt;</c>),
/// which .NET lacks: each call becomes a copy of the group it names, capturing into the same group number. A group that
/// calls itself is copied as deep as bat 0.27.0's Oniguruma was measured to follow it, less when the pattern would grow too long,
/// and past that a call matches nothing.</summary>
internal sealed class OnigurumaSubexpressionCalls
{
    /// <summary>How deep calls are copied inside calls: bat matches 20 nested parentheses with a group that calls itself, and not 21.</summary>
    public const int DeepestCall = 19;

    /// <summary>The length of the written pattern past which no more calls are copied.</summary>
    public const int LongestPattern = 64 * 1024;

    private const string NeverMatches = "(?!)";

    // One piece of a pattern that a parenthesis inside it, or a call, must not be read out of.
    private static readonly Regex PieceSyntax = new(
        @"\G(?:\\g(?:<(?<call>[^>]+)>|'(?<call>[^']+)')|\\k<(?<reference>[^>]+)>|(?<text>\\.|\(\?\#[^)]*\)|\(\?[imx]*(?:-[imx]*)?\))|\((?:\?<(?<name>[A-Za-z_]\w*)>|(?<plain>\?(?:[imx]*(?:-[imx]*)?:|<?[=!]|>))|(?<numbered>))|(?<close>\))|(?<text>.))",
        RegexOptions.Singleline | RegexOptions.CultureInvariant);

    private readonly string pattern;
    private readonly List<Group> captures = [];
    private readonly Dictionary<string, int> numbersByName = new(StringComparer.Ordinal);
    private readonly StringBuilder output = new();
    private bool hasCalls;
    private int deepestCall = DeepestCall;

    private OnigurumaSubexpressionCalls(string pattern) => this.pattern = pattern;

    private interface IPiece;

    /// <summary>Writes out the calls of <paramref name="pattern"/>.</summary>
    /// <param name="pattern">The Oniguruma pattern.</param>
    /// <returns>The pattern without calls, its groups numbered explicitly; <paramref name="pattern"/> itself when it has none.</returns>
    public static string WriteOut(string pattern)
    {
        if (!pattern.Contains(@"\g", StringComparison.Ordinal))
        {
            return pattern;
        }

        OnigurumaSubexpressionCalls calls = new(pattern);
        Group whole = calls.ReadGroups();
        if (!calls.hasCalls)
        {
            return pattern;
        }

        calls.WriteWithinLimits(whole);
        return calls.output.ToString();
    }

    // A group that calls itself more than once grows with every level, so levels are given up until the pattern fits.
    private void WriteWithinLimits(Group whole)
    {
        Write(whole.Pieces, 0);
        while (output.Length > LongestPattern && deepestCall > 1)
        {
            deepestCall--;
            output.Clear();
            Write(whole.Pieces, 0);
        }
    }

    private Group ReadGroups()
    {
        Group whole = new(string.Empty);
        captures.Add(whole);
        Stack<Group> open = new([whole]);
        int position = 0;
        while (position < pattern.Length)
        {
            if (pattern[position] == '[')
            {
                int end = OnigurumaClassSkipper.EndOf(pattern, position);
                open.Peek().Pieces.Add(new Text(pattern[position..end]));
                position = end;
                continue;
            }

            Match piece = PieceSyntax.Match(pattern, position);
            position += piece.Length;
            AddPiece(piece, open);
        }

        return whole;
    }

    private void AddPiece(Match piece, Stack<Group> open)
    {
        if (piece.Groups["text"].Success)
        {
            open.Peek().Pieces.Add(new Text(piece.Value));
        }
        else if (piece.Groups["close"].Success)
        {
            CloseGroup(open);
        }
        else if (!TryAddReference(piece, open.Peek()))
        {
            OpenGroup(piece, open);
        }
    }

    private static void CloseGroup(Stack<Group> open)
    {
        if (open.Count > 1)
        {
            open.Pop();
        }
        else
        {
            open.Peek().Pieces.Add(new Text(")"));
        }
    }

    private bool TryAddReference(Match piece, Group group)
    {
        if (piece.Groups["call"].Success)
        {
            hasCalls = true;
            group.Pieces.Add(new Call(piece.Groups["call"].Value, captures.Count));
            return true;
        }

        if (piece.Groups["reference"].Success)
        {
            group.Pieces.Add(new BackReference(piece.Groups["reference"].Value, captures.Count));
            return true;
        }

        return false;
    }

    private void OpenGroup(Match piece, Stack<Group> open)
    {
        Group group = new(piece.Groups["plain"].Success ? piece.Value : string.Create(CultureInfo.InvariantCulture, $"(?<{captures.Count}>"));
        if (piece.Groups["name"].Success)
        {
            numbersByName[piece.Groups["name"].Value] = captures.Count;
        }

        if (!piece.Groups["plain"].Success)
        {
            captures.Add(group);
        }

        open.Peek().Pieces.Add(group);
        open.Push(group);
    }

    private void Write(List<IPiece> pieces, int depth)
    {
        foreach (IPiece piece in pieces)
        {
            switch (piece)
            {
                case Text text:
                    output.Append(text.Value);
                    break;
                case Group group:
                    WriteGroup(group, depth);
                    break;
                case BackReference reference:
                    output.Append(CultureInfo.InvariantCulture, $@"\k<{NumberOf(reference.Target, reference.GroupsBefore)}>");
                    break;
                default:
                    WriteCall((Call)piece, depth);
                    break;
            }
        }
    }

    private void WriteGroup(Group group, int depth)
    {
        output.Append(group.Opening);
        Write(group.Pieces, depth);
        output.Append(')');
    }

    private void WriteCall(Call call, int depth)
    {
        int number = NumberOf(call.Target, call.GroupsBefore);
        if (number < 0 || number >= captures.Count || depth == deepestCall || output.Length > LongestPattern)
        {
            output.Append(NeverMatches);
            return;
        }

        WriteGroup(number == 0 ? new Group("(?:", captures[0].Pieces) : captures[number], depth + 1);
    }

    // A signed number counts groups from the call's place: -1 is the one opened last before it.
    private int NumberOf(string target, int groupsBefore)
    {
        if (!int.TryParse(target, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number))
        {
            return numbersByName.GetValueOrDefault(target, -1);
        }

        return target[0] switch
        {
            '-' => groupsBefore + number,
            '+' => groupsBefore + number - 1,
            _ => number,
        };
    }

    private sealed record Text(string Value) : IPiece;

    private sealed record Call(string Target, int GroupsBefore) : IPiece;

    private sealed record BackReference(string Target, int GroupsBefore) : IPiece;

    private sealed record Group(string Opening, List<IPiece> Pieces) : IPiece
    {
        public Group(string opening)
            : this(opening, [])
        {
        }
    }
}
