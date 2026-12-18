using System.Globalization;

namespace Snip.Jq.Builtins.Strings.Oniguruma;

/// <summary>
/// Translates Oniguruma's quantifiers: <c>*</c>, <c>+</c>, <c>?</c> and the intervals <c>{n}</c>, <c>{n,}</c> and
/// <c>{n,m}</c> (a brace that opens none, <c>{,n}</c> included, is a literal brace in Perl_NG syntax), each lazy
/// with a trailing <c>?</c> or possessive with a trailing <c>+</c>. A repeat count over Oniguruma's 100000 is refused.
/// </summary>
/// <param name="reader">The pattern being read.</param>
/// <param name="writer">The .NET pattern being written.</param>
internal sealed class JqPatternQuantifiers(JqPatternReader reader, JqPatternWriter writer)
{
    private const int MostRepeats = 100000;

    /// <summary>Translates <c>*</c>, <c>+</c> or <c>?</c>, already read.</summary>
    /// <param name="symbol">The quantifier.</param>
    public void Simple(char symbol) => Apply(symbol.ToString());

    /// <summary>Translates an interval, its <c>{</c> already read, or a literal brace.</summary>
    public void Interval()
    {
        int length = IntervalLength();
        if (length == 0)
        {
            writer.Atom("\\{");
            return;
        }

        string interval = reader.TakeWhile(_ => true, length);
        if (interval[..^1].Split(',').Any(IsTooBig))
        {
            throw JqRegexFailure.Of("too big number for repeat range");
        }

        Apply("{" + interval);
    }

    private static bool IsTooBig(string bound)
    {
        return bound.Length > 6 || (bound.Length > 0 && int.Parse(bound, CultureInfo.InvariantCulture) > MostRepeats);
    }

    private int IntervalLength()
    {
        int low = reader.PeekWhile(JqCharacterTests.Digit, 0).Length;
        if (low == 0)
        {
            return 0;
        }

        int end = reader.Peek(low) == ',' ? low + 1 + reader.PeekWhile(JqCharacterTests.Digit, low + 1).Length : low;
        return reader.Peek(end) == '}' ? end + 1 : 0;
    }

    private void Apply(string quantifier)
    {
        if (reader.TryTake('?'))
        {
            writer.Quantify(quantifier + "?", false);
        }
        else
        {
            writer.Quantify(quantifier, reader.TryTake('+'));
        }
    }
}
