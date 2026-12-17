namespace Snip.Miller.Options;

/// <summary>
/// Reads Miller's <c>.mlrrc</c> files into the options: <c>$MLRRC</c> alone when it names a
/// file that can be read (<c>__none__</c> reads none), else <c>$HOME/.mlrrc</c>, then
/// <c>$XDG_CONFIG_HOME/miller/mlrrc</c> (or <c>$HOME/.config/miller/mlrrc</c>), then
/// <c>./.mlrrc</c>. Each line holds one flag, its leading <c>--</c> optional; <c>#</c>
/// starts a comment; a <c>[name]</c> line starts a section that only <c>--profile name</c> reads.
/// </summary>
internal sealed class MillerRcLoader(MillerOptions options, string profileName, MillerOptionSeams seams)
{
    private static readonly HashSet<string> RefusedFlags = new(StringComparer.Ordinal)
    {
        "--prepipe", "--prepipex", "--load", "--mload", "--profile", "-P",
    };

    private readonly List<string> loadedPaths = [];
    private bool foundProfile;

    /// <summary>Loads the <c>.mlrrc</c> files, giving the whole error message on failure.</summary>
    public string? Load()
    {
        string? mlrrc = Environment("MLRRC");
        if (mlrrc == "__none__")
        {
            return profileName == ""
                ? null
                : $"mlr: --profile \"{profileName}\" was specified, but .mlrrc processing is disabled since the MLRRC environment variable is set to \"__none__\"";
        }

        (bool loaded, string? error) = mlrrc is null ? (false, null) : TryLoad(mlrrc);
        return (loaded ? error : LoadDefaultPaths()) ?? CheckProfileFound();
    }

    private string? LoadDefaultPaths()
    {
        foreach (string path in DefaultPaths())
        {
            (_, string? error) = TryLoad(path);
            if (error is not null)
            {
                return error;
            }
        }

        return null;
    }

    private IEnumerable<string> DefaultPaths()
    {
        string? home = Environment("HOME");
        string? xdgConfigHome = Environment("XDG_CONFIG_HOME") ?? Under(home, "/.config");
        return new[] { Under(home, "/.mlrrc"), Under(xdgConfigHome, "/miller/mlrrc"), "./.mlrrc" }.OfType<string>();
    }

    private static string? Under(string? directory, string relative) => directory is null ? null : directory + relative;

    private string? Environment(string name)
    {
        string? value = seams.ReadEnvironmentVariable(name);
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private string? CheckProfileFound()
    {
        if (profileName == "" || foundProfile)
        {
            return null;
        }

        return loadedPaths.Count == 0
            ? $"mlr: --profile \"{profileName}\" was specified, but no .mlrrc file was found"
            : $"mlr: --profile \"{profileName}\" was specified, but no [{profileName}] section was found in {string.Join(", ", loadedPaths)}";
    }

    private (bool Loaded, string? Error) TryLoad(string path)
    {
        MillerFileRead read = seams.ReadFile(path);
        if (read.Contents is null)
        {
            return (false, null);
        }

        loadedPaths.Add(path);
        string section = "";
        int lineNumber = 0;
        foreach (string line in MillerLines.CompleteLines(read.Contents))
        {
            lineNumber++;
            string? error = ReadLine(line, ref section);
            if (error is not null)
            {
                return (true, error == "" ? $"mlr: parse error at file \"{path}\" line {lineNumber}: {line}" : error);
            }
        }

        return (true, null);
    }

    /// <summary>Reads one line: <see langword="null"/> when fine, the empty string for a parse error, else an error message.</summary>
    private string? ReadLine(string line, ref string section)
    {
        int comment = line.IndexOf('#', StringComparison.Ordinal);
        string stripped = (comment < 0 ? line : line[..comment]).Trim();
        if (stripped == "")
        {
            return null;
        }

        if (stripped.StartsWith('['))
        {
            return ReadSectionHeader(stripped, ref section);
        }

        return section != "" && section != profileName ? null : ReadFlag(stripped);
    }

    private string? ReadSectionHeader(string stripped, ref string section)
    {
        string name = stripped.EndsWith(']') ? stripped[1..^1].Trim() : "";
        if (name == "" || name.Contains('[', StringComparison.Ordinal) || name.Contains(']', StringComparison.Ordinal))
        {
            return "";
        }

        section = name;
        foundProfile |= profileName != "" && name == profileName;
        return null;
    }

    private string? ReadFlag(string stripped)
    {
        string line = stripped.StartsWith('-') ? stripped : "--" + stripped;
        string[] fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (RefusedFlags.Contains(fields[0]))
        {
            return "";
        }

        MillerFlagResult? result = MillerFlagTable.TryParse(new MillerFlagInput(fields, 0, options, seams.ReadFile));
        return result is null ? "" : result.ErrorMessage;
    }
}
