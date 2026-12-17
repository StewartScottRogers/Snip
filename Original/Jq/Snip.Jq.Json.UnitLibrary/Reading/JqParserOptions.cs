namespace Snip.Jq.Json.Reading;

/// <summary>How <see cref="JqJsonParser"/> reads JSON text: jq's <c>JV_PARSE_*</c> flags.</summary>
[Flags]
public enum JqParserOptions
{
    /// <summary>Whole values, one after another (<c>1 2</c>).</summary>
    None = 0,

    /// <summary><c>--seq</c>: application/json-seq, each value after an ASCII RS (0x1E).</summary>
    Seq = 1,

    /// <summary><c>--stream</c>: <c>[path, leaf]</c> and closing <c>[path]</c> events instead of whole values.</summary>
    Stream = 2,

    /// <summary><c>--stream-errors</c>: with <see cref="Stream"/>, a parse error is the value <c>[message, path]</c>; ignored without it.</summary>
    StreamErrors = 4,
}
