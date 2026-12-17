using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Environment;
using Snip.Eza.Render.Long;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Rendering;

namespace Snip.Eza.Render.UnitTests.Rendering;

/// <summary>
/// The fixture measured on eza 0.23.5 (Windows, 17 December 2026): a.txt (5 bytes, modified 5 March 2024 10:07),
/// big.rs (2,048 bytes, 1 December 2026 09:30) and the directory sub (20 November 2026 14:00), all archive but sub.
/// </summary>
internal static class RenderingFixture
{
    /// <summary>The escape character.</summary>
    internal const string E = "\u001b";

    /// <summary>The hyperlink close sequence.</summary>
    internal const string LinkClose = E + "]8;;" + E + "\\";

    /// <summary>The measured attribute cell of an archive file: <c>-a---</c>.</summary>
    internal const string ArchiveFile = E + "[1;90m-" + E + "[0ma" + E + "[1;90m---" + E + "[0m";

    /// <summary>The measured attribute cell of a directory: <c>d----</c>.</summary>
    internal const string DirectoryMode = E + "[1;34md" + E + "[90m----" + E + "[0m";

    /// <summary>The Windows long view's default columns.</summary>
    internal static LongColumn[] WindowsColumns { get; } = [LongColumn.Permissions, LongColumn.Size, LongColumn.Modified];

    /// <summary>The three entries.</summary>
    internal static ListedEntry[] Entries() =>
    [
        Entry("a.txt", EntryKind.File, 5, new DateTimeOffset(2024, 3, 5, 10, 7, 0, TimeSpan.Zero), FileAttributes.Archive),
        Entry("big.rs", EntryKind.File, 2048, new DateTimeOffset(2026, 12, 1, 9, 30, 0, TimeSpan.Zero), FileAttributes.Archive),
        Entry("sub", EntryKind.Directory, 0, new DateTimeOffset(2026, 11, 20, 14, 0, 0, TimeSpan.Zero), FileAttributes.Directory),
    ];

    /// <summary>One entry whose paths sit under <c>C:\fx</c>.</summary>
    internal static ListedEntry Entry(string name, EntryKind kind, long length, DateTimeOffset modified, FileAttributes attributes) =>
        new(new EntryName(name, kind, @"C:\fx\" + name, @"C:\fx\" + name), new EntryMetadata(kind, length) { Modified = modified, WindowsAttributes = attributes });

    /// <summary>A renderer at the measured clock, in UTC.</summary>
    internal static EntryListRenderer Renderer(RenderSettings settings) =>
        new(settings, Clock);

    /// <summary>The measured clock, 17 December 2026 07:31, in UTC.</summary>
    internal static TimeProvider Clock { get; } = new FixedTimeProvider(new DateTimeOffset(2026, 12, 17, 7, 31, 0, TimeSpan.Zero));

    /// <summary>The default colours.</summary>
    internal static ColourScheme DefaultColours() => ColourScheme.Create(null, null, null);

    /// <summary>Windows long view settings.</summary>
    internal static RenderSettings WindowsLong(bool colour) =>
        new(EntryLayout.Long, NameSettings.Default)
        {
            Columns = WindowsColumns,
            Windows = true,
            Colours = colour ? DefaultColours() : null,
        };

    /// <summary>A clock fixed at one instant, in UTC.</summary>
    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => now;
    }
}
