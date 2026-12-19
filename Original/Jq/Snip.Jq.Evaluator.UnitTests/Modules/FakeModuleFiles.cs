using System.Text;
using Snip.Jq.Evaluator.Modules;

namespace Snip.Jq.Evaluator.UnitTests.Modules;

/// <summary>
/// An in-memory disk for the module linker: files and directories by path. <see cref="ResolvePath"/> collapses
/// <c>//</c> and <c>/./</c> as <c>realpath</c> would; a directory cannot be read, as on Windows.
/// </summary>
internal sealed class FakeModuleFiles : IJqModuleFiles
{
    private readonly Dictionary<string, byte[]> files = new(StringComparer.Ordinal);
    private readonly HashSet<string> directories = new(StringComparer.Ordinal);

    public FakeModuleFiles With(string path, string text)
    {
        files[path] = Encoding.UTF8.GetBytes(text);
        return this;
    }

    public FakeModuleFiles WithDirectory(string path)
    {
        directories.Add(path);
        return this;
    }

    public bool Exists(string path) => files.ContainsKey(path) || directories.Contains(path);

    public string ResolvePath(string path)
    {
        string resolved = path;
        while (resolved.Contains("//", StringComparison.Ordinal) || resolved.Contains("/./", StringComparison.Ordinal))
        {
            resolved = resolved.Replace("//", "/", StringComparison.Ordinal).Replace("/./", "/", StringComparison.Ordinal);
        }

        return resolved;
    }

    public JqModuleFileContent Read(string path)
    {
        return files.TryGetValue(path, out byte[]? bytes) ? JqModuleFileContent.FromBytes(bytes) : JqModuleFileContent.FromOpenFailure("Permission denied");
    }
}
