namespace Snip.Miller.Dsl.Parser;

/// <summary>The lexer's tokens with lookahead, read from the lexer only as far as the parser looks.</summary>
/// <param name="lexer">The lexer to read from.</param>
internal sealed class DslTokenStream(DslLexer lexer)
{
    private readonly List<DslToken> lookahead = [];

    /// <summary>The token at the current position.</summary>
    public DslToken Current => Peek(0);

    /// <summary>The token <paramref name="offset"/> places after the current one.</summary>
    /// <param name="offset">How far ahead to look; 0 is the current token.</param>
    /// <returns>The token.</returns>
    public DslToken Peek(int offset)
    {
        while (lookahead.Count <= offset)
        {
            lookahead.Add(lexer.Next());
        }

        return lookahead[offset];
    }

    /// <summary>Whether the current token has type <paramref name="type"/>.</summary>
    public bool At(string type)
    {
        return Current.Type == type;
    }

    /// <summary>Consumes and returns the current token.</summary>
    public DslToken Advance()
    {
        DslToken token = Current;
        lookahead.RemoveAt(0);
        return token;
    }

    /// <summary>Consumes the current token, which must have type <paramref name="type"/>.</summary>
    /// <exception cref="DslParseException">The current token has another type.</exception>
    public DslToken Expect(string type)
    {
        return At(type) ? Advance() : throw DslParseException.ForUnexpected(Current);
    }

    /// <summary>Consumes the current token when it has type <paramref name="type"/>.</summary>
    /// <returns>Whether it did.</returns>
    public bool Accept(string type)
    {
        bool accepted = At(type);
        if (accepted)
        {
            Advance();
        }

        return accepted;
    }
}
