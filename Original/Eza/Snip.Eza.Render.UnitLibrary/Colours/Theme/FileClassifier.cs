using System.Collections.Frozen;

namespace Snip.Eza.Render.Colours.Theme;

/// <summary>Finds the <see cref="FileClass"/> eza 0.23.5 colours a regular file by, from its name alone.</summary>
/// <remarks>
/// Measured by running some 700 candidate names through the pinned binary. A name that starts with <c>readme</c> in any case,
/// or is one of eza's build file names (matched case-sensitively: <c>Makefile</c> and <c>makefile</c>, not <c>MAKEFILE</c>),
/// is <see cref="FileClass.Build"/>; then a name ending <c>~</c>, or starting and ending <c>#</c>, is <see cref="FileClass.Temp"/>;
/// then the extension after the last dot, in any case and even on a dot file such as <c>.png</c>, decides.
/// </remarks>
public static class FileClassifier
{
    private static readonly FrozenSet<string> BuildNames = FrozenSet.ToFrozenSet(
    [
        "Brewfile", "BUILD", "BUILD.bazel", "build.gradle", "build.sbt", "build.xml", "Cargo.toml", "CMakeLists.txt",
        "composer.json", "configure", "Containerfile", "Dockerfile", "Earthfile", "flake.nix", "Gemfile", "GNUmakefile",
        "Gruntfile.coffee", "Gruntfile.js", "Justfile", "justfile", "Makefile", "makefile", "meson.build", "mix.exs",
        "package.json", "Pipfile", "PKGBUILD", "Podfile", "pom.xml", "Procfile", "pyproject.toml", "Rakefile",
        "SConstruct", "Vagrantfile", "WORKSPACE",
    ], StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, FileClass> ClassesByExtension = BuildExtensionTable();

    /// <summary>Returns the class eza colours a regular file named <paramref name="fileName"/> by, or <see langword="null"/> when it has none.</summary>
    /// <param name="fileName">The file's name, without its directory.</param>
    /// <returns>The file's class, or <see langword="null"/>.</returns>
    public static FileClass? Classify(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        if (fileName.StartsWith("readme", StringComparison.OrdinalIgnoreCase) || BuildNames.Contains(fileName))
        {
            return FileClass.Build;
        }

        if (IsTemporaryName(fileName))
        {
            return FileClass.Temp;
        }

        int dot = fileName.LastIndexOf('.');
        return dot >= 0 && ClassesByExtension.TryGetValue(fileName[(dot + 1)..], out FileClass fileClass) ? fileClass : null;
    }

    private static bool IsTemporaryName(string fileName) =>
        fileName.EndsWith('~') || (fileName.Length > 1 && fileName.StartsWith('#') && fileName.EndsWith('#'));

    private static FrozenDictionary<string, FileClass> BuildExtensionTable()
    {
        Dictionary<string, FileClass> table = new(StringComparer.OrdinalIgnoreCase);
        Add(table, FileClass.Image, "arw avif bmp cbr cbz cr2 dvi eps gif heic heif ico j2c j2k jfif jp2 jpeg jpf jpg jpx jxl kra nef odg orf pbm pgm png pnm ppm ps psd qoi raw svg tif tiff webp xcf xpm");
        Add(table, FileClass.Video, "avi flv h264 m2ts m2v m4v mkv mov mp4 mpeg mpg ogm ogv vob webm wmv");
        Add(table, FileClass.Music, "aac m4a mka mp3 ogg opus wma");
        Add(table, FileClass.Lossless, "aif aifc aiff alac ape flac wav wv");
        Add(table, FileClass.Crypto, "age asc cer crt csr gpg kbx md5 p12 pem pfx pgp pub sha1 sha256 sha512 sig signature");
        Add(table, FileClass.Document, "djvu doc docx eml fodt key numbers odp ods odt pages pdf ppt pptx rtf xls xlsx");
        Add(table, FileClass.Compressed, "7z ar arj br bz bz2 bz3 cpio deb dmg gz iso lz lz4 lzh lzma lzo qcow2 rar rpm tar tbz tbz2 tc tgz tlz txz vhd vmdk xz z zip zst");
        Add(table, FileClass.Temp, "bak bk bkp crdownload part swn swo swp tmp");
        Add(table, FileClass.Compiled, "a class cmi cmo cmx dll dylib elc elf ko lib mjs o obj pyc pyd pyo so zwc");
        Add(table, FileClass.Build, "ninja");
        Add(table, FileClass.Source, "applescript as awk c c++ cabal cc clj cpp cr cs csx css cu cxx d dart el elm erl ex exs f f90 fnl for fs fsx gd go gradle groovy h hh hpp hs hxx inc inl ino ipynb java jl js jsx kt kts less lhs lisp lua m ml mli pas php pl pm pp ps1 psd1 psm1 purs py r rb rs sass scad scala scm scss sql ss swift tcl tex ts v vb zig");
        return table.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    private static void Add(Dictionary<string, FileClass> table, FileClass fileClass, string extensions)
    {
        foreach (string extension in extensions.Split(' '))
        {
            table.Add(extension, fileClass);
        }
    }
}
