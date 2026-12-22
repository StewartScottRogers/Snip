# Debugging Snip packages and Native AOT binaries

How to debug into a Snip NuGet package, how to debug a native AOT `snip` or `snip-mcp`, which
platforms are supported, and what Native AOT rules out. The design is
[ADR-0122](../Planning/Decisions/ADR-0122-nuget-debugging-and-native-aot-design.md).

**Status of this page.** Everything here holds from release `v0.1.0-preview.2` on, which was checked in
real debuggers on Windows and Linux on 2026-12-22 (BL-271, BL-512). `v0.1.0-preview.1` predates it and
has no symbol packages.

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
2. In Visual Studio, under Tools, Options, Debugging: turn off "Enable Just My Code", keep "Enable Source
   Link support" on, and under Symbols tick "NuGet.org Symbol Server", which is off by default. Turn off
   automatic decompilation too: with it on, missing symbols go unnoticed, because Visual Studio shows
   decompiled source that looks like the real file (variables named `stringWriter2` give it away).
   In Rider, turn on "Enable external source debugging".
3. With the `dotnet` CLI debuggers (`dotnet-dump`, `netcoredbg`), point the symbol path at the
   same server, or at a folder holding the downloaded `.snupkg` unzipped.
4. Step into a `SnipClient` call: the debugger fetches the file at the commit the
   package was built from, from `raw.githubusercontent.com/StewartScottRogers/Snip`, and shows
   it. The PDBs of the bundled libraries (`Snip.Walk`, `Snip.Composition`, ...) are in the same
   `.snupkg`, so stepping continues into them.
   In Visual Studio, start with a breakpoint on your own line and step in. A breakpoint by function name
   (`Snip.Api.SnipClient.RunAsync`) also stops there, but may show no source, because it binds before the
   symbols load.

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

## Check a release on Linux

`Sandbox/debugger-checks/Test-LinuxDebugging.sh` drives real debuggers over a published release's Linux
x64 files, in a container (BL-512). From the repository root:

```
docker build -t snip-debugger-check -f Sandbox/debugger-checks/linux-debugger.dockerfile Sandbox/debugger-checks
docker run --rm --cap-add=SYS_PTRACE snip-debugger-check v0.1.0-preview.2
```

It checks that `gdb` and `lldb` stop in the native `snip`, and that `lldb` with SOS stops in
`SnipClient.RunAsync` of `Snippy.Snip.Api`, each with source lines and disassembly. It exits 1 if a
check fails. Two settings matter when you do the same by hand:

- In a container, `settings set target.disable-aslr false` in `lldb`: the default seccomp profile
  refuses to turn address randomisation off.
- For a `bpmd` breakpoint in managed code, start the program with `DOTNET_EnableWriteXorExecute=0`:
  otherwise `lldb` cannot write the breakpoint into the compiled method.

## Check a release on Windows

`powershell -NoProfile -File Sandbox/debugger-checks/Test-WindowsNativeDebugging.ps1 -Tag v0.1.0-preview.2`
drives `cdb` over a published release's native x64 `snip.exe` and `snip.pdb` (BL-271). It needs WinDbg
(`winget install Microsoft.WinDbg`). It checks a breakpoint, the source line, disassembly, stepping, and
that Source Link fetches the source file from GitHub. By hand, type `.srcpath srv*` in WinDbg to turn
Source Link on. Debugging the managed package in Visual Studio is checked by hand, as described above.

## Release gate

A `v*` tag reaches nuget.org only through the release gate in `.github/workflows/release.yml`
(BL-270). Its `gate` job runs on `windows-latest`, `ubuntu-22.04` and `macos-latest`, each on its
host RID, and on each it runs `Test-PackageSymbols.ps1` on the managed packages that same run
packed, then `dotnet test --filter "TestCategory=Integration"` for
`Hosts/Api/Snip.Api.AotConsumer.IntegrationTests` and `Hosts/Api/Snip.Api.Debugging.IntegrationTests`.
The numbered GitHub release (`release`) and the push (`nuget`) both `need` it, so if any of the
three legs fails, neither happens.

The tests call `Assert.Inconclusive` when the Native AOT toolchain is missing, and `dotnet test`
exits 0 for that (the `.trx` records it as `NotExecuted`). So
`.github/release/Test-GateResults.ps1` reads the `.trx` files and fails the gate unless every test
passed and each of the twelve tests below ran. An Inconclusive gate is a failed gate.

| Requirement-8 check | Enforced by |
| --- | --- |
| Managed debugging works | `Snupkg_Exists_And_Pdb_Id_Matches_Every_Assembly`, `Consumer_Builds_And_Runs` (Debugging tests); `Test-PackageSymbols.ps1` |
| Source Link works | `Source_Link_Maps_Documents_To_The_Repository`, `Build_Is_Deterministic_And_Has_Repository_Metadata` (Debugging tests); `Test-PackageSymbols.ps1` |
| AOT compatibility verified | `Publish_Succeeds_With_Zero_Aot_Or_Trim_Warnings` (AOT consumer tests); `IsAotCompatible` and warnings as errors in `Directory.Build.props` |
| AOT consumer publish succeeds | `Publish_Succeeds_With_Zero_Aot_Or_Trim_Warnings`, `Published_Binary_Runs_And_Finds_Files`, `Published_Output_Is_Native` (AOT consumer tests) |
| AOT warnings resolved | `Publish_Succeeds_With_Zero_Aot_Or_Trim_Warnings` (AOT consumer tests) |
| Release symbols preserved | `Native_Symbols_Sit_Beside_The_Binary`, `Native_Symbols_Match_The_Binary`, `Debug_Info_Is_Not_Disabled_By_Aot` (AOT consumer tests); `Test-PackageSymbols.ps1`; the `describe` job's `Test-ReleaseFiles.ps1` |
| Disassembly available | `Symbol_Table_Exposes_A_Sized_Function_In_An_Executable_Section` (AOT consumer tests), `Managed_Disassembly_Is_Available` (Debugging tests) |

"AOT consumer tests" is `Snip.Api.AotConsumer.IntegrationTests` (BL-267, BL-268); "Debugging
tests" is `Snip.Api.Debugging.IntegrationTests` (BL-269). Stepping and breakpoints in a real
debugger are not part of the gate: they are the two release checks above.
The managed package was checked in Visual Studio 18 for `v0.1.0-preview.2` (BL-271); repeat that by hand.

The gate also runs for a manual dry run (`workflow_dispatch`), so a release can be rehearsed
before its tag is pushed. It does not run for master's rolling preview, which never reaches
nuget.org, or for pull requests: `integration.yml` runs the same tests there on all three
operating systems, and the preview is not held back.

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
