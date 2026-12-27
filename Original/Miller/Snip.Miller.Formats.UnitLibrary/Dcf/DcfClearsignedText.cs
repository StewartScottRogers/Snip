using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.Dcf;

/// <summary>
/// Takes the signed text out of an OpenPGP clearsigned input, as the control-file reader mlr 6.24.0 uses does: the signature has to
/// be there but is not checked, and what follows it is not read. The rules are those of <c>clearsign.Decode</c> in
/// <c>ProtonMail/go-crypto</c> 1.5.2 (BSD-3-Clause, ADR-0526), reimplemented and measured.
/// </summary>
internal static class DcfClearsignedText
{
    private const string MessageStart = "-----BEGIN PGP SIGNED MESSAGE-----";
    private const string SignatureStart = "-----BEGIN PGP SIGNATURE-----";
    private const string SignatureEnd = "-----END PGP SIGNATURE-----";
    private const string BlockStart = "-----BEGIN ";
    private const int ShortestBlockStartLength = 17;
    private const string DashEscape = "- ";

    private static readonly HashSet<string> HashNames = new(StringComparer.Ordinal)
    {
        "MD5", "SHA1", "RIPEMD160", "SHA224", "SHA256", "SHA384", "SHA512", "SHA3-256", "SHA3-512",
    };

    /// <summary>Tells whether an input is read as clearsigned: its first line starts with <c>-----BEGIN PGP </c>.</summary>
    /// <param name="firstLine">The input's first line.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool Starts(string firstLine) => firstLine.StartsWith("-----BEGIN PGP ", StringComparison.Ordinal);

    /// <summary>Reads the signed text's lines.</summary>
    /// <param name="input">The input's lines from the first one, not yet moved to it.</param>
    /// <returns>The lines, each but the last with a carriage return, since the signed text ends its lines with both.</returns>
    /// <exception cref="MillerFormatException">The input is not one whole clearsigned message.</exception>
    public static IReadOnlyList<string> Unwrap(IEnumerable<string> input)
    {
        using IEnumerator<string> lines = input.GetEnumerator();
        SkipToMessage(lines);
        SkipHashHeaders(lines);
        List<string> signed = SignedLines(lines);
        CheckSignature(lines);
        return signed;
    }

    private static void SkipToMessage(IEnumerator<string> lines)
    {
        string line;
        do
        {
            line = Next(lines);
        }
        while (!line.StartsWith(MessageStart, StringComparison.Ordinal));

        Require(WithoutCarriageReturn(line) == MessageStart);
    }

    private static void SkipHashHeaders(IEnumerator<string> lines)
    {
        string header = WithoutCarriageReturn(Next(lines));
        while (!string.IsNullOrWhiteSpace(header))
        {
            Require(IsHashHeader(header));
            header = WithoutCarriageReturn(Next(lines));
        }
    }

    private static bool IsHashHeader(string header)
    {
        int colon = header.IndexOf(':', StringComparison.Ordinal);
        return colon >= 0
            && !header.AsSpan().ContainsAnyExceptInRange(' ', '~')
            && header.AsSpan(0, colon).Trim() is "Hash"
            && header[(colon + 1)..].Split(',').All(name => HashNames.Contains(name.Trim().ToUpperInvariant()));
    }

    /// <summary>Reads the lines up to the one that starts the signature, undoing the dash escapes and dropping blanks at each end of line.</summary>
    private static List<string> SignedLines(IEnumerator<string> lines)
    {
        List<string> signed = [];
        for (string line = WithoutCarriageReturn(Next(lines)); line != SignatureStart; line = WithoutCarriageReturn(Next(lines)))
        {
            if (signed.Count > 0)
            {
                signed[^1] += "\r";
            }

            string text = line.StartsWith(DashEscape, StringComparison.Ordinal) ? line[DashEscape.Length..] : line;
            signed.Add(text.TrimEnd(' ', '\t'));
        }

        return signed;
    }

    /// <summary>
    /// Reads to the signature's end, and requires a blank line that closes the headers of an armour block before it. A header line without
    /// a colon gives up that block, and the next line that starts one is looked for.
    /// </summary>
    private static void CheckSignature(IEnumerator<string> lines)
    {
        bool inHeaders = true;
        bool headersClosed = false;
        for (string line = Next(lines); !line.StartsWith(SignatureEnd, StringComparison.Ordinal); line = Next(lines))
        {
            string trimmed = line.Trim();
            headersClosed |= inHeaders && trimmed.Length == 0;
            inHeaders = inHeaders ? trimmed.Contains(':', StringComparison.Ordinal) : IsBlockStart(trimmed);
        }

        Require(headersClosed);
    }

    private static bool IsBlockStart(string trimmed) => trimmed.Length >= ShortestBlockStartLength && trimmed.StartsWith(BlockStart, StringComparison.Ordinal);

    private static string WithoutCarriageReturn(string line) => line.EndsWith('\r') ? line[..^1] : line;

    private static string Next(IEnumerator<string> lines)
    {
        Require(lines.MoveNext());
        return lines.Current;
    }

    private static void Require(bool holds)
    {
        if (!holds)
        {
            throw new MillerFormatException("mlr: Invalid clearsigned input");
        }
    }
}
