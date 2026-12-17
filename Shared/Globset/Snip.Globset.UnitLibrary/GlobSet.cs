using System.Text;

namespace Snip.Globset;

/// <summary>Several globs matched against one path together.</summary>
public sealed class GlobSet
{
    private readonly Glob[] _globs;

    /// <summary>Creates a set of <paramref name="globs"/>, each keeping the options it was parsed with.</summary>
    /// <param name="globs">The globs, in the order <see cref="MatchingIndexes"/> numbers them.</param>
    public GlobSet(IEnumerable<Glob> globs)
    {
        ArgumentNullException.ThrowIfNull(globs);
        _globs = [.. globs];
    }

    /// <summary>The number of globs in the set.</summary>
    public int Count => _globs.Length;

    /// <summary>Whether any glob in the set matches <paramref name="path"/>; an empty set matches nothing.</summary>
    /// <param name="path">A path separated by <c>/</c>.</param>
    public bool IsMatch(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        byte[] encoded = Encoding.UTF8.GetBytes(path);
        return Array.Exists(_globs, glob => glob.IsMatchUtf8(encoded));
    }

    /// <summary>The zero-based positions of every glob that matches <paramref name="path"/>, in ascending order.</summary>
    /// <param name="path">A path separated by <c>/</c>.</param>
    public IReadOnlyList<int> MatchingIndexes(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        byte[] encoded = Encoding.UTF8.GetBytes(path);
        List<int> matches = [];
        for (int index = 0; index < _globs.Length; index++)
        {
            if (_globs[index].IsMatchUtf8(encoded))
            {
                matches.Add(index);
            }
        }

        return matches;
    }
}
