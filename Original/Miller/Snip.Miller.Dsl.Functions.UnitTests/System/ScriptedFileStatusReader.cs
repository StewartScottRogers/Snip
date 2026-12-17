namespace Snip.Miller.Dsl.Functions.SystemFunctions;

/// <summary>A file-status reader whose answer a test sets, and which records the path it was asked for.</summary>
internal sealed class ScriptedFileStatusReader : IMillerFileStatusReader
{
    public MillerFileStatus? Status { get; set; }

    public string? LastPath { get; private set; }

    public MillerFileStatus? ReadStatus(string path)
    {
        this.LastPath = path;
        return this.Status;
    }
}
