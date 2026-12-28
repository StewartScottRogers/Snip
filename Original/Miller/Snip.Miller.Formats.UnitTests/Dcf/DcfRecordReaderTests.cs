using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Dcf;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --idcf --ojsonl cat</c> on the same input.</summary>
[TestClass]
public sealed class DcfRecordReaderTests
{
    private const string SignatureLines = "-----BEGIN PGP SIGNATURE-----\n\nabc=\n-----END PGP SIGNATURE-----\n";

    [TestMethod]
    [DataRow("Package: a\nDepends: b, c ,, d\nProvides: x, y\ndepends: e, f\nBuilt-Using:\n", "{\"Package\": \"a\", \"Depends\": [\"b\", \"c\", \"d\"], \"Provides\": \"x, y\", \"depends\": \"e, f\", \"Built-Using\": []}\n")]
    [DataRow("D: one\n two\n .\n   three  \n\tfour\nE:\n  x\nF: 007\nG:\n", "{\"D\": \"one\\ntwo\\n\\n  three\\nfour\\n\", \"E\": \" x\\n\", \"F\": \"007\", \"G\": \"\"}\n")]
    [DataRow("# c\na: 1\n#d\n b\n\n\n\nb : 2 : 3\n: v\n", "{\"a\": \"1\\nb\\n\"}\n{\"b\": \"2 : 3\", \"\": \"v\"}\n")]
    [DataRow("a: 1\r\n b\r\n\r\nc: 2", "{\"a\": \"1\\nb\\n\"}\n{\"c\": \"2\"}\n")]
    [DataRow("a: 1\n   \n\t\nb: 2\n", "{\"a\": \"1\\n\\n\\n\", \"b\": \"2\"}\n")]
    [DataRow(" lead\n\nb: 1\n", "{\"b\": \"1\"}\n")]
    [DataRow(" lead\na: 1\n", "{\"a\": \"1\"}\n")]
    [DataRow("a: 1\na: 2\n", "{\"a\": \"2\", \"a_2\": \"2\"}\n")]
    [DataRow("\ufeffa: 1\n", "{\"\ufeffa\": \"1\"}\n")]
    [DataRow("a: \u00a0x\u00a0\n", "{\"a\": \"x\"}\n")]
    [DataRow("", "")]
    [DataRow("\n\r\n\n", "")]
    [DataRow("-----BEGIN PGP", null)]
    public void ReadRecords_ControlText_GivesAParagraphARecord(string input, string? expected)
    {
        if (expected is null)
        {
            Assert.ThrowsExactly<MillerFormatException>(() => Read(input));
            return;
        }

        Assert.AreEqual(expected, Read(input));
    }

    [TestMethod]
    public void ReadRecords_NoDedupeFieldNames_KeepsOneFieldOfARepeatedName() =>
        Assert.AreEqual(
            1,
            new DcfRecordReader(new RecordReaderOptions { DedupeFieldNames = false }).ReadRecords(new StringReader("a: 1\na: 2\n"), TextWriter.Null).Single().Count);

    [TestMethod]
    [DataRow("a: 1\nnocolon\n", "nocolon")]
    [DataRow("a: 1\n\nnocolon", "nocolon")]
    [DataRow("nocolon\r\n", "nocolon\r")]
    [DataRow("-----BEGIN PGP", "-----BEGIN PGP")]
    [DataRow("\n-----BEGIN PGP SIGNED MESSAGE-----\n", "-----BEGIN PGP SIGNED MESSAGE-----")]
    public void ReadRecords_LineWithoutAColon_ThrowsMillersMessage(string input, string line) =>
        Assert.AreEqual($"mlr: Bad line: '{line}\n' has no ':'", Assert.ThrowsExactly<MillerFormatException>(() => Read(input)).Message);

    [TestMethod]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\nHash: SHA256\n\nSource: x\n- -Dash: 1\n- From: y\nT: trail   \n\nB: 2\n" + SignatureLines + "\nAfter: 1\n", "{\"Source\": \"x\", \"-Dash\": \"1\", \"From\": \"y\", \"T\": \"trail\"}\n{\"B\": \"2\"}\n")]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\r\nHash: SHA1, sha512\r\n\r\nS: x\r\n c\r\n" + SignatureLines, "{\"S\": \"x\\nc\\n\"}\n")]
    [DataRow("-----BEGIN PGP junk\n-----BEGIN PGP SIGNED MESSAGE-----\n\nS: x\n" + SignatureLines, "{\"S\": \"x\"}\n")]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\n\nS: x\n-----BEGIN PGP SIGNATURE-----\n\n!!!\n-----END PGP SIGNATURE-----\n", "{\"S\": \"x\"}\n")]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\n\nS: x\n-----BEGIN PGP SIGNATURE-----\nbad\n-----BEGIN PGP SIGNATURE-----\nV: 1\n\n-----END PGP SIGNATURE-----\n", "{\"S\": \"x\"}\n")]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\n\n" + SignatureLines, "")]
    public void ReadRecords_ClearsignedInput_ReadsTheSignedTextOnly(string input, string expected) => Assert.AreEqual(expected, Read(input));

    [TestMethod]
    [DataRow("-----BEGIN PGP \n")]
    [DataRow("-----BEGIN PGP PUBLIC KEY BLOCK-----\n\nS: x\n")]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE----- \n\nS: x\n" + SignatureLines)]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\n")]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\n\nS: x\n")]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\nHash: SHA999\n\nS: x\n" + SignatureLines)]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\nhash: SHA1\n\nS: x\n" + SignatureLines)]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\nComment: q\n\nS: x\n" + SignatureLines)]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\nHash\n\nS: x\n" + SignatureLines)]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\nHash: SHA1\u00e9\n\nS: x\n" + SignatureLines)]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\n\nS: x\n-----BEGIN PGP SIGNATURE-----\n\nabc=\n")]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\n\nS: x\n-----BEGIN PGP SIGNATURE-----\n-----END PGP SIGNATURE-----\n")]
    [DataRow("-----BEGIN PGP SIGNED MESSAGE-----\n\nS: x\n-----BEGIN PGP SIGNATURE-----\nno colon here\n\n-----END PGP SIGNATURE-----\n")]
    public void ReadRecords_BrokenClearsignedInput_Throws(string input) =>
        Assert.AreEqual("mlr: Invalid clearsigned input", Assert.ThrowsExactly<MillerFormatException>(() => Read(input)).Message);

    [TestMethod]
    public void ReadRecords_ErrorAfterWholeBatches_LosesTheBatchInHandAndCountsIt()
    {
        DcfRecordReader reader = new(new RecordReaderOptions { RecordsPerBatch = 2 });
        List<MillerMap> given = [];

        Assert.ThrowsExactly<MillerFormatException>(() =>
        {
            foreach (MillerMap record in reader.ReadRecords(new StringReader("a: 1\n\na: 2\n\na: 3\n\nbad\n"), TextWriter.Null))
            {
                given.Add(record);
            }
        });

        Assert.AreEqual((2, 1, false), (given.Count, reader.LostRecordCount, reader.HasReadList));
    }

    [TestMethod]
    public void ReadRecords_NullInput_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new DcfRecordReader(new RecordReaderOptions()).ReadRecords(null!, TextWriter.Null));

    private static string Read(string input) => MillerFlagFormats.Cat(input, "--idcf", "--ojsonl");
}
