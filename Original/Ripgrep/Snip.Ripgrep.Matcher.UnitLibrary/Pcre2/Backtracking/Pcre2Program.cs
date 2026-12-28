namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>A pattern written as instructions for <see cref="Pcre2Machine"/>.</summary>
/// <param name="Instructions">The pattern, which starts at the first, and then the subroutines of the groups that are called.</param>
/// <param name="GroupCount">How many numbers the pattern's groups have.</param>
/// <param name="RegisterCount">How many registers matching needs.</param>
/// <param name="GroupNumbers">The numbers of the named groups.</param>
internal sealed record Pcre2Program(
    IReadOnlyList<Pcre2Instruction> Instructions, int GroupCount, int RegisterCount, IReadOnlyDictionary<string, int> GroupNumbers)
{
    /// <summary>
    /// The bytes of UTF-8 a match can start with, when PCRE2 looks for one of them before it tries to match and a <c>(*COMMIT)</c> makes that
    /// matter; else empty.
    /// </summary>
    public IReadOnlyList<byte> FirstBytes { get; init; } = [];
}
