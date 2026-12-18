---
id: BL-267
title: Add a Native AOT consumer integration test for the Snippy.Snip.Api package
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-264, BL-265]
touches: [Hosts/Api/Snip.Api.AotConsumer.IntegrationTests, Snip.slnx]
requirement: none
created: 2026-12-17
completed:
---
# BL-267 — Add a Native AOT consumer integration test for the Snippy.Snip.Api package

## Goal

An integration test packs `Snippy.Snip.Api`, builds a separate consumer app against that package from a local folder feed, publishes it with `PublishAot=true` for the host RID, runs it, and proves the published native binary works with no AOT or trim warnings.

## Context

Delivers requirement items 1, 3 and 6 and the "Native AOT consumer integration test" deliverable (full text in BL-264's Context); design in BL-264's ADR; package config from BL-265. This is Test B of requirement item 7, and must not share a fixture with the managed test (BL-269), so A never substitutes for B.

Create the project `Hosts/Api/Snip.Api.AotConsumer.IntegrationTests` with `.claude/skills/new-project/SKILL.md` (an `.IntegrationTests` project; every test carries `[TestCategory("Integration")]`; add it to `Snip.slnx`). The consumer app is a few template files kept as embedded content or copied to a temp directory by the test (never inside the repository tree, so Directory.Build.props does not apply; it needs its own `NuGet.config` pointing at the temp feed only, plus nuget.org not at all). It calls `SnipClient` through the package's public API (`Hosts/Api/Snip.Api.UnitLibrary/SnipClient.cs`, `SnipClients.cs` in `Snip.Api`) to run `find` over a small temp directory it creates and prints the result. Use `System.Diagnostics.Process` behind a small helper in the test project; no package beyond MSTest.

The test: `dotnet pack Hosts/Api/Snip.Api -c Release -o <feed>` (from the repository root found by walking up to `Snip.slnx`), then `dotnet publish -c Release -r <host rid> -p:PublishAot=true` on the consumer, capturing output.

## Acceptance criteria

- [ ] `Snip.Api.AotConsumer.IntegrationTests` is in `Snip.slnx` and every test in it has `[TestCategory("Integration")]`; the build's integration-category rule passes.
- [ ] Test `Publish_Succeeds_With_Zero_Aot_Or_Trim_Warnings`: publish exits 0 and its output contains no `IL2xxx`, `IL3xxx` or `warning` lines (the consumer sets `TreatWarningsAsErrors` and `<IsAotCompatible>true`, and the test also asserts none by scanning the output).
- [ ] Test `Published_Binary_Runs_And_Finds_Files`: the published native executable exits 0 and its stdout lists the files created by the test, matching what `fd` prints for that directory (compare with the expected lines the test writes, not by running fd).
- [ ] Test `Published_Output_Is_Native`: the published executable is a native image, not a managed one (no `.dll` of the app next to it; the file has no CLR header, checked with `System.Reflection.PortableExecutable.PEReader.PEHeaders.CorHeader is null` on Windows, ELF/Mach-O magic otherwise).
- [ ] Test `Native_Symbols_Sit_Beside_The_Binary`: a `.pdb` (Windows), `.dbg` or `.debug` (Linux; `.dbg` created by the test only if the publish does not already give one, per the ADR) or `.dSYM` (macOS) exists beside the binary after publish.
- [ ] `dotnet test Hosts/Api/Snip.Api.AotConsumer.IntegrationTests --filter "TestCategory=Integration"` passes on the host; `dotnet test --filter "TestCategory!=Integration"` still passes; `dotnet build -warnaserror` is clean.

## Notes

BCL survey: System.Diagnostics.Process, System.IO, System.Reflection.PortableExecutable; no seam needed, integration code. Integration projects are exempt from the 100% coverage gate only if the repository already exempts `.IntegrationTests` (check `Measure-CodeQuality.ps1`). The native publish needs the platform C toolchain; the test calls `Assert.Inconclusive` with a clear message if the publish fails because the ILCompiler runtime pack cannot be restored offline, but never when it fails with warnings.

## Log

- 2026-12-17: Created.
