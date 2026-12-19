using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;

namespace Snip.Csvkit.In2csv;

/// <summary>Files in2csv opens in binary mode (<c>open(path, 'rb')</c>), with the <c>OSError</c> Python raises for one it cannot open.</summary>
internal static class In2csvFiles
{
    /// <summary>Reads every byte of the file.</summary>
    /// <param name="path">The file's path.</param>
    /// <param name="openFile">Opens a file for reading.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="PythonException"><c>FileNotFoundError</c>, <c>IsADirectoryError</c> or <c>PermissionError</c>.</exception>
    public static byte[] ReadAllBytes(string path, Func<string, Stream> openFile)
    {
        try
        {
            using Stream stream = openFile(path);
            using MemoryStream buffer = new();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new PythonException("FileNotFoundError", $"[Errno 2] No such file or directory: {PythonStrings.Repr(path)}");
        }
        catch (UnauthorizedAccessException)
        {
            throw Directory.Exists(path)
                ? new PythonException("IsADirectoryError", $"[Errno 21] Is a directory: {PythonStrings.Repr(path)}")
                : new PythonException("PermissionError", $"[Errno 13] Permission denied: {PythonStrings.Repr(path)}");
        }
    }

    /// <summary>Reads every byte of the file, or returns <see langword="null"/> when it does not exist (a glob that finds nothing).</summary>
    /// <param name="path">The file's path.</param>
    /// <param name="openFile">Opens a file for reading.</param>
    /// <returns>The bytes, or <see langword="null"/>.</returns>
    public static byte[]? ReadIfPresent(string path, Func<string, Stream> openFile)
    {
        try
        {
            return ReadAllBytes(path, openFile);
        }
        catch (PythonException error) when (error.TypeName == "FileNotFoundError")
        {
            return null;
        }
    }

    /// <summary>
    /// <c>os.path.splitext(path)[0]</c>: the path without the last extension of its last component, leading dots not
    /// counting; the platform's separator and <c>/</c> both end a component.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The path without its extension.</returns>
    public static string WithoutExtension(string path)
    {
        int nameStart = Math.Max(path.LastIndexOf('/'), path.LastIndexOf(Path.DirectorySeparatorChar)) + 1;
        string name = path[nameStart..];
        int dot = name.LastIndexOf('.');
        return dot <= 0 || name[..dot].Trim('.').Length == 0 ? path : path[..(nameStart + dot)];
    }
}
