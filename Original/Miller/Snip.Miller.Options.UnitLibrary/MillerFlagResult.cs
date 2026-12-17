namespace Snip.Miller.Options;

/// <summary>What parsing one flag gave: the index after it, an error, or a request for information.</summary>
/// <param name="NextIndex">The index after the flag and its arguments.</param>
/// <param name="ErrorMessage">The whole error message, or <see langword="null"/>.</param>
/// <param name="InformationRequest">The flag asking for information to be printed, or <see langword="null"/>.</param>
internal sealed record MillerFlagResult(int NextIndex, string? ErrorMessage, string? InformationRequest)
{
    /// <summary>Makes the result of a flag that took its arguments.</summary>
    public static MillerFlagResult Advance(int nextIndex) => new(nextIndex, null, null);

    /// <summary>Makes the result of a flag that failed.</summary>
    public static MillerFlagResult Error(string errorMessage) => new(0, errorMessage, null);

    /// <summary>Makes the result of a flag that asks for information and an exit 0.</summary>
    public static MillerFlagResult Information(string request) => new(0, null, request);

    /// <summary>Gets a value indicating whether parsing goes on after this flag.</summary>
    public bool Continues => ErrorMessage is null && InformationRequest is null;
}
