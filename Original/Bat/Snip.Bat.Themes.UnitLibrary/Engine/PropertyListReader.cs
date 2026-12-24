using System.Xml;
using System.Xml.Linq;

namespace Snip.Bat.Themes.Engine;

/// <summary>Reads an XML property list into plain values: a <c>dict</c> becomes a dictionary, an <c>array</c> a list, a <c>string</c> a string, and any other value its element.</summary>
internal static class PropertyListReader
{
    // How deep elements may nest. A theme needs 7. More would take time that grows with the square of the depth, and then the stack.
    private const int DeepestElement = 50;

    /// <summary>Reads the property list's one top-level value. Its XML declaration is dropped first, wherever it stands, since syntect reads a theme whose declaration follows a comment (Nord).</summary>
    /// <param name="reader">The property list's XML.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ThemeReadException">The text is not XML, has no <c>plist</c> value or nests values too deeply. Only the first has an inner exception.</exception>
    public static object Read(TextReader reader)
    {
        XmlReaderSettings settings = new() { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
        XDocument document;
        try
        {
            string text = WithoutXmlDeclaration(reader.ReadToEnd());
            ThrowIfTooDeep(text, settings);
            using XmlReader xml = XmlReader.Create(new StringReader(text), settings);
            document = XDocument.Load(xml);
        }
        catch (XmlException exception)
        {
            throw new ThemeReadException($"The theme is not XML: {exception.Message}", exception);
        }

        XElement? value = document.Root!.Elements().FirstOrDefault();
        return value is null ? throw new ThemeReadException("The property list holds no value.") : ValueOf(value);
    }

    private static void ThrowIfTooDeep(string text, XmlReaderSettings settings)
    {
        using XmlReader xml = XmlReader.Create(new StringReader(text), settings);
        while (xml.Read())
        {
            if (xml.Depth > DeepestElement)
            {
                throw new ThemeReadException("The property list nests values too deeply.");
            }
        }
    }

    private static object ValueOf(XElement element) => element.Name.LocalName switch
    {
        "dict" => DictionaryOf(element),
        "array" => element.Elements().Select(ValueOf).ToList(),
        "string" => element.Value,
        _ => element,
    };

    private static Dictionary<string, object> DictionaryOf(XElement element)
    {
        Dictionary<string, object> dictionary = new(StringComparer.Ordinal);
        string? key = null;
        foreach (XElement child in element.Elements())
        {
            if (child.Name.LocalName == "key")
            {
                key = child.Value;
            }
            else if (key is not null)
            {
                dictionary[key] = ValueOf(child);
                key = null;
            }
        }

        return dictionary;
    }

    private static string WithoutXmlDeclaration(string text)
    {
        int start = text.IndexOf("<?xml", StringComparison.Ordinal);
        int end = start < 0 ? -1 : text.IndexOf("?>", start, StringComparison.Ordinal);
        return end < 0 ? text : text.Remove(start, end + 2 - start);
    }
}
