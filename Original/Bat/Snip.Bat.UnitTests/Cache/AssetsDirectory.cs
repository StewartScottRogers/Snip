using Snip.Bat.UserFiles;

namespace Snip.Bat.Cache;

/// <summary>A temporary directory with a config directory <c>config</c> and a place for a cache <c>cache</c>, deleted at the end. No test
/// reads or writes the user's own. The syntaxes and themes in it were written for these tests.</summary>
internal sealed class AssetsDirectory : IDisposable
{
    public const string FooSyntax = """
        %YAML 1.2
        ---
        name: Foo
        file_extensions: [foo]
        scope: source.foo
        contexts:
          main:
            - match: \bfoo\b
              scope: keyword.foo
        """;

    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-view-");

    public AssetsDirectory()
    {
        System = new BatTestSystem { UserFilesOnDisk = new DiskBatUserFiles(OperatingSystem.IsWindows()) };
        System.Variables["BAT_CONFIG_DIR"] = Config;
        System.Variables["BAT_CACHE_PATH"] = Cache;
        System.Files["a.foo"] = "foo bar\n"u8.ToArray();
    }

    public BatTestSystem System { get; }

    public string Root => directory.FullName;

    public string Config => Path.Combine(Root, "config");

    public string Cache => Path.Combine(Root, "cache");

    public string CacheFile => Path.Combine(Cache, "snip-assets.bin");

    /// <summary>What a build that found nothing wrong prints last.</summary>
    public string Written =>
        $"Writing theme set to {CacheFile} ... okay\nWriting syntax set to {CacheFile} ... okay\nWriting metadata to folder {Cache} ... okay\n";

    /// <summary>A theme with one colour for keywords.</summary>
    public static string Theme(string keyword) =>
        "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<plist version=\"1.0\"><dict><key>settings</key><array>"
        + "<dict><key>settings</key><dict><key>foreground</key><string>#FFFFFF</string></dict></dict>"
        + $"<dict><key>scope</key><string>keyword</string><key>settings</key><dict><key>foreground</key><string>{keyword}</string></dict></dict>"
        + "</array></dict></plist>";

    public string Write(string path, string text)
    {
        string full = Path.Combine(Root, path.Replace('/', Path.DirectorySeparatorChar));
        _ = Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
        return full;
    }

    /// <summary>Writes the syntax Foo and the theme Mine.</summary>
    public void WriteSources()
    {
        _ = Write("config/syntaxes/Foo.sublime-syntax", FooSyntax);
        _ = Write("config/themes/Mine.tmTheme", Theme("#010203"));
    }

    /// <summary>Everything in the directory: each file's path and contents, each directory's path.</summary>
    public string[] Contents() =>
        [.. directory.EnumerateFileSystemInfos("*", SearchOption.AllDirectories).Select(entry => Path.GetRelativePath(Root, entry.FullName).Replace('\\', '/') + (entry is FileInfo ? "=" + Convert.ToHexString(File.ReadAllBytes(entry.FullName)) : "/")).Order(StringComparer.Ordinal)];

    public void Dispose() => directory.Delete(recursive: true);
}
