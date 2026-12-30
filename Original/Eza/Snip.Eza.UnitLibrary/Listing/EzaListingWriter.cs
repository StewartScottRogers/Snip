using Snip.Command.Abstractions;
using Snip.Eza.Code;
using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;
using Snip.Eza.Render.Names;
using Snip.Eza.Render.Rendering;
using Snip.Eza.Settings;
using Snip.Eza.Sorting;
using Snip.Eza.Tree;
using Snip.UnixPaths;

namespace Snip.Eza.Listing;

/// <summary>
/// Lists eza's FILE arguments as eza 0.23.5 does (measured from the pinned binary). A FILE that cannot be read is
/// reported on standard error and the rest are listed, ending with exit code 2; a directory whose contents cannot be read is reported
/// too (<see cref="EzaReadFailures"/>, or in its tree) and changes no exit code. Without <c>-T</c>: the arguments listed
/// as themselves (files, and directories under <c>-d</c>; <c>-I</c> leaves some out) come first, sorted, as one listing;
/// then each directory's contents in command-line order, headed <c>path:</c> when more than one argument was read, a
/// blank line before each heading that follows output; <c>-R</c> adds a section per directory below it, and <c>-aa</c>
/// lists <c>.</c> and <c>..</c> first in each, unless <c>-f</c> or <c>-I</c> leaves them out. With <c>-T</c>: every argument sorted, each drawn as a tree, all in one listing;
/// <c>-I</c> leaves some out, and <c>-f</c> the directories, but not the links to them.
/// With <c>--code</c> the arguments are counted instead of listed. <c>--loc</c> gives each entry its share of the code of its
/// own listing: the directory, or the arguments listed together, counted to the bottom whatever is listed. The git columns come
/// from <see cref="EzaGitColumns"/>, and <c>--git-ignore</c> leaves out entries of the directories listed, never an argument.
/// </summary>
internal sealed class EzaListingWriter
{
    private const int MissingFileExitCode = 2;

    private readonly EzaSettings settings;
    private readonly EzaHost host;
    private readonly TextWriter output;
    private readonly TextWriter error;
    private readonly CancellationToken cancellation;
    private readonly EzaEntryFilter filter;
    private readonly EzaGitIgnoreSource source;
    private readonly EzaWalkOptions walkOptions;
    private readonly EzaGitColumns git;
    private readonly EzaListedEntries listedEntries;
    private readonly EzaEntryReader entryReader;
    private readonly EzaRowDetails details;
    private readonly CodeCounter code;
    private readonly EzaReadFailures failures;

    /// <summary>Initializes the writer for one run.</summary>
    /// <param name="settings">The run's settings.</param>
    /// <param name="host">The disk, clock and platform.</param>
    /// <param name="invocation">The run's standard streams.</param>
    public EzaListingWriter(EzaSettings settings, EzaHost host, SnipInvocation invocation)
    {
        this.settings = settings;
        this.host = host;
        output = invocation.Output;
        error = invocation.Error;
        cancellation = invocation.Cancellation;
        failures = new EzaReadFailures(error, host.Windows, host.ErrorIsTerminal(invocation));
        entryReader = new EzaEntryReader(settings, host);
        IEzaDirectorySource disk = host.Directories((path, kind) =>
        {
            cancellation.ThrowIfCancellationRequested();
            return entryReader.ReadListed(path, kind);
        });
        details = new EzaRowDetails(settings, new EzaMountPoints(host.MountPoints, host.LinkTargets, disk.IdentityOf));
        EzaGitRepositories repositories = new(host.ReadEnvironmentVariable, host.Windows);
        source = new EzaGitIgnoreSource(disk, repositories);
        git = new EzaGitColumns(settings, repositories);
        filter = new EzaEntryFilter(settings.Filter, host.Windows, source.IsGitIgnored);
        walkOptions = new EzaWalkOptions(filter, settings.Sort) { Level = settings.Level, FollowSymlinks = settings.FollowSymlinks, ReversesTies = !host.Windows };
        listedEntries = new EzaListedEntries(settings.Render.Names, !settings.Dereference, host.LinkTargets, disk.IdentityOf, host.Windows);
        code = new CodeCounter(host.Metadata, host.ReadEnvironmentVariable, settings.Render.Colours?.Theme, host.Windows, cancellation);
    }

    /// <summary>Lists the FILE arguments.</summary>
    /// <param name="paths">The FILE arguments, as given.</param>
    /// <returns>0, or 2 when a FILE could not be read.</returns>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public int Write(IReadOnlyList<string> paths)
    {
        List<EzaArgument> arguments = [];
        foreach (string path in paths)
        {
            cancellation.ThrowIfCancellationRequested();
            if (Read(path) is { } argument)
            {
                arguments.Add(argument);
            }
        }

        WriteArguments(arguments);
        return arguments.Count == paths.Count ? SnipExitCodes.Success : MissingFileExitCode;
    }

    private EzaArgument? Read(string path)
    {
        EntryMetadata metadata;
        try
        {
            metadata = entryReader.Read(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            error.Write(EzaFileError.Line(path, exception, host.Windows));
            return null;
        }

        (string parent, string fileName) = EzaPathText.Split(path, host.Windows);
        EzaEntry entry = new(EzaPathText.Shown(fileName, host.Windows), metadata) { NameInDirectory = fileName, LinksToDirectory = metadata.Kind == EntryKind.Symlink && SystemLinkTargetMetadataReader.LeadsToDirectory(path) };
        return new EzaArgument(path, EzaPathText.Shown(parent, host.Windows), entry);
    }

    private void WriteArguments(IReadOnlyList<EzaArgument> arguments)
    {
        if (settings.CodeTable is CodeMode mode)
        {
            WriteCodeTable(arguments, mode);
            return;
        }

        git.Open([.. arguments.Select(argument => argument.Path)]);
        if (settings.Tree)
        {
            WriteTrees(arguments);
        }
        else
        {
            WriteListings(arguments);
        }
    }

    // Measured: with no FILE that could be read (none named on standard input included) nothing is printed, not even that there is no code.
    private void WriteCodeTable(IReadOnlyList<EzaArgument> arguments, CodeMode mode)
    {
        if (arguments.Count > 0)
        {
            output.Write(code.Table([.. arguments.Select(argument => argument.Path)], mode));
        }
    }

    private void WriteTrees(IReadOnlyList<EzaArgument> arguments)
    {
        IReadOnlyList<EzaArgument> roots = Sorted([.. arguments.Where(argument => !IsIgnored(argument.Entry) && !(settings.Filter.OnlyFiles && argument.Entry.IsDirectory))]);
        EzaTreeWalker walker = new(source, walkOptions);
        List<EzaRow> rows = [];
        foreach (EzaArgument argument in roots)
        {
            IReadOnlyList<TreeLine> lines = walker.Walk(argument.Path, argument.Entry);
            rows.AddRange(lines.Select((line, index) => TreeRow(argument, line, line.ReadFailure is not null || (index + 1 < lines.Count && lines[index + 1].Depth > line.Depth))));
        }

        WriteTable(rows, [.. roots.Select(argument => argument.Path)]);
    }

    private EzaRow TreeRow(EzaArgument argument, TreeLine line, bool hasEntriesBelow)
    {
        EzaRow row = line.Depth == 0 ? BareArgumentRow(argument) : BranchRow(line);
        EzaRow detailed = details.AddTo(row, line.Path, line.Branches, hasEntriesBelow);
        return line.ReadFailure is { } failure
            ? details.AddReadFailure(detailed, line.Branches, EzaFileError.Describe(failure, host.Windows))
            : detailed;
    }

    private EzaRow BranchRow(TreeLine line)
    {
        ListedEntry listed = Listed(line.Entry, line.Path);
        return RowOf(listed with { Name = listed.Name with { Branches = line.Branches } }, line.Path);
    }

    private void WriteListings(IReadOnlyList<EzaArgument> arguments)
    {
        IReadOnlyList<EzaArgument> files = Sorted([.. arguments.Where(argument => !filter.ListsContentsOf(argument.Entry) && !IsIgnored(argument.Entry))]);
        WriteTable([.. files.Select(ArgumentRow)], [.. files.Select(file => file.Path)]);
        bool wroteOutput = files.Count > 0;
        bool headsArguments = arguments.Count > 1;
        EzaRecursionWalker walker = new(source, walkOptions);
        foreach (EzaArgument directory in arguments.Where(argument => filter.ListsContentsOf(argument.Entry)))
        {
            IReadOnlyList<RecursionSection> sections = settings.Recurse ? walker.Walk(directory.Path) : [walker.ListArgument(directory.Path)];
            foreach (RecursionSection section in sections)
            {
                wroteOutput |= WriteSection(section, wroteOutput, section.Depth > 0 || headsArguments);
            }
        }

        failures.LeaveTo(EzaReadFailures.AboveArguments);
    }

    private bool WriteSection(RecursionSection section, bool afterOutput, bool headed)
    {
        failures.LeaveTo(section.Depth);
        if (section.ReadFailure is { } failure)
        {
            failures.Report(section.DirectoryPath, section.Depth, failure);
            return false;
        }

        WriteHeading(section.DirectoryPath, afterOutput, headed);
        WriteTable(SectionRows(section), [section.DirectoryPath]);
        return true;
    }

    private void WriteTable(IReadOnlyList<EzaRow> rows, IReadOnlyList<string> paths) =>
        output.Write(new EzaRowRenderer(git.RenderSettingsFor(paths), host.Time).Render(WithCode(rows, paths)));

    private void WriteHeading(string directoryPath, bool afterOutput, bool headed)
    {
        if (headed)
        {
            output.Write((afterOutput ? "\n" : string.Empty) + NameQuoting.Apply(EzaPathText.Shown(directoryPath, host.Windows), settings.Render.Names.Quote, settings.Render.Names.OutputIsTerminal) + ":\n");
        }
    }

    private bool IsIgnored(EzaEntry entry) => settings.Filter.IgnoreGlobs.Any(glob => glob.IsMatch(entry.Name));

    private IReadOnlyList<EzaArgument> Sorted(IReadOnlyList<EzaArgument> arguments)
    {
        List<EzaArgument> remaining = [.. arguments];
        List<EzaArgument> sorted = [];
        foreach (EzaEntry entry in EzaEntrySorter.Sort(arguments.Select(argument => argument.Entry), settings.Sort))
        {
            EzaArgument argument = remaining.First(candidate => ReferenceEquals(candidate.Entry, entry));
            remaining.Remove(argument);
            sorted.Add(argument);
        }

        return sorted;
    }

    private List<EzaRow> SectionRows(RecursionSection section)
    {
        List<EzaRow> rows = [.. section.Entries.Select(entry => Row(entry, EzaChildPath.Join(section.DirectoryPath, entry.NameInDirectory)))];
        if (!filter.ListsDotAndDotDot)
        {
            return rows;
        }

        EzaRow[] dots = [.. DotRow(".", section.DirectoryPath), .. DotRow("..", EzaChildPath.Join(section.DirectoryPath, ".."))];
        return settings.Sort.Reverse ? [.. rows, .. dots.Reverse()] : [.. dots, .. rows];
    }

    private IReadOnlyList<EzaRow> WithCode(IReadOnlyList<EzaRow> rows, IReadOnlyList<string> countedPaths)
    {
        if (settings.CodeColumns is null)
        {
            return rows;
        }

        long total = settings.CodeColumns == CodeMode.Lines ? 0 : code.TotalCode(countedPaths);
        return [.. rows.Select(row => row with { Entry = WithCode(row, total) })];
    }

    private ListedEntry WithCode(EzaRow row, long total)
    {
        CodeCells cells = code.Cells(row.FullPath, total);
        return row.Entry with { Language = cells.Language, CodeLines = cells.Lines, CodePercent = cells.Percent };
    }

    // Measured: . is the link itself in a directory reached through one, and a relative link is filtered as one that leads nowhere (ADR-0443).
    private EzaRow[] DotRow(string name, string path)
    {
        EzaEntry entry = new(name, entryReader.ReadListed(path, EntryKind.Directory));
        return filter.PrintsDotEntry(entry) ? [Row(entry, path)] : [];
    }

    private EzaRow Row(EzaEntry entry, string path) => details.AddTo(RowOf(Listed(entry, path), path), path);

    private static EzaRow RowOf(ListedEntry entry, string path) => new(entry) { FullPath = PathFiles.FullPath(path) };

    private ListedEntry Listed(EzaEntry entry, string path) => git.WithCells(listedEntries.Create(entry, path), entry, path);

    private EzaRow ArgumentRow(EzaArgument argument) => details.AddTo(BareArgumentRow(argument), argument.Path);

    private EzaRow BareArgumentRow(EzaArgument argument)
    {
        ListedEntry listed = Listed(argument.Entry, argument.Path);
        string parent = settings.Render.Names.Absolute == AbsoluteMode.Off ? QuotedParent(argument.Parent) : string.Empty;
        return RowOf(listed with { Name = listed.Name with { Parent = parent } }, argument.Path);
    }

    // Measured: the parent is quoted apart from the name ('sp ace'\'y z.txt'), whole even around a Nix store hash, and so is a
    // heading ('sp ace':), whose hashes --short-nix leaves alone.
    private string QuotedParent(string parent)
    {
        if (parent.Length == 0)
        {
            return parent;
        }

        NameSettings names = settings.Render.Names;
        return NameQuoting.QuoteUnescaped(names.ShortNix ? NixStoreName.Shorten(parent[..^1]) : parent[..^1], names.Quote) + parent[^1];
    }
}
