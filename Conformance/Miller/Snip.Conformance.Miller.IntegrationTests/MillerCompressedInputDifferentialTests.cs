using System.IO.Compression;
using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares <c>snip data</c> with the pinned mlr 6.24.0 on gzip, zlib, bzip2 and Zstandard input, on damaged data and on <c>file://</c> names.
/// Left out, as KnownDifferences.txt says: CSV that is cut short or damaged, where mlr never ends, damage inside a zstd block, where mlr's
/// messages differ, and network input, which snip refuses.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerCompressedInputDifferentialTests
{
    private const string Text = "a=1\na=2\n";

    /// <summary>What bzip2 1.0.8 makes of <see cref="Text"/>.</summary>
    private static readonly byte[] Bzip2 = Convert.FromBase64String("QlpoOTFBWSZTWWdLyK4AAANJAAAQMAIgACAAMM0AkBJTGOLuSKcKEgzpeRXA");

    /// <summary>What bzip2 1.0.8 makes of nothing.</summary>
    private static readonly byte[] EmptyBzip2 = [.. "BZh9"u8, 0x17, 0x72, 0x45, 0x38, 0x50, 0x90, 0, 0, 0, 0];

    /// <summary>What Node's zlib makes of <see cref="Text"/> with zstd, without and with a checksum.</summary>
    private static readonly byte[] Zstd = Convert.FromBase64String("KLUv/SAIQQAAYT0xCmE9Mgo=");

    private static readonly byte[] ZstdChecked = Convert.FromBase64String("KLUv/SQIQQAAYT0xCmE9MgpoYoS/");

    private static readonly byte[] ZstdMagic = [0x28, 0xB5, 0x2F, 0xFD];

    private static readonly byte[] Rubbish = "rubbish that is long"u8.ToArray();

    private static readonly FixtureTreeBuilder Files = CreateFiles();

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("cat", "p.gz")]
    [DataRow("cat", "p.z")]
    [DataRow("cat", "p.bz2")]
    [DataRow("--gzin", "cat", "gzip")]
    [DataRow("--zin", "cat", "zlib")]
    [DataRow("--bz2in", "cat", "bzip2")]
    [DataRow("--gzin", "--zin", "cat", "p.z")]
    [DataRow("--gzin", "cat", "p")]
    [DataRow("--gzin", "cat", "p.bz2")]
    [DataRow("--zin", "cat", "p")]
    [DataRow("--zin", "cat", "p.gz")]
    [DataRow("--bz2in", "cat", "p")]
    [DataRow("cat", "empty.gz")]
    [DataRow("cat", "empty.z")]
    [DataRow("cat", "empty.bz2")]
    [DataRow("--gzin", "cat", "p.gz", "p", "p.gz")]
    [DataRow("--gzin", "put", "-q", "end{print FILENAME.NR.FNR.FILENUM}", "p.gz", "p")]
    [DataRow("cat", "two.gz")]
    [DataRow("cat", "two.z")]
    [DataRow("cat", "two.bz2")]
    [DataRow("cat", "manyempty.gz")]
    [DataRow("cat", "manyempty.bz2")]
    [DataRow("head", "-n", "1", "rows.gz")]
    [DataRow("--icsv", "--ojson", "head", "-n", "1", "csv.gz")]
    [DataRow("cat", "p.zst")]
    [DataRow("--zstdin", "cat", "zstd")]
    [DataRow("--zstdin", "cat", "p")]
    [DataRow("cat", "empty.zst")]
    [DataRow("cat", "two.zst")]
    [DataRow("cat", "rubbish.zst")]
    [DataRow("cat", "half.zst")]
    [DataRow("cat", "badsum.zst")]
    [DataRow("cat", "nochecksum.zst")]
    [DataRow("cat", "skippable.zst")]
    [DataRow("cat", "dictionary.zst")]
    [DataRow("cat", "rows.zst")]
    [DataRow("--ijson", "--ojsonl", "cat", "empty.zst")]
    [DataRow("join", "-j", "a", "-f", "p.zst", "p")]
    [DataRow("join", "--zstdin", "-j", "a", "-f", "zstd", "p")]
    public Task Data_CompressedInput_MatchesMlr(params string[] arguments) => this.CompareAsync([], arguments);

    [TestMethod]
    [DataRow("p.gz", "--gzin")]
    [DataRow("p.z", "--zin")]
    [DataRow("p.bz2", "--bz2in")]
    [DataRow("p.zst", "--zstdin")]
    [DataRow("p", "--zstdin")]
    [DataRow("empty.zst", "--zstdin")]
    [DataRow("p", "--gzin")]
    [DataRow("p", "--zin")]
    [DataRow("p", "--bz2in")]
    [DataRow("empty.gz", "--gzin")]
    [DataRow("empty.gz", "--zin")]
    [DataRow("empty.gz", "--bz2in")]
    public Task Data_StandardInput_MatchesMlr(string fileName, string flag) => this.CompareAsync(BytesOf(fileName), flag, "put", "$n=FILENUM");

    /// <summary>The bytes are ASCII with a line that starts as bzip2 data does, so that both programs print what they read.</summary>
    [TestMethod]
    public Task Data_StandardInputWithoutAFlag_IsNotDecompressed() => this.CompareAsync("BZh91AY&SY=1\n"u8.ToArray(), "cat");

    [TestMethod]
    [DataRow("join", "-j", "a", "-f", "p.gz", "p")]
    [DataRow("join", "-j", "a", "-f", "p.z", "p")]
    [DataRow("join", "-j", "a", "-f", "p.bz2", "p")]
    [DataRow("join", "--gzin", "-j", "a", "-f", "gzip", "p")]
    [DataRow("join", "--zin", "-j", "a", "-f", "zlib", "p")]
    [DataRow("join", "--bz2in", "-j", "a", "-f", "bzip2", "p")]
    [DataRow("--gzin", "join", "-j", "a", "-f", "gzip", "gzip")]
    [DataRow("--gzin", "join", "--zin", "-j", "a", "-f", "zlib", "gzip")]
    [DataRow("join", "--gzin", "-j", "a", "-f", "p", "p")]
    [DataRow("join", "--bz2in", "--ur", "-j", "a", "-f", "p", "p")]
    [DataRow("join", "-j", "a", "-f", "empty.gz", "p")]
    [DataRow("join", "-j", "a", "-f", "half.gz", "p")]
    [DataRow("join", "-j", "a", "-f", "badsum.gz", "p")]
    [DataRow("join", "-i", "json", "-j", "a", "-f", "badsumspace.gz", "p")]
    [DataRow("join", "-s", "-j", "a", "-f", "p.gz", "p")]
    [DataRow("join", "-j", "a", "-f", "nosuch.gz", "p")]
    public Task Data_JoinsLeftFile_MatchesMlr(params string[] arguments) => this.CompareAsync([], arguments);

    /// <summary>JSON and YAML print Go's message with exit code 1, XTAB prints it with exit code 0, and the others end silently.</summary>
    [TestMethod]
    [DataRow("half.gz")]
    [DataRow("half.z")]
    [DataRow("half.bz2")]
    [DataRow("notrailer.gz")]
    [DataRow("notrailer.z")]
    [DataRow("notrailer.bz2")]
    [DataRow("rubbish.gz")]
    [DataRow("rubbish.z")]
    [DataRow("rubbish.bz2")]
    [DataRow("badsum.gz")]
    [DataRow("badsum.z")]
    [DataRow("middle.gz")]
    [DataRow("middle.z")]
    public async Task Data_DamagedData_MatchesMlr(string fileName)
    {
        await this.CompareAsync([], "cat", fileName);
        await this.CompareAsync([], "--ixtab", "--ojsonl", "cat", fileName);
        await this.CompareAsync([], "--inidx", "--ifs", "comma", "--ojsonl", "cat", fileName);
    }

    [TestMethod]
    [DataRow("rubbish.zst")]
    [DataRow("short.zst")]
    [DataRow("half.zst")]
    [DataRow("badsum.zst")]
    [DataRow("nochecksum.zst")]
    [DataRow("skipcut.zst")]
    [DataRow("dictionary.zst")]
    [DataRow("reservedbit.zst")]
    [DataRow("reservedblock.zst")]
    [DataRow("window.zst")]
    [DataRow("toolong.zst")]
    [DataRow("tooshort.zst")]
    public async Task Data_DamagedZstdData_MatchesMlr(string fileName)
    {
        await this.CompareAsync([], "cat", fileName);
        await this.CompareAsync([], "--ixtab", "--ojsonl", "cat", fileName);
        await this.CompareAsync([], "--ijson", "--ojsonl", "cat", fileName);
        await this.CompareAsync([], "--iyaml", "--ojsonl", "cat", fileName);
    }

    [TestMethod]
    [DataRow("badsumspace.gz")]
    [DataRow("badsumspace.z")]
    [DataRow("badblock.gz")]
    [DataRow("name511.gz")]
    [DataRow("name512.gz")]
    [DataRow("nameopen.gz")]
    [DataRow("comment512.gz")]
    [DataRow("extra.gz")]
    [DataRow("extracut.gz")]
    [DataRow("headerchecksum.gz")]
    [DataRow("dictionary.z")]
    [DataRow("emptydictionary.z")]
    [DataRow("level0.bz2")]
    [DataRow("nothuffman.bz2")]
    [DataRow("start.bz2")]
    [DataRow("start.gz")]
    [DataRow("start.z")]
    public async Task Data_HeaderOrDamageNamedForJson_MatchesMlr(string fileName)
    {
        await this.CompareAsync([], "cat", fileName);
        await this.CompareAsync([], "--ijson", "--ojsonl", "cat", fileName);
        await this.CompareAsync([], "--iyaml", "--ojsonl", "cat", fileName);
    }

    [TestMethod]
    [DataRow("cat", "file://p")]
    [DataRow("cat", "file://p.gz")]
    [DataRow("cat", "file://nosuch")]
    [DataRow("cat", "file://folder/../p")]
    [DataRow("cat", "file://%41")]
    [DataRow("cat", "file://A")]
    [DataRow("cat", "file://localhost/p")]
    [DataRow("cat", "file://file://p")]
    [DataRow("cat", "FILE://p")]
    [DataRow("cat", "file:p")]
    [DataRow("cat", "file://p#x")]
    [DataRow("put", "-q", "end{print FILENAME}", "file://p")]
    [DataRow("join", "-j", "a", "-f", "file://p", "p")]
    public Task Data_FileScheme_MatchesMlr(params string[] arguments) => this.CompareAsync([], arguments);

    /// <summary>The records of whole batches before the damage are given, those of the batch in hand are lost, and the next file is still read.</summary>
    [TestMethod]
    [DataRow("jsonrows.gz")]
    [DataRow("jsonrows.z")]
    [DataRow("jsonfew.gz")]
    public async Task Data_DamagedJsonAfterRecords_MatchesMlr(string fileName)
    {
        foreach (string format in new[] { "--ijson", "--ijsonl" })
        {
            await this.CompareAsync([], format, "--ojsonl", "cat", fileName);
            await this.CompareAsync([], format, "--ojsonl", "--records-per-batch", "1", "cat", fileName);
            await this.CompareAsync([], format, "--ojsonl", "put", "$n=NR", fileName, "good.json");
        }
    }

    private static FixtureTreeBuilder CreateFiles()
    {
        FixtureTreeBuilder files = new FixtureTreeBuilder().AddDirectory("folder").AddFile("localhost/p", "a=host\n").AddFile("%41", "a=percent\n");
        foreach (string name in new[] { "p", "p.gz", "p.z", "p.bz2", "empty.gz" })
        {
            files.AddFile(name, BytesOf(name));
        }

        files.AddFile("empty.z", string.Empty).AddFile("empty.bz2", string.Empty);
        files.AddFile("gzip", Gzip(Text)).AddFile("zlib", Zlib(Text)).AddFile("bzip2", Bzip2);
        files.AddFile("two.gz", [.. Gzip(Text), .. Gzip(Text)]).AddFile("two.z", [.. Zlib(Text), .. Zlib(Text)]).AddFile("two.bz2", [.. Bzip2, .. Bzip2]);
        files.AddFile("manyempty.gz", [.. Enumerable.Repeat<byte[]>([.. GzipHeader(0), 3, 0, .. new byte[8]], 2000).SelectMany(member => member), .. Gzip(Text)]);
        files.AddFile("manyempty.bz2", [.. Enumerable.Repeat(EmptyBzip2, 2000).SelectMany(stream => stream), .. Bzip2]);
        files.AddFile("csv.gz", Gzip("a,b\n1,2\n3,4\n"));
        AddDamaged(files);
        AddHeaders(files);
        AddZstd(files);
        return files;
    }

    /// <summary>Zstandard frames, whole and damaged outside their blocks.</summary>
    private static void AddZstd(FixtureTreeBuilder files)
    {
        byte[] skippable = [0x50, 0x2A, 0x4D, 0x18, 3, 0, 0, 0, 1, 2, 3];
        byte[] wrongChecksum = [.. ZstdChecked];
        wrongChecksum[^1] ^= 1;
        files.AddFile("p.zst", Zstd).AddFile("zstd", Zstd).AddFile("empty.zst", string.Empty).AddFile("two.zst", [.. Zstd, .. Zstd]);
        files.AddFile("rubbish.zst", [.. Zstd, .. Rubbish]).AddFile("short.zst", [.. Zstd, (byte)'x']).AddFile("half.zst", Zstd[..^4]);
        files.AddFile("badsum.zst", wrongChecksum).AddFile("nochecksum.zst", ZstdChecked[..^2]);
        files.AddFile("skippable.zst", [.. skippable, .. Zstd, .. skippable]).AddFile("skipcut.zst", [.. Zstd, .. skippable[..9]]);
        byte[] block = [0x41, 0, 0, .. Encoding.ASCII.GetBytes(Text)];
        files.AddFile("dictionary.zst", [.. ZstdMagic, 0x21, 7, 8, .. block]).AddFile("reservedbit.zst", [.. ZstdMagic, 0x28, 8, .. block]);
        files.AddFile("reservedblock.zst", [.. ZstdMagic, 0x20, 8, 0x47, 0, 0]).AddFile("window.zst", [.. ZstdMagic, 0, 0x99, .. block]);
        files.AddFile("toolong.zst", [.. ZstdMagic, 0x20, 7, .. block]).AddFile("tooshort.zst", [.. ZstdMagic, 0x20, 9, .. block]);

        // Blocks that are not the last hold the rows, 1,000 bytes each.
        byte[] rows = Encoding.ASCII.GetBytes(string.Concat(Enumerable.Range(0, 3000).Select(number => $"a={number},b={number * 7919 % 1009}\n")));
        byte[] blocks = [.. rows.Chunk(1000).SelectMany(chunk => (byte[])[(byte)(chunk.Length << 3), (byte)(chunk.Length >> 5), 0, .. chunk])];
        files.AddFile("rows.zst", [.. ZstdMagic, 0, 0, .. blocks, 1, 0, 0]);
    }

    /// <summary>Each damaged file holds many rows, and a last one without its line feed.</summary>
    private static void AddDamaged(FixtureTreeBuilder files)
    {
        string rows = string.Concat(Enumerable.Range(0, 3000).Select(number => $"a={number},b={number * 7919 % 1009}\n")) + "a=last";
        files.AddFile("rows.gz", Gzip(rows));
        foreach ((string end, byte[] whole, int checksumFromEnd) in new[] { (".gz", Gzip(rows), 8), (".z", Zlib(rows), 1) })
        {
            byte[] wrongChecksum = [.. whole];
            wrongChecksum[^checksumFromEnd] ^= 1;
            byte[] middle = [.. whole];
            middle.AsSpan(whole.Length / 2, 40).Fill(0xFF);
            files.AddFile("half" + end, whole[..(whole.Length / 2)]).AddFile("notrailer" + end, whole[..^2]);
            files.AddFile("rubbish" + end, [.. whole, .. Rubbish]).AddFile("badsum" + end, wrongChecksum).AddFile("middle" + end, middle);
        }

        files.AddFile("half.bz2", Bzip2[..(Bzip2.Length / 2)]).AddFile("notrailer.bz2", Bzip2[..^2]).AddFile("rubbish.bz2", [.. Bzip2, .. Rubbish]);
    }

    private static void AddHeaders(FixtureTreeBuilder files)
    {
        AddDamagedJson(files);
        byte[] gzipSpace = Gzip(" \n");
        gzipSpace[^8] ^= 1;
        byte[] zlibSpace = Zlib(" \n");
        zlibSpace[^1] ^= 1;
        files.AddFile("badsumspace.gz", gzipSpace).AddFile("badsumspace.z", zlibSpace);

        byte[] data = Gzip("{\"a\":1}\n")[10..];
        byte[] letters = [.. Enumerable.Repeat((byte)'x', 65535)];
        files.AddFile("badblock.gz", [.. GzipHeader(0), 7, 0, 0]);
        files.AddFile("name511.gz", [.. GzipHeader(8), .. letters[..511], 0, .. data]).AddFile("name512.gz", [.. GzipHeader(8), .. letters[..512], 0, .. data]);
        files.AddFile("nameopen.gz", [.. GzipHeader(8), .. letters[..100]]).AddFile("comment512.gz", [.. GzipHeader(16), .. letters[..512], 0, .. data]);
        files.AddFile("extra.gz", [.. GzipHeader(4), 0xFF, 0xFF, .. letters, .. data]).AddFile("extracut.gz", [.. GzipHeader(4), 0xFF, 0xFF, .. letters[..100]]);
        files.AddFile("headerchecksum.gz", [.. GzipHeader(2), 0, 0, .. data]);

        byte[] zlib = Zlib("{\"a\":1}\n")[2..];
        files.AddFile("dictionary.z", [0x78, 0xBB, 0, 0, 0, 5, .. zlib]).AddFile("emptydictionary.z", [0x78, 0xBB, 0, 0, 0, 1, .. zlib]);
        files.AddFile("level0.bz2", "BZh0").AddFile("nothuffman.bz2", "BZ09").AddFile("start.bz2", "BZ").AddFile("start.gz", GzipHeader(0)[..9]).AddFile("start.z", "x");
    }

    /// <summary>JSON whose checksum is wrong, after 1,408 records or after two.</summary>
    private static void AddDamagedJson(FixtureTreeBuilder files)
    {
        string rows = string.Concat(Enumerable.Range(1, 1408).Select(number => $"{{\"a\":{number}}}\n"));
        byte[] gzipRows = Gzip(rows);
        gzipRows[^8] ^= 1;
        byte[] zlibRows = Zlib(rows);
        zlibRows[^1] ^= 1;
        byte[] gzipFew = Gzip("{\"a\":1}\n{\"a\":2}\n");
        gzipFew[^8] ^= 1;
        files.AddFile("jsonrows.gz", gzipRows).AddFile("jsonrows.z", zlibRows).AddFile("jsonfew.gz", gzipFew).AddFile("good.json", "{\"a\":9}\n");
    }

    private static byte[] BytesOf(string fileName) => fileName switch
    {
        "p" => Encoding.ASCII.GetBytes(Text),
        "p.gz" => Gzip(Text),
        "p.z" => Zlib(Text),
        "p.bz2" => Bzip2,
        "p.zst" => Zstd,
        _ => [],
    };

    private static byte[] GzipHeader(byte fields) => [0x1F, 0x8B, 8, fields, 0, 0, 0, 0, 0, 3];

    private static byte[] Gzip(string text)
    {
        using MemoryStream compressed = new();
        using (GZipStream gzip = new(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(Encoding.ASCII.GetBytes(text));
        }

        return compressed.ToArray();
    }

    private static byte[] Zlib(string text)
    {
        using MemoryStream compressed = new();
        using (ZLibStream zlib = new(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            zlib.Write(Encoding.ASCII.GetBytes(text));
        }

        return compressed.ToArray();
    }

    private Task CompareAsync(byte[] standardInput, params string[] arguments) =>
        MillerComparer.AssertMatchesOnFilesAsync(this.TestContext, Files, standardInput, arguments);
}
