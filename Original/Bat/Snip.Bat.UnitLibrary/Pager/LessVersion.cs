using System.Globalization;

namespace Snip.Bat.Pager;

/// <summary>Which less a program is, read from its answer to <c>--version</c> (src/less.rs).</summary>
/// <param name="Number">The version's number, or <see langword="null"/> when it is not known.</param>
/// <param name="IsBusyBox">Whether it is BusyBox's less, which does not know <c>-K</c>.</param>
internal readonly record struct LessVersion(int? Number, bool IsBusyBox)
{
    private const string Prefix = "less ";

    /// <summary>Reads the version.</summary>
    /// <param name="answer">What the program answered to <c>--version</c>, or <see langword="null"/> when it could not be started.</param>
    /// <returns>The version.</returns>
    public static LessVersion Read(PagerVersionAnswer? answer) => answer switch
    {
        null => default,
        { Succeeded: true } => new LessVersion(ReadNumber(answer.Output), false),
        _ => new LessVersion(null, answer.Error.Contains("BusyBox ", StringComparison.Ordinal)),
    };

    private static int? ReadNumber(string output)
    {
        if (!output.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return null;
        }

        string version = output[Prefix.Length..];
        int end = version.AsSpan().IndexOfAnyExceptInRange('0', '9');
        return end >= 0 && int.TryParse(version.AsSpan(0, end), NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : null;
    }
}
