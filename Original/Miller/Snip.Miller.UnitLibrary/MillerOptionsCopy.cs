using Snip.Miller.Options;

namespace Snip.Miller;

/// <summary>
/// Copies the main options for a verb that applies main flags of its own on top of them, as Go copies its options:
/// <c>join</c>'s left-file input flags and <c>put</c>'s and <c>filter</c>'s writer flags for redirected output.
/// </summary>
internal static class MillerOptionsCopy
{
    /// <summary>Makes new options holding a copy of <paramref name="source"/>'s input and output options and type inference.</summary>
    /// <param name="source">The main options.</param>
    /// <returns>The copy.</returns>
    public static MillerOptions Of(MillerOptions source)
    {
        MillerOptions copy = new() { TypeInference = source.TypeInference };
        CopySeparators(source.Reader, copy.Reader);
        CopyInputSwitches(source.Reader, copy.Reader);
        CopyOutput(source.Writer, copy.Writer);
        CopyOutputSwitches(source.Writer, copy.Writer);
        return copy;
    }

    private static void CopySeparators(MillerReaderOptions from, MillerReaderOptions to)
    {
        to.InputFileFormat = from.InputFileFormat;
        to.Ifs = from.Ifs;
        to.Ips = from.Ips;
        to.Irs = from.Irs;
        to.AllowRepeatIfs = from.AllowRepeatIfs;
        to.IfsRegex = from.IfsRegex;
        to.IpsRegex = from.IpsRegex;
        to.IfsWasSpecified = from.IfsWasSpecified;
        to.IpsWasSpecified = from.IpsWasSpecified;
        to.IrsWasSpecified = from.IrsWasSpecified;
        to.AllowRepeatIfsWasSpecified = from.AllowRepeatIfsWasSpecified;
    }

    private static void CopyInputSwitches(MillerReaderOptions from, MillerReaderOptions to)
    {
        to.DedupeFieldNames = from.DedupeFieldNames;
        to.UseImplicitHeader = from.UseImplicitHeader;
        to.AllowRaggedCsvInput = from.AllowRaggedCsvInput;
        to.CsvLazyQuotes = from.CsvLazyQuotes;
        to.CsvTrimLeadingSpace = from.CsvTrimLeadingSpace;
        to.BarredPprintInput = from.BarredPprintInput;
        to.FixedWidthSpec = from.FixedWidthSpec;
        to.CommentHandling = from.CommentHandling;
        to.CommentString = from.CommentString;
        to.FileInputEncoding = from.FileInputEncoding;
        to.Prepipe = from.Prepipe;
        to.PrepipeIsRaw = from.PrepipeIsRaw;
    }

    private static void CopyOutput(MillerWriterOptions from, MillerWriterOptions to)
    {
        to.OutputFileFormat = from.OutputFileFormat;
        to.Ors = from.Ors;
        to.Ofs = from.Ofs;
        to.Ops = from.Ops;
        to.FlattenSeparator = from.FlattenSeparator;
        to.OfsWasSpecified = from.OfsWasSpecified;
        to.OpsWasSpecified = from.OpsWasSpecified;
        to.OrsWasSpecified = from.OrsWasSpecified;
        to.AutoFlatten = from.AutoFlatten;
        to.AutoUnflatten = from.AutoUnflatten;
    }

    private static void CopyOutputSwitches(MillerWriterOptions from, MillerWriterOptions to)
    {
        to.HeaderlessOutput = from.HeaderlessOutput;
        to.BarredPprintOutput = from.BarredPprintOutput;
        to.BarredUseUnicode = from.BarredUseUnicode;
        to.RightAlignedPprintOutput = from.RightAlignedPprintOutput;
        to.RightAlignedXtabOutput = from.RightAlignedXtabOutput;
        to.MarkdownAlignedOutput = from.MarkdownAlignedOutput;
        to.RightAlignNumericOutput = from.RightAlignNumericOutput;
        to.WrapJsonOutputInOuterList = from.WrapJsonOutputInOuterList;
        to.WrapYamlOutputInOuterList = from.WrapYamlOutputInOuterList;
        to.JsonOutputMultiline = from.JsonOutputMultiline;
        to.JvQuoteAll = from.JvQuoteAll;
        to.CsvQuoteAll = from.CsvQuoteAll;
    }
}
