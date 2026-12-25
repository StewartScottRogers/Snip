using System.Text.RegularExpressions;

namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// Miller's <c>lstrip</c>, <c>rstrip</c>, <c>strip</c>, <c>collapse_whitespace</c> and
/// <c>clean_whitespace</c>, ported from <c>pkg/bifs/strings.go</c>. Stripping removes spaces and tabs only;
/// collapsing turns each run of Go's <c>\s</c> (space, tab, newline, form feed, carriage return) into one
/// space. Only a string changes; any other value comes back unchanged, except that <c>clean_whitespace</c> gives
/// the value inferred from the result's text, which for a map or an array is its JSON text with the whitespace in it as it was.
/// </summary>
internal static class WhitespaceFunctions
{
    private static readonly char[] SpaceAndTab = [' ', '\t'];

    private static readonly Regex GoWhitespaceRun = new("[\t\n\f\r ]+", RegexOptions.CultureInvariant);

    /// <summary>Adds the five whitespace functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("lstrip", call => MapString(call.Arguments[0], text => text.TrimStart(SpaceAndTab)));
        registry.Register("rstrip", call => MapString(call.Arguments[0], text => text.TrimEnd(SpaceAndTab)));
        registry.Register("strip", call => MapString(call.Arguments[0], Strip));
        registry.Register("collapse_whitespace", call => MapString(call.Arguments[0], Collapse));
        registry.Register("clean_whitespace", call => CleanWhitespace(call.Arguments[0], call.Context.InferType));
    }

    private static MillerValue MapString(MillerValue input, Func<string, string> change) =>
        input.Kind == MillerValueKind.String ? MillerValue.FromString(change(input.OutputText)) : input;

    private static string Strip(string text) => text.Trim(SpaceAndTab);

    private static string Collapse(string text) => GoWhitespaceRun.Replace(text, " ");

    private static MillerValue CleanWhitespace(MillerValue input, Func<string, MillerValue> inferType) =>
        inferType(MillerValueText.Format(MapString(input, text => Strip(Collapse(text)))));
}
