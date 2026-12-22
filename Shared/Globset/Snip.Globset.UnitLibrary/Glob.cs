using System.Text;

namespace Snip.Globset;

/// <summary>
/// One parsed glob, matched against whole paths whose directories are separated by <c>/</c> on every platform.
/// <list type="bullet">
/// <item><c>?</c> matches one byte of the path's UTF-8 form, and <c>*</c> any number of them.</item>
/// <item><c>**/</c> at the start, or after a <c>/</c>, matches any number of whole directories, none included.</item>
/// <item><c>/**</c> at the end matches everything below the directory; <c>**</c> alone matches every path.</item>
/// <item><c>[ab]</c>, <c>[a-z]</c>, <c>[!a]</c> and <c>[^a]</c> match one byte in, or not in, the class. A range
/// may be continued, and then ends at its last character: <c>[a-c-z]</c> is <c>[a-z]</c>.</item>
/// <item><c>{a,b}</c> matches any of its alternates, which are globs and may nest.</item>
/// <item><c>\</c> makes the next character literal (<see cref="GlobOptions.BackslashEscapes"/>).</item>
/// </list>
/// A <c>**</c> anywhere else is two ordinary <c>*</c>.
/// </summary>
public sealed class Glob
{
    private readonly GlobProgram _program;

    private Glob(string pattern, GlobProgram program)
    {
        Pattern = pattern;
        _program = program;
    }

    /// <summary>The glob as it was given to <see cref="Parse"/>.</summary>
    public string Pattern { get; }

    /// <summary>Parses <paramref name="pattern"/>.</summary>
    /// <param name="pattern">The glob.</param>
    /// <param name="options">How to read and compare it; <see cref="GlobOptions.Default"/> when null.</param>
    /// <returns>The glob, ready to match from any number of threads.</returns>
    /// <exception cref="GlobSyntaxException"><paramref name="pattern"/> is not a valid glob.</exception>
    public static Glob Parse(string pattern, GlobOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return new Glob(pattern, GlobCompiler.Compile(pattern, options ?? GlobOptions.Default));
    }

    /// <summary>Whether the glob matches the whole of <paramref name="path"/>.</summary>
    /// <param name="path">A path separated by <c>/</c>.</param>
    public bool IsMatch(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return IsMatchUtf8(Encoding.UTF8.GetBytes(path));
    }

    /// <summary>Whether the glob matches the whole of a path already encoded as UTF-8.</summary>
    internal bool IsMatchUtf8(ReadOnlySpan<byte> path) => _program.IsMatch(path);
}
