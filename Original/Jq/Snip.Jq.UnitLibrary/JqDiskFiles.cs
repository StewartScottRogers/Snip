using Snip.Cancellation;
using Snip.Jq.Evaluator.Modules;
using Snip.Jq.Json.Reading;
using Snip.Jq.Options;

namespace Snip.Jq;

/// <summary>
/// The real disk, as jq-1.8.2 reads it: on Windows in text mode (CR LF becomes LF, Ctrl-Z ends the file), a directory
/// cannot be opened (<c>Permission denied</c>) and paths resolve as <c>_fullpath</c> does (absolute even when missing);
/// elsewhere the bytes as they are, and a path resolves only when it exists, as <c>realpath</c> does.
/// </summary>
/// <param name="windows">Whether this is Windows.</param>
/// <param name="calls">The run's calls; opening and reading a file may wait.</param>
internal sealed class JqDiskFiles(bool windows, CancellableCalls calls) : IJqFiles
{
    private const string NoSuchFile = "No such file or directory";

    /// <inheritdoc/>
    public bool Exists(string path) => File.Exists(path) || Directory.Exists(path);

    /// <inheritdoc/>
    public string ResolvePath(string path) => path.Length > 0 && (windows || Exists(path)) ? Path.GetFullPath(path) : path;

    /// <inheritdoc/>
    public JqModuleFileContent Load(string path) => ReadFile(path, windows ? "Permission denied" : "It's a directory");

    /// <inheritdoc/>
    public JqInputFile OpenInput(string path)
    {
        if (Directory.Exists(path))
        {
            return new JqInputFile(null, windows ? "Permission denied" : "Is a directory");
        }

        try
        {
            // Shared with writers, as the C library's fopen shares a file: a log still being written can be read.
            // The path may name a pipe, whose other end can keep both the opening and a read waiting.
            return new JqInputFile(calls.Own(calls.Call(() => new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))), null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return new JqInputFile(null, Reason(exception));
        }
    }

    /// <inheritdoc/>
    JqModuleFileContent IJqModuleFiles.Read(string path) => Load(path);

    /// <inheritdoc/>
    JqArgumentFileContent IJqArgumentFileReader.Read(string path)
    {
        JqModuleFileContent content = Load(path);
        return content.Bytes is null ? JqArgumentFileContent.FromOpenFailure(content.OpenFailure!) : JqArgumentFileContent.FromBytes(content.Bytes);
    }

    /// <summary>Words a failure to read a file as the C library's <c>strerror</c> does.</summary>
    /// <param name="exception">What reading threw.</param>
    /// <returns>The reason.</returns>
    internal static string Reason(Exception exception) =>
        exception is FileNotFoundException or DirectoryNotFoundException or ArgumentException ? NoSuchFile : "Permission denied";

    private byte[] ReadAllBytes(string path)
    {
        if (!calls.Cancellation.CanBeCanceled)
        {
            return File.ReadAllBytes(path);
        }

        // The path may name a pipe, whose other end can keep both the opening and a read waiting.
        using Stream stream = calls.Own(calls.Call(() => File.OpenRead(path)));
        using MemoryStream bytes = new();
        stream.CopyTo(bytes);
        return bytes.ToArray();
    }

    private JqModuleFileContent ReadFile(string path, string directoryReason)
    {
        if (Directory.Exists(path))
        {
            return JqModuleFileContent.FromOpenFailure(directoryReason);
        }

        try
        {
            byte[] bytes = ReadAllBytes(path);
            return JqModuleFileContent.FromBytes(windows ? JqTextModeInput.Translate(bytes) : bytes);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return JqModuleFileContent.FromOpenFailure(Reason(exception));
        }
    }
}
