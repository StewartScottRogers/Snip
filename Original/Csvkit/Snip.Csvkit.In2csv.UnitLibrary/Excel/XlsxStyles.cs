using System.Xml.Linq;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.Excel;

/// <summary>
/// What openpyxl 3.1.5's <c>apply_stylesheet</c> (<c>openpyxl/styles/stylesheet.py</c> lines 199-240) keeps of
/// <c>xl/styles.xml</c> for reading values: each cell style's number format, with custom identifiers rebased from 164
/// (<c>_normalise_numbers</c>, lines 165-190), and which styles are dates and durations.
/// </summary>
internal sealed class XlsxStyles
{
    private static readonly AgateWarningSite NoStylesheet = new("openpyxl/styles/stylesheet.py", 232, "warn(\"Workbook contains no stylesheet, using openpyxl's defaults\")");
    private static readonly AgateWarningSite NoDefaultStyle = new("openpyxl/styles/stylesheet.py", 237, "warn(\"Workbook contains no default style, apply openpyxl's default\")");

    private readonly IReadOnlyList<int> styleFormatIds;
    private readonly IReadOnlyList<string> customFormats;
    private readonly HashSet<int> dateStyles;
    private readonly HashSet<int> timeDeltaStyles;

    private XlsxStyles(IReadOnlyList<int> styleFormatIds, IReadOnlyList<string> customFormats, HashSet<int> dateStyles, HashSet<int> timeDeltaStyles)
    {
        this.styleFormatIds = styleFormatIds;
        this.customFormats = customFormats;
        this.dateStyles = dateStyles;
        this.timeDeltaStyles = timeDeltaStyles;
    }

    /// <summary>Gets a new workbook's styles: one style in the General format, none a date.</summary>
    public static XlsxStyles Default { get; } = new([0], [], [], []);

    /// <summary>
    /// <c>apply_stylesheet</c>: the styles of <paramref name="stylesheet"/>, or the defaults with a <c>UserWarning</c>
    /// when it has no cell styles; a second warning when it names no cell style (<c>cellStyles</c>).
    /// </summary>
    /// <param name="stylesheet">The parsed <c>xl/styles.xml</c>.</param>
    /// <param name="warnings">Where Python's warnings go.</param>
    /// <returns>The styles.</returns>
    public static XlsxStyles Read(XElement stylesheet, AgateWarnings warnings)
    {
        List<XElement> cellStyles = [.. XlsxXml.Grandchildren(stylesheet, "cellXfs", "xf")];
        if (cellStyles.Count == 0)
        {
            warnings.Warn(NoStylesheet, "UserWarning", "Workbook contains no stylesheet, using openpyxl's defaults");
            return Default;
        }

        if (!XlsxXml.Grandchildren(stylesheet, "cellStyles", "cellStyle").Any())
        {
            warnings.Warn(NoDefaultStyle, "UserWarning", "Workbook contains no default style, apply openpyxl's default");
        }

        return Normalise(cellStyles.Select(FormatId), CustomFormats(stylesheet));
    }

    private static int FormatId(XElement element) => XlsxXml.IntegerAttribute(element, "numFmtId", 0);

    private static Dictionary<int, string> CustomFormats(XElement stylesheet)
    {
        Dictionary<int, string> custom = [];
        foreach (XElement format in XlsxXml.Grandchildren(stylesheet, "numFmts", "numFmt"))
        {
            custom[FormatId(format)] = (string?)format.Attribute("formatCode") ?? string.Empty;
        }

        return custom;
    }

    /// <summary>Whether the style's format is a date (<c>style_id in date_formats</c>).</summary>
    /// <param name="styleId">The cell's style identifier.</param>
    /// <returns>Whether its serial number is a date.</returns>
    public bool IsDate(int styleId) => dateStyles.Contains(styleId);

    /// <summary>Whether the style's format is a duration (<c>style_id in timedelta_formats</c>).</summary>
    /// <param name="styleId">The cell's style identifier.</param>
    /// <returns>Whether its serial number is a duration.</returns>
    public bool IsTimeDelta(int styleId) => timeDeltaStyles.Contains(styleId);

    /// <summary><c>ReadOnlyCell.number_format</c>: a built-in code (General when unknown) or the rebased custom code.</summary>
    /// <param name="styleId">The cell's style identifier.</param>
    /// <returns>The format code.</returns>
    /// <exception cref="PythonException"><c>IndexError</c> for a style the stylesheet does not have.</exception>
    public string NumberFormat(int styleId)
    {
        if (styleId < 0 || styleId >= styleFormatIds.Count)
        {
            throw new PythonException("IndexError", "list index out of range");
        }

        int formatId = styleFormatIds[styleId];
        return formatId < OpenpyxlNumberFormats.BuiltinFormatsMaxSize
            ? OpenpyxlNumberFormats.BuiltinFormats.GetValueOrDefault(formatId, "General")
            : customFormats[formatId - OpenpyxlNumberFormats.BuiltinFormatsMaxSize];
    }

    /// <summary><c>_normalise_numbers</c>: custom codes that are built-in take the built-in identifier, others an index from 164.</summary>
    private static XlsxStyles Normalise(IEnumerable<int> formatIds, Dictionary<int, string> custom)
    {
        List<int> normalised = [];
        List<string> formats = [];
        HashSet<int> dates = [];
        HashSet<int> timeDeltas = [];
        foreach (int formatId in formatIds)
        {
            (int id, string? code) = NormaliseOne(formatId, custom, formats);
            if (OpenpyxlNumberFormats.IsDateFormat(code))
            {
                dates.Add(normalised.Count);
            }

            if (OpenpyxlNumberFormats.IsTimeDeltaFormat(code))
            {
                timeDeltas.Add(normalised.Count);
            }

            normalised.Add(id);
        }

        return new XlsxStyles(normalised, formats, dates, timeDeltas);
    }

    private static (int Id, string? Code) NormaliseOne(int formatId, Dictionary<int, string> custom, List<string> formats)
    {
        if (!custom.TryGetValue(formatId, out string? code))
        {
            return (formatId, OpenpyxlNumberFormats.BuiltinFormats.GetValueOrDefault(formatId));
        }

        if (OpenpyxlNumberFormats.BuiltinFormatsReverse.TryGetValue(code, out int builtinId))
        {
            return (builtinId, code);
        }

        if (!formats.Contains(code, StringComparer.Ordinal))
        {
            formats.Add(code);
        }

        return (formats.IndexOf(code) + OpenpyxlNumberFormats.BuiltinFormatsMaxSize, code);
    }
}
