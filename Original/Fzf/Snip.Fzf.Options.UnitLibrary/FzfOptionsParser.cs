namespace Snip.Fzf.Options;

/// <summary>
/// Parses fzf 0.76.0's options: the <c>FZF_DEFAULT_OPTS_FILE</c> file, then <c>FZF_DEFAULT_OPTS</c>,
/// then the command line, each later option overriding an earlier one.
/// </summary>
public static class FzfOptionsParser
{
    /// <summary>The environment variable holding default options.</summary>
    public const string DefaultOptionsVariable = "FZF_DEFAULT_OPTS";

    /// <summary>The environment variable naming a file of default options.</summary>
    public const string DefaultOptionsFileVariable = "FZF_DEFAULT_OPTS_FILE";

    /// <summary>The environment variable that turns <c>--ambidouble</c> on when it is <c>1</c>.</summary>
    public const string AmbiguousWidthVariable = "RUNEWIDTH_EASTASIAN";

    /// <summary>Parses the default options and <paramref name="arguments"/>.</summary>
    /// <param name="arguments">The command-line arguments after the command name.</param>
    /// <param name="readEnvironmentVariable">Gives an environment variable's value, or <see langword="null"/> when it is unset.</param>
    /// <param name="readDefaultOptionsFile">Reads the file <c>FZF_DEFAULT_OPTS_FILE</c> names.</param>
    /// <returns>The options, or fzf's error message (fzf then exits <see cref="FzfOptionsParseResult.ErrorExitCode"/>).</returns>
    /// <remarks><c>--walker-root</c> takes the next arguments that name directories on the real file system.</remarks>
    public static FzfOptionsParseResult Parse(
        IReadOnlyList<string> arguments,
        Func<string, string?> readEnvironmentVariable,
        Func<string, FzfDefaultOptionsFile> readDefaultOptionsFile) =>
        Parse(arguments, readEnvironmentVariable, readDefaultOptionsFile, Directory.Exists);

    /// <summary>Parses the default options and <paramref name="arguments"/>.</summary>
    /// <param name="arguments">The command-line arguments after the command name.</param>
    /// <param name="readEnvironmentVariable">Gives an environment variable's value, or <see langword="null"/> when it is unset.</param>
    /// <param name="readDefaultOptionsFile">Reads the file <c>FZF_DEFAULT_OPTS_FILE</c> names.</param>
    /// <param name="directoryExists">Whether a path names a directory; <c>--walker-root</c> takes the next arguments that do.</param>
    /// <returns>The options, or fzf's error message (fzf then exits <see cref="FzfOptionsParseResult.ErrorExitCode"/>).</returns>
    public static FzfOptionsParseResult Parse(
        IReadOnlyList<string> arguments,
        Func<string, string?> readEnvironmentVariable,
        Func<string, FzfDefaultOptionsFile> readDefaultOptionsFile,
        Func<string, bool> directoryExists)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(readEnvironmentVariable);
        ArgumentNullException.ThrowIfNull(readDefaultOptionsFile);
        ArgumentNullException.ThrowIfNull(directoryExists);
        string prefix = string.Empty;
        try
        {
            FzfOptions options = FzfOptions.Default with { Ambidouble = readEnvironmentVariable(AmbiguousWidthVariable) == "1" };
            string? path = readEnvironmentVariable(DefaultOptionsFileVariable);
            if (!string.IsNullOrEmpty(path))
            {
                prefix = $"${DefaultOptionsFileVariable}: ";
                string text = ReadFile(path, readDefaultOptionsFile);
                prefix = $"{path}: ";
                options = FzfArgumentReader.Apply(options, SplitWords(text), directoryExists);
            }

            prefix = $"${DefaultOptionsVariable}: ";
            options = FzfArgumentReader.Apply(options, SplitWords(readEnvironmentVariable(DefaultOptionsVariable) ?? string.Empty), directoryExists);
            prefix = string.Empty;
            return new FzfOptionsParseResult(FzfCombinedOptionChecks.Check(FzfArgumentReader.Apply(options, arguments, directoryExists)), null);
        }
        catch (FzfOptionsException error)
        {
            return new FzfOptionsParseResult(null, prefix + error.Message);
        }
    }

    private static string ReadFile(string path, Func<string, FzfDefaultOptionsFile> readDefaultOptionsFile)
    {
        FzfDefaultOptionsFile file = readDefaultOptionsFile(path);
        return file.Text ?? throw new FzfOptionsException($"open {path}: {file.Error}");
    }

    private static IReadOnlyList<string> SplitWords(string text) =>
        FzfShellWordsParser.Parse(text, skipsComments: true) ?? throw new FzfOptionsException("invalid command line string");
}
