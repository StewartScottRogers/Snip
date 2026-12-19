using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Render.Theme.FzfStylesMeasured;

namespace Snip.Fzf.Render.Layout;

/// <summary>
/// Lays fzf's screen out from its options and writes each section in one line, as the layout tests pin them.
/// </summary>
/// <remarks>
/// A section is its letter (<c>B</c> border, <c>L</c> list, <c>I</c> input, <c>H</c> header, <c>HL</c> header lines,
/// <c>F</c> footer, <c>P</c> preview) and its window as <c>[top,left,width,height]</c>, then <c>/[...]</c> when its
/// content rectangle differs and <c>:Style</c> when it has a border; sections without a window are left out.
/// </remarks>
internal static class FzfLayoutText
{
    /// <summary>The settings fzf's options give, with the Linux and macOS default border style.</summary>
    public static FzfLayoutSettings SettingsOf(string options) =>
        FzfLayoutSettings.From(OptionsOf(options.Split(' ', StringSplitOptions.RemoveEmptyEntries)), FzfBorderStyles.UnixDefault);

    /// <summary>The layout on a terminal of <paramref name="columns"/> by <paramref name="rows"/>, with <c>--height</c> applied.</summary>
    public static FzfScreenLayout LayoutOf(string options, int columns, int rows)
    {
        FzfLayoutSettings settings = SettingsOf(options);
        return FzfScreenLayout.Compute(new TerminalSize(columns, FzfFinderHeight.Rows(rows, settings)), settings);
    }

    /// <summary>The sections of <paramref name="layout"/> in one line.</summary>
    public static string Describe(FzfScreenLayout layout)
    {
        (string Name, FzfSection? Section)[] sections =
        [
            ("B", layout.Border), ("L", layout.List), ("I", layout.Input), ("H", layout.Header), ("HL", layout.HeaderLines),
            ("F", layout.Footer), ("P", layout.Preview),
        ];
        return string.Join(' ', sections.Where(s => s.Section is not null).Select(s => s.Name + " " + Describe(s.Section!)));
    }

    private static string Describe(FzfSection section)
    {
        string content = section.Content == section.Window ? string.Empty : "/" + Describe(section.Content);
        string border = section.Border == FzfBorderStyle.None ? string.Empty : ":" + section.Border;
        return Describe(section.Window) + content + border;
    }

    private static string Describe(FzfRectangle rectangle) => $"[{rectangle.Top},{rectangle.Left},{rectangle.Width},{rectangle.Height}]";
}
