using Snip.Fd.Output;

namespace Snip.Fd.Exec;

/// <summary>
/// Splits a path into the parts fd's placeholders name, by the rules of Rust's
/// <c>Path::file_name</c>, <c>Path::parent</c> and <c>Path::file_stem</c> on the path's text.
/// </summary>
/// <param name="syntax">How paths are written on the platform.</param>
internal sealed class FdPathParts(FdPathSyntax syntax)
{
    /// <summary>The last component; the whole path when it has none (a root, a drive, <c>.</c> or <c>..</c>).</summary>
    public string Basename(string path)
    {
        int end = EndWithoutTrailingSeparators(path, path.Length);
        int start = Math.Max(LastSeparatorBefore(path, end) + 1, PrefixLength(path));
        return start < end && path[start..end] is not ("." or "..") ? path[start..end] : path;
    }

    /// <summary>The parent directory as written; <c>.</c> for a bare name; the drive for a name in its current folder; the path itself for a root.</summary>
    public string Parent(string path)
    {
        int end = EndWithoutTrailingSeparators(path, path.Length);
        int prefix = PrefixLength(path);
        if (end <= prefix)
        {
            return path;
        }

        int lastSeparator = LastSeparatorBefore(path, end);
        if (lastSeparator < prefix)
        {
            return prefix == 0 ? "." : path[..prefix];
        }

        string parent = path[..EndWithoutTrailingSeparators(path, lastSeparator)];
        return parent.Length == PrefixLength(parent) ? path[..(parent.Length + 1)] : parent;
    }

    /// <summary>The file name without its last extension; a leading dot is not an extension.</summary>
    public static string Stem(string name)
    {
        int dot = name.LastIndexOf('.');
        return dot <= 0 || name == ".." ? name : name[..dot];
    }

    /// <summary>The parent joined to the stem, with a leading <c>./</c> removed, as fd's <c>{.}</c> gives.</summary>
    public string WithoutExtension(string path)
    {
        string parent = Parent(path);
        string stem = Stem(Basename(path));
        string joined = IsDrive(parent) || (parent.Length > 0 && syntax.IsSeparator(parent[^1]))
            ? parent + stem
            : parent + syntax.JoinSeparator + stem;
        return WithoutLeadingCurrentDirectory(joined);
    }

    private string WithoutLeadingCurrentDirectory(string path)
    {
        if (!path.StartsWith('.'))
        {
            return path;
        }

        string rest = path[1..].TrimStart(syntax.Separators.ToCharArray());
        return rest.Length < path.Length - 1 ? rest : path;
    }

    private int EndWithoutTrailingSeparators(string path, int end)
    {
        while (end > 0 && syntax.IsSeparator(path[end - 1]))
        {
            end--;
        }

        return end;
    }

    private int LastSeparatorBefore(string path, int end)
    {
        for (int index = end - 1; index >= 0; index--)
        {
            if (syntax.IsSeparator(path[index]))
            {
                return index;
            }
        }

        return -1;
    }

    private int PrefixLength(string path) => FdPathComponents.PrefixLength(path, syntax.JoinSeparator);

    private bool IsDrive(string text) =>
        syntax.HasDriveLetters && text.Length == 2 && text[1] == ':' && char.IsAsciiLetter(text[0]);
}
