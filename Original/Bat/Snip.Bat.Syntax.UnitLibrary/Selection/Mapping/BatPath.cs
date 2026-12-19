namespace Snip.Bat.Syntax.Selection.Mapping;

/// <summary>The few operations of Rust's <c>Path</c> that bat's syntax selection uses, on paths whose folders are
/// separated by <c>/</c>.</summary>
internal static class BatPath
{
    /// <summary>The path with every backslash turned into <c>/</c> when backslashes separate folders, as globset's
    /// <c>Candidate</c> and Rust's <c>Path</c> read it on Windows.</summary>
    public static string Normalize(string path, bool backslashSeparates)
        => backslashSeparates ? path.Replace('\\', '/') : path;

    /// <summary>The last component, ignoring trailing <c>/</c> and <c>.</c> components; <see langword="null"/> when
    /// there is none or it is <c>..</c> (Rust's <c>Path::file_name</c>).</summary>
    public static string? FileName(string path)
    {
        string? last = path.Split('/').LastOrDefault(component => component.Length > 0 && component != ".");
        return last is null || last == ".." ? null : last;
    }

    /// <summary>The path with its last component replaced (Rust's <c>Path::with_file_name</c> for a path that has a file name).</summary>
    public static string WithFileName(string path, string fileName)
    {
        string trimmed = path.TrimEnd('/');
        return trimmed[..(trimmed.LastIndexOf('/') + 1)] + fileName;
    }

    /// <summary>The text after the file name's last dot, or empty when it has none but a leading one (Rust's
    /// <c>Path::extension</c>, with bat's <c>unwrap_or_default</c>).</summary>
    public static string Extension(string fileName)
    {
        int dot = fileName.LastIndexOf('.');
        return dot > 0 ? fileName[(dot + 1)..] : "";
    }
}
