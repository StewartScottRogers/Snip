using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Snip.UnixPaths;

/// <summary>
/// Gives a command its arguments with the bytes that are not UTF-8 kept on Linux and macOS, where .NET hands a program U+FFFD in the
/// place of each and so the name of another file (ADR-0423).
/// </summary>
public static class ProcessArguments
{
    // The assembly of the snip executable. A host whose calls are not its own command line, as the MCP server or a program that uses the .NET API, has another.
    private const string SnipExecutable = "snip";

    /// <summary>
    /// Reads a command's arguments again by their bytes. The process's command line is looked at only in the <c>snip</c> executable, off
    /// Windows, and when an argument holds U+FFFD.
    /// </summary>
    /// <param name="arguments">The arguments after the command's name, as .NET read them.</param>
    /// <returns>The arguments, a byte that is not UTF-8 held as <see cref="PathBytes"/> holds it; <paramref name="arguments"/> itself when nothing is to be changed or the two readings do not agree.</returns>
    public static IReadOnlyList<string> WithBytesKept(IReadOnlyList<string> arguments) =>
        WithBytesKept(arguments, OperatingSystem.IsWindows(), NameOf(Assembly.GetEntryAssembly()), Environment.GetCommandLineArgs, ReadStartedWith);

    /// <summary>Reads a command's arguments again by their bytes, asking the given sources only when they are needed.</summary>
    /// <param name="arguments">The arguments after the command's name.</param>
    /// <param name="windows">Whether the process runs on Windows, whose command line is text.</param>
    /// <param name="program">The name of the program's own assembly.</param>
    /// <param name="processArguments">Gives the process's command line as .NET read it.</param>
    /// <param name="startedWith">Gives the bytes the process was started with, or <see langword="null"/> when they cannot be read.</param>
    /// <returns>The arguments.</returns>
    internal static IReadOnlyList<string> WithBytesKept(
        IReadOnlyList<string> arguments, bool windows, string? program, Func<string[]> processArguments, Func<IReadOnlyList<byte[]>?> startedWith)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        return !windows && program == SnipExecutable && arguments.Any(argument => argument.Contains('\uFFFD', StringComparison.Ordinal))
            ? CommandLineBytes.Restore(arguments, processArguments(), startedWith())
            : arguments;
    }

    /// <summary>Gives the name of a program's own assembly.</summary>
    /// <param name="program">The assembly, or <see langword="null"/> for a host that is no .NET program.</param>
    /// <returns>The name, or <see langword="null"/> without an assembly.</returns>
    internal static string? NameOf(Assembly? program) => program?.GetName().Name;

    /// <summary>Reads the bytes the process was started with.</summary>
    /// <returns>Each argument's bytes, the program's first, or <see langword="null"/> when the system does not give them, as where <c>/proc</c> is not mounted.</returns>
    [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
    internal static IReadOnlyList<byte[]>? ReadStartedWith()
    {
        if (OperatingSystem.IsMacOS())
        {
            return ReadOnMac();
        }

        try
        {
            return CommandLineBytes.Split(File.ReadAllBytes("/proc/self/cmdline"));
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Runs only on macOS; coverage is measured on Windows only.")]
    private static List<byte[]> ReadOnMac()
    {
        nint first = Marshal.ReadIntPtr(MacArguments());
        List<byte[]> arguments = [];
        while (Marshal.ReadIntPtr(first, arguments.Count * nint.Size) is not 0 and nint argument)
        {
            arguments.Add(BytesAt(argument));
        }

        return arguments;
    }

    [ExcludeFromCodeCoverage(Justification = "Runs only on macOS; coverage is measured on Windows only.")]
    private static byte[] BytesAt(nint text)
    {
        int length = 0;
        while (Marshal.ReadByte(text, length) != 0)
        {
            length++;
        }

        byte[] bytes = new byte[length];
        Marshal.Copy(text, bytes, 0, length);
        return bytes;
    }

    // The address of the program's argv.
    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "_NSGetArgv")]
    private static extern nint MacArguments();
}
