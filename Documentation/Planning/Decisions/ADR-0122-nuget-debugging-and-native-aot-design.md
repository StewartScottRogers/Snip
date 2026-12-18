# ADR-0122: How Snip meets NuGet source debugging and Native AOT

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-264)

## Context

Stewart's requirement (2026-12-17, summarised in BL-264) has two halves. A consumer of a Snip
NuGet package must be able to debug into Snip's source (portable PDBs, Source Link,
deterministic builds, `.snupkg` symbol packages), and Snip must be Native AOT compatible, with
native debug symbols kept for every released AOT binary and two independent validations: a
managed consumer and a Native AOT consumer. BL-265 to BL-271 implement this ADR; this ADR and
`Documentation/Wiki/Debugging-and-Native-AOT.md` are the only deliverables of BL-264, and no build
file, workflow or code changed with it. Everything below is a decision, not a description of
something that already works. Facts were checked on 2026-12-17 against the repository, the
.NET SDK 10.0.405 installed (`global.json` pins 10.0.401 with `rollForward: latestFeature`) and the
ILCompiler 10.x and 11.0.1 packages in the local NuGet cache.

What exists today: `Directory.Build.props` sets `IsAotCompatible=true` on every production project
and fails the build if one turns it off, with warnings as errors; `.github/workflows/release.yml`
publishes six native `snip` archives and packs 15 packages; nothing sets Source Link,
`ContinuousIntegrationBuild`, symbol packages or keeps native symbols. The release's Package step
copies only the binary out of the publish directory, so the native symbols of today's archives are
discarded.

## Decision: Source Link comes from the .NET SDK alone

The SDK can do it, so there is no package and no Stewart task. SDK 10.0.405 ships
`Microsoft.SourceLink.GitHub`, `.GitLab`, `.AzureRepos.Git`, `.Bitbucket.Git`, `.Common` and
`Microsoft.Build.Tasks.Git` in its own `Sdks` folder, and `Microsoft.NET.Sdk.SourceLink.props` and
`.targets` import them for every SDK-style project unless a `Microsoft.SourceLink.*` package is
referenced (`SuppressImplicitGitSourceLink`). The SDK also defaults `Deterministic=true`,
`DebugType=portable` and `EmbedUntrackedSources=true`. Snip's `RepositoryUrl` is already a
`https://github.com/...` URL in each host project, which is what the GitHub provider reads.

`Directory.Build.props` will set, for every production project (BL-265):

| Property | Value | Why |
| --- | --- | --- |
| `ContinuousIntegrationBuild` | `true` when `GITHUB_ACTIONS` is `true` | Turns on `-pathmap` of the checkout root to `/_/`, so a package built in CI has no machine path in it and is byte-reproducible. Never `true` on a developer machine: local debugging needs real paths. |
| `PublishRepositoryUrl` | `true` | Writes the `<repository url= commit=>` element into the `.nuspec`, so the package names its repository and commit. |
| `EmbedUntrackedSources` | `true` (the SDK default, set explicitly so it is visible) | Embeds generated files that git does not track, so stepping into them works. |
| `DebugType` | `portable` (the SDK default, set explicitly) | Portable PDBs are the format Source Link and `.snupkg` require. `embedded` is not used: the PDBs ship in the `.snupkg`, not inside the assembly. |
| `IncludeSymbols` and `SymbolPackageFormat` | `true` and `snupkg` | `dotnet pack` writes a `.snupkg` beside each `.nupkg`. |
| `Deterministic` | `true` (the SDK default, set explicitly) | |

Release optimisations are not touched: `DebugType=portable` and symbols do not change the code
generated for `-c Release`. `DebugSymbols` is never set to `false`, and `PublishAot` never
disables debug info (see below). Snip adds no runtime dependency for debugging.

BL-265 measures, with `dotnet pack` and by opening the `.nupkg` and `.snupkg`, what this repository's
two special cases actually produce, and fixes the configuration if the result differs: the two
`PackAsTool` projects (whether the `.snupkg` of a tool package holds the publish directory's PDBs),
and `Snippy.Snip.Api`, whose `BundleReferencedProjectAssemblies` target adds only the referenced
projects' `.dll` files to `lib/`. The PDBs of those bundled libraries must be in the `.snupkg`; the
SDK's hook for that is `TargetsForTfmSpecificDebugSymbolsInPackage` adding
`TfmSpecificDebugSymbolsFile` items, and BL-265 uses it (or whatever it measures to work) so that
a consumer debugging into `Snip.Walk` finds its PDB, not only `Snip.Api`'s.

## Decision: classification of the 15 release packages

Every package is classified by what is inside it, not by its name.

| Family | Packages | Holds | Shipped as |
| --- | --- | --- | --- |
| Snippy.Snip tool | 1 (`any`) | the .NET tool pointer package, managed | `.nupkg` + `.snupkg` |
| Snippy.Snip runtime packs, Windows | 2 (`win-x64`, `win-arm64`) | managed `snip.dll` and the Snip libraries, run by the .NET runtime (deliberately not AOT, so the install is `snip.exe`) | `.nupkg` + `.snupkg` with portable PDBs |
| Snippy.Snip runtime packs, Linux and macOS | 4 (`linux-x64`, `linux-arm64`, `osx-x64`, `osx-arm64`) | one native AOT `snip` binary | RID-specific `.nupkg`; native symbols as a release asset (below) |
| Snippy.Snip.Mcp tool | 1 (`any`) | the .NET tool pointer package, managed | `.nupkg` + `.snupkg` |
| Snippy.Snip.Mcp runtime packs | 6 | one native AOT `snip-mcp` binary each | RID-specific `.nupkg`; native symbols as a release asset |
| Snippy.Snip.Api | 1 | managed `Snip.Api` plus the bundled Snip libraries (`Snip.Api.UnitLibrary`, `Snip.Composition`, and the ports and shared layers they reference), platform-neutral `net10.0` | `.nupkg` + `.snupkg` holding the PDB of every bundled assembly |

Only `Snippy.Snip.Api` is referenced by a consumer's code. The two tool families are installed
(`dotnet tool install`, `dnx`), not referenced, so no managed API compatibility is claimed for them
and no managed wrapper over a native pack is offered. A pointer package that holds no assembly
gets no useful `.snupkg`; BL-265 records which of the two `any` packages produce one and the
release does not require an empty one.

What a "Native AOT consumer" means:

- **Snippy.Snip.Api**: an app that references the package and is published with
  `dotnet publish -c Release -r <rid> -p:PublishAot=true`. The validation is that the publish
  succeeds with no AOT or trim warning from Snip code, the native binary runs, and calling the API
  gives the right exit code, stdout and stderr (BL-267).
- **Snippy.Snip and Snippy.Snip.Mcp**: the released native binary is the artifact. What is
  validated is the publish of that binary (its AOT and trim warnings, already errors through
  `TreatWarningsAsErrors` and `IsAotCompatible`), that it runs, and that its symbols match it
  (BL-268). The Windows `snip` packs are managed, so for them the managed validation applies and
  the Windows native `snip.exe` of the GitHub archive is validated as a Snippy.Snip binary.

## Decision: Native AOT is applied where a native binary is produced

`PublishAot` stays only on the two executable hosts, `Snip.Console` (default `true`, overridable)
and `Snip.Mcp`; it is never set for a library, `Directory.Build.props` never sets it, and
`dotnet build`, `dotnet test` and `dotnet pack` of a library never produce native code.
`IsAotCompatible` stays on every production project: it enables the trim, AOT and single-file
analyzers and marks the assembly trimmable, which is what lets a consumer's `PublishAot` analyse
`Snippy.Snip.Api` rather than warn about it.

## Decision: native symbols per OS, shipped as release assets, never stripped away

Native AOT keeps debug info by default; Snip keeps `DebugType=portable` on the hosts, which makes
ILCompiler's `NativeDebugSymbols` true. Checked in ILCompiler's `Microsoft.NETCore.Native*.targets`:

| OS | What `dotnet publish -p:PublishAot=true` emits | Symbol artifact Snip ships |
| --- | --- | --- |
| Windows | a `.pdb` beside `snip.exe` (the linker's `/DEBUG` and `/PDB`) | `snip.pdb` / `snip-mcp.pdb` |
| Linux | `StripSymbols` defaults to `true` off Windows: `objcopy --only-keep-debug` writes `snip.dbg`, the binary is stripped, and `--add-gnu-debuglink` ties them; needs `objcopy` (or `llvm-objcopy`) | `snip.dbg` / `snip-mcp.dbg` |
| macOS | `StripSymbols` runs `dsymutil` and `strip`, writing `snip.dSYM` | `snip.dSYM` bundle (a directory) |

Rules:

1. **No stripping without the artifact.** Snip keeps the default `StripSymbols` (small binaries)
   only because the symbol file it produces is always shipped. A build job that produces a native
   binary also uploads its symbol file; the release fails when that file is missing
   (BL-266). `StripSymbols=false` is the fallback if a platform's tool cannot produce one, and
   the binary is then shipped with its symbols inside it.
2. **Same build, same identity.** Native AOT output is not promised bit-identical between two
   compiles, so a symbol file always comes from the compile that made the binary it describes.
   The `snip` GitHub archive and the Snippy.Snip runtime pack are two compiles and so have two
   symbol artifacts. Identity is the PDB GUID and age on Windows, the GNU build-id (`-Wl,--build-id`
   is already passed by ILCompiler) on Linux and the Mach-O UUID on macOS; BL-268 compares each
   to its binary.
3. **Where they ship.** As GitHub release assets, one archive per binary, each with an entry in
   `SHA256SUMS`: `snip-<rid>-symbols.zip` (Windows) or `.tar.gz` (elsewhere) for the six archive
   binaries, `Snippy.Snip.<rid>-symbols` for the four native Snippy.Snip packs,
   `Snippy.Snip.Mcp.<rid>-symbols` for the six `snip-mcp` binaries. Sixteen native binaries,
   sixteen symbol assets. They are not placed inside the runtime packs, so installs stay small
   and the `dotnet tool` package is the binary only; the release notes link the assets. The
   `describe` job's `SHA256SUMS` glob (`snip-* *.nupkg`) is widened by BL-266 to cover them and
   the `.snupkg` files.
4. **Source Link and native.** On Windows, ILCompiler passes the Source Link map to the linker
   (`/SOURCELINK`) when `EnableSourceLink` and native symbols are on, so the `.pdb` can fetch
   sources. On Linux and macOS nothing in the 10.x or 11.0.1 targets does, so native source-level
   debugging there uses the source checked out at the commit named in the release, with the
   debugger's path substitution. The guide says so; no claim of Source Link for `.dbg` or `.dSYM`
   is made.
5. **Disassembly** needs only the binary and its symbols (`lldb`, `gdb`, `windbg`, `dumpbin`,
   `llvm-objdump`); BL-268 proves a named function resolves to an address and disassembles.

## Decision: the two validations stay independent

- **Managed consumer (BL-269)**: a normal `net10.0` app references `Snippy.Snip.Api` from a local
  feed. The test proves the `.snupkg` PDB matches the DLL (by the debug directory's GUID and the
  PDB's id), that the PDB's Source Link JSON maps its documents to
  `raw.githubusercontent.com/StewartScottRogers/Snip/<commit>/*`, that the nuspec names the
  repository and commit, and that the package is deterministic.
- **Native AOT consumer (BL-267, BL-268)**: a separate app, published with
  `PublishAot=true -r <host rid>`. It is not a managed run, and a green BL-269 never stands in for it.
- **Real debuggers (BL-271)**: breakpoints, stepping and disassembly cannot be driven from the
  repository's tests; Stewart confirms them. That task is a release checklist, not a CI check.

Integration tests that pack and publish touch the disk and child processes, so they sit in
`Snip.<Area>.IntegrationTests` projects under `[TestCategory("Integration")]` (root `CLAUDE.md`).
The AOT consumer test runs on the host RID only; CI's matrix covers the three OSes.

## Decision: the release gate

No `nuget.org` push unless every row is green for that exact build (BL-270 wires the gate into
`release.yml`; the push step then `needs:` the gate job).

| Gate check | Enforced by |
| --- | --- |
| Managed debugging works (symbols resolve from the package) | BL-269 test, BL-271 by hand |
| Source Link works | BL-265 configuration; BL-269 test reads the PDB's Source Link JSON |
| AOT compatibility verified | `IsAotCompatible` and `VerifyAotCompatibility` in `Directory.Build.props` (exist today); BL-267 |
| AOT consumer publish succeeds | BL-267 |
| AOT warnings resolved | `TreatWarningsAsErrors` for the build; BL-267 fails on any warning in the consumer's publish output |
| Release symbols preserved | BL-266 (every symbol asset exists and is in `SHA256SUMS`), BL-265 (`.snupkg` exists) |
| Native symbols match the binary | BL-268 |
| Disassembly available | BL-268, BL-271 by hand |

## Decision: limitations are documented, not hidden

`Documentation/Wiki/Debugging-and-Native-AOT.md` carries the AOT limitations section and the
supported OS and architecture list: `win-x64`, `win-arm64`, `linux-x64`, `linux-arm64` (glibc, built
on Ubuntu 22.04), `osx-x64` and `osx-arm64`. `osx-x64` is cross-built on an arm64 runner and its
binary is not run by the release's smoke test. musl, other RIDs and 32-bit are not claimed.

## Consequences

- BL-265 touches `Directory.Build.props` and the three host project files; BL-266 and BL-270 touch
  `release.yml`; BL-267, BL-268 and BL-269 add integration test projects. This ADR changes none of
  them, so until they land the guide's debugging steps describe the design and are marked as such.
- `SHA256SUMS` grows from the 6 archives and 15 packages to also list 16 symbol assets and the
  `.snupkg` files; `New-ResourcesJson.ps1` and `Test-ResourcesJson.ps1` change with BL-266.
- A symbol file in a GitHub release is not a symbol server. Debuggers load it by pointing at the
  downloaded file; publishing to a symbol server is outside this decision.
- Nothing here needs a new package: Stewart is asked for no decision.
