using System.Xml;
using System.Xml.Linq;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.Excel;

/// <summary>
/// How openpyxl 3.1.5 reads a part's XML: parsed whole with its whitespace kept (ElementTree keeps every text node),
/// children matched by local name as <c>Serialisable.from_tree</c> does, and integer attributes read with <c>int()</c>.
/// </summary>
internal static class XlsxXml
{
    /// <summary>The SpreadsheetML main namespace (<c>SHEET_MAIN_NS</c>), which the worksheet and shared string readers match exactly.</summary>
    public static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    /// <summary>Parses a part.</summary>
    /// <param name="bytes">The part's bytes.</param>
    /// <returns>The root element.</returns>
    /// <exception cref="PythonException"><c>xml.etree.ElementTree.ParseError</c> for XML that is not well formed.</exception>
    public static XElement Parse(byte[] bytes)
    {
        try
        {
            using MemoryStream stream = new(bytes);
            return XDocument.Load(stream, LoadOptions.PreserveWhitespace).Root!;
        }
        catch (XmlException error)
        {
            throw new PythonException("xml.etree.ElementTree.ParseError", error.Message);
        }
    }

    /// <summary>The child elements whose local name is <paramref name="localName"/>.</summary>
    /// <param name="element">The parent.</param>
    /// <param name="localName">The local name.</param>
    /// <returns>The children, in document order.</returns>
    public static IEnumerable<XElement> Children(XElement element, string localName) =>
        element.Elements().Where(child => child.Name.LocalName == localName);

    /// <summary>The <paramref name="item"/> children of every <paramref name="list"/> child, as <c>list/item</c> finds them.</summary>
    /// <param name="element">The parent.</param>
    /// <param name="list">The local name of the lists.</param>
    /// <param name="item">The local name of the items.</param>
    /// <returns>The items, in document order.</returns>
    public static IEnumerable<XElement> Grandchildren(XElement element, string list, string item) =>
        Children(element, list).SelectMany(child => Children(child, item));

    /// <summary>An attribute read with <c>int()</c>, or <paramref name="defaultValue"/> when it is absent.</summary>
    /// <param name="element">The element.</param>
    /// <param name="name">The attribute's name.</param>
    /// <param name="defaultValue">The value when the attribute is absent.</param>
    /// <returns>The integer.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> when the attribute is not an integer.</exception>
    public static int IntegerAttribute(XElement element, string name, int defaultValue)
    {
        string? text = (string?)element.Attribute(name);
        return text is null ? defaultValue : ParseInteger(text);
    }

    /// <summary><c>int(text)</c> for an identifier.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The integer.</returns>
    /// <exception cref="PythonException"><c>ValueError</c> when the text is not an integer.</exception>
    public static int ParseInteger(string text) =>
        PythonNumberText.ParseInteger(text) is { } value && value >= int.MinValue && value <= int.MaxValue
            ? (int)value
            : throw new PythonException("ValueError", $"invalid literal for int() with base 10: {PythonStrings.Repr(text)}");
}
