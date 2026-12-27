namespace Snip.Composition.SideEffectAudit;

/// <summary>
/// Knows which calls out of the program can write a file, start a program or hide what they do. Each type that can is listed
/// with the members that only read; any other member of it, also one a later .NET adds, counts as a side effect. So does
/// a native function that is not listed as harmless.
/// </summary>
internal static class SideEffectCatalogue
{
    private const long ModeOpen = 3;
    private const long AccessRead = 1;
    private const long DeleteOnClose = 0x04000000;

    // Members named here, or starting with a name that ends in *, only read.
    private static readonly Dictionary<string, string[]> ReadingMembers = new()
    {
        ["System.IO.File"] = ["Exists", "Get*", "OpenRead", "OpenText", "ReadAll*", "ReadLines*", "ResolveLinkTarget"],
        ["System.IO.Directory"] = ["Exists", "Enumerate*", "Get*", "ResolveLinkTarget"],
        ["System.IO.FileSystemInfo"] = ReadingInfoMembers,
        ["System.IO.FileInfo"] = ReadingInfoMembers,
        ["System.IO.DirectoryInfo"] = ReadingInfoMembers,
        ["System.IO.DriveInfo"] = [".ctor", "Get*", "get_*", "ToString"],
        ["System.IO.FileSystemAclExtensions"] = ["GetAccessControl"],
        ["System.IO.RandomAccess"] = ["GetLength", "Read*"],
        ["System.IO.MemoryMappedFiles.MemoryMappedFile"] = ["CreateView*", "Dispose", "get_*"], // a view writes only what the map allows
        ["System.IO.Pipes.NamedPipeServerStream"] = [],
        ["System.IO.Pipes.NamedPipeClientStream"] = [],
        ["System.IO.Pipes.NamedPipeServerStreamAcl"] = [],
        ["System.IO.Compression.ZipFile"] = ["OpenRead"],
        ["System.IO.Compression.ZipFileExtensions"] = [],
        ["System.Formats.Tar.TarFile"] = [],
        ["System.Diagnostics.Process"] =
        [
            ".ctor", "BeginErrorReadLine", "BeginOutputReadLine", "CancelErrorRead", "CancelOutputRead", "Close", "Dispose", "Get*", "Refresh",
            "WaitFor*", "add_*", "get_*", "remove_*", "set_EnableRaisingEvents", "set_StartInfo",
        ],
        ["Microsoft.Win32.Registry"] = ["GetValue"],
        ["Microsoft.Win32.RegistryKey"] = ["Close", "Dispose", "Get*", "OpenBaseKey", "get_*"],
        ["System.Reflection.Emit.DynamicMethod"] = [],
        ["System.Runtime.InteropServices.NativeLibrary"] = [],
    };

    // Of these types only the members named here are side effects, or hide one: a call made through reflection names nothing.
    private static readonly Dictionary<string, string[]> ActingMembers = new()
    {
        ["System.Environment"] = ["SetEnvironmentVariable", "set_CurrentDirectory"],
        ["System.IO.Path"] = ["GetTempFileName"],
        ["System.IO.FileStreamOptions"] = ["set_Access", "set_Mode", "set_Options"],
        ["System.IO.FileStream"] = [".ctor", "SetAccessControl"],
        ["System.Formats.Tar.TarEntry"] = ["ExtractToFile*"],
        ["System.Diagnostics.DefaultTraceListener"] = ["set_LogFileName"],
        ["System.Delegate"] = ["CreateDelegate"],
        ["System.Reflection.MethodBase"] = ["Invoke"],
        ["System.Reflection.MethodInfo"] = ["CreateDelegate", "Invoke"],
        ["System.Reflection.ConstructorInfo"] = ["Invoke"],
        ["System.Reflection.PropertyInfo"] = ["SetValue"],
        ["System.Reflection.MethodInvoker"] = ["Create", "Invoke"],
        ["System.Reflection.ConstructorInvoker"] = ["Create", "Invoke"],
        ["System.Type"] = ["InvokeMember", "GetTypeFromCLSID", "GetTypeFromProgID"],
        ["System.Runtime.InteropServices.Marshal"] = ["GetDelegateForFunctionPointer", "GetObjectForIUnknown", "BindToMoniker"],
        ["System.Reflection.Assembly"] = ["Load*", "UnsafeLoadFrom"],
        ["System.Runtime.Loader.AssemblyLoadContext"] = ["Load*"],
        ["Microsoft.CSharp.RuntimeBinder.Binder"] = ["*"],
        ["System.Net.Sockets.Socket"] = [".ctor"], // a Unix domain socket is a file

        // These lose the caller's ExecutionContext, and with it that the gate refuses.
        ["System.Threading.CancellationToken"] = ["UnsafeRegister"],
        ["System.Threading.ExecutionContext"] = ["SuppressFlow"],
        ["System.Threading.Thread"] = ["UnsafeStart"],
        ["System.Threading.ThreadPool"] = ["UnsafeQueueUserWorkItem", "UnsafeRegisterWaitForSingleObject"],
    };

    // These write the file that a path given as their first parameter names; with a stream or a writer they do not.
    private static readonly HashSet<string> WritersByPath =
    [
        "System.IO.StreamWriter..ctor",
        "System.Diagnostics.TextWriterTraceListener..ctor",
        "System.Diagnostics.DelimitedListTraceListener..ctor",
        "System.Diagnostics.XmlWriterTraceListener..ctor",
        "System.Xml.XmlWriter.Create",
        "System.Xml.XmlTextWriter..ctor",
        "System.Xml.XmlDocument.Save",
        "System.Xml.Linq.XDocument.Save",
        "System.Xml.Linq.XElement.Save",
        "System.Xml.Linq.XStreamingElement.Save",
    ];

    // Native functions that change nothing outside this process but its terminal's modes. posix_spawnattr_* and
    // posix_spawn_file_actions_* only fill in what posix_spawn, which is not listed, is told.
    private static readonly string[] HarmlessNativeFunctions =
    [
        "CreateFileW", "DeviceIoControl", "open", "SystemNative_Open", // by their arguments, below
        "FindClose", "FindFirstFileW", "GetConsoleMode", "GetConsoleScreenBufferInfo", "GetFileInformationByHandle", "GetFileInformationByHandleEx",
        "GetCompressedFileSizeW", "GetFinalPathNameByHandleW", "GetFullPathNameW",
        "GetCommandLineW", "GetFileType", "GetStdHandle", "MapVirtualKeyW", "ReadConsoleInputW", "SetConsoleMode", "VkKeyScanW", "WaitForSingleObject", "WriteConsoleW",
        "SystemNative_CloseDir", "SystemNative_FStat", "SystemNative_GetCwd", "SystemNative_GetWindowSize", "SystemNative_LStat", "SystemNative_OpenDir",
        "SystemNative_ReadDir", "SystemNative_ReadLink", "SystemNative_Stat",
        "__fxstatat*", "_NSGetArgv", "__lxstat*", "close", "dirfd", "fstatat*", "getattrlist", "getfsstat*", "getgrgid", "getgrnam", "getgrouplist", "gethostname", "getpgrp",
        "getpwnam", "getpwuid", "getpwuid_r", "getuid", "getxattr", "lgetxattr", "listxattr", "llistxattr", "lstat*", "poll",
        "posix_spawn_file_actions_*", "posix_spawnattr_*", "read", "realpath", "select", "sigaddset", "sigemptyset", "stat", "stat$INODE64", "statfs*", "statx", "waitid", "waitpid",
        "__exp10", "_hypot", "_j0", "_j1", "_jn", "_y0", "_y1", "_yn", "erf", "erfc", "exp10", "exp2", "expm1", "faccessat", "hypot", "j0", "j1", "jn",
        "lgamma", "log1p", "tgamma", "y0", "y1", "yn",
    ];

    /// <summary>Gets what stands for <c>calli</c>: a call of a function that only its address names.</summary>
    public static CalledMethod FunctionPointer { get; } = new("(function pointer)", "calli", [], HasThis: false, ReturnType: "System.Void", StateMachine: null);

    private static string[] ReadingInfoMembers =>
        [".ctor", "Enumerate*", "Equals", "Get*", "OpenRead", "OpenText", "Refresh", "ResolveLinkTarget", "ToString", "get_*"];

    /// <summary>Whether a call can write a file, start a program or hide what it does.</summary>
    /// <param name="method">What is called.</param>
    /// <param name="arguments">What is known of its arguments, without the object; empty when nothing is.</param>
    public static bool IsSideEffect(CalledMethod method, IReadOnlyList<IlValue> arguments)
    {
        if (method.EntryPoint is string function)
        {
            return !Matches(HarmlessNativeFunctions, function) || !OnlyReads(function, arguments);
        }

        if (method == FunctionPointer)
        {
            return true;
        }

        string firstParameter = method.Parameters.FirstOrDefault(string.Empty);
        if (WritersByPath.Contains(method.Type + "." + method.Name))
        {
            return firstParameter == "System.String";
        }

        bool isListed = ReadingMembers.TryGetValue(method.Type, out string[]? reading)
            ? !Matches(reading, method.Name)
            : ActingMembers.TryGetValue(method.Type, out string[]? acting) && Matches(acting, method.Name);
        return isListed && !OnlyReads(method, arguments);
    }

    private static bool Matches(string[] names, string name) =>
        names.Any(listed => listed.EndsWith('*') ? name.StartsWith(listed[..^1], StringComparison.Ordinal) : name == listed);

    // Whether the arguments, as far as they are constants, show that a call that can write only reads here.
    private static bool OnlyReads(CalledMethod method, IReadOnlyList<IlValue> arguments) => (method.Type, method.Name) switch
    {
        ("System.IO.FileStreamOptions", "set_Access") => ArgumentAt(arguments, 0).Is(AccessRead),
        ("System.IO.FileStreamOptions", "set_Mode") => ArgumentAt(arguments, 0).Is(ModeOpen),
        ("System.IO.FileStreamOptions", "set_Options") => ArgumentAt(arguments, 0).HasNone(DeleteOnClose),
        ("System.IO.FileStream", ".ctor") or ("System.IO.File" or "System.IO.FileInfo", "Open" or "OpenHandle") =>
            HasOptions(method) || Reads(method, arguments, "System.IO.FileAccess", AccessRead),
        ("System.IO.MemoryMappedFiles.MemoryMappedFile", "CreateFromFile") => Reads(method, arguments, "System.IO.MemoryMappedFiles.MemoryMappedFileAccess", 1),
        ("System.IO.Compression.ZipFile", "Open") => Reads(method, arguments, "System.IO.Compression.ZipArchiveMode", 0),
        ("Microsoft.Win32.RegistryKey", "OpenSubKey") => method.Parameters.Length == 1 || (method.Parameters[1] == "System.Boolean" && ArgumentAt(arguments, 1).Is(0)),
        _ => false,
    };

    private static IlValue ArgumentAt(IReadOnlyList<IlValue> arguments, int index) => index < arguments.Count ? arguments[index] : IlValue.Unknown;

    // The options' own setters are looked at where they are called.
    private static bool HasOptions(CalledMethod method) => method.Parameters.Contains("System.IO.FileStreamOptions");

    // The access must be there and be the reading one; without it .NET opens to read and write. A mode must be Open, and
    // options must not delete the file when it is closed.
    private static bool Reads(CalledMethod method, IReadOnlyList<IlValue> arguments, string accessType, long readingAccess)
    {
        bool hasAccess = false;
        for (int index = 0; index < method.Parameters.Length; index++)
        {
            IlValue argument = ArgumentAt(arguments, index);
            string type = method.Parameters[index];
            bool isReading = type == accessType ? argument.Is(readingAccess)
                : type == "System.IO.FileMode" ? argument.Is(ModeOpen)
                : type != "System.IO.FileOptions" || argument.HasNone(DeleteOnClose);
            if (!isReading)
            {
                return false;
            }

            hasAccess |= type == accessType;
        }

        return hasAccess;
    }

    // Each only reads when its flags, or its code, are constants that neither create, change nor delete the file.
    private static bool OnlyReads(string function, IReadOnlyList<IlValue> arguments) => function switch
    {
        // The access may ask to read data, attributes or permissions, or to execute; the disposition must be OPEN_EXISTING, without FILE_FLAG_DELETE_ON_CLOSE.
        "CreateFileW" => arguments.Count == 7 && arguments[1].HasNone(0x7FFFFFFF & ~0x001200A9) && arguments[4].Is(3) && arguments[5].HasNone(DeleteOnClose),

        // FSCTL_GET_REPARSE_POINT, the one code known to read; others write to the file or the device.
        "DeviceIoControl" => arguments.Count == 8 && arguments[1].Is(0x000900A8),

        // .NET's own numbers: anything but O_RDONLY, O_CLOEXEC and O_NOFOLLOW.
        "SystemNative_Open" => arguments.Count == 3 && arguments[1].HasNone(~0x0210),

        // O_ACCMODE, and O_CREAT, O_TRUNC and O_APPEND as Linux and macOS number them.
        "open" => arguments.Count >= 2 && arguments[1].HasNone(0x3 | 0x8 | 0x40 | 0x200 | 0x400),
        _ => true,
    };
}
