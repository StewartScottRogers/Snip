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

    // Where ripgrep's source prints that a decompressor chosen by the file's name, or by its magic number, did not start.
    private const int NotStartedByNameLine = 259;
    private const int NotStartedByMagicLine = 306;

    private readonly IChildProcessStarter starter;
    private readonly Func<string, Stream> openFile;
    private readonly string? preprocessor;
    private readonly PreprocessorGlobs preprocessorGlobs;
    private readonly DecompressionCommands? decompression;
    private readonly Action<PreprocessingDebugMessage> reportDebugMessage;

    /// <summary>Resolves the <c>--pre</c> program and the decompressors, and parses the <c>--pre-glob</c> globs.</summary>
    /// <param name="options">The options.</param>
    /// <param name="resolver">Finds each program.</param>
    /// <param name="starter">Starts each child process.</param>
    /// <param name="openFile">Opens a file to read its magic number.</param>
    /// <param name="reportDebugMessage">Receives the messages ripgrep prints only under <c>--debug</c>, as they arise; null to drop them.</param>
    /// <exception cref="ExecutableResolutionException">The <c>--pre</c> program cannot be found.</exception>
    /// <exception cref="GlobSyntaxException">A <c>--pre-glob</c> glob is not valid.</exception>
    public PreprocessedInputOpener(PreprocessingOptions options, ExecutableResolver resolver, IChildProcessStarter starter, Func<string, Stream> openFile, Action<PreprocessingDebugMessage>? reportDebugMessage = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(starter);
        ArgumentNullException.ThrowIfNull(openFile);
        this.starter = starter;
        this.openFile = openFile;
        this.reportDebugMessage = reportDebugMessage ?? (_ => { });
        if (options.Preprocessor is not null)
        {
            ExecutableResolution resolution = resolver.Resolve(options.Preprocessor);
            preprocessor = resolution.Program ?? throw new ExecutableResolutionException(resolution.Error!);
        }

        preprocessorGlobs = new PreprocessorGlobs(options.PreprocessorGlobs, options.WorkingDirectory, options.IsWindows);
        decompression = options.SearchZip ? new DecompressionCommands(resolver, this.reportDebugMessage) : null;
    }

    /// <summary>Starts the child process whose output is searched in place of <paramref name="path"/>.</summary>
    /// <param name="path">The file, as the search names it.</param>
    /// <param name="readPath">
    /// The path the file is read by, for the preprocessor's standard input and the magic number, when it is not <paramref name="path"/>.
    /// </param>
    /// <returns>The child process's output, or null to search the file as it is.</returns>
    /// <exception cref="ChildProcessFailedException">The <c>--pre</c> preprocessor could not start.</exception>
    public ChildProcessInput? Open(string path, string? readPath = null)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (preprocessor is not null && preprocessorGlobs.Selects(path))
        {
            return StartPreprocessor(preprocessor, path, readPath ?? path);
        }

        return decompression is null ? null : Decompress(decompression, path, readPath ?? path);
    }

    private ChildProcessInput? Decompress(DecompressionCommands commands, string path, string readPath)
    {
        if (commands.ForPath(path) is DecompressionCommand named)
        {
            return StartDecompressor(named.For(path), path, NotStartedByNameLine);
        }

        DecompressionCommand? sniffed = commands.HasMagic ? commands.ForHeader(ReadHeader(readPath)) : null;
        return sniffed is null ? null : StartDecompressor(sniffed.For(path), path, NotStartedByMagicLine);
    }

    private ChildProcessInput StartPreprocessor(string program, string path, string readPath)
    {
        ChildProcessCommand command = new(program, [path], readPath);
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

    private ChildProcessInput? StartDecompressor(ChildProcessCommand command, string path, int sourceLine)
    {
        try
        {
            return new ChildProcessInput(starter.Start(command), string.Empty);
        }
        catch (ChildProcessStartException exception) when (exception.IsAlwaysAnError)
        {
            throw new ChildProcessFailedException($"decompression command could not start: '{command.ToRustDebugString()}': {exception.Message}");
        }
        catch (ChildProcessStartException exception)
        {
            reportDebugMessage(new PreprocessingDebugMessage(
                sourceLine, $"{path}: error spawning command '{command.ToRustDebugString()}': {exception.Message} (falling back to uncompressed reader)"));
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
