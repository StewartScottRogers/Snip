using Snip.UserSettings;

namespace Snip.Miller.Options;

/// <summary>
/// Reads Miller's <c>.mlrrc</c> files into the options: <c>$MLRRC</c> alone when it names a
/// file that can be read (<c>__none__</c> reads none), else <c>$HOME/.mlrrc</c>, then
/// <c>$XDG_CONFIG_HOME/miller/mlrrc</c> (or <c>$HOME/.config/miller/mlrrc</c>), then
/// <c>./.mlrrc</c>. One that cannot be opened is passed over; one that opens but cannot be read, such as a folder, is an error. Each line holds one flag, its leading <c>--</c> optional; <c>#</c>
/// starts a comment; a <c>[name]</c> line starts a section that only <c>--profile name</c> reads.
/// A flag that asks for information, such as <c>list-color-names</c>, stops the run there as
/// it would on the command line (measured: mlr prints the colour names and exits 0).
/// None is read where the user's settings are ignored (ADR-0440).
/// </summary>
internal sealed class MillerRcLoader(MillerOptions options, string profileName, MillerOptionSeams seams)
{
    private static readonly HashSet<string> RefusedFlags = new(StringComparer.Ordinal)
    {
        "--prepipe", "--prepipex", "--load", "--mload", "--profile", "-P",
    };

    /// <summary>What a line that is not a flag, a comment or a section header gives, before its place is known.</summary>
    private static readonly MillerFlagResult ParseError = MillerFlagResult.Error("");

    private readonly List<string> loadedPaths = [];
    private bool foundProfile;

    /// <summary>
    /// Loads the <c>.mlrrc</c> files: <see langword="null"/> when every line was applied, else
    /// the error (its whole message) or the request for information that stops the run.
    /// </summary>
    public MillerFlagResult? Load()
    {
        if (UserSettingsGate.IsIgnoring)
        {
            return RefuseProfile(".mlrrc files are not read here");
        }

        string? mlrrc = Environment("MLRRC");
        if (mlrrc == "__none__")
        {
            return RefuseProfile(".mlrrc processing is disabled since the MLRRC environment variable is set to \"__none__\"");
        }

        (bool loaded, MillerFlagResult? stop) = mlrrc is null ? (false, null) : TryLoad(mlrrc);
        return (loaded ? stop : LoadDefaultPaths()) ?? CheckProfileFound();
    }

    /// <summary>The error of a <c>--profile</c> where no file is read, or <see langword="null"/> without one.</summary>
    private MillerFlagResult? RefuseProfile(string reason) =>
        profileName == "" ? null : MillerFlagResult.Error($"mlr: --profile \"{profileName}\" was specified, but {reason}");

    private MillerFlagResult? LoadDefaultPaths()
    {
        foreach (string path in DefaultPaths())
        {
            (_, MillerFlagResult? stop) = TryLoad(path);
            if (stop is not null)
            {
                return stop;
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

    private MillerFlagResult? CheckProfileFound()
    {
        if (profileName == "" || foundProfile)
        {
            return null;
        }

        return MillerFlagResult.Error(loadedPaths.Count == 0
            ? $"mlr: --profile \"{profileName}\" was specified, but no .mlrrc file was found"
            : $"mlr: --profile \"{profileName}\" was specified, but no [{profileName}] section was found in {string.Join(", ", loadedPaths)}");
    }

    private (bool Loaded, MillerFlagResult? Stop) TryLoad(string path)
    {
        MillerFileRead read = seams.ReadFile(path);
        if (read.Contents is null)
        {
            return read.WasOpened ? (true, MillerFlagResult.Error($"mlr: {read.ErrorText}")) : (false, null);
        }

        loadedPaths.Add(path);
        string section = "";
        int lineNumber = 0;
        foreach (string line in MillerLines.CompleteLines(read.Contents))
        {
            lineNumber++;
            MillerFlagResult? stop = ReadLine(line, ref section);
            if (stop is not null)
            {
                return (true, ReferenceEquals(stop, ParseError) ? MillerFlagResult.Error($"mlr: parse error at file \"{path}\" line {lineNumber}: {line}") : stop);
            }
        }

        return (true, null);
    }

    /// <summary>Reads one line: <see langword="null"/> when fine, <see cref="ParseError"/>, or the flag's error or request for information.</summary>
    private MillerFlagResult? ReadLine(string line, ref string section)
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

    private MillerFlagResult? ReadSectionHeader(string stripped, ref string section)
    {
        string name = stripped.EndsWith(']') ? stripped[1..^1].Trim() : "";
        if (name == "" || name.Contains('[', StringComparison.Ordinal) || name.Contains(']', StringComparison.Ordinal))
        {
            return ParseError;
        }

        section = name;
        foundProfile |= profileName != "" && name == profileName;
        return null;
    }

    private MillerFlagResult? ReadFlag(string stripped)
    {
        string line = stripped.StartsWith('-') ? stripped : "--" + stripped;
        string[] fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (RefusedFlags.Contains(fields[0]))
        {
            return ParseError;
        }

        MillerFlagResult? result = MillerFlagTable.TryParse(new MillerFlagInput(fields, 0, options, seams.ReadFile));
        if (result is null)
        {
            return ParseError;
        }

        return result.Continues ? null : result;
    }
}
