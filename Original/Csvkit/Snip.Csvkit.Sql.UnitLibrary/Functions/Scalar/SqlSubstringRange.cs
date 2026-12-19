namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// The characters <c>substr(X,Y,Z)</c> takes (<c>lang_corefunc.html</c>), worked in 128-bit integers so no Y or Z
/// overflows: position Y counts from 1, or from the right when negative (-1 is the last character), and 0 lies just
/// before the first. The range runs Z characters on from there, or the abs(Z) before it when Z is negative, and keeps
/// only what lies inside X. Observed, sqlite3 3.50.4: an omitted Z is a billion (SQLite's length limit).
/// </summary>
internal static class SqlSubstringRange
{
    /// <summary>The range of a text or BLOB of <paramref name="count"/> characters or bytes.</summary>
    internal static Range Of(int count, long start, long? length)
    {
        Int128 first = start < 0 ? count + (Int128)start + 1 : start;
        Int128 size = length ?? SqlScalarArguments.LengthLimit;
        Int128 low = Hold(size < 0 ? first + size : first, count);
        Int128 high = Hold(size < 0 ? first : first + size, count);
        return high > low ? new Range((int)low - 1, (int)high - 1) : new Range(0, 0);
    }

    // A 1-based position held inside 1..count+1.
    private static Int128 Hold(Int128 position, int count) => Int128.Clamp(position, 1, count + 1);
}
