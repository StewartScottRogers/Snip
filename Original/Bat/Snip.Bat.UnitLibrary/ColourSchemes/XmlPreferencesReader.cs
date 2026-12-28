using System.Xml;

namespace Snip.Bat.ColourSchemes;

/// <summary>Finds <c>AppleInterfaceStyle</c> in an XML property list, reading it node by node: no tree is built, no DTD is
/// read and nothing recurses, so no content takes more than time in proportion to its length.</summary>
internal static class XmlPreferencesReader
{
    /// <summary>Reads the whole property list.</summary>
    /// <param name="file">The XML.</param>
    /// <returns>The appearance it gives, or <see langword="null"/> when it is not XML or its value is no dictionary.</returns>
    public static AppearanceStyle? Read(byte[] file)
    {
        XmlReaderSettings settings = new() { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
        try
        {
            using XmlReader xml = XmlReader.Create(new MemoryStream(file), settings);
            AppearanceStyle? style = MoveIntoRootDictionary(xml) ? ReadDictionary(xml) : null;
            while (style is not null && xml.Read())
            {
                // The rest has to be XML too.
            }

            return style;
        }
        catch (XmlException)
        {
            return null;
        }
    }

    // Leaves the reader on the dictionary's start tag.
    private static bool MoveIntoRootDictionary(XmlReader xml)
    {
        xml.MoveToContent();
        if (xml.Name != "plist")
        {
            return false;
        }

        xml.Read();
        return xml.MoveToContent() == XmlNodeType.Element && xml.Name == "dict";
    }

    private static AppearanceStyle? ReadDictionary(XmlReader xml)
    {
        if (xml.IsEmptyElement)
        {
            return new AppearanceStyle(null);
        }

        xml.Read();
        string? key = null;
        string? style = null;
        while (xml.MoveToContent() == XmlNodeType.Element)
        {
            if (xml.Name == "key")
            {
                key = xml.ReadElementContentAsString();
                continue;
            }

            if (key == AppearanceStyle.Key)
            {
                style = ReadStringOrSkip(xml);
            }
            else
            {
                xml.Skip();
            }

            key = null;
        }

        return xml.NodeType == XmlNodeType.EndElement ? new AppearanceStyle(style) : null;
    }

    private static string? ReadStringOrSkip(XmlReader xml)
    {
        if (xml.Name == "string")
        {
            return xml.ReadElementContentAsString();
        }

        xml.Skip();
        return null;
    }
}
