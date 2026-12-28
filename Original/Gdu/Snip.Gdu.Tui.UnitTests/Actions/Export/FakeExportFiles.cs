using System.Text;

namespace Snip.Gdu.Tui.Actions.Export;

/// <summary>Records what the UI would write.</summary>
internal sealed class FakeExportFiles : IExportFiles
{
    public List<(string Path, string Export)> Written { get; } = [];

    /// <summary>The answer to every write; null lets it pass.</summary>
    public string? Error { get; set; }

    public string? Write(string path, ReadOnlyMemory<byte> export)
    {
        Written.Add((path, Encoding.UTF8.GetString(export.Span)));
        return Error;
    }
}
