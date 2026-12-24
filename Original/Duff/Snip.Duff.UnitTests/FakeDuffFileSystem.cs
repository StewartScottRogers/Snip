using System.Text;

using Snip.Duff.Grouping;

namespace Snip.Duff;

/// <summary>An in-memory <see cref="IDuffFileSystem"/> and <see cref="IDuffFileContents"/> for the duff command's tests.</summary>
internal sealed class FakeDuffFileSystem : IDuffFileSystem, IDuffFileContents
{
    private readonly Dictionary<string, DuffPathStatus> linkStatuses = [];
    private readonly Dictionary<string, DuffPathStatus> statuses = [];
    private readonly Dictionary<string, string> contents = [];
    private readonly Dictionary<string, List<string>> directories = [];
    private readonly Dictionary<string, Exception> failures = [];
    private ulong nextInode = 1;

    public FakeDuffFileSystem AddFile(string path, string text)
    {
        statuses[path] = new DuffPathStatus(DuffPathKind.Regular, Encoding.UTF8.GetByteCount(text), new DuffFileIdentity(1, nextInode++));
        contents[path] = text;
        return AddToParent(path);
    }

    public FakeDuffFileSystem AddHardLink(string path, string existing)
    {
        statuses[path] = statuses[existing];
        contents[path] = contents[existing];
        return AddToParent(path);
    }

    public FakeDuffFileSystem AddDirectory(string path, DuffFileIdentity? identity = null)
    {
        statuses[path] = new DuffPathStatus(DuffPathKind.Directory, 0, identity ?? new DuffFileIdentity(1, nextInode++));
        directories[path] = [];
        return AddToParent(path);
    }

    public FakeDuffFileSystem AddSpecial(string path, DuffPathKind kind)
    {
        statuses[path] = new DuffPathStatus(kind, 0, new DuffFileIdentity(1, nextInode++));
        return AddToParent(path);
    }

    public FakeDuffFileSystem AddLink(string path, string target)
    {
        linkStatuses[path] = new DuffPathStatus(DuffPathKind.SymbolicLink, target.Length, null);
        if (statuses.TryGetValue(target, out DuffPathStatus? targetStatus))
        {
            statuses[path] = targetStatus;
            contents[path] = contents.GetValueOrDefault(target, string.Empty);
        }

        return AddToParent(path);
    }

    public FakeDuffFileSystem AddFailure(string path, Exception failure)
    {
        failures[path] = failure;
        return this;
    }

    public DuffPathStatus GetStatus(string path, bool followLink)
    {
        if (!followLink && linkStatuses.TryGetValue(path, out DuffPathStatus? link))
        {
            return link;
        }

        if (failures.TryGetValue("status:" + path, out Exception? failure))
        {
            throw failure;
        }

        return statuses.TryGetValue(path, out DuffPathStatus? status) ? status : throw new FileNotFoundException(path);
    }

    public IReadOnlyList<string> ListNames(string directory) =>
        failures.TryGetValue("list:" + directory, out Exception? failure) ? throw failure : directories[directory];

    public Stream OpenRead(string path) =>
        failures.TryGetValue("read:" + path, out Exception? failure) ? throw failure : new MemoryStream(Encoding.UTF8.GetBytes(contents[path]));

    private FakeDuffFileSystem AddToParent(string path)
    {
        int slash = path.LastIndexOf('/');
        if (slash > 0 && directories.TryGetValue(path[..slash], out List<string>? names))
        {
            names.Add(path[(slash + 1)..]);
        }

        return this;
    }
}
