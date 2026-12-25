using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;
using Snip.SideEffects;

namespace Snip.Csvkit.In2csv;

/// <summary>Files in2csv opens (<c>open(path, 'rb')</c>, and <c>open(path, 'w')</c> for a sheet), with the exception Python raises for one it cannot open.</summary>
internal static class In2csvFiles
{
    /// <summary>Reads every byte of the file.</summary>
    /// <param name="path">The file's path.</param>
    /// <param name="openFile">Opens a file for reading.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="PythonException">What <see cref="PythonOpenError"/> gives for a file that cannot be read.</exception>
    public static byte[] ReadAllBytes(string path, Func<string, Stream> openFile)
    {
        try
        {
            using Stream stream = openFile(path);
            using MemoryStream buffer = new();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
        catch (Exception error) when (PythonOpenError.Translates(error))
        {
            throw PythonOpenError.From(error, path);
        }
    }

    /// <summary>Creates a sheet's file, or empties the one there. Its name comes from the workbook, so it may hold any character.</summary>
    /// <param name="path">The file's path.</param>
    /// <param name="createFile">Creates (or truncates) a file for writing.</param>
    /// <returns>The file, open for writing.</returns>
    /// <exception cref="PythonException">What <see cref="PythonOpenError"/> gives for a file that cannot be created, or <c>ValueError</c> for a NUL in its name.</exception>
    /// <exception cref="SideEffectRefusedException">File writes are refused here (ADR-0213).</exception>
    public static Stream CreateSheetFile(string path, Func<string, Stream> createFile)
    {
        if (path.Contains('\0'))
        {
            throw PythonOpenError.ForEmbeddedNull();
        }

        try
        {
            return createFile(path);
        }
        catch (Exception error) when (error is IOException and not SideEffectRefusedException or UnauthorizedAccessException)
        {
            throw PythonOpenError.From(error, path);
        }
    }

    /// <summary>
    /// Creates a sheet's file and writes it. One whose writing or closing fails keeps what reached it, as Python leaves it, and the
    /// first failure is the one reported.
    /// </summary>
    /// <param name="path">The file's path.</param>
    /// <param name="bytes">The file's whole content.</param>
    /// <param name="createFile">Creates (or truncates) a file for writing.</param>
    /// <exception cref="PythonException">What <see cref="CreateSheetFile"/> gives, or <see cref="PythonWriteError"/> for a write that failed.</exception>
    /// <exception cref="SideEffectRefusedException">File writes are refused here (ADR-0213).</exception>
    public static void WriteSheetFile(string path, byte[] bytes, Func<string, Stream> createFile)
    {
        Stream file = CreateSheetFile(path, createFile);
        Exception? writing = WriteFailureOf(() => file.Write(bytes));
        Exception? closing = WriteFailureOf(file.Dispose);
        if ((writing ?? closing) is Exception error)
        {
            throw PythonWriteError.From(error);
        }
    }

    private static Exception? WriteFailureOf(Action write)
    {
        try
        {
            write();
            return null;
        }
        catch (Exception error) when (PythonWriteError.IsWriteFailure(error))
        {
            return error;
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
