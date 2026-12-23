using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Environment;
using Snip.Eza.Render.Colours.Scale;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Long;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Rendering;

namespace Snip.Eza.Render;

/// <summary>Everything <see cref="EntryListRenderer"/> needs from eza's options and environment, as plain values.</summary>
/// <param name="Layout">The view: one-line, grid or long.</param>
/// <param name="Names">The name options: icons, <c>-F</c>, quoting, hyperlinks, <c>--absolute</c>.</param>
public sealed record RenderSettings(EntryLayout Layout, NameSettings Names)
{
    /// <summary>Gets whether the grid fills down (<c>-G</c>, the default) or across (<c>-x</c>).</summary>
    public GridDirection Direction { get; init; } = GridDirection.Down;

    /// <summary>Gets whether <c>-G</c>/<c>--grid</c> was given with <c>-l</c>, asking for the grid-details view.</summary>
    public bool LongGrid { get; init; }

    /// <summary>Gets the width from <see cref="GridWidth.Resolve"/>, or <see langword="null"/> when none is known.</summary>
    public ulong? Width { get; init; }

    /// <summary>Gets the fewest lines the grid-details view is used for, from <see cref="GridRows.Resolve"/>; a shorter grid is printed as the long table.</summary>
    public ulong MinimumGridRows { get; init; }

    /// <summary>Gets the colours when colouring is on (<see cref="Colours.Theme.ColourChoice.ShouldColour"/>), or <see langword="null"/> when it is off.</summary>
    public ColourScheme? Colours { get; init; }

    /// <summary>Gets the <c>--color-scale</c> choice, or <see langword="null"/> for no scale (the theme's fixed size and date colours).</summary>
    public ColourScale? Scale { get; init; }

    /// <summary>Gets the long view's columns, from <see cref="LongColumnSelection.Select"/>; the name always follows them.</summary>
    public IReadOnlyList<LongColumn> Columns { get; init; } = [LongColumn.Permissions, LongColumn.Size, LongColumn.User, LongColumn.Modified];

    /// <summary>Gets whether <c>-h</c>/<c>--header</c> was given.</summary>
    public bool Header { get; init; }

    /// <summary>Gets whether the listing is of Windows entries (attributes for permissions, <c>Mode</c> for its header).</summary>
    public bool Windows { get; init; }

    /// <summary>Gets the size format: decimal (default), <c>-b</c>/<c>--binary</c> or <c>-B</c>/<c>--bytes</c>.</summary>
    public SizeFormat SizeFormat { get; init; } = SizeFormat.Decimal;

    /// <summary>Gets the <c>--time-style</c>.</summary>
    public TimeStyle TimeStyle { get; init; } = TimeStyle.Default;

    /// <summary>Gets whether <c>-n</c>/<c>--numeric</c> was given.</summary>
    public bool NumericOwners { get; init; }

    /// <summary>Gets whether <c>--smart-group</c> was given, so a group named as its user is printed <c>:</c>.</summary>
    public bool SmartGroup { get; init; }

    /// <summary>Gets the running user's ID, whose entries' user cell is painted <c>uu</c>; <see langword="null"/> when unknown.</summary>
    public long? CurrentUserId { get; init; }

    /// <summary>Gets the running user's group IDs, whose entries' group cell is painted <c>gu</c>.</summary>
    public IReadOnlyCollection<long> CurrentGroupIds { get; init; } = [];
}
