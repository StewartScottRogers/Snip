using System.Collections.Frozen;
using System.Text.RegularExpressions;

namespace Snip.Fzf.Options;

/// <summary>fzf 0.76.0's check of a <c>--preview-window</c> layout, its <c>parsePreviewWindowImpl</c>.</summary>
internal static class FzfPreviewWindowChecks
{
    private static readonly Regex TokenPattern = new(@"[:,]*(<([1-9][0-9]*)\(([^)<]+)\)|[^,:]+)", RegexOptions.CultureInvariant);

    private static readonly Regex SizePattern = new(@"^[0-9]+%?\z", RegexOptions.CultureInvariant);

    private static readonly Regex ScrollPattern = new(@"^(\+\{(-?[0-9]+|n)\})?([+-][0-9]+)*(-?/[1-9][0-9]*)?\z", RegexOptions.CultureInvariant);

    private static readonly Regex HeaderPattern = new(@"^~(0|[1-9][0-9]*)\z", RegexOptions.CultureInvariant);

    private static readonly FrozenSet<string> Words = new[]
    {
        "default", "hidden", "nohidden", "wrap", "wrap-word", "nowrap", "cycle", "nocycle", "up", "top", "down", "bottom",
        "left", "right", "next", "rounded", "border", "border-rounded", "border-line", "sharp", "border-sharp",
        "border-bold", "border-block", "border-thinblock", "border-double", "border-dashed", "noborder", "border-none",
        "border-horizontal", "border-vertical", "border-up", "border-top", "border-down", "border-bottom", "border-left",
        "border-right", "follow", "nofollow", "info", "noinfo",
    }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Checks a preview window layout and gives it back unchanged.</summary>
    public static string CheckPreviewWindow(string value)
    {
        string alternative = string.Empty;
        foreach (Match token in TokenPattern.Matches(value))
        {
            if (token.Groups[2].Success)
            {
                FzfLayoutChecks.ParseGoInteger(token.Groups[2].Value);
                alternative = token.Groups[3].Value;
                continue;
            }

            CheckToken(token.Groups[1].Value);
        }

        if (alternative.Length > 0)
        {
            CheckPreviewWindow(alternative);
        }

        return value;
    }

    private static void CheckToken(string token)
    {
        if (Words.Contains(token) || ScrollPattern.IsMatch(token))
        {
            return;
        }

        if (HeaderPattern.IsMatch(token))
        {
            FzfLayoutChecks.ParseGoInteger(token[1..]);
        }
        else if (SizePattern.IsMatch(token))
        {
            FzfLayoutChecks.CheckSize(token, 99, "window size");
        }
        else
        {
            throw new FzfOptionsException($"invalid preview window option: {token}");
        }
    }
}
