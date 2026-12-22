namespace Snip.Composition.SideEffects;

/// <summary>
/// Which .NET members can start a program, change a file or reach the network. A type that can is closed by default: only the
/// members listed here as harmless are let through, so a new or forgotten member counts as a side effect.
/// </summary>
internal static class SideEffectMembers
{
    private static readonly string[] ReadingFile =
    [
        "Exists", "GetAttributes", "GetCreationTime", "GetCreationTimeUtc", "GetLastAccessTime", "GetLastAccessTimeUtc", "GetLastWriteTime",
        "GetLastWriteTimeUtc", "GetUnixFileMode", "OpenRead", "OpenText", "ReadAllBytes", "ReadAllBytesAsync", "ReadAllLines",
        "ReadAllLinesAsync", "ReadAllText", "ReadAllTextAsync", "ReadLines", "ReadLinesAsync", "ResolveLinkTarget",
    ];

    private static readonly string[] ReadingInfo =
    [
        ".ctor", "EnumerateDirectories", "EnumerateFileSystemInfos", "EnumerateFiles", "GetDirectories", "GetFileSystemInfos", "GetFiles",
        "OpenRead", "OpenText", "Refresh", "ResolveLinkTarget", "ToString", "get_Attributes", "get_CreationTime", "get_CreationTimeUtc",
        "get_Directory", "get_DirectoryName", "get_Exists", "get_Extension", "get_FullName", "get_IsReadOnly", "get_LastAccessTime",
        "get_LastAccessTimeUtc", "get_LastWriteTime", "get_LastWriteTimeUtc", "get_Length", "get_LinkTarget", "get_Name", "get_Parent",
        "get_Root", "get_UnixFileMode",
    ];

    private static readonly Dictionary<string, string[]> HarmlessMembers = new(StringComparer.Ordinal)
    {
        ["System.IO.File"] = ReadingFile,
        ["System.IO.FileInfo"] = ReadingInfo,
        ["System.IO.DirectoryInfo"] = ReadingInfo,
        ["System.IO.FileSystemInfo"] = ReadingInfo,
        ["System.IO.Directory"] =
        [
            "EnumerateDirectories", "EnumerateFileSystemEntries", "EnumerateFiles", "Exists", "GetCreationTime", "GetCreationTimeUtc",
            "GetCurrentDirectory", "GetDirectories", "GetDirectoryRoot", "GetFileSystemEntries", "GetFiles", "GetLastAccessTime",
            "GetLastAccessTimeUtc", "GetLastWriteTime", "GetLastWriteTimeUtc", "GetLogicalDrives", "GetParent", "ResolveLinkTarget",
        ],
        ["System.IO.FileStream"] = ["Flush", "get_SafeFileHandle"],
        ["System.IO.FileSystemAclExtensions"] = ["GetAccessControl"],
        ["System.IO.MemoryMappedFiles.MemoryMappedFile"] = [],
        ["System.IO.RandomAccess"] = ["GetLength", "Read", "ReadAsync"],
        ["System.IO.Compression.ZipFile"] = ["OpenRead"],
        ["System.IO.Compression.ZipFileExtensions"] = [],
        ["System.IO.IsolatedStorage.IsolatedStorageFile"] = [],
        ["System.IO.Pipes.NamedPipeClientStream"] = [],
        ["System.IO.Pipes.NamedPipeServerStream"] = [],
        ["System.Diagnostics.Process"] =
        [
            ".ctor", "Kill", "WaitForExit", "WaitForExitAsync", "get_ExitCode", "get_HasExited", "get_Id", "get_StandardError",
            "get_StandardInput", "get_StandardOutput", "get_StartInfo", "set_StartInfo",
        ],
        ["System.Net.Dns"] = ["GetHostName"],
        ["System.Reflection.Assembly"] =
        [
            "GetExecutingAssembly", "GetManifestResourceNames", "GetManifestResourceStream", "GetName", "get_FullName", "get_Location",
        ],
        ["System.Runtime.InteropServices.NativeLibrary"] = [],
    };

    private static readonly string[] ClosedNamespaces = ["System.Net.Http.", "System.Net.Sockets.", "System.Runtime.Loader.", "Microsoft.Win32.Registry"];

    private static readonly string[] ClosedMembers =
    [
        "System.Environment.SetEnvironmentVariable", "System.Environment.set_CurrentDirectory", "System.IO.Path.GetTempFileName",
    ];

    private static readonly string[] EveryObjectsMembers = ["Dispose", "DisposeAsync", "Equals", "GetHashCode"];

    /// <summary>Returns whether a call can have a side effect that the gate must see. Every imported native function can.</summary>
    /// <param name="call">The call.</param>
    public static bool CanHaveSideEffect(CompiledCall call) =>
        call.Type == CompiledCall.Native
        || (HarmlessMembers.TryGetValue(call.Type, out string[]? harmless) && !harmless.Contains(call.Member) && !EveryObjectsMembers.Contains(call.Member))
        || call is { Type: "System.IO.StreamWriter", Member: ".ctor", TakesAStringFirst: true }
        || ClosedNamespaces.Any(prefix => call.Type.StartsWith(prefix, StringComparison.Ordinal))
        || ClosedMembers.Contains($"{call.Type}.{call.Member}");
}
