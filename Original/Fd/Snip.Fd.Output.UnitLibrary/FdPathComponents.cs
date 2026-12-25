using System.Text;

namespace Snip.Fd.Output;

/// <summary>
/// A path as the components Rust's <c>Path::components</c> gives, from which fd builds each placeholder's text again when a
/// path separator is set. '/' is always a separator, and the native separator (the '\' on Windows) is one too.
/// </summary>
public static class FdPathComponents
{
    private const string CurrentDirectory = ".";
    private const char WindowsSeparator = '\\';
    private const int DriveLength = 2;

    /// <summary>
    /// Joins a path's components again with <paramref name="pathSeparator"/>, as fd does: a repeated or last separator is lost, and so is
    /// a <c>.</c> that is not the start of the path. On Windows a drive, and a prefix behind <c>\\?\</c> or <c>\\.\</c>, stays as written.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="nativeSeparator">The platform's own directory separator.</param>
    /// <param name="pathSeparator">The separator to join with, or <see langword="null"/> to return the path as it is.</param>
    /// <returns>The joined path.</returns>
    public static string JoinWith(string path, char nativeSeparator, string? pathSeparator)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (pathSeparator is null)
        {
            return path;
        }

        int prefixLength = PrefixLength(path, nativeSeparator);
        string rest = path[prefixLength..];
        StringBuilder joined = new(path.Length);
        bool isRooted = AppendPrefix(joined, path[..prefixLength], pathSeparator) || IsSeparatorAt(rest, 0, nativeSeparator);
        joined.Append(isRooted ? pathSeparator : string.Empty);
        IEnumerable<string> components = Named(rest, nativeSeparator);
        return joined.AppendJoin(pathSeparator, StartsInCurrentDirectory(path, nativeSeparator) ? components.Prepend(CurrentDirectory) : components).ToString();
    }

    /// <summary>Writes a prefix: a network share with the path separator, any other as it is.</summary>
    /// <returns>Whether what follows the prefix is below a root even without a separator, as it is in a network share.</returns>
    private static bool AppendPrefix(StringBuilder joined, string prefix, string pathSeparator)
    {
        if (prefix.Length <= DriveLength || IsDevicePath(prefix))
        {
            joined.Append(prefix);
            return false;
        }

        joined.Append(pathSeparator).Append(pathSeparator).AppendJoin(pathSeparator, Named(prefix, WindowsSeparator));
        return true;
    }

    /// <summary>
    /// The length of the prefix a Windows path starts with: a drive (<c>C:</c>), a network share (<c>\\server\share</c>) or a
    /// device (<c>\\?\C:</c>, <c>\\?\UNC\server\share</c>, <c>\\.\C:</c>).
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="nativeSeparator">The platform's own directory separator; only a path of Windows has a prefix.</param>
    /// <returns>The length, 0 when the path has no prefix.</returns>
    public static int PrefixLength(string path, char nativeSeparator)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (nativeSeparator != WindowsSeparator)
        {
            return 0;
        }

        if (StartsWithDrive(path))
        {
            return DriveLength;
        }

        return IsDevicePath(path) ? DeviceEnd(path) : ShareEnd(path);
    }

    private static bool StartsWithDrive(string path) => path.Length >= DriveLength && path[1] == ':' && char.IsAsciiLetter(path[0]);

    private static int DeviceEnd(string path)
    {
        int end = ComponentEnd(path, 4);
        return path[2..end] == @"?\UNC" ? ComponentEnd(path, ComponentEnd(path, end + 1) + 1) : end;
    }

    /// <summary>Where the share of <c>\\server\share</c> ends, or 0 when the path does not name both.</summary>
    private static int ShareEnd(string path)
    {
        if (!IsSeparatorAt(path, 0, WindowsSeparator) || !IsSeparatorAt(path, 1, WindowsSeparator))
        {
            return 0;
        }

        int serverEnd = ComponentEnd(path, 2);
        int shareEnd = ComponentEnd(path, serverEnd + 1);
        return serverEnd > 2 && shareEnd > serverEnd + 1 ? shareEnd : 0;
    }

    private static bool IsDevicePath(string path) =>
        path.StartsWith(@"\\?\", StringComparison.Ordinal) || path.StartsWith(@"\\.\", StringComparison.Ordinal);

    private static int ComponentEnd(string path, int start)
    {
        int end = start < path.Length ? path.AsSpan(start).IndexOfAny('/', '\\') : -1;
        return end < 0 ? path.Length : start + end;
    }

    private static bool IsSeparatorAt(string path, int index, char nativeSeparator) =>
        index < path.Length && FdPathText.IsSeparator(path[index], nativeSeparator);

    private static bool StartsInCurrentDirectory(string path, char nativeSeparator) =>
        path == CurrentDirectory || (path.StartsWith('.') && IsSeparatorAt(path, 1, nativeSeparator));

    private static IEnumerable<string> Named(string text, char nativeSeparator) =>
        text.Split(['/', nativeSeparator], StringSplitOptions.RemoveEmptyEntries).Where(component => component != CurrentDirectory);
}
