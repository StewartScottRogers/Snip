using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.UnitTests.Colours.Theme;

[TestClass]
public sealed class FileClassifierTests
{
    // Every name below was run through eza 0.23.5 with --color=always; the class is the colour it printed.
    private static readonly (FileClass Class, string Names)[] Measured =
    [
        (FileClass.Image, "x.arw x.avif x.bmp x.cbr x.cbz x.cr2 x.dvi x.eps x.gif x.heic x.heif x.ico x.j2c x.j2k x.jfif x.jp2 x.jpeg x.jpf x.jpg x.jpx x.jxl x.kra x.nef x.odg x.orf x.pbm x.pgm x.png x.pnm x.ppm x.ps x.psd x.qoi x.raw x.svg x.tif x.tiff x.webp x.xcf x.xpm X.PNG .png"),
        (FileClass.Video, "x.avi x.flv x.h264 x.m2ts x.m2v x.m4v x.mkv x.mov x.mp4 x.mpeg x.mpg x.ogm x.ogv x.vob x.webm x.wmv"),
        (FileClass.Music, "x.aac x.m4a x.mka x.mp3 x.ogg x.opus x.wma y.MP3"),
        (FileClass.Lossless, "x.aif x.aifc x.aiff x.alac x.ape x.flac x.wav x.wv"),
        (FileClass.Crypto, "x.age x.asc x.cer x.crt x.csr x.gpg x.kbx x.md5 x.p12 x.pem x.pfx x.pgp x.pub x.sha1 x.sha256 x.sha512 x.sig x.signature Q.Gpg"),
        (FileClass.Document, "x.djvu x.doc x.docx x.eml x.fodt x.key x.numbers x.odp x.ods x.odt x.pages x.pdf x.ppt x.pptx x.rtf x.xls x.xlsx y.PDF"),
        (FileClass.Compressed, "x.7z x.ar x.arj x.br x.bz x.bz2 x.bz3 x.cpio x.deb x.dmg x.gz x.iso x.lz x.lz4 x.lzh x.lzma x.lzo x.qcow2 x.rar x.rpm x.tar x.tar.gz x.tbz x.tbz2 x.tc x.tgz x.tlz x.txz x.vhd x.vmdk x.xz x.z x.zip x.zst Y.ZIP .zip"),
        (FileClass.Temp, "#x# x.bak x.bk x.bkp x.crdownload x.part x.swn x.swo x.swp x.tmp x~ y.TMP Makefile~ x.png~ #x.png# #README# x.tmp~ .x.tmp"),
        (FileClass.Compiled, "x.a x.class x.cmi x.cmo x.cmx x.dll x.dylib x.elc x.elf x.ko x.lib x.mjs x.o x.obj x.pyc x.pyd x.pyo x.so x.zwc"),
        (FileClass.Build, "Brewfile BUILD BUILD.bazel build.gradle build.sbt build.xml Cargo.toml CMakeLists.txt composer.json configure Containerfile Dockerfile Earthfile flake.nix Gemfile GNUmakefile Gruntfile.coffee Gruntfile.js Justfile justfile Makefile makefile meson.build mix.exs package.json Pipfile PKGBUILD Podfile pom.xml Procfile pyproject.toml Rakefile SConstruct Vagrantfile WORKSPACE build.ninja x.ninja README README.md readme readme.txt Readme README.rst README-foo READMEx README~ README.png readme.c README.zip"),
        (FileClass.Source, "x.applescript x.as x.awk x.c x.c++ x.cabal x.cc x.clj x.cpp x.cr x.cs x.csx x.css x.cu x.cxx x.d x.dart x.el x.elm x.erl x.ex x.exs x.f x.f90 x.fnl x.for x.fs x.fsx x.gd x.go x.gradle x.groovy x.h x.hh x.hpp x.hs x.hxx x.inc x.inl x.ino x.ipynb x.java x.jl x.js x.jsx x.kt x.kts x.less x.lhs x.lisp x.lua x.m x.ml x.mli x.pas x.php x.pl x.pm x.pp x.ps1 x.psd1 x.psm1 x.purs x.py x.R x.r x.rb x.rs x.sass x.scad x.scala x.scm x.scss x.sql x.ss x.swift x.tcl x.tex x.ts x.v x.vb x.zig y.C setup.py build.zig Makefile.PL settings.gradle build.gradle.kts"),
    ];

    private const string Unclassified =
        "a.txt INSTALL .hidden .gitignore .DS_Store .Makefile .readme CHANGELOG COPYING LICENSE TODO MAKEFILE Cargo.TOML cmakelists.txt Cargo.lock Makefile.am Build BUILD.txt " +
        "go.mod Jenkinsfile Taskfile.yml x. #x x# ~x ab~c x.csv x.exe x.json x.lock x.md x.sh x.sqlite x.toml x.ttf x.html x.xml x.yaml x.dng x.3gp x.jar x.epub x.enc x.hi x.cmake x.zsh x.vim x.wasm";

    [TestMethod]
    public void Classify_EveryMeasuredName_GivesTheClassEzaColoursItBy()
    {
        foreach ((FileClass expected, string names) in Measured)
        {
            foreach (string name in names.Split(' '))
            {
                FileClass? fileClass = FileClassifier.Classify(name);

                Assert.AreEqual(expected, fileClass, name);
            }
        }
    }

    [TestMethod]
    public void Classify_MeasuredUncolouredName_GivesNoClass()
    {
        foreach (string name in Unclassified.Split(' '))
        {
            FileClass? fileClass = FileClassifier.Classify(name);

            Assert.IsNull(fileClass, name);
        }
    }

    [TestMethod]
    public void Classify_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FileClassifier.Classify(null!));
    }
}
