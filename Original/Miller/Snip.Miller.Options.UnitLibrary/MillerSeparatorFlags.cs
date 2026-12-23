using Snip.Miller.Formats.Abstractions;
using static Snip.Miller.Options.MillerFlagBuilder;

namespace Snip.Miller.Options;

/// <summary>Miller's separator flags: <c>--fs</c>, <c>--ifs</c>, <c>--ofs</c>, <c>--ps</c>, <c>--rs</c> and their kin.</summary>
internal static class MillerSeparatorFlags
{
    /// <summary>Gets the section's flags.</summary>
    public static IEnumerable<MillerFlag> Flags => [.. InputSeparatorFlags, .. RecordAndOutputSeparatorFlags, .. PairedSeparatorFlags];

    private static IEnumerable<MillerFlag> InputSeparatorFlags =>
    [
        Valued("--ifs", (o, v) => SetIfs(o.Reader, v)),
        Checked("--ifs-regex", (o, v) => SetIfsRegex(o.Reader, v)),
        Valued("--ips", (o, v) => SetIps(o.Reader, v)),
        Checked("--ips-regex", (o, v) => SetIpsRegex(o.Reader, v)),
    ];

    private static IEnumerable<MillerFlag> RecordAndOutputSeparatorFlags =>
    [
        Valued("--irs", (o, v) => SetIrs(o.Reader, v)),
        Switch("--repifs", o =>
        {
            o.Reader.AllowRepeatIfs = true;
            o.Reader.AllowRepeatIfsWasSpecified = true;
        }),
        Valued("--ors", (o, v) => SetOrs(o.Writer, v)),
        Valued("--ofs", (o, v) => SetOfs(o.Writer, v)),
    ];

    private static IEnumerable<MillerFlag> PairedSeparatorFlags =>
    [
        Valued("--ops", (o, v) => SetOps(o.Writer, v)),
        Valued("--rs", (o, v) =>
        {
            SetIrs(o.Reader, v);
            SetOrs(o.Writer, v);
        }),
        Valued("--fs", (o, v) =>
        {
            SetIfs(o.Reader, v);
            SetOfsUnlessAuto(o.Writer, v);
        }),
        Valued("--ps", (o, v) =>
        {
            SetIps(o.Reader, v);
            SetOps(o.Writer, v);
        }),
    ];

    private static void SetIfs(MillerReaderOptions reader, string value)
    {
        if (value != "auto")
        {
            reader.Ifs = MillerSeparatorNames.Separator(value);
            reader.IfsWasSpecified = true;
        }
    }

    /// <summary>Sets the field separator regex, or gives mlr's message when Go refuses it: Go compiles it here, whatever the input format.</summary>
    private static string? SetIfsRegex(MillerReaderOptions reader, string value)
    {
        if (value == "auto")
        {
            return null;
        }

        reader.IfsRegex = MillerSeparatorNames.Regex(value);
        reader.IfsWasSpecified = true;
        return RegexError(reader.IfsRegex);
    }

    /// <summary>Sets the pair separator regex, or gives mlr's message when Go refuses it.</summary>
    private static string? SetIpsRegex(MillerReaderOptions reader, string value)
    {
        reader.IpsRegex = MillerSeparatorNames.Regex(value);
        reader.IpsWasSpecified = true;
        return RegexError(reader.IpsRegex);
    }

    /// <summary>Gives mlr's message for a pattern Go refuses, else <see langword="null"/>; a pattern only .NET refuses is left to the reader that uses it.</summary>
    private static string? RegexError(string pattern)
    {
        try
        {
            GoRegexSyntax.Check(pattern);
            return null;
        }
        catch (MillerFormatException exception)
        {
            return exception.Message;
        }
    }

    private static void SetIps(MillerReaderOptions reader, string value)
    {
        reader.Ips = MillerSeparatorNames.Separator(value);
        reader.IpsWasSpecified = true;
    }

    private static void SetIrs(MillerReaderOptions reader, string value)
    {
        if (value != "auto")
        {
            reader.Irs = MillerSeparatorNames.Separator(value);
            reader.IrsWasSpecified = true;
        }
    }

    private static void SetOrs(MillerWriterOptions writer, string value)
    {
        if (value != "auto")
        {
            writer.Ors = MillerSeparatorNames.Separator(value);
            writer.OrsWasSpecified = true;
        }
    }

    private static void SetOfs(MillerWriterOptions writer, string value)
    {
        writer.Ofs = MillerSeparatorNames.Separator(value);
        writer.OfsWasSpecified = true;
    }

    private static void SetOfsUnlessAuto(MillerWriterOptions writer, string value)
    {
        if (value != "auto")
        {
            SetOfs(writer, value);
        }
    }

    private static void SetOps(MillerWriterOptions writer, string value)
    {
        writer.Ops = MillerSeparatorNames.Separator(value);
        writer.OpsWasSpecified = true;
    }
}
