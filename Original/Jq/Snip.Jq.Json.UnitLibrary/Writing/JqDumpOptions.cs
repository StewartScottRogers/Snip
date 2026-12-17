namespace Snip.Jq.Json.Writing;

/// <summary>How jq-1.8.2 dumps one value as JSON text (its <c>dumpopts</c>).</summary>
public sealed record JqDumpOptions
{
    /// <summary>Gets a value indicating whether the output is pretty: a line per element and member (no <c>-c</c>). <c>--indent 0</c> is still pretty, with no indentation.</summary>
    public bool Pretty { get; init; } = true;

    /// <summary>Gets the number of spaces per level when pretty (<c>--indent n</c>, 0 to 7; 2 by default).</summary>
    public int IndentWidth { get; init; } = 2;

    /// <summary>Gets a value indicating whether each level is indented by one tab instead of spaces (<c>--tab</c>, or <c>--indent -1</c>).</summary>
    public bool UseTab { get; init; }

    /// <summary>Gets a value indicating whether every character outside ASCII is written as a <c>\uXXXX</c> escape (<c>-a</c>).</summary>
    public bool Ascii { get; init; }

    /// <summary>Gets a value indicating whether every object's keys are written in code point order (<c>-S</c>).</summary>
    public bool SortKeys { get; init; }

    /// <summary>Gets the colours to write with (<c>-C</c>), or <see langword="null"/> for monochrome output.</summary>
    public JqColours? Colours { get; init; }
}
