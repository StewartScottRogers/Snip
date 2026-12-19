namespace Snip.Fzf.Process.Templates;

/// <summary>Keeps the files the <c>f</c> flag writes in memory and records which were deleted.</summary>
internal sealed class RecordingTemporaryFileStore : IFzfTemporaryFileStore
{
    public Dictionary<string, string> Files { get; } = [];

    public List<string> Deleted { get; } = [];

    public bool FailsToCreate { get; init; }

    public string Create(string content)
    {
        if (this.FailsToCreate)
        {
            return string.Empty;
        }

        string path = "/tmp/fzf-temp-" + (this.Files.Count + 1);
        this.Files[path] = content;
        return path;
    }

    public void Delete(string path)
    {
        this.Deleted.Add(path);
        this.Files.Remove(path);
    }
}
