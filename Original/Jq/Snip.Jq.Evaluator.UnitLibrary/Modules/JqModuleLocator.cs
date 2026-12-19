using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Modules;

/// <summary>
/// Finds a module's file as jq-1.8.2's src/linker.c does (<c>validate_relpath</c>, <c>build_lib_search_chain</c>,
/// <c>find_lib</c>): for each directory of the search chain, <c>dir/rel.jq</c>, then <c>dir/rel/jq/main.jq</c>, then
/// <c>dir/rel/base.jq</c>, where <c>~/</c> is the home directory, <c>$ORIGIN/</c> the jq executable's directory, and a
/// relative directory starts from the importing file's directory (the program's, for the main program).
/// </summary>
internal static class JqModuleLocator
{
    private const string OriginPrefix = "$ORIGIN/";

    /// <summary>Finds a module.</summary>
    /// <param name="relativePath">The path the <c>import</c> names.</param>
    /// <param name="search">The search path: strings, anything else skipped.</param>
    /// <param name="suffix"><c>.jq</c> for a module, <c>.json</c> for data.</param>
    /// <param name="settings">The home and jq origin directories, and the files.</param>
    /// <param name="libraryOrigin">The importing file's directory, or <see langword="null"/> to leave relative directories as they are.</param>
    /// <returns>The module's path, or jq's message.</returns>
    public static JqModuleLookup Find(string relativePath, IReadOnlyList<JqValue> search, string suffix, JqModuleSettings settings, string? libraryOrigin)
    {
        string? invalid = ValidationError(relativePath);
        if (invalid is not null)
        {
            return new JqModuleLookup(null, invalid);
        }

        List<string> chain = SearchChain(search, settings, libraryOrigin, out string? expandError);
        string? found = chain.Where(directory => directory.Length > 0)
            .SelectMany(directory => Candidates(directory, relativePath, suffix))
            .Select(settings.Files.ResolvePath)
            .FirstOrDefault(settings.Files.Exists);
        string notFound = expandError is null ? $"module not found: {relativePath}" : $"module not found: {relativePath} ({expandError})";
        return found is null ? new JqModuleLookup(null, notFound) : new JqModuleLookup(found, null);
    }

    /// <summary>Gets the directory of a file's path, as C's <c>dirname</c> does for the paths the linker finds.</summary>
    /// <param name="path">The file's path.</param>
    /// <returns>The directory.</returns>
    public static string DirectoryOf(string path)
    {
        int separator = path.LastIndexOfAny(['/', '\\']);
        return separator switch
        {
            < 0 => ".",
            0 => path[..1],
            _ => path[..separator],
        };
    }

    // build_lib_search_chain: the string directories, expanded; a `~/` with no home is left out and named in the error.
    private static List<string> SearchChain(IReadOnlyList<JqValue> search, JqModuleSettings settings, string? libraryOrigin, out string? expandError)
    {
        expandError = null;
        List<string> chain = [];
        foreach (string directory in search.OfType<JqString>().Select(path => path.Value))
        {
            string? expanded = Expand(directory, settings, libraryOrigin, ref expandError);
            if (expanded is not null)
            {
                chain.Add(expanded);
            }
        }

        return chain;
    }

    private static string? ValidationError(string relativePath)
    {
        if (relativePath.Contains('\0', StringComparison.Ordinal))
        {
            return "Module path contains a NUL byte";
        }

        if (relativePath.Contains('\\', StringComparison.Ordinal))
        {
            return $"Modules must be named by relative paths using '/', not '\\' ({relativePath})";
        }

        string[] components = relativePath.Split('/');
        if (components.Contains(".."))
        {
            return $"Relative paths to modules may not traverse to parent directories ({relativePath})";
        }

        bool repeated = components.Skip(1).Where((component, index) => component == components[index]).Any();
        return repeated ? $"module names must not have equal consecutive components: {relativePath}" : null;
    }

    private static string? Expand(string directory, JqModuleSettings settings, string? libraryOrigin, ref string? expandError)
    {
        if (directory.StartsWith("~/", StringComparison.Ordinal))
        {
            if (settings.Home is null)
            {
                expandError = $"Could not expand {directory}. (Could not find home directory.)";
                return null;
            }

            directory = $"{settings.Home}/{directory[2..]}";
        }

        return Anchor(directory, settings.JqOrigin, libraryOrigin);
    }

    private static string Anchor(string directory, string jqOrigin, string? libraryOrigin)
    {
        if (directory == ".")
        {
            return directory;
        }

        if (directory.StartsWith(OriginPrefix, StringComparison.Ordinal))
        {
            return $"{jqOrigin}/{directory[OriginPrefix.Length..]}";
        }

        return libraryOrigin is not null && !Path.IsPathRooted(directory) ? $"{libraryOrigin}/{directory}" : directory;
    }

    private static IEnumerable<string> Candidates(string directory, string relativePath, string suffix)
    {
        int slash = relativePath.LastIndexOf('/');
        string baseName = slash < 0 ? relativePath : relativePath[slash..];
        yield return $"{directory}/{relativePath}{suffix}";
        yield return $"{directory}/{relativePath}/jq/main{suffix}";
        yield return $"{directory}/{relativePath}/{baseName}{suffix}";
    }
}
