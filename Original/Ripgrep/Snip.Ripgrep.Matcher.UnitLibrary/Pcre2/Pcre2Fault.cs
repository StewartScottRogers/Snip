using System.Text;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>ripgrep 16.0.0's error text for a <c>-P</c> pattern PCRE2 refuses.</summary>
/// <param name="Pattern">The whole pattern PCRE2 is given.</param>
/// <param name="Index">Where in it the fault is, in characters of .NET.</param>
/// <param name="Reason">PCRE2's reason, or that snip search lacks something PCRE2 has.</param>
/// <param name="BytesPast">How many bytes past that index PCRE2 says it is; negative for before it.</param>
internal sealed record Pcre2Fault(string Pattern, int Index, string Reason, int BytesPast = 0)
{
    /// <summary>A part of PCRE2 that .NET cannot do, which is refused so that it is never read as something else (ADR-0034).</summary>
    /// <param name="pattern">The whole pattern.</param>
    /// <param name="index">Where the part is.</param>
    /// <param name="feature">What it is.</param>
    public static Pcre2Fault Unsupported(string pattern, int index, string feature) => new(pattern, index, $"snip search does not support {feature}");

    /// <summary>The exception to throw. Its offset is in bytes of UTF-8, as PCRE2 counts.</summary>
    public RipgrepPatternException ToException()
    {
        int offset = Encoding.UTF8.GetByteCount(Pattern.AsSpan(0, Index)) + BytesPast;
        return new RipgrepPatternException($"rg: PCRE2: error compiling pattern at offset {offset}: {Reason}\n");
    }
}
