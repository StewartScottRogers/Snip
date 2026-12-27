using Snip.Command.Abstractions;
using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;
using Snip.Eza.Tree;
using Snip.UnixPaths;
using Snip.UserSettings;

namespace Snip.Eza;

/// <summary>What <c>snip list</c> reads from outside its arguments: the environment, the terminal, the clock and the disk.</summary>
/// <param name="ReadEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/> when it is unset.</param>
/// <param name="InputIsTerminal">Whether the invocation's standard input is a terminal; eza reads file names from it when it is not.</param>
/// <param name="OutputIsTerminal">Whether the invocation's standard output is a terminal, for <c>auto</c> colours, icons and the grid.</param>
/// <param name="TerminalWidth">The terminal's width in columns, or <see langword="null"/> when the output is not a terminal.</param>
/// <param name="Time">The clock and time zone the date columns are formatted against.</param>
/// <param name="Metadata">Reads each entry's metadata.</param>
/// <param name="LinkTargets">Reads what a symbolic link leads to, for the arrow after its name and for <c>-X</c>.</param>
/// <param name="ExtendedAttributes">Reads an entry's extended attributes, for <c>-@</c> and the long view's <c>@</c> mark.</param>
/// <param name="MountPoints">Reads the file systems mounted, for <c>-M</c> and the colour of a directory mounted on.</param>
/// <param name="ReadRunningUser">Reads the running user and their groups, for the colours of the user and group columns.</param>
/// <param name="Directories">Opens the reader of directories, given how to read an entry from its full path and the kind its directory records.</param>
/// <param name="Windows">Whether eza's Windows rules apply: hidden entries, attributes for permissions, OS error codes, no <c>--sort=inode</c>.</param>
internal sealed record EzaHost(
    Func<string, string?> ReadEnvironmentVariable,
    Func<SnipInvocation, bool> InputIsTerminal,
    Func<SnipInvocation, bool> OutputIsTerminal,
    Func<SnipInvocation, ulong?> TerminalWidth,
    TimeProvider Time,
    IEntryMetadataReader Metadata,
    ILinkTargetMetadataReader LinkTargets,
    IExtendedAttributeReader ExtendedAttributes,
    IMountPointReader MountPoints,
    Func<RunningUser> ReadRunningUser,
    Func<Func<string, EntryKind, EntryMetadata>, IEzaDirectorySource> Directories,
    bool Windows)
{
    /// <summary>Gets whether the invocation's standard error is a terminal, where messages show control characters as text (ADR-0415).</summary>
    public Func<SnipInvocation, bool> ErrorIsTerminal { get; init; } = EzaConsole.ErrorIsTerminal;

    /// <summary>Gets what reads a run's arguments again with each byte that is not UTF-8 kept, or gives them back as they are (ADR-0423).</summary>
    public Func<IReadOnlyList<string>, IReadOnlyList<string>> KeepArgumentBytes { get; init; } = ProcessArguments.WithBytesKept;

    /// <summary>Gets the host of the running process: its environment, console, clock and file system.</summary>
    public static EzaHost Process { get; } = new(
        UserSettingsGate.ReadVariable,
        EzaConsole.InputIsTerminal,
        EzaConsole.OutputIsTerminal,
        EzaConsole.TerminalWidth,
        TimeProvider.System,
        new SystemEntryMetadataReader(),
        new SystemLinkTargetMetadataReader(),
        new SystemExtendedAttributeReader(),
        new SystemMountPointReader(),
        SystemRunningUser.Read,
        metadataOf => new FileSystemDirectorySource(metadataOf),
        OperatingSystem.IsWindows());
}
