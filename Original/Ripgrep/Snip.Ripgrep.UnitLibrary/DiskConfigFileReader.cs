using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep;

/// <summary>Reads the <c>RIPGREP_CONFIG_PATH</c> file from the disk.</summary>
/// <param name="workingDirectory">The full path a relative path starts from.</param>
/// <param name="isWindows">Whether error numbers are Windows'.</param>
internal sealed class DiskConfigFileReader(string workingDirectory, bool isWindows) : IRipgrepConfigFileReader
{
    /// <inheritdoc/>
    public bool TryReadAllText(string path, out string contents, out string errorText)
    {
        contents = string.Empty;
        errorText = string.Empty;
        try
        {
            contents = RipgrepPathFiles.ReadPathText(Path.Combine(workingDirectory, path));
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            errorText = FileSystemErrorText.Describe(exception, isWindows);
            return false;
        }
    }
}
