using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// A jq runtime error: the value <c>error</c> raised, which <c>try</c> catches and the host reports.
/// </summary>
public sealed class JqError : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="JqError"/> class with a string message.
    /// </summary>
    /// <param name="message">The message, raised as a jq string.</param>
    public JqError(string message)
        : this(new JqString(message))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="JqError"/> class with any value.
    /// </summary>
    /// <param name="value">The value raised.</param>
    public JqError(JqValue value)
        : base(DescribeValue(value))
    {
        Value = value;
    }

    /// <summary>
    /// Gets the value raised.
    /// </summary>
    public JqValue Value { get; }

    /// <summary>
    /// Gets a value indicating whether the value raised is a string, which jq reports as it is; any other value jq
    /// reports as compact JSON after <c>(not a string)</c>.
    /// </summary>
    public bool IsString => Value is JqString;

    private static string DescribeValue(JqValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value is JqString text ? text.Value : JqValueText.ToJson(value);
    }
}
