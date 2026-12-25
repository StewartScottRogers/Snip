using Snip.Miller.Records;

namespace Snip.Miller.Dsl.Parser;

/// <summary>
/// Splits a Miller DSL program into tokens on demand, taking the longest match at each position
/// as Miller's generated lexer does. Input it cannot read becomes one token of type
/// <see cref="DslToken.LexerErrorType"/> holding the character where the failed token starts. As in mlr, a byte of the program that is not UTF-8
/// is U+FFFD in a token and counts as one column; the escape <c>\xff</c> gives a program such a byte.
/// </summary>
/// <param name="program">The DSL program.</param>
internal sealed class DslLexer(string program)
{
    private readonly DslSourcePosition sourcePosition = new(program);
    private int position;

    /// <summary>Reads the next token, or an <see cref="DslToken.EndOfInputType"/> token at the end.</summary>
    /// <returns>The token, with the line and column it starts at.</returns>
    public DslToken Next()
    {
        SkipWhitespaceAndComments();
        (int line, int column) = sourcePosition.At(position);
        if (position >= program.Length)
        {
            return new DslToken(DslToken.EndOfInputType, string.Empty, line, column);
        }

        char first = program[position];
        (string type, int length) = MatchToken(first);
        if (length == 0)
        {
            position = program.Length;
            return new DslToken(DslToken.LexerErrorType, first.ToString(), line, column);
        }

        DslToken token = new(type, MillerTextEncoding.WithoutLoneBytes(program.Substring(position, length)), line, column);
        position += length;
        return token;
    }

    private (string Type, int Length) MatchToken(char first)
    {
        return first switch
        {
            '$' => MatchSigil(DslSigil.Field),
            '@' => MatchSigil(DslSigil.Oosvar),
            '"' => Typed("string_literal", DslLiteralScanner.MeasureString(program, position)),
            _ when DslCharacterClasses.IsLeadingNameCharacter(first) => MatchName(),
            _ => MatchNumberOrOperator(),
        };
    }

    private static (string Type, int Length) Typed(string type, int length)
    {
        return (type, length);
    }

    private void SkipWhitespaceAndComments()
    {
        while (position < program.Length)
        {
            char character = program[position];
            if (character == '#')
            {
                int newline = program.IndexOf('\n', position);
                position = newline < 0 ? program.Length : newline + 1;
            }
            else if (DslCharacterClasses.IsWhitespace(character))
            {
                position++;
            }
            else
            {
                return;
            }
        }
    }

    private (string Type, int Length) MatchSigil(DslSigil sigil)
    {
        char next = position + 1 < program.Length ? program[position + 1] : '\0';
        return next switch
        {
            '{' => Typed(sigil.BracedType, DslLiteralScanner.MeasureBracedName(program, position)),
            '*' => Typed(sigil.FullType, 2),
            '[' => Typed(sigil.IndirectType, 2),
            _ when sigil.StartsName(next) => Typed(sigil.NameType, 1 + CountNameCharacters(position + 1)),
            _ => Typed(sigil.NameType, 0),
        };
    }

    private (string Type, int Length) MatchName()
    {
        int length = CountNameCharacters(position);
        string name = program.Substring(position, length);
        if (name == "b" && position + 1 < program.Length && program[position + 1] == '"')
        {
            int bytesLength = DslLiteralScanner.MeasureString(program, position + 1);
            if (bytesLength > 0)
            {
                return ("bytes_literal", bytesLength + 1);
            }
        }

        return (DslKeywords.TokenTypeOf(name), length);
    }

    private (string Type, int Length) MatchNumberOrOperator()
    {
        if (program.AsSpan(position).StartsWith("%%%panic%%%", StringComparison.Ordinal))
        {
            return ("panic", 11);
        }

        int numberLength = DslLiteralScanner.MeasureNumber(program, position, out bool isFloat);
        return numberLength > 0
            ? (isFloat ? "float_literal" : "int_literal", numberLength)
            : DslOperators.MatchLongest(program, position);
    }

    private int CountNameCharacters(int start)
    {
        int end = start;
        while (end < program.Length && DslCharacterClasses.IsNameCharacter(program[end]))
        {
            end++;
        }

        return end - start;
    }
}
