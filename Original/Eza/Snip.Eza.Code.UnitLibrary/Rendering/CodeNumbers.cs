using System.Globalization;

namespace Snip.Eza.Code.Rendering;

/// <summary>Writes the counts and shares as eza 0.23.5 does. Measured: only the Windows build puts commas between thousands.</summary>
/// <param name="groupsDigits">Whether to put commas between thousands.</param>
internal sealed class CodeNumbers(bool groupsDigits)
{
    /// <summary>Writes a count.</summary>
    /// <param name="count">The count.</param>
    /// <returns>Its digits.</returns>
    public string Count(long count) => count.ToString(groupsDigits ? "#,0" : "0", CultureInfo.InvariantCulture);

    /// <summary>Writes a share with one decimal, a tie going to the even digit (one line of 16 is <c>6.2%</c>).</summary>
    /// <param name="code">The part.</param>
    /// <param name="total">The whole.</param>
    /// <returns>The share, or <see langword="null"/> of a whole of nothing.</returns>
    public static string? Percent(long code, long total) =>
        total == 0 ? null : (code * 100.0 / total).ToString("F1", CultureInfo.InvariantCulture) + "%";
}
