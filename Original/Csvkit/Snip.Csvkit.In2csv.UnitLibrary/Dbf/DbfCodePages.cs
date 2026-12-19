namespace Snip.Csvkit.In2csv.Dbf;

/// <summary>
/// dbfread 2.0.7's <c>codepages.py</c>: the Python codec a dBASE header's language driver byte names
/// (<c>guess_encoding</c>), with the name <c>PythonCodecs</c> decodes it by.
/// </summary>
internal static class DbfCodePages
{
    private static readonly Dictionary<int, string> Codecs = new()
    {
        [0x00] = "ascii",
        [0x01] = "cp437",
        [0x02] = "cp850",
        [0x03] = "cp1252",
        [0x04] = "cp10000",
        [0x08] = "cp865",
        [0x09] = "cp437",
        [0x0A] = "cp850",
        [0x0B] = "cp437",
        [0x0D] = "cp437",
        [0x0E] = "cp850",
        [0x0F] = "cp437",
        [0x10] = "cp850",
        [0x11] = "cp437",
        [0x12] = "cp850",
        [0x13] = "cp932",
        [0x14] = "cp850",
        [0x15] = "cp437",
        [0x16] = "cp850",
        [0x17] = "cp865",
        [0x18] = "cp437",
        [0x19] = "cp437",
        [0x1A] = "cp850",
        [0x1B] = "cp437",
        [0x1C] = "cp863",
        [0x1D] = "cp850",
        [0x1F] = "cp852",
        [0x22] = "cp852",
        [0x23] = "cp852",
        [0x24] = "cp860",
        [0x25] = "cp850",
        [0x26] = "cp866",
        [0x37] = "cp850",
        [0x40] = "cp852",
        [0x4D] = "cp936",
        [0x4E] = "cp949",
        [0x4F] = "cp950",
        [0x50] = "cp874",
        [0x57] = "cp1252",
        [0x58] = "cp1252",
        [0x59] = "cp1252",
        [0x64] = "cp852",
        [0x65] = "cp866",
        [0x66] = "cp865",
        [0x67] = "cp861",
        [0x6A] = "cp737",
        [0x6B] = "cp857",
        [0x78] = "cp950",
        [0x79] = "cp949",
        [0x7A] = "cp936",
        [0x7B] = "cp932",
        [0x7C] = "cp874",
        [0x7D] = "cp1255",
        [0x7E] = "cp1256",
        [0xC8] = "cp1250",
        [0xC9] = "cp1251",
        [0xCA] = "cp1254",
        [0xCB] = "cp1253",
        [0x96] = "cp10007",
        [0x97] = "cp10029",
        [0x98] = "cp10006",
    };

    /// <summary>
    /// <c>guess_encoding(language_driver)</c>, falling back to <c>ascii</c> for a byte the table does not know, as
    /// <c>DBF._read_header</c> does. Python's <c>mac_roman</c>, <c>mac_cyrillic</c>, <c>mac_latin2</c> and
    /// <c>mac_greek</c> are Windows code pages 10000, 10007, 10029 and 10006.
    /// </summary>
    /// <param name="languageDriver">The header's language driver byte.</param>
    /// <returns>The codec's name.</returns>
    public static string Guess(int languageDriver) => Codecs.GetValueOrDefault(languageDriver, "ascii");
}
