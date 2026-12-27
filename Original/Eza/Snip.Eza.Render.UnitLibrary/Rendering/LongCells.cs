using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Scale;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Grid;
using Snip.Eza.Render.Long;

namespace Snip.Eza.Render.Rendering;

/// <summary>Renders the cells of eza's long view columns for the entries of one listing.</summary>
/// <remarks>
/// Measured on eza 0.23.5 (the Windows x64 release, and the Linux x86_64 release under WSL for the Unix-only columns):
/// a size is painted whole in its magnitude's number style (<c>nb</c>, <c>nk</c>, <c>nm</c>...; the unit keys never show),
/// the magnitude counted in thousands for the decimal format and in 1,024s for <c>-b</c> and <c>-B</c>; a size or blocks
/// cell of <c>-</c> is <c>xx</c>; a device size is <c>df</c> major, <c>xx</c> comma, <c>ds</c> minor; a date is <c>da</c>;
/// the inode is <c>in</c> (from eza_colors(5); not measured), the octal permissions <c>oc</c>, the links <c>lc</c> (<c>lm</c> for a file with several);
/// the user <c>uu</c> when it is the running user, <c>uR</c> for root and <c>un</c> otherwise, the group <c>gu</c>,
/// <c>gR</c> or <c>gn</c> alike, and either <c>xx</c> when it is unknown; an <c>@</c> after the permissions of an entry with
/// extended attributes is <c>xa</c>, and a broken link's permissions under <c>-X</c> are all <c>xx</c>; the flags and security context are uncoloured.
/// </remarks>
internal sealed class LongCells
{
    private const string NoPermissions = "----------";

    private readonly RenderSettings settings;
    private readonly TimestampFormatter timestamps;
    private readonly ColourScale? scale;
    private readonly EzaTheme? theme;
    private readonly long smallestSize;
    private readonly long largestSize;
    private readonly IReadOnlyList<ListedEntry> entries;

    /// <summary>Initialises the renderer for one listing, whose sizes the colour scale ranges over.</summary>
    /// <param name="settings">The render settings.</param>
    /// <param name="timestamps">Formats the date columns.</param>
    /// <param name="entries">Every entry of the listing.</param>
    internal LongCells(RenderSettings settings, TimestampFormatter timestamps, IReadOnlyList<ListedEntry> entries)
    {
        this.settings = settings;
        this.timestamps = timestamps;
        this.entries = entries;
        theme = settings.Colours?.Theme;
        scale = ScaleFor(settings);
        long[] sizes = [.. entries.Select(entry => entry.Metadata.ShownBytes).OfType<long>()];
        smallestSize = sizes.DefaultIfEmpty().Min();
        largestSize = sizes.DefaultIfEmpty().Max();
    }

    private static readonly Dictionary<LongColumn, Func<LongCells, ListedEntry, GridCell>> Renderers = new()
    {
        [LongColumn.Inode] = (cells, entry) => cells.Paint(OwnershipFormatter.FormatInode(entry.Metadata), "in"),
        [LongColumn.Octal] = (cells, entry) => cells.Paint(Octal(entry.Metadata), "oc"),
        [LongColumn.Permissions] = (cells, entry) => cells.Permissions(entry.Metadata),
        [LongColumn.Links] = (cells, entry) => cells.Links(entry.Metadata),
        [LongColumn.Size] = (cells, entry) => cells.Size(entry.Metadata, EntrySizeFormatter.FormatSize(entry.Metadata, cells.settings.SizeFormat, cells.settings.Windows), entry.Metadata.ShownBytes ?? 0),
        [LongColumn.Language] = (cells, entry) => entry.Language,
        [LongColumn.CodeLines] = (cells, entry) => entry.CodeLines,
        [LongColumn.CodePercent] = (cells, entry) => entry.CodePercent,
        [LongColumn.Blocks] = (cells, entry) => cells.Size(entry.Metadata, EntrySizeFormatter.FormatBlocks(entry.Metadata, cells.settings.SizeFormat, cells.settings.Windows), entry.Metadata.ShownBlocks ?? 0),
        [LongColumn.User] = (cells, entry) => cells.User(entry.Metadata),
        [LongColumn.Group] = (cells, entry) => cells.Group(entry.Metadata),
        [LongColumn.Flags] = (cells, entry) => Paint(Flags(entry.Metadata), AnsiStyle.Plain),
        [LongColumn.SecurityContext] = (cells, entry) => Paint(entry.SecurityContext, AnsiStyle.Plain),
        [LongColumn.Modified] = (cells, entry) => cells.Date(entry.Metadata, TimeField.Modified),
        [LongColumn.Changed] = (cells, entry) => cells.Date(entry.Metadata, TimeField.Changed),
        [LongColumn.Created] = (cells, entry) => cells.Date(entry.Metadata, TimeField.Created),
        [LongColumn.Accessed] = (cells, entry) => cells.Date(entry.Metadata, TimeField.Accessed),
        [LongColumn.Git] = (cells, entry) => entry.GitStatus,
        [LongColumn.GitRepo] = (cells, entry) => entry.GitRepository,
    };

    /// <summary>Renders one row's cells, one per column.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The cells in column order.</returns>
    internal IReadOnlyList<GridCell> Row(ListedEntry entry) => [.. settings.Columns.Select(column => Renderers[column](this, entry))];

    private static ColourScale? ScaleFor(RenderSettings settings) =>
        settings.Colours is null ? null : settings.Scale ?? new ColourScale(ColourScaleFields.None, ColourScaleMode.Fixed, MinimumLuminance.Default, settings.Colours);

    private static string Octal(EntryMetadata metadata) =>
        metadata.UnixMode is UnixFileMode mode ? PermissionsFormatter.FormatOctal(mode) : metadata.IsBrokenLink ? "----" : "-";

    private static string Flags(EntryMetadata metadata) =>
        metadata.WindowsAttributes is FileAttributes attributes ? PermissionsFormatter.FormatWindowsFlags(attributes) : "-";

    private GridCell Links(EntryMetadata metadata) =>
        Paint(OwnershipFormatter.FormatLinks(metadata), theme?.LinkCountStyle(metadata.Kind, metadata.LinkCount ?? 0));

    private GridCell User(EntryMetadata metadata) =>
        Paint(OwnershipFormatter.FormatUser(metadata, settings.NumericOwners), metadata.UserId is long user ? theme?.UserStyle(user == settings.CurrentUserId, user == 0) : theme?["xx"]);

    private GridCell Group(EntryMetadata metadata) =>
        Paint(
            OwnershipFormatter.FormatGroup(metadata, settings.NumericOwners, settings.SmartGroup),
            metadata.GroupId is long group ? theme?.GroupStyle(settings.CurrentGroupIds.Contains(group), group == 0) : theme?["xx"]);

    private GridCell Permissions(EntryMetadata metadata) =>
        settings.Windows ? WindowsPermissions(metadata) : UnixPermissions(metadata);

    private GridCell WindowsPermissions(EntryMetadata metadata)
    {
        string text = PermissionsFormatter.FormatAttributes(metadata.Kind, metadata.WindowsAttributes ?? FileAttributes.None);
        return theme is null ? PaintedSpans.Paint(text, AnsiStyle.Plain) : PaintedSpans.Join(PermissionsCell.WindowsSpans(metadata.Kind, text, theme));
    }

    private GridCell UnixPermissions(EntryMetadata metadata)
    {
        if (metadata.IsBrokenLink)
        {
            return Paint(NoPermissions, "xx");
        }

        string text = PermissionsFormatter.FormatUnix(metadata.Kind, metadata.UnixMode ?? UnixFileMode.None);
        string mark = metadata.ExtendedAttributes.Count > 0 ? "@" : string.Empty;
        return theme is null
            ? PaintedSpans.Paint(text + mark, AnsiStyle.Plain)
            : PaintedSpans.Join([.. PermissionsCell.UnixSpans(metadata.Kind, text, theme), .. mark.Select(character => (character.ToString(), theme["xa"]))]);
    }

    private GridCell Size(EntryMetadata metadata, string text, long bytes)
    {
        if (scale is null || theme is null)
        {
            return PaintedSpans.Paint(text, AnsiStyle.Plain);
        }

        if (text == "-")
        {
            return PaintedSpans.Paint(text, theme["xx"]);
        }

        if (metadata.SizedKind is EntryKind.CharacterDevice or EntryKind.BlockDevice)
        {
            int comma = text.IndexOf(',', StringComparison.Ordinal);
            return PaintedSpans.Join([(text[..comma], theme["df"]), (",", theme["xx"]), (text[(comma + 1)..], theme["ds"])]);
        }

        return PaintedSpans.Paint(text, scale.SizeStyles(Magnitude(bytes), bytes, smallestSize, largestSize).Number);
    }

    private GridCell Date(EntryMetadata metadata, TimeField field)
    {
        DateTimeOffset? when = metadata.Timestamp(field);
        string text = timestamps.Format(when, settings.TimeStyle);
        if (scale is null || when is not DateTimeOffset time)
        {
            return Paint(text, "da");
        }

        long[] times = [.. entries.Select(entry => entry.Metadata.Timestamp(field)).OfType<DateTimeOffset>().Select(stamp => stamp.UtcTicks)];
        return PaintedSpans.Paint(text, scale.DateStyle(time.UtcTicks, times.Min(), times.Max()));
    }

    private int Magnitude(long bytes)
    {
        long unitBase = settings.SizeFormat == SizeFormat.Decimal ? 1000 : 1024;
        int magnitude = 0;
        for (long remaining = bytes; remaining >= unitBase; remaining /= unitBase)
        {
            magnitude++;
        }

        return magnitude;
    }

    private GridCell Paint(string text, string key) => Paint(text, theme?[key]);

    private static GridCell Paint(string text, AnsiStyle? style) => PaintedSpans.Paint(text, style ?? AnsiStyle.Plain);
}
