using Snip.Ripgrep.Options.Flags;
using Snip.UnixPaths;

namespace Snip.Ripgrep;

/// <summary>
/// Says what rg 16.0.0 says of an argument that is not UTF-8 where it takes only text: a pattern, a glob, a type or a replacement.
/// Every other argument that holds such bytes is a path, or is read as text (ADR-0473).
/// </summary>
internal static class ByteArguments
{
    /// <summary>Gives rg's refusal of a command line, without the leading <c>rg: </c>.</summary>
    /// <param name="arguments">The arguments, a byte that is not UTF-8 held as <see cref="PathBytes"/> holds it.</param>
    /// <param name="settings">What they were parsed to.</param>
    /// <returns>The message, or <see langword="null"/> when rg takes them.</returns>
    public static string? Refusal(IReadOnlyList<string> arguments, RipgrepSettings settings)
    {
        if (settings.PatternSources.Count == 0 && IsBytes(settings.Pattern))
        {
            return "pattern given is not valid UTF-8";
        }

        string? refused = TextValues(settings).FirstOrDefault(IsBytes);
        return refused is null ? null : $"error parsing flag {FlagOf(arguments, refused)}: value is not valid UTF-8";
    }

    private static IEnumerable<string?> TextValues(RipgrepSettings settings) =>
    [
        .. settings.PatternSources.Where(source => source.Kind == RipgrepPatternSourceKind.Regexp).Select(source => source.Value),
        .. settings.Globs,
        .. settings.CaseInsensitiveGlobs,
        .. settings.PreprocessorGlobs,
        .. settings.TypeChanges.Select(change => change.Value),
        settings.Replace,
    ];

    private static bool IsBytes(string? value) => value is not null && PathBytes.HasByteOutsideUtf8(value);

    // The flag is in the value's own argument (--glob=x, -gx) or in the one before it.
    private static string FlagOf(IReadOnlyList<string> arguments, string value)
    {
        int index = 0;
        while (index < arguments.Count - 1 && !arguments[index].EndsWith(value, StringComparison.Ordinal))
        {
            index++;
        }

        string argument = arguments[index];
        if (argument.Length == value.Length)
        {
            return arguments[Math.Max(index - 1, 0)];
        }

        return argument.StartsWith("--", StringComparison.Ordinal) ? argument.Split('=')[0] : $"-{argument[argument.Length - value.Length - 1]}";
    }
}
