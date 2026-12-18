namespace Snip.Jq.Evaluator.Modules;

/// <summary>What <see cref="IJqModuleFiles.Read"/> read: the file's bytes, or why it could not be opened.</summary>
public sealed class JqModuleFileContent
{
    private JqModuleFileContent(byte[]? bytes, string? openFailure)
    {
        Bytes = bytes;
        OpenFailure = openFailure;
    }

    /// <summary>Gets the file's bytes, or <see langword="null"/> when it could not be opened.</summary>
    public byte[]? Bytes { get; }

    /// <summary>
    /// Gets why the file could not be opened, as jq's <c>jv_load_file</c> words it (on Windows a directory is
    /// <c>Permission denied</c>, elsewhere <c>It's a directory</c>), or <see langword="null"/> when it was read.
    /// </summary>
    public string? OpenFailure { get; }

    /// <summary>Makes the content of a file that was read.</summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <returns>The content.</returns>
    public static JqModuleFileContent FromBytes(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        return new JqModuleFileContent(bytes, null);
    }

    /// <summary>Makes the content of a file that could not be opened.</summary>
    /// <param name="reason">Why, as <c>strerror</c> words it.</param>
    /// <returns>The content.</returns>
    public static JqModuleFileContent FromOpenFailure(string reason)
    {
        ArgumentNullException.ThrowIfNull(reason);
        return new JqModuleFileContent(null, reason);
    }
}
