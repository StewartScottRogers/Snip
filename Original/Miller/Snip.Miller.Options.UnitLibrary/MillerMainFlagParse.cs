namespace Snip.Miller.Options;

/// <summary>The answer of <see cref="MillerMainFlags.Parse"/>.</summary>
/// <param name="IsMainFlag">Whether a main flag has the name.</param>
/// <param name="End">For a flag taken, the index just after it and its values.</param>
/// <param name="ErrorMessage">For a main flag used wrongly, mlr's whole message without a final newline; else <see langword="null"/>.</param>
public sealed record MillerMainFlagParse(bool IsMainFlag, int End, string? ErrorMessage)
{
    /// <summary>Makes the answer for a main flag that took its values.</summary>
    /// <param name="end">The index just after the flag and its values.</param>
    /// <returns>The answer.</returns>
    public static MillerMainFlagParse Taken(int end) => new(true, end, null);

    /// <summary>Makes the answer for a name no main flag has.</summary>
    /// <returns>The answer.</returns>
    public static MillerMainFlagParse NotAMainFlag() => new(false, 0, null);

    /// <summary>Makes the answer for a main flag used wrongly, such as one missing its value.</summary>
    /// <param name="errorMessage">mlr's whole message, without a final newline.</param>
    /// <returns>The answer.</returns>
    public static MillerMainFlagParse Failed(string errorMessage) => new(true, 0, errorMessage);
}
