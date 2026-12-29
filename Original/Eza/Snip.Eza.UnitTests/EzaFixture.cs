using Snip.Command.Abstractions;
using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;
using Snip.Eza.Sorting;
using Snip.Eza.Tree;

namespace Snip.Eza;

/// <summary>
/// A temporary directory holding eza's measured fixture - <c>a.txt</c> (6 bytes), <c>big.bin</c> (2000 bytes),
/// <c>.hidden</c>, <c>empty/</c>, <c>src/main.rs</c>, <c>src/sub/lib.rs</c> - and a way to run <c>snip list</c> over it.
/// </summary>
internal sealed class EzaFixture : IDisposable
{
    /// <summary>The instant every file was last modified and accessed.</summary>
    public static readonly DateTimeOffset FileTime = new(2020, 1, 2, 3, 4, 0, TimeSpan.Zero);

    public EzaFixture()
    {
        Root = Path.Join(Path.GetTempPath(), "snip-eza " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Join(Root, "empty"));
        Directory.CreateDirectory(Path.Join(Root, "src", "sub"));
        File.WriteAllText(Path.Join(Root, "a.txt"), "hello\n");
        File.WriteAllBytes(Path.Join(Root, "big.bin"), new byte[2000]);
        File.WriteAllText(Path.Join(Root, ".hidden"), string.Empty);
        File.WriteAllText(Path.Join(Root, "src", "main.rs"), string.Empty);
        File.WriteAllText(Path.Join(Root, "src", "sub", "lib.rs"), string.Empty);
        foreach (string path in Directory.GetFileSystemEntries(Root, "*", SearchOption.AllDirectories).OrderByDescending(path => path.Length))
        {
            if (Directory.Exists(path))
            {
                Directory.SetLastWriteTimeUtc(path, FileTime.UtcDateTime);
                Directory.SetLastAccessTimeUtc(path, FileTime.UtcDateTime);
            }
            else
            {
                File.SetLastWriteTimeUtc(path, FileTime.UtcDateTime);
                File.SetLastAccessTimeUtc(path, FileTime.UtcDateTime);
            }
        }
    }

    /// <summary>Gets the fixture's root directory; its name holds a space.</summary>
    public string Root { get; }

    /// <summary>Gets the environment variables a run sees.</summary>
    public Dictionary<string, string> Environment { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the paths whose metadata read fails, and the exception it fails with.</summary>
    public Dictionary<string, Exception> FailingReads { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the directories, by the path the listing builds, whose entries cannot be read, and the exception it fails with.</summary>
    public Dictionary<string, Exception> FailingDirectories { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the paths whose metadata reads as a symbolic link.</summary>
    public HashSet<string> Symlinks { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets what each path in <see cref="Symlinks"/> leads to; a path not here is a broken link.</summary>
    public Dictionary<string, EntryMetadata> LinkTargets { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the target each symbolic link stores; a link not here cannot be read, and has no arrow after its name.</summary>
    public Dictionary<string, string> LinkTexts { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets or sets the running user.</summary>
    public RunningUser RunningUser { get; set; } = RunningUser.Unknown;

    /// <summary>Gets the extended attributes of the paths that have some.</summary>
    public Dictionary<string, ExtendedAttribute[]> ExtendedAttributes { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the file systems mounted.</summary>
    public List<MountPoint> MountPoints { get; } = [];

    /// <summary>Gets the metadata each path reads as, in place of the disk's.</summary>
    public Dictionary<string, EntryMetadata> Metadata { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets or sets whether eza's Windows rules apply; the running platform's by default.</summary>
    public bool Windows { get; set; } = OperatingSystem.IsWindows();

    /// <summary>Gets or sets whether standard input is a terminal.</summary>
    public bool InputIsTerminal { get; set; }

    /// <summary>Gets or sets whether standard output is a terminal.</summary>
    public bool OutputIsTerminal { get; set; }

    /// <summary>Gets or sets whether standard error is a terminal.</summary>
    public bool ErrorIsTerminal { get; set; }

    /// <summary>Gets or sets the terminal's width.</summary>
    public ulong? TerminalWidth { get; set; }

    /// <summary>Gets or sets what reads the arguments again by their bytes; by default they stay as they are.</summary>
    public Func<IReadOnlyList<string>, IReadOnlyList<string>> KeepArgumentBytes { get; set; } = arguments => arguments;

    /// <summary>Gets a path inside the fixture.</summary>
    /// <param name="parts">The names below the root.</param>
    /// <returns>The path.</returns>
    public string PathOf(params string[] parts) => Path.Join([Root, .. parts]);

    /// <summary>
    /// Gets a path with the links of its directories resolved, as a mount table holds it: the temporary directory may itself
    /// be reached through a link, as macOS's is.
    /// </summary>
    /// <param name="parts">The names below the root.</param>
    /// <returns>The path <c>-M</c> looks a mount up by.</returns>
    public string RealPathOf(params string[] parts) =>
        new FileSystemDirectorySource((_, _) => new EntryMetadata(EntryKind.File, 0)).IdentityOf(PathOf(parts));

    /// <summary>Makes a path of the fixture read as a symbolic link.</summary>
    /// <param name="path">The path.</param>
    /// <param name="text">The target the link stores.</param>
    /// <param name="target">What it leads to, or <see langword="null"/> for a broken link.</param>
    public void AddLink(string path, string text, EntryMetadata? target)
    {
        Metadata[path] = new EntryMetadata(EntryKind.Symlink, text.Length) { UnixMode = (UnixFileMode)511 };
        LinkTexts[path] = text;
        if (target is not null)
        {
            LinkTargets[path] = target;
        }
    }

    /// <summary>Makes a symbolic link to a directory on the disk.</summary>
    /// <param name="path">The link.</param>
    /// <param name="text">The target the link stores.</param>
    public void LinkDirectory(string path, string text)
    {
        Directory.CreateSymbolicLink(path, text);
        AddLink(path, text, new EntryMetadata(EntryKind.Directory, 0));
    }

    /// <summary>Runs <c>snip list</c>.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The exit code, standard output and standard error.</returns>
    public (int ExitCode, string Output, string Error) Run(params string[] arguments) => RunWithInput(string.Empty, arguments);

    /// <summary>Runs <c>snip list</c> with standard input.</summary>
    /// <param name="input">Standard input.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The exit code, standard output and standard error.</returns>
    public (int ExitCode, string Output, string Error) RunWithInput(string input, params string[] arguments)
    {
        using StringReader reader = new(input);
        return RunReading(reader, arguments);
    }

    /// <summary>Runs <c>snip list</c> with the reader a host gives it as standard input.</summary>
    /// <param name="input">The reader.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The exit code, standard output and standard error.</returns>
    public (int ExitCode, string Output, string Error) RunReading(TextReader input, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        SnipInvocation invocation = new(arguments, input, output, error, CancellationToken.None);
        int exitCode = new EzaCommand(Host()).Run(invocation);
        return (exitCode, output.ToString(), error.ToString());
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);

    private EzaHost Host() => new(
        name => Environment.GetValueOrDefault(name),
        _ => InputIsTerminal,
        _ => OutputIsTerminal,
        _ => TerminalWidth,
        new FixedTimeProvider(FileTime.AddDays(30)),
        new FakeMetadataReader(this),
        new FakeLinkTargetReader(this),
        new FakeExtendedAttributeReader(this),
        new FakeMountPointReader(this),
        () => RunningUser,
        metadataOf => new FailingDirectorySource(this, EzaHost.Process.Directories(metadataOf)),
        Windows)
    {
        ErrorIsTerminal = _ => ErrorIsTerminal,
        KeepArgumentBytes = arguments => KeepArgumentBytes(arguments),
    };

    private sealed class FailingDirectorySource(EzaFixture fixture, IEzaDirectorySource disk) : IEzaDirectorySource
    {
        public IReadOnlyList<EzaEntry> ReadEntries(string directoryPath) =>
            fixture.FailingDirectories.TryGetValue(directoryPath, out Exception? exception) ? throw exception : disk.ReadEntries(directoryPath);

        public string IdentityOf(string directoryPath) => disk.IdentityOf(directoryPath);
    }

    private sealed class FakeLinkTargetReader(EzaFixture fixture) : ILinkTargetMetadataReader
    {
        public EntryMetadata? Read(string linkPath) => fixture.LinkTargets.GetValueOrDefault(linkPath);

        public string? ReadText(string linkPath) => fixture.LinkTexts.GetValueOrDefault(linkPath);
    }

    private sealed class FakeExtendedAttributeReader(EzaFixture fixture) : IExtendedAttributeReader
    {
        public IReadOnlyList<ExtendedAttribute> Read(string path, bool followLink) => fixture.ExtendedAttributes.GetValueOrDefault(path, []);
    }

    private sealed class FakeMountPointReader(EzaFixture fixture) : IMountPointReader
    {
        public IReadOnlyList<MountPoint> Read() => fixture.MountPoints;
    }

    private sealed class FakeMetadataReader(EzaFixture fixture) : IEntryMetadataReader
    {
        private readonly SystemEntryMetadataReader system = new();

        public EntryMetadata Read(string path)
        {
            if (fixture.FailingReads.TryGetValue(path, out Exception? exception))
            {
                throw exception;
            }

            EntryMetadata metadata = fixture.Metadata.GetValueOrDefault(path) ?? system.Read(path);
            return fixture.Symlinks.Contains(path) ? metadata with { Kind = EntryKind.Symlink } : metadata;
        }
    }
}
