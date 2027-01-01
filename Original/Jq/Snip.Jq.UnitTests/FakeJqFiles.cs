using System.Text;
using Snip.Jq.Evaluator.Modules;
using Snip.Jq.Options;

namespace Snip.Jq;

/// <summary>An in-memory disk under <c>/work</c>: files by path as given, and directories, which cannot be opened.</summary>
internal sealed class FakeJqFiles : IJqFiles
{
    public const string WorkingDirectory = "/work";

    private readonly Dictionary<string, byte[]> files = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Stream> streams = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> unopenable = new(StringComparer.Ordinal);
    private readonly HashSet<string> directories = new(StringComparer.Ordinal);

    public FakeJqFiles WithFile(string path, string text)
    {
        files[path] = Encoding.UTF8.GetBytes(text);
        return this;
    }

    public FakeJqFiles WithFile(string path, byte[] bytes)
    {
        files[path] = bytes;
        return this;
    }

    public FakeJqFiles WithInputStream(string path, Stream content)
    {
        streams[path] = content;
        return this;
    }

    public FakeJqFiles WithDirectory(string path)
    {
        directories.Add(path);
        return this;
    }

    public FakeJqFiles WithUnopenable(string path, string reason)
    {
        unopenable[path] = reason;
        return this;
    }

    public bool Exists(string path) => files.ContainsKey(path) || directories.Contains(path);

    public string ResolvePath(string path) => path == "." ? WorkingDirectory : path.StartsWith('/') ? path : WorkingDirectory + "/" + path;

    public JqModuleFileContent Load(string path) => Read(path, "It's a directory");

    public JqInputFile OpenInput(string path)
    {
        if (unopenable.TryGetValue(path, out string? reason))
        {
            return new JqInputFile(null, reason);
        }

        if (streams.TryGetValue(path, out Stream? stream))
        {
            return new JqInputFile(stream, null);
        }

        JqModuleFileContent content = Read(path, "Is a directory");
        return content.Bytes is null ? new JqInputFile(null, content.OpenFailure) : new JqInputFile(new MemoryStream(content.Bytes), null);
    }

    JqModuleFileContent IJqModuleFiles.Read(string path) => Load(path);

    JqArgumentFileContent IJqArgumentFileReader.Read(string path)
    {
        JqModuleFileContent content = Load(path);
        return content.Bytes is null ? JqArgumentFileContent.FromOpenFailure(content.OpenFailure!) : JqArgumentFileContent.FromBytes(content.Bytes);
    }

    private JqModuleFileContent Read(string path, string directoryReason)
    {
        if (directories.Contains(path))
        {
            return JqModuleFileContent.FromOpenFailure(directoryReason);
        }

        return files.TryGetValue(path, out byte[]? bytes) ? JqModuleFileContent.FromBytes(bytes) : JqModuleFileContent.FromOpenFailure("No such file or directory");
    }
}
