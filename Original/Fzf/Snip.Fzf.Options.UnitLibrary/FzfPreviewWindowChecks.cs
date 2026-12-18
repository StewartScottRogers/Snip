using System.Collections.Frozen;
using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;

namespace Snip.Fzf.Options;

/// <summary>fzf 0.76.0's parser of a <c>--preview-window</c> layout, its <c>parsePreviewWindowImpl</c>.</summary>
internal static class FzfPreviewWindowChecks
{
    private static readonly Regex TokenPattern = new(@"[:,]*(<([1-9][0-9]*)\(([^)<]+)\)|[^,:]+)", RegexOptions.CultureInvariant);

    private static readonly Regex SizePattern = new(@"^[0-9]+%?\z", RegexOptions.CultureInvariant);

    private static readonly Regex ScrollPattern = new(@"^(\+\{(-?[0-9]+|n)\})?([+-][0-9]+)*(-?/([1-9][0-9]*))?\z", RegexOptions.CultureInvariant);

    private static readonly Regex HeaderPattern = new(@"^~(0|[1-9][0-9]*)\z", RegexOptions.CultureInvariant);

    private static readonly FrozenDictionary<string, Func<FzfPreviewWindowSpec, FzfPreviewWindowSpec>> Words = BuildWords();

    /// <summary>Checks a preview window layout and gives it back unchanged.</summary>
    public static string CheckPreviewWindow(string value)
    {
        ApplyPreviewWindow(FzfPreviewWindowSpec.Default(FzfBorderStyle.Undefined), value, FzfBorderStyle.Undefined);
        return value;
    }

    /// <summary>
    /// Applies a preview window layout onto <paramref name="spec"/>, token by token, as fzf does for each
    /// <c>--preview-window</c>; an alternative <c>&lt;N(...)</c> starts from the result, shown.
    /// </summary>
    public static FzfPreviewWindowSpec ApplyPreviewWindow(FzfPreviewWindowSpec spec, string value, FzfBorderStyle defaultBorder)
    {
        string alternative = string.Empty;
        foreach (Match token in TokenPattern.Matches(value))
        {
            if (token.Groups[2].Success)
            {
                spec = spec with { Threshold = FzfLayoutChecks.ParseGoInteger(token.Groups[2].Value) };
                alternative = token.Groups[3].Value;
                continue;
            }

            spec = ApplyToken(spec, token.Groups[1].Value, defaultBorder);
        }

        return alternative.Length > 0
            ? spec with { Alternative = ApplyPreviewWindow(spec with { Hidden = false, Alternative = null }, alternative, defaultBorder) }
            : spec;
    }

    private static FzfPreviewWindowSpec ApplyToken(FzfPreviewWindowSpec spec, string token, FzfBorderStyle defaultBorder)
    {
        if (token == "default")
        {
            return FzfPreviewWindowSpec.Default(defaultBorder);
        }

        if (Words.TryGetValue(token, out Func<FzfPreviewWindowSpec, FzfPreviewWindowSpec>? apply))
        {
            return apply(spec);
        }

        if (HeaderPattern.IsMatch(token))
        {
            return spec with { HeaderLines = FzfLayoutChecks.ParseGoInteger(token[1..]) };
        }

        if (SizePattern.IsMatch(token))
        {
            return spec with { Size = FzfLayoutChecks.ParseSize(token, 99, "window size") };
        }

        Match scroll = ScrollPattern.Match(token);
        return scroll.Success ? spec with { Scroll = ParseScroll(token, scroll) } : throw new FzfOptionsException($"invalid preview window option: {token}");
    }

    private static FzfPreviewScroll ParseScroll(string token, Match scroll)
    {
        string? field = scroll.Groups[2].Success ? scroll.Groups[2].Value : null;
        long[] offsets = [.. scroll.Groups[3].Captures.Select(offset => GoIntegerOrZero(offset.Value))];
        long denominator = scroll.Groups[5].Success ? GoIntegerOrZero(scroll.Groups[5].Value) : 0;
        return new FzfPreviewScroll(token, field, offsets, denominator);
    }

    /// <summary>Reads an integer as fzf's scroll offset evaluation does: one Go's <c>strconv.Atoi</c> rejects is 0.</summary>
    private static long GoIntegerOrZero(string value) =>
        long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number) ? number : 0;

    private static FrozenDictionary<string, Func<FzfPreviewWindowSpec, FzfPreviewWindowSpec>> BuildWords()
    {
        Dictionary<string, Func<FzfPreviewWindowSpec, FzfPreviewWindowSpec>> words = new(StringComparer.Ordinal);
        AddSwitches(words);
        AddPositions(words);
        AddBorders(words);
        return words.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private enum PreviewSwitch
    {
        Hidden,
        Wrap,
        WrapWord,
        Cycle,
        Follow,
        Info,
    }

    private static void AddSwitches(Dictionary<string, Func<FzfPreviewWindowSpec, FzfPreviewWindowSpec>> words)
    {
        (string Word, PreviewSwitch Switch, bool On)[] switches =
        [
            ("hidden", PreviewSwitch.Hidden, true), ("nohidden", PreviewSwitch.Hidden, false),
            ("wrap", PreviewSwitch.Wrap, true), ("wrap-word", PreviewSwitch.WrapWord, true), ("nowrap", PreviewSwitch.Wrap, false),
            ("cycle", PreviewSwitch.Cycle, true), ("nocycle", PreviewSwitch.Cycle, false),
            ("follow", PreviewSwitch.Follow, true), ("nofollow", PreviewSwitch.Follow, false),
            ("info", PreviewSwitch.Info, true), ("noinfo", PreviewSwitch.Info, false),
        ];
        foreach ((string word, PreviewSwitch previewSwitch, bool on) in switches)
        {
            words[word] = spec => Switched(spec, previewSwitch, on);
        }
    }

    /// <summary>Turns one switch on or off; <c>wrap</c> and <c>nowrap</c> also clear word wrapping, <c>wrap-word</c> sets both.</summary>
    private static FzfPreviewWindowSpec Switched(FzfPreviewWindowSpec spec, PreviewSwitch previewSwitch, bool on) => previewSwitch switch
    {
        PreviewSwitch.Hidden => spec with { Hidden = on },
        PreviewSwitch.Wrap => spec with { Wrap = on, WrapWord = false },
        PreviewSwitch.WrapWord => spec with { Wrap = on, WrapWord = on },
        PreviewSwitch.Cycle => spec with { Cycle = on },
        PreviewSwitch.Follow => spec with { Follow = on },
        _ => spec with { Info = on },
    };

    private static void AddPositions(Dictionary<string, Func<FzfPreviewWindowSpec, FzfPreviewWindowSpec>> words)
    {
        (string Word, FzfPreviewPosition Position)[] positions =
        [
            ("up", FzfPreviewPosition.Up), ("top", FzfPreviewPosition.Up), ("down", FzfPreviewPosition.Down),
            ("bottom", FzfPreviewPosition.Down), ("left", FzfPreviewPosition.Left), ("right", FzfPreviewPosition.Right),
            ("next", FzfPreviewPosition.Next),
        ];
        foreach ((string word, FzfPreviewPosition position) in positions)
        {
            words[word] = spec => spec with { Position = position };
        }
    }

    private static void AddBorders(Dictionary<string, Func<FzfPreviewWindowSpec, FzfPreviewWindowSpec>> words)
    {
        (string Word, FzfBorderStyle Border)[] borders =
        [
            ("rounded", FzfBorderStyle.Rounded), ("border", FzfBorderStyle.Rounded), ("border-rounded", FzfBorderStyle.Rounded),
            ("border-line", FzfBorderStyle.Line), ("sharp", FzfBorderStyle.Sharp), ("border-sharp", FzfBorderStyle.Sharp),
            ("border-bold", FzfBorderStyle.Bold), ("border-block", FzfBorderStyle.Block),
            ("border-thinblock", FzfBorderStyle.ThinBlock), ("border-double", FzfBorderStyle.Double),
            ("border-dashed", FzfBorderStyle.Dashed), ("noborder", FzfBorderStyle.None), ("border-none", FzfBorderStyle.None),
            ("border-horizontal", FzfBorderStyle.Horizontal), ("border-vertical", FzfBorderStyle.Vertical),
            ("border-up", FzfBorderStyle.Top), ("border-top", FzfBorderStyle.Top), ("border-down", FzfBorderStyle.Bottom),
            ("border-bottom", FzfBorderStyle.Bottom), ("border-left", FzfBorderStyle.Left), ("border-right", FzfBorderStyle.Right),
        ];
        foreach ((string word, FzfBorderStyle border) in borders)
        {
            words[word] = spec => spec with { Border = border };
        }
    }
}
