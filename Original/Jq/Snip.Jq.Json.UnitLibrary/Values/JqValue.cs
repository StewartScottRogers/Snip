namespace Snip.Jq.Json.Values;

/// <summary>One jq value: null, a boolean, a number, a string, an array or an object.</summary>
public abstract class JqValue
{
    /// <summary>The one <c>null</c> value.</summary>
    public static JqValue Null { get; } = new JqNull();

    /// <summary>The <c>true</c> value.</summary>
    public static JqBoolean True { get; } = new(true);

    /// <summary>The <c>false</c> value.</summary>
    public static JqBoolean False { get; } = new(false);

    /// <summary>Gets which kind of value this is.</summary>
    public abstract JqValueKind Kind { get; }
}
