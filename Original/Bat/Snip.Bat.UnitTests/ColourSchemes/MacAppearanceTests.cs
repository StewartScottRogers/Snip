using System.Text;
using Snip.Bat.Syntax.Selection.Mapping;
using Snip.Bat.Themes.Selection;

namespace Snip.Bat.ColourSchemes;

/// <summary><c>--theme=auto:system</c> over preferences files in a temporary directory.</summary>
[TestClass]
public sealed class MacAppearanceTests : IDisposable
{
    private const string Key = "AppleInterfaceStyle";

    private readonly DirectoryInfo home = Directory.CreateTempSubdirectory("snip-appearance-");

    public void Dispose() => home.Delete(recursive: true);

    [TestMethod]
    [DataRow("Dark", ColourScheme.Dark)]
    [DataRow("Light", ColourScheme.Light)]
    [DataRow("dark", ColourScheme.Light)]
    [DataRow("Darker than dark", ColourScheme.Light)]
    public void ReadColourScheme_BinaryList_ReadsTheStyle(string style, ColourScheme expected)
    {
        Write(Preferences(style));

        Assert.AreEqual(expected, MacAppearance.ReadColourScheme(home.FullName));
    }

    [TestMethod]
    public void ReadColourScheme_NoHomeOrNoFileOrAnEmptyOne_IsNone()
    {
        Assert.IsNull(MacAppearance.ReadColourScheme(null));
        Assert.IsNull(MacAppearance.ReadColourScheme(home.FullName));
        Assert.IsNull(MacAppearance.ReadColourScheme("\0"));
        Write([]);
        Assert.IsNull(MacAppearance.ReadColourScheme(home.FullName));
    }

    [TestMethod]
    public void ReadColourScheme_TooLargeAFile_IsNone()
    {
        Write(Preferences("Dark"));
        using (FileStream stream = File.OpenWrite(PreferencesFile()))
        {
            stream.SetLength(MacAppearance.LargestFile + 1);
        }

        Assert.IsNull(MacAppearance.ReadColourScheme(home.FullName));
    }

    [TestMethod]
    public void ReadColourScheme_AFileAnotherHolds_IsNone()
    {
        Write(Preferences("Dark"));
        using FileStream held = new(PreferencesFile(), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.IsNull(MacAppearance.ReadColourScheme(home.FullName));
    }

    [TestMethod]
    [DataRow("--theme-light=GitHub", "Dark", "Dracula")]
    [DataRow("--theme-light=GitHub", "Other", "GitHub")]
    [DataRow("--theme-light=GitHub", null, "Monokai Extended")]
    public void Run_AutoSystemOnMacOs_UsesTheThemeOfTheAppearance(string option, string? style, string expected)
    {
        if (style is not null)
        {
            Write(Preferences(style));
        }

        BatTestSystem system = new() { MappingPlatform = MappingPlatform.MacOS };
        system.Variables["HOME"] = home.FullName;
        string[] styled = ["--theme=auto:system", "--theme-dark=Dracula", option, "--color=always", "--style=plain", "a.txt"];

        BatRunResult result = system.Run(styled);
        BatRunResult named = system.Run("--theme=" + expected, "--color=always", "--style=plain", "a.txt");

        Assert.AreEqual(named, result);
    }

    [TestMethod]
    public void Run_AutoSystemOnMacOsWithoutHome_UsesTheDefaultAndDoesNotWarn()
    {
        BatTestSystem system = new() { MappingPlatform = MappingPlatform.MacOS };

        BatRunResult result = system.Run("--theme=auto:system", "a.txt");

        Assert.AreEqual(new BatRunResult(0, "a\nb\n", string.Empty), result);
    }

    [TestMethod]
    public void ColourSchemeOf_BinaryListWithoutTheKey_IsLight()
    {
        byte[] list = Binary([Dictionary([1], [2]), Ascii("Other"), Ascii("Dark")]);

        Assert.AreEqual(ColourScheme.Light, MacAppearance.ColourSchemeOf(list));
    }

    // A number for a value, and every other kind of object beside it, one of them shared.
    [TestMethod]
    public void ColourSchemeOf_BinaryListOfEveryKind_IsRead()
    {
        byte[] list = Binary(
        [
            Dictionary([1, 2], [3, 3]),
            Ascii(Key),
            Utf16("a"),
            [0xA9, 4, 5, 6, 7, 8, 9, 10, 11, 1],
            [0x00],
            [0x09],
            [0x10, 7],
            [0x23, 0, 0, 0, 0, 0, 0, 0, 0],
            [0x33, 0, 0, 0, 0, 0, 0, 0, 0],
            [0x81, 1, 2],
            [0x4F, 0x10, 16, .. new byte[16]],
            [0x08],
        ]);

        Assert.AreEqual(ColourScheme.Light, MacAppearance.ColourSchemeOf(list));
    }

    [TestMethod]
    public void ColourSchemeOf_BinaryListInUtf16_IsRead()
    {
        byte[] list = Binary([Dictionary([1], [2]), Utf16(Key), Utf16("Dark")]);

        Assert.AreEqual(ColourScheme.Dark, MacAppearance.ColourSchemeOf(list));
    }

    [TestMethod]
    [DataRow("A1 01", DisplayName = "the top object is an array")]
    [DataRow("10 00", DisplayName = "the top object is a number")]
    [DataRow("D1 00 00", DisplayName = "a dictionary as its own key")]
    [DataRow("D1 01 00", DisplayName = "a dictionary holding itself")]
    [DataRow("D1 01 09", DisplayName = "a value past the objects")]
    [DataRow("D1 09 01", DisplayName = "a key past the objects")]
    [DataRow("DF 13 7F FF FF FF FF FF FF FF", DisplayName = "a count of billions")]
    [DataRow("DF 13 FF FF FF FF FF FF FF FF", DisplayName = "the largest count")]
    [DataRow("DF 13 00", DisplayName = "a count cut short")]
    [DataRow("DF 14 00", DisplayName = "a count of no integer size")]
    [DataRow("DF", DisplayName = "no count")]
    [DataRow("DE 01 01", DisplayName = "references past the objects")]
    [DataRow("C0", DisplayName = "a set")]
    [DataRow("0F", DisplayName = "fill")]
    [DataRow("15", DisplayName = "an integer of no size")]
    [DataRow("21", DisplayName = "a real of no size")]
    [DataRow("32", DisplayName = "a date of no size")]
    [DataRow("23 00", DisplayName = "a real cut short")]
    public void ColourSchemeOf_MalformedTopObject_IsNone(string top)
    {
        byte[] list = Binary([Bytes(top), Ascii(Key)]);

        Assert.IsNull(MacAppearance.ColourSchemeOf(list));
    }

    [TestMethod]
    public void ColourSchemeOf_MalformedObjectDeeperDown_IsNone()
    {
        byte[] cycle = Binary([Dictionary([1], [2]), Ascii("a"), [0xA1, 3], [0xA1, 2]]);
        byte[] unknown = Binary([Dictionary([1], [2]), Ascii("a"), [0x70]]);

        Assert.IsNull(MacAppearance.ColourSchemeOf(cycle));
        Assert.IsNull(MacAppearance.ColourSchemeOf(unknown));
    }

    [TestMethod]
    [DataRow("10 00", DisplayName = "a number as a key")]
    [DataRow("70", DisplayName = "an unknown kind as a key")]
    [DataRow("DF", DisplayName = "a count past the objects")]
    [DataRow("DF 00", DisplayName = "a count that is no integer")]
    [DataRow("DF 13", DisplayName = "a count wider than what is left")]
    public void ColourSchemeOf_MalformedKey_IsNone(string key)
    {
        byte[] list = Binary([Dictionary([2], [1]), Ascii("a"), Bytes(key)]);

        Assert.IsNull(MacAppearance.ColourSchemeOf(list));
    }

    // Many objects at one offset would otherwise be followed once each: the square of the file's size.
    [TestMethod]
    public void ColourSchemeOf_ReferencesBeyondTheFilesSize_IsNone()
    {
        byte[] array = [0xAF, 0x11, 0x01, 0x00, .. Enumerable.Repeat((byte)2, 256)];
        List<byte[]> objects = [Dictionary([1], [2]), Ascii("a"), [.. array]];
        byte[] list = Binary(objects);

        Assert.AreEqual(ColourScheme.Light, MacAppearance.ColourSchemeOf(Binary([Dictionary([1], [2]), Ascii("a"), [0xA1, 1]])));
        Assert.IsNull(MacAppearance.ColourSchemeOf(list), "an array of itself");

        // Objects 2 to 40 are one offset's array of 256 references to the string.
        byte[] shared = Binary(
            [Dictionary([1], [2]), Ascii("a"), [0xAF, 0x10, 39, .. Enumerable.Range(3, 39).Select(index => (byte)index)],
                [0xAF, 0x11, 0x01, 0x00, .. Enumerable.Repeat((byte)1, 256)]],
            sharedLast: 38);
        Assert.IsNull(MacAppearance.ColourSchemeOf(shared));
    }

    [TestMethod]
    [DataRow(6, 0, DisplayName = "no offset size")]
    [DataRow(6, 9, DisplayName = "too wide an offset")]
    [DataRow(7, 0, DisplayName = "no reference size")]
    [DataRow(8, 1, DisplayName = "more objects than a file holds")]
    [DataRow(15, 200, DisplayName = "more objects than the table holds")]
    [DataRow(23, 3, DisplayName = "a top object past the objects")]
    [DataRow(24, 1, DisplayName = "a table past the file")]
    [DataRow(31, 0, DisplayName = "a table in the header")]
    [DataRow(31, 9, DisplayName = "objects past the table")]
    public void ColourSchemeOf_MalformedTrailer_IsNone(int at, int value)
    {
        byte[] list = Preferences("Dark");
        list[list.Length - 32 + at] = (byte)value;

        Assert.IsNull(MacAppearance.ColourSchemeOf(list));
    }

    [TestMethod]
    public void ColourSchemeOf_OffsetOutsideTheObjects_IsNone()
    {
        byte[] list = Preferences("Dark");
        list[list.Length - 32 - 1] = 0;

        Assert.IsNull(MacAppearance.ColourSchemeOf(list));
        Assert.IsNull(MacAppearance.ColourSchemeOf("bplist00"u8.ToArray()));
    }

    [TestMethod]
    [DataRow("<dict><key>AppleInterfaceStyle</key><string>Dark</string></dict>", ColourScheme.Dark)]
    [DataRow("<dict> <key>a</key><array><string>Dark</string></array> <!-- c --> <key>AppleInterfaceStyle</key><string>Dark</string></dict>", ColourScheme.Dark)]
    [DataRow("<dict><key>a</key><dict><key>AppleInterfaceStyle</key><string>Dark</string></dict></dict>", ColourScheme.Light)]
    [DataRow("<dict><key>AppleInterfaceStyle</key><integer>1</integer></dict>", ColourScheme.Light)]
    [DataRow("<dict/>", ColourScheme.Light)]
    [DataRow("<dict></dict>", ColourScheme.Light)]
    [DataRow("<array/>", null)]
    [DataRow("text", null)]
    [DataRow("<dict>text</dict>", null)]
    [DataRow("<dict><key><a/></key></dict>", null)]
    [DataRow("<dict></dict><", null)]
    public void ColourSchemeOf_XmlList(string content, ColourScheme? expected)
    {
        string list = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n"
            + "<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n"
            + $"<plist version=\"1.0\">{content}</plist>\n";

        Assert.AreEqual(expected, MacAppearance.ColourSchemeOf(Encoding.UTF8.GetBytes(list)));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("{ AppleInterfaceStyle = Dark; }")]
    [DataRow("<other><dict/></other>")]
    [DataRow("<plist/>")]
    [DataRow("<plist><dict>")]
    public void ColourSchemeOf_NoPropertyList_IsNone(string content) =>
        Assert.IsNull(MacAppearance.ColourSchemeOf(Encoding.UTF8.GetBytes(content)));

    private static byte[] Preferences(string style) => Binary([Dictionary([1], [2]), Ascii(Key), Ascii(style)]);

    private static byte[] Dictionary(byte[] keys, byte[] values) => [(byte)(0xD0 | keys.Length), .. keys, .. values];

    private static byte[] Ascii(string text) => [.. Marker(0x50, text.Length), .. Encoding.ASCII.GetBytes(text)];

    private static byte[] Utf16(string text) => [.. Marker(0x60, text.Length), .. Encoding.BigEndianUnicode.GetBytes(text)];

    private static byte[] Marker(int kind, int count) =>
        count < 15 ? [(byte)(kind | count)] : [(byte)(kind | 15), 0x10, (byte)count];

    private static byte[] Bytes(string hex) => Convert.FromHexString(hex.Replace(" ", string.Empty, StringComparison.Ordinal));

    // A bplist00 with two-byte offsets and one-byte references, its first object on top. The last object's offset can be
    // entered several more times, as further objects.
    private static byte[] Binary(IReadOnlyList<byte[]> objects, int sharedLast = 0)
    {
        List<byte> list = [.. "bplist00"u8];
        List<int> offsets = [];
        foreach (byte[] value in objects)
        {
            offsets.Add(list.Count);
            list.AddRange(value);
        }

        offsets.AddRange(Enumerable.Repeat(offsets[^1], sharedLast));
        int table = list.Count;
        foreach (int offset in offsets)
        {
            list.AddRange([(byte)(offset >> 8), (byte)offset]);
        }

        list.AddRange([0, 0, 0, 0, 0, 0, 2, 1]);
        list.AddRange([0, 0, 0, 0, 0, 0, 0, (byte)offsets.Count]);
        list.AddRange(new byte[8]);
        list.AddRange([0, 0, 0, 0, 0, 0, (byte)(table >> 8), (byte)table]);
        return [.. list];
    }

    private string PreferencesFile() => Path.Combine(home.FullName, "Library", "Preferences", ".GlobalPreferences.plist");

    private void Write(byte[] content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PreferencesFile())!);
        File.WriteAllBytes(PreferencesFile(), content);
    }
}
