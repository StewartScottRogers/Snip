namespace Snip.Jq.Json.Reading;

/// <summary>What one step of reading gave.</summary>
public enum JqReadOutcome
{
    /// <summary>A value (with <c>--stream</c>, an event).</summary>
    Value,

    /// <summary>A parse error, with its message.</summary>
    Error,

    /// <summary>Nothing this step: call again, or give the parser its next buffer once none of the current one remains.</summary>
    NeedInput,

    /// <summary>The input has ended and holds nothing more.</summary>
    End,
}
