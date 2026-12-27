using System.Globalization;
using Snip.Eza.Git.Files;
using Snip.Eza.Git.Objects;
using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Git.Configuration;

/// <summary>
/// The settings of one or more git configuration files, the last of which wins. Nothing a setting names is ever run:
/// <c>core.fsmonitor</c>, hooks and filters are only text here. A file's <c>include.path</c> is read where it stands, and so is
/// <c>includeIf.&lt;condition&gt;.path</c> when its <see cref="GitIncludeCondition"/> holds.
/// </summary>
internal sealed class GitConfiguration
{
    private const int MaximumIncludeDepth = 10;
    private const int MaximumFileCount = 100;
    private static readonly HashSet<string> OnValues = new(["true", "yes", "on"], StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> OffValues = new(["", "false", "no", "off"], StringComparer.OrdinalIgnoreCase);
    private readonly List<GitConfigurationEntry> entries = [];
    private readonly string? home;
    private readonly GitIncludeCondition condition;
    private int fileCount;

    private GitConfiguration(GitRepositoryLocation? repository, string? home)
    {
        this.home = home;
        condition = new GitIncludeCondition(repository, home);
    }

    /// <summary>
    /// Reads files and those they include, outside any repository, so that no <c>includeIf</c> condition holds. As in eza, a path that holds no readable regular file is passed over: nothing, a
    /// directory, a pipe, a device or a file that may not be read.
    /// </summary>
    /// <param name="paths">The files' full paths, the first overridden by the next.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="InvalidDataException">A file is malformed, or they nest more than ten deep or are more than a hundred.</exception>
    public static GitConfiguration Read(params IEnumerable<string> paths) => ReadFor(null, null, paths);

    /// <summary>
    /// As <see cref="Read"/>, for a repository, whose <c>includeIf</c> sections are followed when their condition holds, and with
    /// an included path that starts with <c>~/</c> starting in the home directory.
    /// </summary>
    /// <param name="repository">The repository, or <see langword="null"/> for none.</param>
    /// <param name="home">The home directory, or <see langword="null"/> when it is not known.</param>
    /// <param name="paths">The files' full paths, the first overridden by the next.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="InvalidDataException">As for <see cref="Read"/>.</exception>
    public static GitConfiguration ReadFor(GitRepositoryLocation? repository, string? home, IEnumerable<string> paths)
    {
        GitConfiguration configuration = new(repository, home);
        foreach (string path in paths)
        {
            configuration.AddFile(path, depth: 0);
        }

        return configuration;
    }

    /// <summary>Returns a path of a setting with a leading <c>~</c> replaced by the home directory.</summary>
    /// <param name="path">The path as written.</param>
    /// <param name="home">The home directory, or <see langword="null"/> when it is not known.</param>
    /// <returns>The path.</returns>
    public static string ExpandHome(string path, string? home) =>
        home is not null && (path == "~" || path.StartsWith("~/", StringComparison.Ordinal)) ? home + path[1..] : path;

    /// <summary>Returns a setting's last value.</summary>
    /// <param name="section">The section's name in lower case.</param>
    /// <param name="subsection">The subsection's name, or empty.</param>
    /// <param name="name">The setting's name in lower case.</param>
    /// <returns>The setting, or <see langword="null"/> when no file has it.</returns>
    public GitConfigurationEntry? Find(string section, string subsection, string name) =>
        entries.FindLast(entry => entry.Section == section && entry.Subsection == subsection && entry.Name == name);

    /// <summary>Returns the names of a section's settings.</summary>
    /// <param name="section">The section's name in lower case.</param>
    /// <returns>The names, in lower case.</returns>
    public IEnumerable<string> NamesIn(string section) => entries.Where(entry => entry.Section == section).Select(entry => entry.Name);

    /// <summary>Returns a true or false setting.</summary>
    /// <param name="section">The section's name in lower case.</param>
    /// <param name="name">The setting's name in lower case.</param>
    /// <param name="defaultValue">The answer when no file has the setting.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidDataException">The value is neither true nor false.</exception>
    public bool IsOn(string section, string name, bool defaultValue) =>
        Find(section, string.Empty, name) is { } entry ? IsOn(entry) : defaultValue;

    private static bool IsOn(GitConfigurationEntry entry)
    {
        string value = entry.Value ?? "true";
        if (OnValues.Contains(value) || OffValues.Contains(value))
        {
            return OnValues.Contains(value);
        }

        return long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number)
            ? number != 0
            : throw new InvalidDataException($"The git setting {entry.Section}.{entry.Name} is neither true nor false.");
    }

    private static string ReadOrEmpty(string path)
    {
        try
        {
            string? text = SystemRegularFile.Exists(path) ? GitFileReader.ReadSmallText(path) : null;
            return text ?? string.Empty;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return string.Empty;
        }
    }

    private string? IncludedBy(GitConfigurationEntry entry, string path) =>
        entry.Name == "path" && entry.Value is string included && IsInclude(entry, path)
            ? GitPathInRepository.Resolve(Path.GetDirectoryName(path)!, ExpandHome(included, home))
            : null;

    // Measured: [include "x"] includes nothing.
    private bool IsInclude(GitConfigurationEntry entry, string path) =>
        entry.Section switch
        {
            "include" => entry.Subsection.Length == 0,
            "includeif" => condition.Holds(entry.Subsection, path),
            _ => false,
        };

    private void AddFile(string path, int depth)
    {
        fileCount++;
        if (depth >= MaximumIncludeDepth || fileCount > MaximumFileCount)
        {
            throw new InvalidDataException($"Git configuration files nest more than {MaximumIncludeDepth} deep or are more than {MaximumFileCount}.");
        }

        foreach (GitConfigurationEntry entry in GitConfigurationParser.Parse(ReadOrEmpty(path)))
        {
            entries.Add(entry);
            if (IncludedBy(entry, path) is string includedPath)
            {
                AddFile(includedPath, depth + 1);
            }
        }
    }
}
