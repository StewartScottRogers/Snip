namespace Snip.Diff;

/// <summary>One side of a comparison, opened.</summary>
/// <param name="name">The name diff shows for it.</param>
/// <param name="content">Its bytes, none read yet.</param>
/// <param name="modified">The time its header line gives.</param>
internal sealed class DiffInput(string name, Stream content, DateTime modified) : IDisposable
{
    /// <summary>Gets the name diff shows.</summary>
    public string Name => name;

    /// <summary>Gets the bytes not yet read.</summary>
    public Stream Content => content;

    /// <summary>Gets the time, in UTC.</summary>
    public DateTime Modified => modified;

    /// <summary>Gets or sets the first block, read to look for a NUL byte.</summary>
    public byte[] FirstBlock { get; set; } = [];

    /// <summary>Gets a value indicating whether the bytes are closed with the input: not the host's standard input.</summary>
    public bool OwnsContent { get; init; }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (OwnsContent)
        {
            content.Dispose();
        }
    }
}
