namespace Snip.Miller.Records;

/// <summary>
/// Makes error values with the reason mlr 6.24.0 gives, in the wordings of its <c>pkg/mlrval/mlrval_new.go</c>. Where the run keeps no
/// reasons (<see cref="MillerErrorReasons"/>) every method gives <see cref="MillerValue.Error"/> and words nothing.
/// </summary>
public static class MillerError
{
    /// <summary>Makes an error with a reason that is always the same, such as <c>exec: disabled by --no-shell / MLR_NO_SHELL</c>.</summary>
    /// <param name="reason">The reason.</param>
    /// <returns>The error.</returns>
    public static MillerValue Because(string reason)
    {
        ArgumentNullException.ThrowIfNull(reason);
        return MillerErrorReasons.AreKeptHere ? MillerValue.FromErrorReason(reason) : MillerValue.Error;
    }

    /// <summary>Makes an error with a reason that names values, given as an interpolated string: <c>Because($"madd: ... {value}")</c>.</summary>
    /// <param name="reason">The reason.</param>
    /// <returns>The error.</returns>
    public static MillerValue Because(MillerErrorReasonText reason) => reason.ToText() is string text ? MillerValue.FromErrorReason(text) : MillerValue.Error;

    /// <summary>Makes the error of a function whose arguments' types do not go together: <c>abs: unacceptable type string with value "x"</c>.</summary>
    /// <param name="function">The name mlr gives the function in the reason.</param>
    /// <param name="arguments">The arguments the reason names, at least one.</param>
    /// <returns>The error.</returns>
    public static MillerValue UnacceptableTypes(string function, params ReadOnlySpan<MillerValue> arguments)
    {
        if (!MillerErrorReasons.AreKeptHere)
        {
            return MillerValue.Error;
        }

        string plural = arguments.Length == 1 ? string.Empty : "s";
        string[] types = new string[arguments.Length];
        string[] texts = new string[arguments.Length];
        for (int index = 0; index < arguments.Length; index++)
        {
            types[index] = arguments[index].TypeName;
            texts[index] = MillerErrorReasonText.Of(arguments[index]);
        }

        return MillerValue.FromErrorReason($"{function}: unacceptable type{plural} {string.Join(", ", types)} with value{plural} {string.Join(", ", texts)}");
    }

    /// <summary>Makes the error of a function that needs another type: <c>urandint: unacceptable value "x" with type string; needed type int</c>.</summary>
    /// <param name="function">The name mlr gives the function in the reason.</param>
    /// <param name="argument">The argument.</param>
    /// <param name="neededType">What mlr says it needed, such as <c>int or float</c>.</param>
    /// <returns>The error.</returns>
    public static MillerValue NeededType(string function, MillerValue argument, string neededType)
    {
        ArgumentNullException.ThrowIfNull(argument);
        return Because($"{function}: unacceptable value {argument} with type {argument.TypeName}; needed type {neededType}");
    }

    /// <summary>Makes the error of a conversion of text that cannot be read: <c>int: unacceptable value "x" with type string</c>.</summary>
    /// <param name="function">The function's name.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The error.</returns>
    public static MillerValue UnacceptableValue(string function, MillerValue argument)
    {
        ArgumentNullException.ThrowIfNull(argument);
        return Because($"{function}: unacceptable value {argument} with type {argument.TypeName}");
    }
}
