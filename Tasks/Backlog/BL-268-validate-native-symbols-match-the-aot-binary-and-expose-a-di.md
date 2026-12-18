---
id: BL-268
title: Validate native symbols match the AOT binary and expose a disassemblable entry point
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-267]
touches: [Hosts/Api/Snip.Api.AotConsumer.IntegrationTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-268 — Validate native symbols match the AOT binary and expose a disassemblable entry point

## Goal

The AOT consumer test also proves the published native binary's symbols match the binary and that disassembly is possible from them.

## Context

Delivers requirement items 4 and 6 and "native debugging validation" (full text in BL-264's Context). Extends the project BL-267 created, `Hosts/Api/Snip.Api.AotConsumer.IntegrationTests`; add new test files there, not edits to BL-267's, and reuse its publish helper (read it first). Follow BL-264's ADR for the symbol formats.

Matching rules, all read with the BCL only (`System.Reflection.PortableExecutable`, `System.Reflection.Metadata`, `System.Buffers.Binary`, `System.IO`):
- Windows: the PE debug directory CodeView entry (GUID and age) equals the `.pdb` file's own GUID/age (native PDB is MSF, so compare the 16-byte GUID at the known stream offset or the PDB info stream; document the offset read in a comment).
- Linux: the binary's `.note.gnu.build-id` equals the `.dbg` file's build-id note, and the `.dbg` has a `.symtab` section or `.debug_info`.
- macOS: the Mach-O `LC_UUID` of the binary equals the `LC_UUID` of `<name>.dSYM/Contents/Resources/DWARF/<name>`.
"Disassembly available" is checked as: the symbol file or binary symbol table exposes the program entry point symbol with a non-zero size inside an executable section, which is what a disassembler needs (the real disassembler run is the manual task for Stewart).

## Acceptance criteria

- [ ] Test `Native_Symbols_Match_The_Binary` passes on the host OS using the rule for that OS above, and a deliberately mismatched symbol file (the test copies and alters one byte of the id) makes the same matcher report a mismatch (so the matcher is proven to discriminate).
- [ ] Test `Symbol_Table_Exposes_A_Sized_Function_In_An_Executable_Section` passes on the host OS.
- [ ] Test `Debug_Info_Is_Not_Disabled_By_Aot`: the publish command used does not pass `-p:DebugType=none` or `StripSymbols`, and the binary's PDB/DWARF is non-empty.
- [ ] The matchers are classes in the test project with a test per OS format that runs on every OS using small fixture byte arrays built in the test (no real binary), so the Windows, Linux and macOS formats are all covered on every CI OS.
- [ ] `dotnet test Hosts/Api/Snip.Api.AotConsumer.IntegrationTests --filter "TestCategory=Integration"` passes; `dotnet test --filter "TestCategory!=Integration"` passes; `dotnet build -warnaserror` is clean.

## Notes

Fixture-byte-array tests that touch nothing real may live in a normal test, but this project is an IntegrationTests project, so keep the category tag on all of them unless the repository's rule allows untagged tests there (check `Directory.Build.props`).

## Log

- 2026-12-17: Created.
