using Snip.Fzf.Options.Typed.PreviewWindow;

namespace Snip.Fzf.Actions.Preview;

/// <summary>
/// One preview layout as it changes at run time (fzf's <c>*previewOpts</c>). It is shared by reference on purpose: the
/// alternative of <c>--preview-window</c> stays the same object through <c>change-preview-window</c>, so hiding it
/// lasts (measured: <c>right,&lt;90(up,4)</c>, <c>toggle-preview</c>, then <c>change-preview-window(cycle)</c> stays hidden).
/// </summary>
/// <param name="spec">The layout.</param>
/// <param name="alternative">The state of its alternative, or <see langword="null"/>.</param>
internal sealed class FzfPreviewLayoutState(FzfPreviewWindowSpec spec, FzfPreviewLayoutState? alternative)
{
    private FzfPreviewWindowSpec own = spec;

    /// <summary>Gets the state of the layout used below the threshold, or <see langword="null"/>.</summary>
    internal FzfPreviewLayoutState? Alternative { get; private set; } = alternative;

    /// <summary>Gets the layout now, with its alternative as that is now.</summary>
    internal FzfPreviewWindowSpec Spec => own with { Alternative = Alternative?.Spec };

    /// <summary>Gets a value indicating whether the layout, or its alternative, has a size (fzf's <c>previewOpts.Visible</c>), hidden or not.</summary>
    internal bool HasSize => own.Size.Value > 0 || Alternative is { own.Size.Value: > 0 };

    /// <summary>The state of a layout and its alternative.</summary>
    /// <param name="spec">The layout.</param>
    /// <returns>The state.</returns>
    internal static FzfPreviewLayoutState Of(FzfPreviewWindowSpec spec) =>
        new(spec, spec.Alternative is null ? null : Of(spec.Alternative));

    /// <summary>Changes the layout and keeps its alternative.</summary>
    /// <param name="change">Gives the new layout from the layout now.</param>
    internal void Change(Func<FzfPreviewWindowSpec, FzfPreviewWindowSpec> change) => own = change(own);

    /// <summary>Replaces the layout and which alternative it has.</summary>
    /// <param name="spec">The layout.</param>
    /// <param name="alternative">Its alternative's state.</param>
    internal void Replace(FzfPreviewWindowSpec spec, FzfPreviewLayoutState? alternative)
    {
        own = spec;
        Alternative = alternative;
    }
}
