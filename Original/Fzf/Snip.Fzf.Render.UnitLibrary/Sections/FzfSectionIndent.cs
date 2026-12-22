using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;

namespace Snip.Fzf.Render.Sections;

/// <summary>Where header and footer text starts, so that it lines up with the list's text (<c>headerIndent</c> in fzf 0.76.0's <c>src/terminal.go</c>, MIT).</summary>
internal static class FzfSectionIndent
{
    /// <summary>The blank columns before the text of <paramref name="section"/>, or of a header drawn inside the list when it is null.</summary>
    public static int Of(FzfScreenLayout layout, FzfSection? section, FzfListSettings settings)
    {
        int signs = settings.PointerWidth + settings.MarkerWidth;
        if (section is null)
        {
            return signs;
        }

        bool listHasLeft = layout.List.Border.HasLeft();
        bool startsPastListSide = section.Border.HasLeft() || (section.Border == FzfBorderStyle.Inline && listHasLeft);
        int listSide = listHasLeft ? FzfBorderEdges.SideColumns : 0;
        return Math.Max(0, signs + listSide - (startsPastListSide ? FzfBorderEdges.SideColumns : 0));
    }
}
