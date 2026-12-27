using Snip.Eza.Git.Files;
using Snip.Eza.Git.Objects;
using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Git.Configuration;

/// <summary>
/// Finds the files of git that stand outside a repository where eza 0.23.5 finds them, as measured on Linux and on Windows.
/// The variables say where files are, so they are read for every host (ADR-0440, ADR-0466).
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>The user's <c>.gitconfig</c> is in <c>HOME</c>; on Windows also in <c>HOMEDRIVE</c>+<c>HOMEPATH</c> and then
/// <c>USERPROFILE</c>, the first that has one.</item>
/// <item><c>git/config</c> and <c>git/ignore</c> are in <c>XDG_CONFIG_HOME</c>, or else <c>.config</c> of the home directory. On Unix
/// a set <c>XDG_CONFIG_HOME</c> is the only place, and an empty one is none. On Windows the first of <c>XDG_CONFIG_HOME</c>,
/// <c>APPDATA</c>, <c>LOCALAPPDATA</c> and <c>.config</c> of each home directory that has the file counts.</item>
/// <item>The system's configuration is <c>/etc/gitconfig</c>; on Windows <c>etc/gitconfig</c> or <c>mingw64/etc/gitconfig</c>
/// of the git that <c>PATH</c> finds, and below it <c>Git/config</c> in <c>PROGRAMDATA</c>.</item>
/// </list>
/// <c>--git</c> and <c>--git-ignore</c> also heed <c>GIT_CONFIG_GLOBAL</c>, which replaces <c>.gitconfig</c>,
/// <c>GIT_CONFIG_SYSTEM</c> and <c>GIT_CONFIG_NOSYSTEM</c>, which replaces or drops the system's; <c>--code</c> heeds none of the three.
/// </remarks>
public sealed class GitUserFileSearch
{
    private readonly Func<string, string?> readVariable;
    private readonly bool windows;
    private readonly bool readsGitVariables;
    private readonly string[] homes;
    private readonly string[] configurationDirectories;
    private readonly Lazy<GitUserFiles> withoutExcludes;

    /// <summary>Initializes a search, which looks at the disk when a file is first asked for.</summary>
    /// <param name="readEnvironmentVariable">Reads the variables that say where the files are.</param>
    /// <param name="windows">Whether to look where eza's Windows build looks.</param>
    /// <param name="readsGitVariables">Whether the <c>GIT_CONFIG_</c> variables count, as they do for <c>--git</c> but not for <c>--code</c>.</param>
    public GitUserFileSearch(Func<string, string?> readEnvironmentVariable, bool windows, bool readsGitVariables)
    {
        ArgumentNullException.ThrowIfNull(readEnvironmentVariable);
        readVariable = readEnvironmentVariable;
        this.windows = windows;
        this.readsGitVariables = readsGitVariables;
        homes = [.. NotEmpty(windows ? [Variable("HOME"), DriveHome(), Variable("USERPROFILE")] : [Variable("HOME")])];
        configurationDirectories = [.. ConfigurationDirectories()];
        withoutExcludes = new(() => new GitUserFiles(null, [.. ConfigurationFiles()]) { HomeDirectory = homes.FirstOrDefault() });
    }

    /// <summary>Gets the files of every repository: the system's and the user's configuration, and no excludes file.</summary>
    public GitUserFiles WithoutExcludes => withoutExcludes.Value;

    /// <summary>Returns the files of one repository, whose configuration may name the global excludes file.</summary>
    /// <param name="repository">The repository.</param>
    /// <returns>The files.</returns>
    public GitUserFiles For(GitRepositoryLocation repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        return WithoutExcludes with { ExcludesFile = ExcludesFile(repository) };
    }

    private static IEnumerable<string> NotEmpty(IEnumerable<string?> values) => values.Where(value => !string.IsNullOrEmpty(value))!;

    private static string? FirstFile(IEnumerable<string> paths) => paths.Select(Path.GetFullPath).FirstOrDefault(File.Exists);

    // The value of GIT_CONFIG_NOSYSTEM as git reads a boolean: a word for yes, or a number that is not zero.
    private static bool IsYes(string? value) =>
        value is not null
        && (new[] { "true", "yes", "on" }.Contains(value, StringComparer.OrdinalIgnoreCase) || (long.TryParse(value, out long number) && number != 0));

    private static string? NamedFile(string named) => named.Length == 0 ? null : Path.GetFullPath(named);

    private static bool HoldsGit(string directory) => File.Exists(Path.Join(directory, "git.exe")) || File.Exists(Path.Join(directory, "git.cmd"));

    private string? Variable(string name) => readVariable(name);

    private string? GitVariable(string name) => readsGitVariables ? Variable(name) : null;

    private string? DriveHome() =>
        Variable("HOMEDRIVE") is { Length: > 0 } drive && Variable("HOMEPATH") is { Length: > 0 } path ? drive + path : null;

    private IEnumerable<string> ConfigurationDirectories()
    {
        string? named = Variable("XDG_CONFIG_HOME");
        IEnumerable<string> inHomes = homes.Select(home => Path.Join(home, ".config", "git"));
        if (windows)
        {
            return NotEmpty([named, Variable("APPDATA"), Variable("LOCALAPPDATA")]).Select(directory => Path.Join(directory, "git")).Concat(inHomes);
        }

        return named is null ? inHomes : NotEmpty([named]).Select(directory => Path.Join(directory, "git"));
    }

    // Lowest first: each file's settings override those of the ones before.
    private IEnumerable<string> ConfigurationFiles()
    {
        string? programData = windows ? NotEmpty([Variable("PROGRAMDATA")]).Select(directory => Path.Join(directory, "Git", "config")).FirstOrDefault() : null;
        string?[] files =
        [
            programData is null ? null : FirstFile([programData]),
            SystemFile(),
            FirstFile(configurationDirectories.Select(directory => Path.Join(directory, "config"))),
            GlobalFile(),
        ];
        return NotEmpty(files);
    }

    private string? GlobalFile() =>
        GitVariable("GIT_CONFIG_GLOBAL") is { Length: > 0 } named
            ? Path.GetFullPath(named)
            : FirstFile(homes.Select(home => Path.Join(home, ".gitconfig")));

    // Measured: on Unix an empty GIT_CONFIG_SYSTEM leaves no system file; on Windows it counts as not set.
    private string? SystemFile()
    {
        if (IsYes(GitVariable("GIT_CONFIG_NOSYSTEM")))
        {
            return null;
        }

        return GitVariable("GIT_CONFIG_SYSTEM") is { } named && (named.Length > 0 || !windows) ? NamedFile(named) : UsualSystemFile();
    }

    private string? UsualSystemFile() => windows ? SystemFileOfGitOnPath() : Path.GetFullPath("/etc/gitconfig");

    private string? SystemFileOfGitOnPath() =>
        InstallationOfGitOnPath() is { } installation
            ? FirstFile([Path.Join(installation, "etc", "gitconfig"), Path.Join(installation, "mingw64", "etc", "gitconfig")])
            : null;

    // The folder above the one of PATH that holds git.
    private string? InstallationOfGitOnPath()
    {
        string? git = (Variable("PATH") ?? string.Empty)
            .Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(directory => directory.Trim('"'))
            .Where(Path.IsPathFullyQualified)
            .FirstOrDefault(HoldsGit);
        return git is null ? null : Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(git));
    }

    // The last core.excludesfile of all the files counts, even an empty one; only without one is git/ignore read.
    private string? ExcludesFile(GitRepositoryLocation repository)
    {
        string? home = homes.FirstOrDefault();
        GitConfigurationEntry? setting;
        try
        {
            setting = GitConfiguration
                .ReadFor(repository, home, [.. WithoutExcludes.ConfigurationFiles, Path.Join(repository.CommonDirectory, "config")])
                .Find("core", string.Empty, "excludesfile");
        }
        catch (Exception exception) when (GitUnreadable.Is(exception))
        {
            return null;
        }

        return Readable(setting is null
            ? FirstFile(configurationDirectories.Select(directory => Path.Join(directory, "ignore")))
            : GitPathInRepository.Resolve(repository.WorkTreeDirectory, GitConfiguration.ExpandHome(setting.Value ?? string.Empty, home)));
    }

    // Measured: eza passes over an excludes file it may not read, and still shows its column. Whatever is no regular file
    // is left to the reader of ignore rules, which never opens it.
    private static string? Readable(string? path)
    {
        if (path is null || !SystemRegularFile.Exists(path))
        {
            return path;
        }

        try
        {
            File.OpenHandle(path).Dispose();
            return path;
        }
        catch (Exception exception) when (GitUnreadable.Is(exception))
        {
            return null;
        }
    }
}
