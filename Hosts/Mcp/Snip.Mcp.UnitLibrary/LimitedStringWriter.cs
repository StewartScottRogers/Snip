namespace Snip.Mcp;

/// <summary>
/// Keeps one stream of a tool call's output in memory while the call's <see cref="OutputLimit"/> allows it. Once the limit is
/// passed every write throws, so a command that swallows the exception still adds nothing.
/// </summary>
/// <param name="limit">The limit the call's streams share.</param>
internal sealed class LimitedStringWriter(OutputLimit limit) : StringWriter
{
    // Every other Write, WriteLine and WriteAsync of a class derived from StringWriter ends in one of these three.

    /// <inheritdoc/>
    public override void Write(char value)
    {
        limit.Count(1);
        base.Write(value);
    }

    /// <inheritdoc/>
    public override void Write(char[] buffer, int index, int count)
    {
        limit.Count(count);
        base.Write(buffer, index, count);
    }

    /// <inheritdoc/>
    public override void Write(string? value)
    {
        limit.Count(value?.Length ?? 0);
        base.Write(value);
    }
}
