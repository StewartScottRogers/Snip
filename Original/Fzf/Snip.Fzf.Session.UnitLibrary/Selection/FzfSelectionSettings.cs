using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf.Session.Selection;

/// <summary>The options that decide what <see cref="FzfSelection"/> allows: multi-select, <c>--track</c> and <c>--id-nth</c>.</summary>
public sealed record FzfSelectionSettings
{
    /// <summary>Gets how many items may be marked: 0 without <c>-m</c>, N for <c>-m N</c>, <see cref="int.MaxValue"/> for <c>-m</c> alone.</summary>
    public int Multi { get; init; }

    /// <summary>Gets a value indicating whether the cursor follows its item when the results change (<c>--track</c>).</summary>
    public bool Track { get; init; }

    /// <summary>Gets the fields that identify an item across a reload (<c>--id-nth</c>); empty when not given.</summary>
    public IReadOnlyList<FzfFieldRange> IdNth { get; init; } = [];

    /// <summary>Gets how an item is split into the <see cref="IdNth"/> fields (<c>--delimiter</c>).</summary>
    public FzfFieldDelimiter Delimiter { get; init; } = FzfFieldDelimiter.Awk;

    /// <summary>Gets a value indicating whether colour codes are removed before the <see cref="IdNth"/> fields are taken (<c>--ansi</c>).</summary>
    public bool Ansi { get; init; }
}
