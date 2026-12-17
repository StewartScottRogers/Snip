namespace Snip.Output;

/// <summary>How <see cref="PathDisplay"/> shows a path the walk produced.</summary>
/// <param name="NativeSeparator">The platform's separator: <c>\</c> on Windows, <c>/</c> elsewhere. Passed in, never read from the platform, so every platform's answer is testable anywhere.</param>
/// <param name="StripCurrentDirectoryPrefix">Whether to remove a leading <c>./</c> (fd removes it when no search path was given, and keeps it with <c>-0</c> or <c>-x</c>).</param>
/// <param name="PathSeparator">The separator to print in place of the native one (fd's <c>--path-separator</c>), or <see langword="null"/> to print the native one.</param>
public sealed record PathDisplaySettings(char NativeSeparator, bool StripCurrentDirectoryPrefix, string? PathSeparator)
{
    /// <summary>The separator a directory's trailing separator is written with: <see cref="PathSeparator"/> when given, else the native one.</summary>
    public string ActiveSeparator => PathSeparator ?? NativeSeparator.ToString();
}
