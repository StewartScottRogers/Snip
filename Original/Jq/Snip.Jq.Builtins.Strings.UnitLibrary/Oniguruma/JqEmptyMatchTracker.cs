namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// Follows, piece by piece as a pattern is written, whether each group can match no text. When in doubt it says that
/// one can: the answer only decides whether a lazy repetition of it is written another way for .NET (ADR-0449).
/// </summary>
internal sealed class JqEmptyMatchTracker
{
    private readonly Stack<(bool Before, bool Alternatives)> outer = [];
    private bool before = true;
    private bool alternatives;

    /// <summary>Gets whether the last piece can match no text.</summary>
    public bool LastMayBeEmpty { get; private set; } = true;

    /// <summary>Follows a piece.</summary>
    /// <param name="mayBeEmpty">Whether it can match no text.</param>
    public void Piece(bool mayBeEmpty)
    {
        before &= LastMayBeEmpty;
        LastMayBeEmpty = mayBeEmpty;
    }

    /// <summary>Follows a repetition of the last piece.</summary>
    /// <param name="quantifier">The quantifier; the piece may be left out with one from none on.</param>
    public void Repeat(string quantifier) => LastMayBeEmpty |= quantifier[0] is '*' or '?' || IsFromNone(quantifier);

    private static bool IsFromNone(string quantifier) => quantifier.StartsWith("{0", StringComparison.Ordinal);

    /// <summary>Follows a bar between two alternatives.</summary>
    public void Bar()
    {
        alternatives |= before && LastMayBeEmpty;
        before = LastMayBeEmpty = true;
    }

    /// <summary>Follows the opening of a group.</summary>
    /// <param name="mayBeEmpty">Whether it can match no text whatever is in it, as a condition without a second alternative.</param>
    public void Open(bool mayBeEmpty)
    {
        Piece(true);
        outer.Push((before, alternatives));
        (before, alternatives) = (true, mayBeEmpty);
    }

    /// <summary>Follows the end of a group, which becomes the last piece.</summary>
    public void Close()
    {
        Bar();
        bool mayBeEmpty = alternatives;
        (before, alternatives) = outer.Pop();
        LastMayBeEmpty = mayBeEmpty;
    }
}
