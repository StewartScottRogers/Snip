using System.Text.RegularExpressions;

namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>
/// Miller's regular-expression string functions <c>sub</c>, <c>gsub</c>, <c>regextract</c>,
/// <c>regextract_or_else</c>, <c>strmatch</c> and <c>strmatchx</c>, ported from <c>pkg/bifs/regex.go</c>,
/// in Miller's regex dialect (<see cref="MillerRegex"/>).
/// </summary>
internal static class RegexFunctions
{
    /// <summary>Adds the six functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("sub", call => Substitute(call.Arguments, all: false));
        registry.Register("gsub", call => Substitute(call.Arguments, all: true));
        RegisterExtractions(registry);
        RegisterMatches(registry);
    }

    private static void RegisterExtractions(MillerFunctionRegistry registry)
    {
        registry.Register("regextract", call => Extract(call.Arguments[0], call.Arguments[1], MillerValue.Absent));
        registry.Register("regextract_or_else", call => Extract(call.Arguments[0], call.Arguments[1], call.Arguments[2]));
    }

    private static void RegisterMatches(MillerFunctionRegistry registry)
    {
        registry.Register("strmatch", call => StringMatch(call.Arguments[0], call.Arguments[1]));
        registry.Register("strmatchx", call => StringMatchWithDetails(call.Arguments[0], call.Arguments[1]));
    }

    private static MillerValue Substitute(IReadOnlyList<MillerValue> arguments, bool all)
    {
        MillerValue? passedThrough = arguments.FirstOrDefault(MillerStringText.IsAbsentOrError);
        if (passedThrough is not null)
        {
            return passedThrough;
        }

        return arguments.All(MillerStringText.IsStringOrEmpty)
            ? MillerValue.FromString(MillerRegex.Substitute(arguments[0].OutputText, arguments[1].OutputText, arguments[2].OutputText, all))
            : MillerValue.Error;
    }

    private static MillerValue Extract(MillerValue input, MillerValue pattern, MillerValue otherwise)
    {
        if (input.Kind != MillerValueKind.String || pattern.Kind != MillerValueKind.String)
        {
            return MillerValue.Error;
        }

        Match match = MillerRegex.Compile(pattern.OutputText).Match(input.OutputText);
        return match.Success ? MillerValue.FromString(match.Value) : otherwise;
    }

    /// <summary>Reads the subject text, any non-collection value but absent, error and JSON null; <see langword="null"/> when there is none.</summary>
    private static string? SubjectText(MillerValue input, MillerValue pattern) =>
        MillerStringText.IsAbsentOrError(input) || input.Kind == MillerValueKind.Null || MillerStringText.IsCollection(input) || !MillerStringText.IsStringOrEmpty(pattern)
            ? null
            : input.OutputText;

    private static MillerValue StringMatch(MillerValue input, MillerValue pattern)
    {
        string? text = SubjectText(input, pattern);
        return text is null ? MillerValue.Error : MillerValue.FromBoolean(MillerRegex.Compile(pattern.OutputText).IsMatch(text));
    }

    private static MillerValue StringMatchWithDetails(MillerValue input, MillerValue pattern)
    {
        string? text = SubjectText(input, pattern);
        if (text is null)
        {
            return MillerValue.Error;
        }

        MillerMap results = new();
        Match? match = MillerRegex.GoMatches(MillerRegex.Compile(pattern.OutputText), text).FirstOrDefault();
        results.Put("matched", MillerValue.FromBoolean(match is not null));
        if (match is not null)
        {
            PutMatchDetails(results, text, match);
        }

        return MillerValue.FromMap(results);
    }

    private static void PutMatchDetails(MillerMap results, string text, Match match)
    {
        List<MillerValue> captures = [];
        List<MillerValue> starts = [];
        List<MillerValue> ends = [];
        foreach (Group group in match.Groups)
        {
            captures.Add(MillerValue.FromString(group.Value));
            starts.Add(MillerValue.FromInt(group.Success ? MillerStringText.CountRunes(text[..group.Index]) + 1 : -1));
            ends.Add(MillerValue.FromInt(group.Success ? MillerStringText.CountRunes(text[..(group.Index + group.Length)]) : -1));
        }

        results.Put("full_capture", captures[0]);
        results.Put("full_start", starts[0]);
        results.Put("full_end", ends[0]);
        if (captures.Count > 1)
        {
            results.Put("captures", MillerValue.FromArray(captures[1..]));
            results.Put("starts", MillerValue.FromArray(starts[1..]));
            results.Put("ends", MillerValue.FromArray(ends[1..]));
        }
    }
}
