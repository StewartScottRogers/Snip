using System.Text;

namespace Snip.Jq.Lexer;

/// <summary>
/// The state machine behind <see cref="JqLexer"/>: a translation of jq-1.8.2's flex rules, which match the longest
/// token at each byte, take the earlier rule on a tie, and keep a stack of open brackets and strings.
/// </summary>
/// <param name="source">The program's UTF-8 bytes.</param>
internal sealed class JqScanner(byte[] source)
{
    private static readonly Dictionary<string, JqTokenKind> Keywords = new(StringComparer.Ordinal)
    {
        ["as"] = JqTokenKind.As,
        ["import"] = JqTokenKind.Import,
        ["include"] = JqTokenKind.Include,
        ["module"] = JqTokenKind.Module,
        ["def"] = JqTokenKind.Def,
        ["if"] = JqTokenKind.If,
        ["then"] = JqTokenKind.Then,
        ["else"] = JqTokenKind.Else,
        ["elif"] = JqTokenKind.ElseIf,
        ["and"] = JqTokenKind.And,
        ["or"] = JqTokenKind.Or,
        ["end"] = JqTokenKind.End,
        ["reduce"] = JqTokenKind.Reduce,
        ["foreach"] = JqTokenKind.Foreach,
        ["try"] = JqTokenKind.Try,
        ["catch"] = JqTokenKind.Catch,
        ["label"] = JqTokenKind.Label,
        ["break"] = JqTokenKind.Break,
    };

    private static readonly (string Text, JqTokenKind Kind)[] Operators =
    [
        ("?//", JqTokenKind.Alternation),
        ("//=", JqTokenKind.DefinedOrAssign),
        ("!=", JqTokenKind.NotEqual),
        ("==", JqTokenKind.Equal),
        ("//", JqTokenKind.DefinedOr),
        ("|=", JqTokenKind.UpdateAssign),
        ("+=", JqTokenKind.AddAssign),
        ("-=", JqTokenKind.SubtractAssign),
        ("*=", JqTokenKind.MultiplyAssign),
        ("/=", JqTokenKind.DivideAssign),
        ("%=", JqTokenKind.ModuloAssign),
        ("<=", JqTokenKind.LessOrEqual),
        (">=", JqTokenKind.GreaterOrEqual),
        ("?", JqTokenKind.Question),
        ("=", JqTokenKind.Assign),
        (";", JqTokenKind.Semicolon),
        (",", JqTokenKind.Comma),
        (":", JqTokenKind.Colon),
        ("|", JqTokenKind.Pipe),
        ("+", JqTokenKind.Plus),
        ("-", JqTokenKind.Minus),
        ("*", JqTokenKind.Star),
        ("/", JqTokenKind.Slash),
        ("%", JqTokenKind.Percent),
        ("<", JqTokenKind.Less),
        (">", JqTokenKind.Greater),
    ];

    private static readonly Dictionary<byte, (JqScannerState State, JqTokenKind Kind)> Openers = new()
    {
        [(byte)'('] = (JqScannerState.Parenthesis, JqTokenKind.LeftParenthesis),
        [(byte)'['] = (JqScannerState.Bracket, JqTokenKind.LeftBracket),
        [(byte)'{'] = (JqScannerState.Brace, JqTokenKind.LeftBrace),
        [(byte)'"'] = (JqScannerState.String, JqTokenKind.StringStart),
    };

    private readonly Stack<JqScannerState> states = new();
    private readonly List<JqToken> tokens = [];
    private int position;

    private JqScannerState State => states.Count == 0 ? JqScannerState.Initial : states.Peek();

    /// <summary>
    /// Scans the whole program.
    /// </summary>
    /// <returns>The tokens, ending with <see cref="JqTokenKind.EndOfFile"/>, and the first lexical error.</returns>
    public JqLexResult ScanAll()
    {
        while (position < source.Length)
        {
            if (State == JqScannerState.String)
            {
                ScanInString();
            }
            else
            {
                ScanInCode();
            }
        }

        tokens.Add(EndOfFileToken());
        return new JqLexResult(source, tokens, states.Contains(JqScannerState.String));
    }

    private JqToken EndOfFileToken()
    {
        if (tokens.Count == 0)
        {
            return new JqToken(JqTokenKind.EndOfFile, 0, 0, string.Empty, null, null);
        }

        JqToken last = tokens[^1];
        return new JqToken(JqTokenKind.EndOfFile, last.Start, last.End, string.Empty, null, null);
    }

    private void ScanInCode()
    {
        byte current = source[position];
        if (IsWhitespace(current))
        {
            position++;
            return;
        }

        if (current == (byte)'#')
        {
            SkipComment();
            return;
        }

        (JqTokenKind kind, int length) = MatchInCode(current);
        Emit(kind, length, null);
    }

    private (JqTokenKind Kind, int Length) MatchInCode(byte current)
    {
        if (IsDigit(current))
        {
            return (JqTokenKind.Number, NumberLength(position));
        }

        if (IsWordStart(current))
        {
            return MatchIdentifier();
        }

        return current switch
        {
            (byte)'.' => MatchDot(),
            (byte)'$' => MatchDollar(),
            (byte)'@' => MatchFormat(),
            _ => MatchPunctuation(current),
        };
    }

    private (JqTokenKind Kind, int Length) MatchIdentifier()
    {
        int length = QualifiedNameLength(position);
        string text = Encoding.ASCII.GetString(source, position, length);
        return (Keywords.GetValueOrDefault(text, JqTokenKind.Identifier), length);
    }

    private (JqTokenKind Kind, int Length) MatchDot()
    {
        byte next = At(position + 1);
        if (IsWordStart(next))
        {
            return (JqTokenKind.Field, 1 + WordLength(position + 1));
        }

        if (IsDigit(next))
        {
            return (JqTokenKind.Number, NumberLength(position));
        }

        return next == (byte)'.' ? (JqTokenKind.Recurse, 2) : (JqTokenKind.Dot, 1);
    }

    private (JqTokenKind Kind, int Length) MatchDollar()
    {
        int nameLength = QualifiedNameLength(position + 1);
        if (nameLength == 0)
        {
            return (JqTokenKind.Dollar, 1);
        }

        bool isLocation = nameLength == 7 && source.AsSpan(position + 1, 7).SequenceEqual("__loc__"u8);
        return (isLocation ? JqTokenKind.Location : JqTokenKind.Binding, 1 + nameLength);
    }

    private (JqTokenKind Kind, int Length) MatchFormat()
    {
        int nameLength = WordPartLength(position + 1);
        return nameLength == 0 ? (JqTokenKind.InvalidCharacter, 1) : (JqTokenKind.Format, 1 + nameLength);
    }

    private (JqTokenKind Kind, int Length) MatchPunctuation(byte current)
    {
        if (Openers.TryGetValue(current, out (JqScannerState State, JqTokenKind Kind) opener))
        {
            states.Push(opener.State);
            return (opener.Kind, 1);
        }

        if (current is (byte)')' or (byte)']' or (byte)'}')
        {
            return (TryExit(current), 1);
        }

        return MatchOperator();
    }

    private JqTokenKind TryExit(byte closing)
    {
        (byte expected, JqTokenKind kind) = State switch
        {
            JqScannerState.Parenthesis => ((byte)')', JqTokenKind.RightParenthesis),
            JqScannerState.Bracket => ((byte)']', JqTokenKind.RightBracket),
            JqScannerState.Brace => ((byte)'}', JqTokenKind.RightBrace),
            JqScannerState.Interpolation => ((byte)')', JqTokenKind.InterpolationEnd),
            _ => ((byte)0, JqTokenKind.InvalidCharacter),
        };
        if (expected != closing)
        {
            return JqTokenKind.InvalidCharacter;
        }

        states.Pop();
        return kind;
    }

    private (JqTokenKind Kind, int Length) MatchOperator()
    {
        ReadOnlySpan<byte> rest = source.AsSpan(position);
        foreach ((string text, JqTokenKind kind) in Operators)
        {
            if (StartsWithAscii(rest, text))
            {
                return (kind, text.Length);
            }
        }

        return (JqTokenKind.InvalidCharacter, 1);
    }

    private void ScanInString()
    {
        byte current = source[position];
        if (current == (byte)'"')
        {
            states.Pop();
            Emit(JqTokenKind.StringEnd, 1, null);
        }
        else if (current != (byte)'\\')
        {
            int length = source.AsSpan(position).IndexOfAny((byte)'\\', (byte)'"');
            length = length < 0 ? source.Length - position : length;
            Emit(JqTokenKind.StringText, length, Encoding.UTF8.GetString(source, position, length));
        }
        else
        {
            ScanBackslashInString();
        }
    }

    private void ScanBackslashInString()
    {
        if (At(position + 1) == (byte)'(')
        {
            states.Push(JqScannerState.Interpolation);
            Emit(JqTokenKind.InterpolationStart, 2, null);
            return;
        }

        int length = EscapeRunLength(position);
        if (length == 0)
        {
            Emit(JqTokenKind.InvalidCharacter, 1, null);
            return;
        }

        (string? value, string? error) = JqStringEscapes.Decode(source.AsSpan(position, length));
        tokens.Add(new JqToken(JqTokenKind.StringText, position, position + length, TextOf(length), value, error));
        position += length;
    }

    private int EscapeRunLength(int start)
    {
        int index = start;
        while (At(index) == (byte)'\\' && index + 1 < source.Length && source[index + 1] != (byte)'(')
        {
            index += source[index + 1] == (byte)'u' ? 2 + Math.Min(4, AlphanumericLength(index + 2)) : 2;
        }

        return index - start;
    }

    private void SkipComment()
    {
        position++;
        while (position < source.Length)
        {
            int lineEnd = LineEndLength(position);
            if (lineEnd > 0)
            {
                position += lineEnd;
                return;
            }

            position += Math.Max(1, CommentEscapeLength(position));
        }
    }

    private int CommentEscapeLength(int index)
    {
        if (At(index) != (byte)'\\' || index + 1 >= source.Length)
        {
            return 0;
        }

        if (source[index + 1] == (byte)'\\')
        {
            return 2;
        }

        int lineEnd = LineEndLength(index + 1);
        return lineEnd == 0 ? 0 : 1 + lineEnd;
    }

    private int LineEndLength(int index)
    {
        if (At(index) == (byte)'\n')
        {
            return 1;
        }

        return At(index) == (byte)'\r' && At(index + 1) == (byte)'\n' ? 2 : 0;
    }

    private int NumberLength(int start)
    {
        int index = SkipDigits(start);
        if (At(index) == (byte)'.')
        {
            index = SkipDigits(index + 1);
        }

        return ExponentEnd(index) - start;
    }

    private int ExponentEnd(int index)
    {
        if ((At(index) | 0x20) != (byte)'e')
        {
            return index;
        }

        int digitsStart = At(index + 1) is (byte)'+' or (byte)'-' ? index + 2 : index + 1;
        int digitsEnd = SkipDigits(digitsStart);
        return digitsEnd > digitsStart ? digitsEnd : index;
    }

    private int SkipDigits(int index)
    {
        while (IsDigit(At(index)))
        {
            index++;
        }

        return index;
    }

    private int QualifiedNameLength(int start)
    {
        int length = WordLength(start);
        while (length > 0 && At(start + length) == (byte)':' && At(start + length + 1) == (byte)':')
        {
            int next = WordLength(start + length + 2);
            if (next == 0)
            {
                break;
            }

            length += 2 + next;
        }

        return length;
    }

    private int WordLength(int start) => IsWordStart(At(start)) ? WordPartLength(start) : 0;

    private int WordPartLength(int start)
    {
        int index = start;
        while (IsWordStart(At(index)) || IsDigit(At(index)))
        {
            index++;
        }

        return index - start;
    }

    private int AlphanumericLength(int start)
    {
        int index = start;
        while (char.IsAsciiLetterOrDigit((char)At(index)))
        {
            index++;
        }

        return index - start;
    }

    private byte At(int index) => index < source.Length ? source[index] : (byte)0;

    private void Emit(JqTokenKind kind, int length, string? value)
    {
        string text = TextOf(length);
        tokens.Add(new JqToken(kind, position, position + length, text, value ?? ValueOf(kind, text), null));
        position += length;
    }

    private string TextOf(int length) => Encoding.UTF8.GetString(source, position, length);

    private static string? ValueOf(JqTokenKind kind, string text) => kind switch
    {
        JqTokenKind.Identifier or JqTokenKind.Number => text,
        JqTokenKind.Field or JqTokenKind.Binding or JqTokenKind.Format => text[1..],
        _ => null,
    };

    private static bool StartsWithAscii(ReadOnlySpan<byte> rest, string text)
    {
        if (rest.Length < text.Length)
        {
            return false;
        }

        for (int index = 0; index < text.Length; index++)
        {
            if (rest[index] != (byte)text[index])
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsWhitespace(byte value) => value is (byte)' ' or (byte)'\t' or (byte)'\n' or (byte)'\r';

    private static bool IsDigit(byte value) => value is >= (byte)'0' and <= (byte)'9';

    private static bool IsWordStart(byte value) => char.IsAsciiLetter((char)value) || value == (byte)'_';
}
