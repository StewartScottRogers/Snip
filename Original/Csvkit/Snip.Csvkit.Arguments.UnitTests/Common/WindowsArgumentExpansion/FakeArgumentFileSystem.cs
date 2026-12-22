using Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

namespace Snip.Csvkit.Arguments.UnitTests.Common.WindowsArgumentExpansion;

/// <summary>
/// A Windows file system held in memory: paths split at <c>\</c> and <c>/</c> and compared without regard to
/// case on every host. A path given with a trailing <c>\</c> is a directory; names list in the order given.
/// </summary>
internal sealed class FakeArgumentFileSystem : IArgumentFileSystem
{
    private readonly Dictionary<string, List<string>> namesByDirectory = new(StringComparer.OrdinalIgnoreCase) { [string.Empty] = [] };
    private readonly HashSet<string> files = new(StringComparer.OrdinalIgnoreCase);

    public FakeArgumentFileSystem(params string[] paths)
    {
        foreach (string path in paths)
        {
            Add(path);
        }
    }

    public bool Exists(string path) => files.Contains(Normalize(path)) || IsDirectory(path);

    public bool IsDirectory(string path) => path.Length > 0 && namesByDirectory.ContainsKey(Normalize(path));

    public IReadOnlyList<string> ListNames(string directory) =>
        namesByDirectory.TryGetValue(Normalize(directory), out List<string>? names) ? names : [];

    private static string[] Segments(string path) =>
        [.. path.Split('\\', '/').Where(segment => segment is not ("" or "."))];

    private static string Normalize(string path) => string.Join('\\', Segments(path));

    private void Add(string path)
    {
        string[] segments = Segments(path);
        string parent = string.Empty;
        for (int index = 0; index < segments.Length; index++)
        {
            string full = string.Join('\\', segments[..(index + 1)]);
            if (!namesByDirectory[parent].Contains(segments[index]))
            {
                namesByDirectory[parent].Add(segments[index]);
            }

            if (index == segments.Length - 1 && !path.EndsWith('\\'))
            {
                files.Add(full);
            }
            else
            {
                namesByDirectory.TryAdd(full, []);
            }

            parent = full;
        }
    }
}
