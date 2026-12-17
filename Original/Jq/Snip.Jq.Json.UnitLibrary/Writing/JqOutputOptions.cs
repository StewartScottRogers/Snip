namespace Snip.Jq.Json.Writing;

/// <summary>How jq-1.8.2 writes each result of the program: the dump options and the raw, <c>-j</c>, <c>--raw-output0</c> and <c>--seq</c> choices.</summary>
public sealed record JqOutputOptions
{
    /// <summary>Gets how a result that is not written raw is dumped.</summary>
    public JqDumpOptions Dump { get; init; } = new();

    /// <summary>Gets a value indicating whether a string result is written as its text, unquoted (<c>-r</c>, <c>-j</c>, <c>--raw-output0</c>).</summary>
    public bool RawOutput { get; init; }

    /// <summary>Gets a value indicating whether no line feed follows each result (<c>-j</c>, <c>--raw-output0</c>).</summary>
    public bool NoLineFeed { get; init; }

    /// <summary>Gets a value indicating whether a NUL follows each result (<c>--raw-output0</c>).</summary>
    public bool NulAfterEachResult { get; init; }

    /// <summary>Gets a value indicating whether an ASCII record separator (0x1E) comes before each dumped result (<c>--seq</c>).</summary>
    public bool Seq { get; init; }
}
