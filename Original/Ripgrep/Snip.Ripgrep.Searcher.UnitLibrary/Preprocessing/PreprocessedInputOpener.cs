using Snip.Globset;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>
/// Chooses, for each file, the child process whose output ripgrep searches instead of the file (<c>crates/core/search.rs</c>):
/// the <c>--pre</c> preprocessor when <c>--pre-glob</c> selects the file, given the path as its argument and the file as its
/// standard input; otherwise, with <c>-z</c>, the decompressor the file's name chooses, or failing that the one its magic
/// number chooses. A decompressor that cannot be found or started leaves the file searched as it is, with a <c>--debug</c>
/// message. Standard input is never preprocessed; the caller searches it directly.
/// </summary>
public sealed class PreprocessedInputOpener
{
    /// <summary>The exit code ripgrep ends with when <c>--pre</c> cannot be found, cannot start or fails, or a decompressor fails.</summary>
    public const int FailureExitCode = 2;

    private const int HeaderLength = 8;

    private readonly IChildProcessStarter starter;
    private readonly Func<string, Stream> openFile;
    private readonly string? preprocessor;
    private readonly PreprocessorGlobs preprocessorGlobs;
    private readonly DecompressionCommands? decompression;
    private readonly List<string> debugMessages = [];

    /// <summary>Resolves the <c>--pre</c> program and the decompressors, and parses the <c>--pre-glob</c> globs.</summary>
    /// <param name="options">The options.</param>
    /// <param name="resolver">Finds each program.</param>
    /// <param name="starter">Starts each child process.</param>
    /// <param name="openFile">Opens a file to read its magic number.</param>
    /// <exception cref="ExecutableResolutionException">The <c>--pre</c> program cannot be found.</exception>
    /// <exception cref="GlobSyntaxException">A <c>--pre-glob</c> glob is not valid.</exception>
    public PreprocessedInputOpener(PreprocessingOptions options, ExecutableResolver resolver, IChildProcessStarter starter, Func<string, Stream> openFile)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(starter);
        ArgumentNullException.ThrowIfNull(openFile);
        this.starter = starter;
        this.openFile = openFile;
        if (options.Preprocessor is not null)
        {
            ExecutableResolution resolution = resolver.Resolve(options.Preprocessor);
            preprocessor = resolution.Program ?? throw new ExecutableResolutionException(resolution.Error!);
        }

        preprocessorGlobs = new PreprocessorGlobs(options.PreprocessorGlobs, options.WorkingDirectory);
        decompression = options.SearchZip ? new DecompressionCommands(resolver, debugMessages) : null;
    }

    /// <summary>The messages ripgrep prints only under <c>--debug</c>, in the order they arose.</summary>
    public IReadOnlyList<string> DebugMessages => debugMessages;

    /// <summary>Starts the child process whose output is searched in place of <paramref name="path"/>.</summary>
    /// <param name="path">The file, as the search names it.</param>
    /// <returns>The child process's output, or null to search the file as it is.</returns>
    /// <exception cref="ChildProcessFailedException">The <c>--pre</c> preprocessor could not start.</exception>
    public ChildProcessInput? Open(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (preprocessor is not null && preprocessorGlobs.Selects(path))
        {
            return StartPreprocessor(preprocessor, path);
        }

        DecompressionCommand? chosen = decompression is null ? null : ChooseDecompressor(decompression, path);
        return chosen is null ? null : StartDecompressor(chosen.For(path), path);
    }

    private DecompressionCommand? ChooseDecompressor(DecompressionCommands commands, string path) =>
        commands.ForPath(path) ?? (commands.HasMagic ? commands.ForHeader(ReadHeader(path)) : null);

    private ChildProcessInput StartPreprocessor(string program, string path)
    {
        ChildProcessCommand command = new(program, [path], path);
        string shown = command.ToRustDebugString();
        try
        {
            return new ChildProcessInput(starter.Start(command), $"preprocessor command failed: '{shown}': ");
        }
        catch (ChildProcessStartException exception)
        {
            throw new ChildProcessFailedException($"preprocessor command could not start: '{shown}': {exception.Message}");
        }
    }

    private ChildProcessInput? StartDecompressor(ChildProcessCommand command, string path)
    {
        try
        {
            return new ChildProcessInput(starter.Start(command), string.Empty);
        }
        catch (ChildProcessStartException exception)
        {
            debugMessages.Add($"{path}: error spawning command '{command.ToRustDebugString()}': {exception.Message} (falling back to uncompressed reader)");
            return null;
        }
    }

    private byte[] ReadHeader(string path)
    {
        using Stream file = openFile(path);
        byte[] header = new byte[HeaderLength];
        int length = file.ReadAtLeast(header, HeaderLength, throwOnEndOfStream: false);
        return header[..length];
    }
}
