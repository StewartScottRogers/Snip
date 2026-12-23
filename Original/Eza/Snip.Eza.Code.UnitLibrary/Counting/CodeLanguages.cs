namespace Snip.Eza.Code.Counting;

/// <summary>
/// The languages eza 0.23.5 recognises and the comments it knows in each, measured from the pinned binary: every
/// extension of one to three letters and digits was tried, and about 1,000 longer extensions and whole file names.
/// </summary>
/// <remarks>
/// An extension is the text after the last dot, in either case, even in a name that starts with that dot (<c>.c</c> is C).
/// A whole name counts only as spelled here (<c>dockerfile</c> and <c>Dockerfile.dev</c> are not recognised). The contents
/// are never looked at, so a script with only a <c>#!</c> line has no language.
/// </remarks>
internal static class CodeLanguages
{
    private static readonly (string, string) CBlock = ("/*", "*/");
    private static readonly (string, string) MarkupBlock = ("<!--", "-->");
    private static readonly (string, string) MlBlock = ("(*", "*)");
    private static readonly (string, string) HaskellBlock = ("{-", "-}");
    private static readonly (string, string) LispBlock = ("#|", "|#");

    private static readonly CommentSyntax None = new([], []);
    private static readonly CommentSyntax Slashes = new(["//"], [CBlock]);
    private static readonly CommentSyntax Hash = new(["#"], []);
    private static readonly CommentSyntax Percent = new(["%"], []);
    private static readonly CommentSyntax Semicolon = new([";"], []);
    private static readonly CommentSyntax Markup = new([], [MarkupBlock]);

    private static readonly (string Name, CommentSyntax Comments, string[] Extensions, string[] FileNames)[] Table =
    [
        ("Assembly", Semicolon, ["asm", "s"], []),
        ("C", Slashes, ["c", "h"], []),
        ("C#", Slashes, ["cs"], []),
        ("C++", Slashes, ["cc", "cpp", "cxx", "hh", "hpp"], []),
        ("CSS", new CommentSyntax([], [CBlock]), ["css"], []),
        ("Clojure", Semicolon, ["clj", "cljs"], []),
        ("Dart", Slashes, ["dart"], []),
        ("Dockerfile", Hash, [], ["Dockerfile", "Containerfile"]),
        ("Elixir", Hash, ["ex", "exs"], []),
        ("Elm", new CommentSyntax(["--"], [HaskellBlock]), ["elm"], []),
        ("Erlang", Percent, ["erl", "hrl"], []),
        ("F#", new CommentSyntax(["//"], [MlBlock]), ["fs", "fsx"], []),
        ("Fish", Hash, ["fish"], []),
        ("GLSL", Slashes, ["glsl", "vert", "frag"], []),
        ("Go", Slashes, ["go"], []),
        ("HTML", Markup, ["html", "htm"], []),
        ("Haskell", new CommentSyntax(["--"], [HaskellBlock]), ["hs"], []),
        ("JSON", None, ["json"], []),
        ("JSX", Slashes, ["jsx"], []),
        ("Java", Slashes, ["java"], []),
        ("JavaScript", Slashes, ["js", "mjs", "cjs"], []),
        ("Julia", Hash, ["jl"], []),
        ("Kotlin", Slashes, ["kt", "kts"], []),
        ("Lisp", new CommentSyntax([";"], [LispBlock]), ["lisp", "el"], []),
        ("Lua", new CommentSyntax(["--"], []), ["lua"], []),
        ("Makefile", Hash, [], ["Makefile", "makefile", "GNUmakefile", "CMakeLists.txt"]),
        ("Markdown", None, ["md", "markdown"], []),
        ("Nix", new CommentSyntax(["#"], [CBlock]), ["nix"], []),
        ("OCaml", new CommentSyntax([], [MlBlock]), ["ml", "mli"], []),
        ("Objective-C", Slashes, ["m", "mm"], []),
        ("PHP", new CommentSyntax(["//", "#"], [CBlock]), ["php"], []),
        ("Perl", new CommentSyntax(["#"], [("=pod", "=cut")]), ["pl", "pm"], []),
        ("PowerShell", new CommentSyntax(["#"], [("<#", "#>")]), ["ps1", "psm1"], []),
        ("Protocol Buffers", Slashes, ["proto"], []),
        ("Python", new CommentSyntax(["#"], [("\"\"\"", "\"\"\""), ("'''", "'''")]), ["py", "pyw"], []),
        ("R", Hash, ["r"], []),
        ("Ruby", new CommentSyntax(["#"], [("=begin", "=end")]), ["rb"], ["Gemfile", "Rakefile"]),
        ("Rust", Slashes, ["rs"], []),
        ("SCSS", Slashes, ["scss", "sass"], []),
        ("SQL", new CommentSyntax(["--"], [CBlock]), ["sql"], []),
        ("Scala", Slashes, ["scala", "sc"], []),
        ("Scheme", new CommentSyntax([";"], [LispBlock]), ["scm"], []),
        ("Shell", Hash, ["sh", "bash", "zsh", "ksh"], []),
        ("Swift", Slashes, ["swift"], []),
        ("TOML", Hash, ["toml"], []),
        ("TSX", Slashes, ["tsx"], []),
        ("TeX", Percent, ["tex"], []),
        ("TypeScript", Slashes, ["ts"], []),
        ("Vim script", new CommentSyntax(["\""], []), ["vim"], []),
        ("XML", Markup, ["xml"], []),
        ("YAML", Hash, ["yaml", "yml"], []),
        ("Zig", new CommentSyntax(["//"], []), ["zig"], []),
    ];

    private static readonly Dictionary<string, CodeLanguage> ByExtension = Table
        .SelectMany(row => row.Extensions.Select(extension => (Key: extension, Language: new CodeLanguage(row.Name, row.Comments))))
        .ToDictionary(pair => pair.Key, pair => pair.Language, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, CodeLanguage> ByFileName = Table
        .SelectMany(row => row.FileNames.Select(name => (Key: name, Language: new CodeLanguage(row.Name, row.Comments))))
        .ToDictionary(pair => pair.Key, pair => pair.Language, StringComparer.Ordinal);

    /// <summary>Returns the language eza gives a file name.</summary>
    /// <param name="fileName">The name, without its directory.</param>
    /// <returns>The language, or <see langword="null"/> when eza recognises none.</returns>
    public static CodeLanguage? Of(string fileName) =>
        ByFileName.GetValueOrDefault(fileName) ?? ByExtensionOf(fileName);

    /// <summary>Returns the language eza gives a path, by its last name.</summary>
    /// <param name="path">The path. The name is taken before the path is made full, which on Windows would drop a dot at its end; only <c>.</c>, <c>..</c> and a path ending in a separator need the full one.</param>
    /// <returns>The language, or <see langword="null"/> when eza recognises none.</returns>
    public static CodeLanguage? OfPath(string path)
    {
        string name = Path.GetFileName(path);
        return Of(name.Trim('.').Length == 0 ? Path.GetFileName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(path))) : name);
    }

    private static CodeLanguage? ByExtensionOf(string fileName)
    {
        int dot = fileName.LastIndexOf('.');
        return dot < 0 ? null : ByExtension.GetValueOrDefault(fileName[(dot + 1)..]);
    }
}
