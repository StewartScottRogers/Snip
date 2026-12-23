using System.Reflection;
using System.Security.Cryptography;
using Snip.Bat.Syntax.Definitions;

namespace Snip.Bat.Syntax.Assets.Extra;

/// <summary>
/// Pins bat's 02_Extra syntax definitions (its licensed submodules and the files in its own tree)
/// and their licences that Snip.Bat.Syntax embeds as manifest resources
/// (Assets/Import-BatSyntaxes.ps1, BL-137).
/// </summary>
[TestClass]
public sealed class EmbeddedExtraSyntaxesTests
{
    private const string ExtraPrefix = "Assets/Extra/";

    private const string AcknowledgementsPrefix = "Assets/Acknowledgements/02_Extra/";

    /// <summary>
    /// SHA-256 of every Assets/Extra resource's bytes, concatenated in ordinal name order:
    /// the pinned commits' files with bat 0.27.0's patches applied.
    /// </summary>
    private const string ExtraSha256 = "796B76C822043CB823E235FBFDD6B607E57BD1AE946DCCB5D9D1D6A9BCC94942";

    private static readonly string[] ExpectedExtra =
    [
        "Assets/Extra/AWK/AWK.sublime-syntax",
        "Assets/Extra/Ada/ada-sublime-syntax/Ada.sublime-syntax",
        "Assets/Extra/Apache.sublime-syntax",
        "Assets/Extra/AsciiDoc.sublime-syntax",
        "Assets/Extra/Assembly (x86_64).sublime-syntax",
        "Assets/Extra/CFML/syntaxes/cfml.sublime-syntax",
        "Assets/Extra/CFML/syntaxes/cfscript-in-tags.sublime-syntax",
        "Assets/Extra/CFML/syntaxes/cfscript.sublime-syntax",
        "Assets/Extra/CFML/syntaxes/testbox.sublime-syntax",
        "Assets/Extra/CMake/CMake C Header.sublime-syntax",
        "Assets/Extra/CMake/CMake C++ Header.sublime-syntax",
        "Assets/Extra/CMake/CMake.sublime-syntax",
        "Assets/Extra/CMake/CMakeCache.sublime-syntax",
        "Assets/Extra/CMake/CMakeCommands.sublime-syntax",
        "Assets/Extra/COBOL/syntaxes/ACUCOBOL.sublime-syntax",
        "Assets/Extra/COBOL/syntaxes/COBOL.sublime-syntax",
        "Assets/Extra/COBOL/syntaxes/OpenCOBOL.sublime-syntax",
        "Assets/Extra/COBOL/syntaxes/dir.sublime-syntax",
        "Assets/Extra/COBOL/syntaxes/jcl.sublime-syntax",
        "Assets/Extra/COBOL/syntaxes/utreport.sublime-syntax",
        "Assets/Extra/CSV/CSV-comma.sublime-syntax",
        "Assets/Extra/CSV/CSV-pipe.sublime-syntax",
        "Assets/Extra/CSV/CSV-semi-colon.sublime-syntax",
        "Assets/Extra/CSV/CSV.sublime-syntax",
        "Assets/Extra/CSV/TSV.sublime-syntax",
        "Assets/Extra/CUE.sublime-syntax",
        "Assets/Extra/Cabal.sublime-syntax",
        "Assets/Extra/Caddy/Caddyfile.sublime-syntax",
        "Assets/Extra/CoffeeScript.sublime-syntax",
        "Assets/Extra/CpuInfo.sublime-syntax",
        "Assets/Extra/Crontab/Crontab.sublime-syntax",
        "Assets/Extra/Crystal.sublime-syntax",
        "Assets/Extra/Dart.sublime-syntax",
        "Assets/Extra/Docker/Syntaxes/Dockerfile-bash.sublime-syntax",
        "Assets/Extra/Docker/Syntaxes/Dockerfile.sublime-syntax",
        "Assets/Extra/DotENV.sublime-syntax",
        "Assets/Extra/Elixir/Elixir.sublime-syntax",
        "Assets/Extra/Elixir/HTML (EEx).sublime-syntax",
        "Assets/Extra/Elixir/Regular Expressions (Elixir).sublime-syntax",
        "Assets/Extra/Elm/Syntaxes/Elm Compile Messages.sublime-syntax",
        "Assets/Extra/Elm/Syntaxes/Elm Documentation.sublime-syntax",
        "Assets/Extra/Elm/Syntaxes/Elm.sublime-syntax",
        "Assets/Extra/Email/email.sublime-syntax",
        "Assets/Extra/Fish/fish.sublime-syntax",
        "Assets/Extra/Fstab.sublime-syntax",
        "Assets/Extra/GDScript-sublime/GDScript.sublime-syntax",
        "Assets/Extra/GLSL/GLSL.sublime-syntax",
        "Assets/Extra/Gomod/Gomod.sublime-syntax",
        "Assets/Extra/Gomod/Gosum.sublime-syntax",
        "Assets/Extra/GraphQL/GraphQL.sublime-syntax",
        "Assets/Extra/Groff/Man Page/Man Page.sublime-syntax",
        "Assets/Extra/Group.sublime-syntax",
        "Assets/Extra/HTML (Twig).sublime-syntax",
        "Assets/Extra/Idris2/idris2.sublime-syntax",
        "Assets/Extra/JavaScript (Babel).sublime-syntax",
        "Assets/Extra/Jsonnet/jsonnet.sublime-syntax",
        "Assets/Extra/Julia/Julia.sublime-syntax",
        "Assets/Extra/Kotlin/Kotlin.sublime-syntax",
        "Assets/Extra/LLVM/LLVM.sublime-syntax",
        "Assets/Extra/Lean.sublime-syntax",
        "Assets/Extra/LiveScript.sublime-syntax",
        "Assets/Extra/Manpage.sublime-syntax",
        "Assets/Extra/MediaWiki/MediawikerPanel.sublime-syntax",
        "Assets/Extra/MediaWiki/MediawikiNG.sublime-syntax",
        "Assets/Extra/MemInfo.sublime-syntax",
        "Assets/Extra/NSIS/NSIS.sublime-syntax",
        "Assets/Extra/Nginx/Syntaxes/nginx.sublime-syntax",
        "Assets/Extra/Nim.sublime-syntax",
        "Assets/Extra/Ninja.sublime-syntax",
        "Assets/Extra/Nix.sublime-syntax",
        "Assets/Extra/Org mode.sublime-syntax",
        "Assets/Extra/Passwd.sublime-syntax",
        "Assets/Extra/PowerShell.sublime-syntax",
        "Assets/Extra/Protobuf/Protobuf.sublime-syntax",
        "Assets/Extra/Protobuf/ProtobufText.sublime-syntax",
        "Assets/Extra/Puppet/Syntaxes/Puppet.sublime-syntax",
        "Assets/Extra/PureScript/purescript.sublime-syntax",
        "Assets/Extra/QML.sublime-syntax",
        "Assets/Extra/Rego.sublime-syntax",
        "Assets/Extra/Requirementstxt.sublime-syntax",
        "Assets/Extra/Resolv.sublime-syntax",
        "Assets/Extra/Robot.sublime-syntax",
        "Assets/Extra/SCSS_Sass/Syntaxes/SCSS.sublime-syntax",
        "Assets/Extra/SCSS_Sass/Syntaxes/Sass.sublime-syntax",
        "Assets/Extra/SLS/SLS.sublime-syntax",
        "Assets/Extra/SML.sublime-syntax",
        "Assets/Extra/Slim.sublime-syntax",
        "Assets/Extra/SmartVHDL/VHDL.sublime-syntax",
        "Assets/Extra/SmartVHDL/navbar.sublime-syntax",
        "Assets/Extra/Strace/strace.sublime-syntax",
        "Assets/Extra/Stylus.sublime-syntax",
        "Assets/Extra/SublimeEthereum/Solidity.sublime-syntax",
        "Assets/Extra/SublimeEthereum/Vyper.sublime-syntax",
        "Assets/Extra/SublimeJQ/JQ.sublime-syntax",
        "Assets/Extra/Svelte/Svelte.sublime-syntax",
        "Assets/Extra/Swift.sublime-syntax",
        "Assets/Extra/SystemVerilog/SystemVerilog.sublime-syntax",
        "Assets/Extra/SystemVerilog/navbar.sublime-syntax",
        "Assets/Extra/TOML/TOML.sublime-syntax",
        "Assets/Extra/Terraform/JSON (Terraform).sublime-syntax",
        "Assets/Extra/Terraform/Terraform.sublime-syntax",
        "Assets/Extra/TypeScript.sublime-syntax",
        "Assets/Extra/TypsecriptReact.sublime-syntax",
        "Assets/Extra/VimHelp.sublime-syntax",
        "Assets/Extra/VimL/VimL.sublime-syntax",
        "Assets/Extra/Vue/Vue Component.sublime-syntax",
        "Assets/Extra/Zig/Syntaxes/Zig.sublime-syntax",
        "Assets/Extra/apt-source-list.sublime-syntax",
        "Assets/Extra/cmd-help/syntaxes/cmd-help.sublime-syntax",
        "Assets/Extra/gnuplot.sublime-syntax",
        "Assets/Extra/hosts/hosts.sublime-syntax",
        "Assets/Extra/http-request-response/http-request-response.sublime-syntax",
        "Assets/Extra/log.sublime-syntax",
        "Assets/Extra/show-nonprintable.sublime-syntax",
        "Assets/Extra/sublime-odin/Odin.sublime-syntax",
        "Assets/Extra/syslog.sublime-syntax",
        "Assets/Extra/typst-syntax-highlight/Build Results.sublime-syntax",
        "Assets/Extra/typst-syntax-highlight/Typst.sublime-syntax",
        "Assets/Extra/typst-syntax-highlight/TypstCode.sublime-syntax",
        "Assets/Extra/varlink/varlink.sublime-syntax",
        "Assets/Extra/wgsl.sublime-syntax",
    ];

    private static readonly string[] ExpectedAcknowledgements =
    [
        "Assets/Acknowledgements/02_Extra/AWK/LICENSE",
        "Assets/Acknowledgements/02_Extra/Ada/LICENSE",
        "Assets/Acknowledgements/02_Extra/Apache/LICENSE",
        "Assets/Acknowledgements/02_Extra/AsciiDoc/LICENSE",
        "Assets/Acknowledgements/02_Extra/CFML/LICENSE.md",
        "Assets/Acknowledgements/02_Extra/CMake/LICENSE",
        "Assets/Acknowledgements/02_Extra/COBOL/LICENSE",
        "Assets/Acknowledgements/02_Extra/CUE/LICENSE",
        "Assets/Acknowledgements/02_Extra/CUE/extension/LICENSE",
        "Assets/Acknowledgements/02_Extra/Caddy/LICENSE",
        "Assets/Acknowledgements/02_Extra/CoffeeScript/LICENSE",
        "Assets/Acknowledgements/02_Extra/Crontab/LICENSE",
        "Assets/Acknowledgements/02_Extra/Crontab/cron_descriptor/LICENSE",
        "Assets/Acknowledgements/02_Extra/Crystal/LICENSE",
        "Assets/Acknowledgements/02_Extra/Dart/LICENSE",
        "Assets/Acknowledgements/02_Extra/Docker/LICENSE",
        "Assets/Acknowledgements/02_Extra/DotENV/LICENSE",
        "Assets/Acknowledgements/02_Extra/Elixir/LICENSE",
        "Assets/Acknowledgements/02_Extra/Elm/LICENSE",
        "Assets/Acknowledgements/02_Extra/Email/LICENSE.md",
        "Assets/Acknowledgements/02_Extra/Fish/LICENSE",
        "Assets/Acknowledgements/02_Extra/GDScript-sublime/LICENSE.txt",
        "Assets/Acknowledgements/02_Extra/GLSL/LICENSE",
        "Assets/Acknowledgements/02_Extra/Gomod/readme.md",
        "Assets/Acknowledgements/02_Extra/GraphQL/LICENSE",
        "Assets/Acknowledgements/02_Extra/Groff/LICENSE",
        "Assets/Acknowledgements/02_Extra/HTML_(Twig)/LICENSE",
        "Assets/Acknowledgements/02_Extra/Idris2/LICENSE",
        "Assets/Acknowledgements/02_Extra/Idris2/NOTICE",
        "Assets/Acknowledgements/02_Extra/JavaScript_(Babel)/LICENSE",
        "Assets/Acknowledgements/02_Extra/Jsonnet/LICENSE",
        "Assets/Acknowledgements/02_Extra/Julia/LICENSE",
        "Assets/Acknowledgements/02_Extra/Kotlin/LICENSE.md",
        "Assets/Acknowledgements/02_Extra/LICENSE-APACHE",
        "Assets/Acknowledgements/02_Extra/LICENSE-MIT",
        "Assets/Acknowledgements/02_Extra/LLVM/LICENSE.txt",
        "Assets/Acknowledgements/02_Extra/Lean/LICENSE",
        "Assets/Acknowledgements/02_Extra/Lean/lean4-unicode-input-component/LICENSE",
        "Assets/Acknowledgements/02_Extra/Lean/lean4-unicode-input/LICENSE",
        "Assets/Acknowledgements/02_Extra/Lean/vscode-lean4/LICENSE",
        "Assets/Acknowledgements/02_Extra/Lean/vscode-lean4/media/diagnostic-gutter-icons/LICENSE",
        "Assets/Acknowledgements/02_Extra/MediaWiki/license.md",
        "Assets/Acknowledgements/02_Extra/NSIS/LICENSE",
        "Assets/Acknowledgements/02_Extra/Nginx/LICENSE.md",
        "Assets/Acknowledgements/02_Extra/Ninja/LICENSE",
        "Assets/Acknowledgements/02_Extra/Nix/LICENSE",
        "Assets/Acknowledgements/02_Extra/Org_mode/LICENSE",
        "Assets/Acknowledgements/02_Extra/PowerShell/LICENSE",
        "Assets/Acknowledgements/02_Extra/Protobuf/LICENSE",
        "Assets/Acknowledgements/02_Extra/Puppet/LICENSE",
        "Assets/Acknowledgements/02_Extra/PureScript/LICENSE",
        "Assets/Acknowledgements/02_Extra/PureScript/NOTICE",
        "Assets/Acknowledgements/02_Extra/QML/LICENSE",
        "Assets/Acknowledgements/02_Extra/Robot/LICENSE",
        "Assets/Acknowledgements/02_Extra/SCSS_Sass/LICENSE",
        "Assets/Acknowledgements/02_Extra/SLS/LICENSE",
        "Assets/Acknowledgements/02_Extra/Slim/LICENSE",
        "Assets/Acknowledgements/02_Extra/SmartVHDL/LICENSE",
        "Assets/Acknowledgements/02_Extra/Strace/README.md",
        "Assets/Acknowledgements/02_Extra/Stylus/LICENSE",
        "Assets/Acknowledgements/02_Extra/SublimeEthereum/LICENSE",
        "Assets/Acknowledgements/02_Extra/SublimeJQ/LICENCE",
        "Assets/Acknowledgements/02_Extra/Svelte/LICENSE",
        "Assets/Acknowledgements/02_Extra/Swift/LICENSE",
        "Assets/Acknowledgements/02_Extra/SystemVerilog/LICENSE",
        "Assets/Acknowledgements/02_Extra/TOML/LICENSE",
        "Assets/Acknowledgements/02_Extra/Terraform/LICENSE",
        "Assets/Acknowledgements/02_Extra/TypeScript/LICENSE",
        "Assets/Acknowledgements/02_Extra/VimL/LICENSE",
        "Assets/Acknowledgements/02_Extra/Vue/LICENSE",
        "Assets/Acknowledgements/02_Extra/Zig/LICENSE",
        "Assets/Acknowledgements/02_Extra/cmd-help/LICENSE.txt",
        "Assets/Acknowledgements/02_Extra/gnuplot/LICENSE",
        "Assets/Acknowledgements/02_Extra/hosts/LICENSE",
        "Assets/Acknowledgements/02_Extra/http-request-response/LICENSE",
        "Assets/Acknowledgements/02_Extra/sublime-odin/LICENSE",
        "Assets/Acknowledgements/02_Extra/typst-syntax-highlight/LICENSE.txt",
        "Assets/Acknowledgements/02_Extra/varlink/LICENSE",
        "Assets/Acknowledgements/02_Extra/vscode-wgsl/LICENSE",
    ];

    private static readonly Assembly SyntaxAssembly = typeof(SyntaxDefinitionLoader).Assembly;

    [TestMethod]
    public void GetManifestResourceNames_ExtraSyntaxes_AreEveryEmbeddedExtraFile()
    {
        string[] actual = ResourceNames(ExtraPrefix);

        Assert.HasCount(121, actual);
        CollectionAssert.AreEqual(ExpectedExtra, actual);
    }

    [TestMethod]
    public void GetManifestResourceStream_ExtraSyntaxes_MatchThePatchedPinnedCommitsByteForByte()
    {
        using MemoryStream all = new();
        foreach (string name in ResourceNames(ExtraPrefix))
        {
            using Stream resource = SyntaxAssembly.GetManifestResourceStream(name)!;
            resource.CopyTo(all);
        }

        string actual = Convert.ToHexString(SHA256.HashData(all.ToArray()));

        Assert.AreEqual(ExtraSha256, actual);
    }

    [TestMethod]
    public void GetManifestResourceStream_GroffPatch_IsApplied()
    {
        string groff = ReadResource(ExtraPrefix + "Groff/Man Page/Man Page.sublime-syntax");

        Assert.Contains("name: Groff/troff", groff);
    }

    [TestMethod]
    public void GetManifestResourceStream_MediaWikiPatch_IsApplied()
    {
        string mediaWiki = ReadResource(ExtraPrefix + "MediaWiki/MediawikiNG.sublime-syntax");

        Assert.Contains("name: MediaWiki", mediaWiki);
    }

    [TestMethod]
    public void GetManifestResourceNames_ExtraSyntaxes_LeaveOutEverySyntaxWithNoLicence()
    {
        string[] actual = ResourceNames(ExtraPrefix);

        string[] unlicensed = ["Assembly (ARM)", "INI", "Racket", "Verilog", "Assembly_(ARM)/", "FSharp/", "Fortran/", "Jinja2/", "LESS/", "TodoTxt/", "ssh-config/"];
        foreach (string name in unlicensed)
        {
            Assert.IsFalse(actual.Any(resource => resource.StartsWith(ExtraPrefix + name, StringComparison.Ordinal)), name);
        }
    }

    [TestMethod]
    public void GetManifestResourceNames_Acknowledgements_AreEveryEmbeddedExtraLicence()
    {
        string[] actual = ResourceNames(AcknowledgementsPrefix);

        CollectionAssert.AreEqual(ExpectedAcknowledgements, actual);
    }

    [TestMethod]
    public void GetManifestResourceStream_BatLicences_AreMitAndApache()
    {
        string mit = ReadResource(AcknowledgementsPrefix + "LICENSE-MIT");
        string apache = ReadResource(AcknowledgementsPrefix + "LICENSE-APACHE");

        Assert.Contains("Permission is hereby granted, free of charge", mit);
        Assert.Contains("Apache License", apache);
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
