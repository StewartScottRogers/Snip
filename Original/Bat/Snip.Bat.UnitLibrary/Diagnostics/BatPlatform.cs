using System.Globalization;

namespace Snip.Bat.Diagnostics;

/// <summary>What <c>--diagnostic</c> says of the machine and of the running program. The operating system's names follow the
/// sysinfo crate 0.33.1 (MIT, Bat.md).</summary>
/// <param name="OperatingSystem">The operating system's name, such as <c>Windows 11 Home</c>.</param>
/// <param name="Kernel">Its kernel's version; on Windows the build number.</param>
/// <param name="ProgramFacts">What the program runs on, one <c>name: value</c> each.</param>
internal sealed record BatPlatform(string OperatingSystem, string Kernel, IReadOnlyList<string> ProgramFacts)
{
    /// <summary>What is said where the system does not tell.</summary>
    public const string Unknown = "Unknown";

    private const int FirstWindows11Build = 22000;

    /// <summary>Windows' name: the registry calls Windows 11 by the name of Windows 10.</summary>
    /// <param name="productName">The registry's <c>ProductName</c>, or <see langword="null"/>.</param>
    /// <param name="build">The registry's <c>CurrentBuildNumber</c>, or <see langword="null"/>.</param>
    /// <returns>The name.</returns>
    public static string WindowsName(string? productName, string? build)
    {
        _ = int.TryParse(build, NumberStyles.None, CultureInfo.InvariantCulture, out int number);
        string name = productName ?? Unknown;
        return number >= FirstWindows11Build ? name.Replace("Windows 10 ", "Windows 11 ", StringComparison.Ordinal) : name;
    }

    /// <summary>A Linux distribution's name.</summary>
    /// <param name="osRelease">The text of <c>/etc/os-release</c>, or <see langword="null"/>.</param>
    /// <param name="lsbRelease">The text of <c>/etc/lsb-release</c>, or <see langword="null"/>, for what the other does not say.</param>
    /// <returns>The name, such as <c>Linux (Ubuntu 24.04)</c>.</returns>
    public static string LinuxName(string? osRelease, string? lsbRelease)
    {
        string? distribution = ReadField(osRelease, "NAME=") ?? ReadField(lsbRelease, "DISTRIB_ID=");
        string? version = ReadField(osRelease, "VERSION_ID=") ?? ReadField(lsbRelease, "DISTRIB_RELEASE=");
        if (version is null)
        {
            return distribution is null ? "Linux" : $"Linux ({distribution})";
        }

        return $"Linux ({distribution ?? "unknown"} {version})";
    }

    /// <summary>macOS's name.</summary>
    /// <param name="version">Its version.</param>
    /// <returns>The name, such as <c>macOS 15.1 Sequoia</c>; without the word for a version the crate does not know.</returns>
    public static string MacOsName(Version version)
    {
        string number = version.Build > 0 ? version.ToString(3) : version.ToString(2);
        return version.Major switch
        {
            14 => $"macOS {number} Sonoma",
            15 => $"macOS {number} Sequoia",
            _ => $"macOS {number}",
        };
    }

    private static string? ReadField(string? text, string field) => text?
        .Split('\n')
        .Where(line => line.StartsWith(field, StringComparison.Ordinal))
        .Select(line => line[field.Length..].TrimEnd('\r').Replace("\"", string.Empty, StringComparison.Ordinal))
        .FirstOrDefault();
}
