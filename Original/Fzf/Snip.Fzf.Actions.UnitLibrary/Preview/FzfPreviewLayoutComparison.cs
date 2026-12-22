using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Options.Typed.PreviewWindow;
using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Actions.Preview;

/// <summary>Compares preview layouts as fzf's <c>previewOpts.compare</c>.</summary>
internal static class FzfPreviewLayoutComparison
{
    /// <summary>Compares the layout before a change with the one after.</summary>
    /// <param name="before">The layout before.</param>
    /// <param name="alternativeInUse">The alternative in effect before the change, or <see langword="null"/> when the layout itself was.</param>
    /// <param name="after">The layout after.</param>
    /// <returns>What differs.</returns>
    internal static FzfPreviewLayoutDifference Compare(FzfPreviewWindowSpec before, FzfPreviewWindowSpec? alternativeInUse, FzfPreviewWindowSpec after)
    {
        // Which alternative applies depends on the threshold and on the side it measures.
        if (after.Alternative is null)
        {
            return CompareOne(alternativeInUse ?? before, after);
        }

        if (before.Position != after.Position || before.Threshold != after.Threshold)
        {
            return FzfPreviewLayoutDifference.Window;
        }

        return alternativeInUse is null ? CompareOne(before, after) : CompareOne(alternativeInUse, after.Alternative);
    }

    private static FzfPreviewLayoutDifference CompareOne(FzfPreviewWindowSpec before, FzfPreviewWindowSpec after)
    {
        if (!WindowOf(before).Equals(WindowOf(after)))
        {
            return FzfPreviewLayoutDifference.Window;
        }

        return DrawingOf(before).Equals(DrawingOf(after)) ? FzfPreviewLayoutDifference.None : FzfPreviewLayoutDifference.Text;
    }

    private static (FzfSize Size, FzfPreviewPosition Position, FzfBorderStyle Border, bool Hidden) WindowOf(FzfPreviewWindowSpec spec) =>
        (spec.Size, spec.Position, spec.Border, spec.Hidden);

    private static (bool Wrap, bool WrapWord, long HeaderLines, bool Info, string? Scroll) DrawingOf(FzfPreviewWindowSpec spec) =>
        (spec.Wrap, spec.WrapWord, spec.HeaderLines, spec.Info, spec.Scroll?.Expression);
}
