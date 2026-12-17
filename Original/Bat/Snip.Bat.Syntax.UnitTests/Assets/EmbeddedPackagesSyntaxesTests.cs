using System.Reflection;
using System.Security.Cryptography;
using Snip.Bat.Syntax.Definitions;

namespace Snip.Bat.Syntax.Assets;

/// <summary>
/// Pins the sublimehq/Packages (bat's 01_Packages) syntax definitions and their licences that
/// Snip.Bat.Syntax embeds as manifest resources (Assets/Import-BatSyntaxes.ps1, BL-136).
/// </summary>
[TestClass]
public sealed class EmbeddedPackagesSyntaxesTests
{
    private const string PackagesPrefix = "Assets/Packages/";

    /// <summary>
    /// SHA-256 of every Assets/Packages resource's bytes, concatenated in ordinal name order:
    /// the pinned commit's files with bat 0.27.0's patches applied.
    /// </summary>
    private const string PackagesSha256 = "870AEE268593F189576BD211366DB4636E20A1CAC954C1C2F1150A678A1C5C52";

    private static readonly string[] ExpectedPackages =
    [
        "Assets/Packages/ASP/ASP.sublime-syntax",
        "Assets/Packages/ASP/HTML-ASP.sublime-syntax",
        "Assets/Packages/ActionScript/ActionScript.sublime-syntax",
        "Assets/Packages/AppleScript/AppleScript.sublime-syntax",
        "Assets/Packages/Batch File/Batch File.sublime-syntax",
        "Assets/Packages/C#/Build.sublime-syntax",
        "Assets/Packages/C#/C#.sublime-syntax",
        "Assets/Packages/C++/C++.sublime-syntax",
        "Assets/Packages/C++/C.sublime-syntax",
        "Assets/Packages/CSS/CSS.sublime-syntax",
        "Assets/Packages/Clojure/Clojure.sublime-syntax",
        "Assets/Packages/D/D.sublime-syntax",
        "Assets/Packages/D/DMD Output.sublime-syntax",
        "Assets/Packages/Diff/Diff.sublime-syntax",
        "Assets/Packages/Erlang/Erlang.sublime-syntax",
        "Assets/Packages/Erlang/HTML (Erlang).sublime-syntax",
        "Assets/Packages/Git Formats/Git Attributes.sublime-syntax",
        "Assets/Packages/Git Formats/Git Commit.sublime-syntax",
        "Assets/Packages/Git Formats/Git Common.sublime-syntax",
        "Assets/Packages/Git Formats/Git Config.sublime-syntax",
        "Assets/Packages/Git Formats/Git Ignore.sublime-syntax",
        "Assets/Packages/Git Formats/Git Link.sublime-syntax",
        "Assets/Packages/Git Formats/Git Log.sublime-syntax",
        "Assets/Packages/Git Formats/Git Mailmap.sublime-syntax",
        "Assets/Packages/Git Formats/Git Rebase.sublime-syntax",
        "Assets/Packages/Go/Go.sublime-syntax",
        "Assets/Packages/Graphviz/DOT.sublime-syntax",
        "Assets/Packages/Groovy/Groovy.sublime-syntax",
        "Assets/Packages/HTML/HTML.sublime-syntax",
        "Assets/Packages/Haskell/Haskell.sublime-syntax",
        "Assets/Packages/Haskell/Literate Haskell.sublime-syntax",
        "Assets/Packages/JSON/JSON.sublime-syntax",
        "Assets/Packages/Java/Java Server Pages (JSP).sublime-syntax",
        "Assets/Packages/Java/Java.sublime-syntax",
        "Assets/Packages/Java/JavaDoc.sublime-syntax",
        "Assets/Packages/Java/JavaProperties.sublime-syntax",
        "Assets/Packages/JavaScript/JavaScript.sublime-syntax",
        "Assets/Packages/JavaScript/Regular Expressions (JavaScript).sublime-syntax",
        "Assets/Packages/LaTeX/Bibtex.sublime-syntax",
        "Assets/Packages/LaTeX/LaTeX Log.sublime-syntax",
        "Assets/Packages/LaTeX/LaTeX.sublime-syntax",
        "Assets/Packages/LaTeX/TeX.sublime-syntax",
        "Assets/Packages/Lisp/Lisp.sublime-syntax",
        "Assets/Packages/Lua/Lua.sublime-syntax",
        "Assets/Packages/Makefile/Make Output.sublime-syntax",
        "Assets/Packages/Makefile/Makefile.sublime-syntax",
        "Assets/Packages/Markdown/Markdown.sublime-syntax",
        "Assets/Packages/Markdown/MultiMarkdown.sublime-syntax",
        "Assets/Packages/Matlab/Matlab.sublime-syntax",
        "Assets/Packages/OCaml/OCaml.sublime-syntax",
        "Assets/Packages/OCaml/OCamllex.sublime-syntax",
        "Assets/Packages/OCaml/OCamlyacc.sublime-syntax",
        "Assets/Packages/OCaml/camlp4.sublime-syntax",
        "Assets/Packages/Objective-C/Objective-C++.sublime-syntax",
        "Assets/Packages/Objective-C/Objective-C.sublime-syntax",
        "Assets/Packages/PHP/PHP Source.sublime-syntax",
        "Assets/Packages/PHP/PHP.sublime-syntax",
        "Assets/Packages/PHP/Regular Expressions (PHP).sublime-syntax",
        "Assets/Packages/Pascal/Pascal.sublime-syntax",
        "Assets/Packages/Perl/Perl.sublime-syntax",
        "Assets/Packages/Python/Python.sublime-syntax",
        "Assets/Packages/Python/Regular Expressions (Python).sublime-syntax",
        "Assets/Packages/R/R Console.sublime-syntax",
        "Assets/Packages/R/R.sublime-syntax",
        "Assets/Packages/R/Rd (R Documentation).sublime-syntax",
        "Assets/Packages/Rails/HTML (Rails).sublime-syntax",
        "Assets/Packages/Rails/JavaScript (Rails).sublime-syntax",
        "Assets/Packages/Rails/Ruby Haml.sublime-syntax",
        "Assets/Packages/Rails/Ruby on Rails.sublime-syntax",
        "Assets/Packages/Rails/SQL (Rails).sublime-syntax",
        "Assets/Packages/Regular Expressions/RegExp.sublime-syntax",
        "Assets/Packages/RestructuredText/reStructuredText.sublime-syntax",
        "Assets/Packages/Ruby/Ruby.sublime-syntax",
        "Assets/Packages/Rust/Cargo.sublime-syntax",
        "Assets/Packages/Rust/Rust.sublime-syntax",
        "Assets/Packages/SQL/SQL.sublime-syntax",
        "Assets/Packages/Scala/Scala.sublime-syntax",
        "Assets/Packages/ShellScript/Bash.sublime-syntax",
        "Assets/Packages/ShellScript/Shell-Unix-Generic.sublime-syntax",
        "Assets/Packages/ShellScript/commands-builtin-shell-bash.sublime-syntax",
        "Assets/Packages/TCL/HTML (Tcl).sublime-syntax",
        "Assets/Packages/TCL/Tcl.sublime-syntax",
        "Assets/Packages/Textile/Textile.sublime-syntax",
        "Assets/Packages/XML/XML.sublime-syntax",
        "Assets/Packages/YAML/YAML.sublime-syntax",
    ];

    private static readonly string[] ExpectedAcknowledgements =
    [
        "Assets/Acknowledgements/01_Packages/C#/C#.sublime-syntax-license.txt",
        "Assets/Acknowledgements/01_Packages/LICENSE",
        "Assets/Acknowledgements/01_Packages/Rust/LICENSE.txt",
        "Assets/Acknowledgements/01_Packages/YAML/YAML.sublime-syntax-license.txt",
    ];

    private static readonly Assembly SyntaxAssembly = typeof(SyntaxDefinitionLoader).Assembly;

    [TestMethod]
    public void GetManifestResourceNames_PackagesSyntaxes_AreEveryEmbeddedPackagesFile()
    {
        string[] actual = ResourceNames(PackagesPrefix);

        Assert.HasCount(85, actual);
        CollectionAssert.AreEqual(ExpectedPackages, actual);
    }

    [TestMethod]
    public void GetManifestResourceStream_PackagesSyntaxes_MatchThePatchedPinnedCommitByteForByte()
    {
        using MemoryStream all = new();
        foreach (string name in ResourceNames(PackagesPrefix))
        {
            using Stream resource = SyntaxAssembly.GetManifestResourceStream(name)!;
            resource.CopyTo(all);
        }

        string actual = Convert.ToHexString(SHA256.HashData(all.ToArray()));

        Assert.AreEqual(PackagesSha256, actual);
    }

    [TestMethod]
    public void GetManifestResourceStream_RustPatch_IsApplied()
    {
        string rust = ReadResource(PackagesPrefix + "Rust/Rust.sublime-syntax");

        Assert.Contains(@"\b(async|await|break|else|for|if|loop|match|while|continue)\b", rust);
    }

    [TestMethod]
    public void GetManifestResourceNames_Acknowledgements_AreThePackagesLicenceAndEveryException()
    {
        string[] actual = ResourceNames("Assets/Acknowledgements/01_Packages/");

        CollectionAssert.AreEqual(ExpectedAcknowledgements, actual);
    }

    [TestMethod]
    public void GetManifestResourceStream_PackagesLicence_IsSublimeHqPermissiveNotice()
    {
        string licence = ReadResource("Assets/Acknowledgements/01_Packages/LICENSE");

        Assert.Contains("Permission to copy, use, modify, sell and distribute this", licence);
    }

    private static string[] ResourceNames(string prefix)
    {
        string[] names = [.. SyntaxAssembly.GetManifestResourceNames().Where(name => name.StartsWith(prefix, StringComparison.Ordinal))];
        Array.Sort(names, StringComparer.Ordinal);
        return names;
    }

    private static string ReadResource(string name)
    {
        using Stream resource = SyntaxAssembly.GetManifestResourceStream(name)!;
        using StreamReader reader = new(resource);
        return reader.ReadToEnd();
    }
}
