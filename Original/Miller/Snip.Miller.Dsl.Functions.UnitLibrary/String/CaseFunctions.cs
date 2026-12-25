using System.Text;

namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// Miller's <c>toupper</c>, <c>tolower</c> and <c>capitalize</c>, ported from <c>pkg/bifs/strings.go</c>: a
/// string changes case; any other value, the empty value and numbers included, comes back unchanged. As in mlr, a byte that is not
/// UTF-8 becomes U+FFFD.
/// </summary>
internal static class CaseFunctions
{
    /// <summary>Adds the three case functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("toupper", call => MapString(call.Arguments[0], text => text.ToUpperInvariant()));
        registry.Register("tolower", call => MapString(call.Arguments[0], text => text.ToLowerInvariant()));
        registry.Register("capitalize", call => MapString(call.Arguments[0], Capitalize));
    }

    private static MillerValue MapString(MillerValue input, Func<string, string> change) =>
        input.Kind == MillerValueKind.String ? MillerValue.FromString(change(MillerTextEncoding.WithoutLoneBytes(input.OutputText))) : input;

    private static string Capitalize(string text)
    {
        Rune first = Rune.GetRuneAt(text, 0);
        return Rune.ToUpperInvariant(first).ToString() + text[first.Utf16SequenceLength..];
    }
}
