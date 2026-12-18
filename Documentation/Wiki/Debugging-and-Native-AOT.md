# Debugging Snip packages and Native AOT binaries

How to debug into a Snip NuGet package, how to debug a native AOT `snip` or `snip-mcp`, which
platforms are supported, and what Native AOT rules out. The design is
[ADR-0122](../Planning/Decisions/ADR-0122-nuget-debugging-and-native-aot-design.md).

**Status of this page.** ADR-0122 decides all of this; the tasks that make it true are BL-265
(Source Link and `.snupkg` in the build), BL-266 (native symbols in the release), BL-267 to
BL-269 (the tests) and BL-270 (the release gate). Until each lands, the matching section below
says what it will do, not what a published package already does. The preview release
`v0.1.0-preview.1` on nuget.org predates all of it and has no symbol packages.

## What each package holds

| Package family | Contents | Debug information |
| --- | --- | --- |
| `Snippy.Snip.Api` | managed `net10.0` assemblies: `Snip.Api` and the Snip libraries it bundles | portable PDBs in the `.snupkg`, with Source Link |
| `Snippy.Snip` tool, and its Windows runtime packs | managed assemblies, run by the .NET runtime | portable PDBs in the `.snupkg` |
| `Snippy.Snip` runtime packs for Linux and macOS | one native AOT `snip` binary | native symbol file, a release asset |
| `Snippy.Snip.Mcp` runtime packs | one native AOT `snip-mcp` binary | native symbol file, a release asset |
| the `snip-<rid>` archives on the GitHub release | the native AOT `snip` binary | native symbol file, a release asset |

Only `Snippy.Snip.Api` is referenced by code. The tools are installed, not referenced.

## Debug into Snippy.Snip.Api (managed)

1. Reference the package from a normal `net10.0` app: `dotnet add package Snippy.Snip.Api`.
2. In Visual Studio: Tools, Options, Debugging, General, turn off "Enable Just My Code" and turn on
   "Enable Source Link support". Symbols come from the
   `.snupkg` on nuget.org's symbol server (`https://symbols.nuget.org/download/symbols`), which
   is added under Tools, Options, Debugging, Symbols. In Rider, turn on "Enable external
   source debugging".
3. With the `dotnet` CLI debuggers (`dotnet-dump`, `netcoredbg`), point the symbol path at the
   same server, or at a folder holding the downloaded `.snupkg` unzipped.
4. Step into a `SnipClient` call: the debugger fetches the file at the commit the
   package was built from, from `raw.githubusercontent.com/StewartScottRogers/Snip`, and shows
   it. The PDBs of the bundled libraries (`Snip.Walk`, `Snip.Composition`, ...) are in the same
   `.snupkg`, so stepping continues into them.

If a frame shows "source not available", check in this order: the package version is one built
with BL-265's configuration; the PDB loaded (Modules window, "Symbol status"); the commit named in
the `.nuspec`'s `<repository>` element exists on GitHub; the debugger may reach the network.

## Debug a native AOT binary

A native AOT binary has no IL and no managed debugger can step it: use a native debugger. The
symbol file is not inside the binary on Linux and macOS, so download it from the same GitHub
release as the binary (`snip-<rid>-symbols`, or `Snippy.Snip.Mcp.<rid>-symbols`) and check the
`SHA256SUMS` entry. The symbol file must come from the same build as the binary; a mismatch
shows as "no debug info" and is not repairable by renaming.

| OS | Symbol file | Debugger | Loading the symbols |
| --- | --- | --- | --- |
| Windows | `snip.pdb` | WinDbg, Visual Studio (attach or open the exe) | keep the `.pdb` beside `snip.exe`, or add its folder to `.sympath`; Source Link is passed to the linker, so the debugger can fetch sources |
| Linux | `snip.dbg` | `gdb`, `lldb` | keep `snip.dbg` beside `snip` (the binary names it through `.gnu_debuglink`), or `set debug-file-directory`; matched by the GNU build id |
| macOS | `snip.dSYM` (a folder) | `lldb` | keep the `.dSYM` beside `snip` or `add-dsym snip.dSYM`; matched by UUID |

Disassembly needs only the binary and its symbols: `disassemble` in `gdb` or `lldb`, `u` in WinDbg,
or `llvm-objdump -d`. On Linux and macOS the native debug info has no Source Link, so for
source-level stepping check out the commit the release names and map the paths with the
debugger's substitution (`set substitute-path`, `settings set target.source-map`).

Build one yourself and keep the symbols: `dotnet publish Hosts/Snip/Snip.Console -c Release
-r <rid> -o publish`. Off Windows this strips the binary and writes `snip.dbg` or `snip.dSYM`
beside it (ILCompiler's `StripSymbols`, which needs `objcopy` on Linux and `dsymutil` on macOS);
keep that file.

## Supported platforms

| RID | Operating system | Built on |
| --- | --- | --- |
| `win-x64` | Windows | `windows-latest` |
| `win-arm64` | Windows on Arm | `windows-11-arm` |
| `linux-x64` | Linux, glibc | `ubuntu-22.04` |
| `linux-arm64` | Linux, glibc | `ubuntu-22.04-arm` |
| `osx-x64` | macOS on Intel | `macos-latest` (arm64 runner, cross-built; not smoke-tested) |
| `osx-arm64` | macOS on Apple silicon | `macos-latest` |

Native AOT cannot cross-compile between operating systems, so each binary is built on its own
OS. Other RIDs, musl Linux and 32-bit are not supported. The Windows `Snippy.Snip` packs are
managed and need a .NET 10 runtime; the GitHub release's `snip.exe` archive is native.

## AOT limitations

- **Consuming `Snippy.Snip.Api` with `PublishAot=true`** is the supported route. The assemblies are
  marked trimmable and AOT compatible, and every production project is built with the trim, AOT and
  single-file analyzers and warnings as errors, so a warning from Snip code is a bug to report.
- No `Reflection.Emit`, no dynamic assembly loading, no runtime code generation. A feature that
  needs one is ported another way or not at all; code that needs `RegexOptions.Compiled`-style IL emission is unavailable in a native
  binary.
- JSON is written through source-generated serialization metadata (`McpJsonContext`, and the type info `JsonLineWriter` is given); no
  `JsonSerializer` call without type info is used.
- `InvariantGlobalization` is on in `snip` and `snip-mcp`: culture-sensitive behaviour is the
  invariant culture's, and no ICU is needed or used.
- A consumer's publish is only as AOT clean as the consumer: an AOT warning from the consumer's
  own code, or from another package it references, is not Snip's.
- A native AOT binary cannot load plug-ins or assemblies at run time, and stack traces name
  methods through the symbol file, so a binary shipped without one reports less.
- Native source-level debugging with Source Link is a Windows feature; see above.
