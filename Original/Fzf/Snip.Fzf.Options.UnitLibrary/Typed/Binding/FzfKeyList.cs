namespace Snip.Fzf.Options.Typed.Binding;

/// <summary>
/// Reads a comma-separated list of key and event names, the <c>KEYS</c> argument of fzf 0.76.0's <c>trigger</c>,
/// <c>unbind</c>, <c>rebind</c> and <c>toggle-bind</c> actions, into triggers, as fzf's <c>parseKeyChords</c> does
/// and with the same checks as <c>--expect</c> and <c>--bind</c>.
/// </summary>
public static class FzfKeyList
{
    /// <summary>The message for an empty list, the one <c>--expect</c> gives for an empty value.</summary>
    public const string EmptyListMessage = "key names required";

    /// <summary>
    /// The triggers <paramref name="keys"/> names, in the order written, reading keys as fzf does on this platform.
    /// </summary>
    /// <exception cref="FormatException">
    /// The list is empty (<see cref="EmptyListMessage"/>) or names a key fzf does not know (<c>unsupported key: KEY</c>).
    /// </exception>
    public static IReadOnlyList<FzfBindingTrigger> Parse(string keys) => Parse(keys, OperatingSystem.IsWindows());

    /// <summary>
    /// The triggers <paramref name="keys"/> names, in the order written; <paramref name="isWindows"/> says whether
    /// <c>ctrl-h</c> and <c>ctrl-alt-h</c> are keys of their own (Windows) or <c>ctrl-backspace</c> and <c>ctrl-alt-backspace</c>.
    /// </summary>
    /// <exception cref="FormatException">The list is empty or names a key fzf does not know.</exception>
    internal static IReadOnlyList<FzfBindingTrigger> Parse(string keys, bool isWindows)
    {
        ArgumentNullException.ThrowIfNull(keys);
        try
        {
            return [.. FzfKeyNames.ParseKeyChords(keys, EmptyListMessage).Select(key => FzfKeyNames.Trigger(key, isWindows))];
        }
        catch (FzfOptionsException error)
        {
            throw new FormatException(error.Message, error);
        }
    }
}
