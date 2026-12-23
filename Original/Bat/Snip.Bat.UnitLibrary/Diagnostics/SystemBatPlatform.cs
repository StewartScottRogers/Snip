using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Snip.Bat.Diagnostics;

/// <summary>Reads <see cref="BatPlatform"/> from the machine the program runs on.</summary>
[ExcludeFromCodeCoverage(Justification = "Each platform runs only its own part; what is made of the values is BatPlatform's, which is tested.")]
internal static class SystemBatPlatform
{
    private const string WindowsVersionKey = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion";

    /// <summary>Reads the platform.</summary>
    /// <returns>The platform.</returns>
    public static BatPlatform Read()
    {
        (string name, string kernel) = OperatingSystem.IsWindows() ? ReadWindows()
            : OperatingSystem.IsMacOS() ? ReadMacOs()
            : ReadLinux();
        return new BatPlatform(name, kernel, ReadProgramFacts());
    }

    [SupportedOSPlatform("windows")]
    private static (string Name, string Kernel) ReadWindows()
    {
        string? build = Registry.GetValue(WindowsVersionKey, "CurrentBuildNumber", null) as string;
        string? productName = Registry.GetValue(WindowsVersionKey, "ProductName", null) as string;
        return (BatPlatform.WindowsName(productName, build), build ?? BatPlatform.Unknown);
    }

    // OSDescription is uname's system name, release and version there.
    private static (string Name, string Kernel) ReadMacOs() =>
        (BatPlatform.MacOsName(Environment.OSVersion.Version), RuntimeInformation.OSDescription.Split(' ').ElementAtOrDefault(1) ?? BatPlatform.Unknown);

    private static (string Name, string Kernel) ReadLinux() =>
        (BatPlatform.LinuxName(ReadText("/etc/os-release"), ReadText("/etc/lsb-release")), ReadText("/proc/sys/kernel/osrelease")?.TrimEnd() ?? BatPlatform.Unknown);

    private static string? ReadText(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string[] ReadProgramFacts() =>
    [
        "Runtime: " + RuntimeInformation.FrameworkDescription,
        "Family: " + (OperatingSystem.IsWindows() ? "windows" : "unix"),
        "OS: " + (OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : "linux"),
        "Architecture: " + RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 => "x86_64",
            Architecture.Arm64 => "aarch64",
            Architecture other => other.ToString().ToLowerInvariant(),
        },
        "Pointer width: " + (IntPtr.Size * 8),
        "Endian: " + (BitConverter.IsLittleEndian ? "little" : "big"),
    ];
}
