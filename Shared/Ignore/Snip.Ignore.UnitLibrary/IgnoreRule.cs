using Snip.Globset;

namespace Snip.Ignore;

/// <summary>One line of an ignore file that ignores or keeps paths.</summary>
/// <param name="FilePath">
/// The ignore file: for one in a directory its full path, for an explicit file the path as it was given, and for the
/// global file that of <see cref="IgnoreOptions.GlobalGitIgnoreFile"/> joined to the working directory.
/// </param>
/// <param name="Glob">The line's glob. Its <see cref="GitignoreGlob.Pattern"/> is the line without a leading <c>!</c> and trailing blanks.</param>
/// <param name="IsWhitelist">Whether the line starts with <c>!</c>, so that it keeps what it matches.</param>
public sealed record IgnoreRule(string FilePath, GitignoreGlob Glob, bool IsWhitelist);
