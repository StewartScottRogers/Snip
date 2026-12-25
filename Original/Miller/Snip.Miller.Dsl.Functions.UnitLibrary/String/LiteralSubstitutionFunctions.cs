namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// Miller's <c>ssub</c> and <c>gssub</c>, ported from <c>pkg/bifs/regex.go</c>: replace the first, or every,
/// occurrence of a plain string, with no regular expression. Absent and error pass through; any other value
/// that is not a string or empty is an error.
/// </summary>
internal static class LiteralSubstitutionFunctions
{
    /// <summary>Adds <c>ssub</c> and <c>gssub</c> to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("ssub", call => Substitute(call.Arguments, all: false));
        registry.Register("gssub", call => Substitute(call.Arguments, all: true));
    }

    private static MillerValue Substitute(IReadOnlyList<MillerValue> arguments, bool all)
    {
        MillerValue? passedThrough = arguments.FirstOrDefault(MillerStringText.IsAbsentOrError);
        if (passedThrough is not null)
        {
            return passedThrough;
        }

        if (!arguments.All(MillerStringText.IsStringOrEmpty))
        {
            return MillerValue.Error;
        }

        string input = arguments[0].OutputText;
        string old = arguments[1].OutputText;
        string replacement = arguments[2].OutputText;
        return MillerValue.FromString(all ? ReplaceAll(input, old, replacement) : ReplaceFirst(input, old, replacement));
    }

    private static string ReplaceFirst(string input, string old, string replacement)
    {
        int at = input.IndexOf(old, StringComparison.Ordinal);
        return at < 0 ? input : string.Concat(input.AsSpan(0, at), replacement, input.AsSpan(at + old.Length));
    }

    /// <summary>Go's <c>strings.ReplaceAll</c>: an empty <paramref name="old"/> matches before every code point and at the end.</summary>
    private static string ReplaceAll(string input, string old, string replacement) =>
        old.Length == 0
            ? replacement + string.Concat(MillerTextEncoding.Characters(input).Select(character => character + replacement))
            : input.Replace(old, replacement, StringComparison.Ordinal);
}
