---
id: BL-648
title: Build and load custom syntaxes and themes with snip view cache --build
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Definitions, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Highlighting, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Catalogue, Original/Bat/Snip.Bat.Syntax.UnitTests/Definitions, Original/Bat/Snip.Bat.Syntax.UnitTests/Highlighting, Original/Bat/Snip.Bat.Syntax.UnitTests/Selection/Catalogue, Original/Bat/Snip.Bat.Themes.UnitLibrary/Engine, Original/Bat/Snip.Bat.Themes.UnitLibrary/Selection, Original/Bat/Snip.Bat.Themes.UnitTests, Conformance/Bat, Documentation/Product/Upstreams/Bat.md, Documentation/Planning/Decisions/ADR-0239-snip-view-describes-its-own-program-and-bundled-notices-and-clears-only-bat-s-three-cache-files.md, Documentation/Planning/Decisions/ADR-0355-snip-view-keeps-custom-syntaxes-and-themes-in-one-checked-file-of-its-own.md, Original/Bat/Snip.Bat.Syntax.UnitLibrary/CLAUDE.md, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Mapping/SyntaxSelector.cs, CommandLine/Composition/Snip.Composition.UnitTests/AllWithoutSideEffectsTests.cs, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-648 — Build and load custom syntaxes and themes with snip view cache --build

## Goal

snip view cache --build builds a cache of the user's own syntax definitions and themes, and later runs of snip view use it.

## Context

Left out of BL-297 (ADR-0239), which answers `cache --build` with "not yet ported". bat 0.27.0 reads `syntaxes` and `themes` below the config directory (or `--source`), writes `themes.bin`, `syntaxes.bin` and `metadata.yaml` to the cache directory (or `--target`), and `--blank` leaves out the built-in ones (src/assets/build_assets.rs and src/bin/bat/assets.rs at a1a7917). A run with custom files and no cache builds one first, and one of another version is refused with an error. bat's binary format is Rust's own, and both programs share the directory: decide in an ADR how Snip's cache lives beside bat's without either breaking the other. Point the config and cache paths at a temporary directory, for the pinned bat too. File writes must ask SideEffectGate (ADR-0213). Split the task if it is too big for one run.

## Acceptance criteria

- [x] An ADR decides the cache format, where it is kept and what --clear then deletes.
- [x] After cache --build, -l NAME, --list-languages, --theme and --list-themes find a custom syntax and theme, pinned by tests over a temporary directory.
- [x] --source, --target, --blank and --no-custom-assets do what bat does, with its messages, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- 2026-12-23: `touches` narrowed from `Original/Bat`: the command, and the folders of the syntax and theme libraries that load definitions. Widened by `Conformance/Bat`, whose runs must not read the real config and cache directories once custom files are loaded, and by the documents.

- 2026-12-24: Delivered whole. ADR-0355: one file, `snip-assets.bin`; `cache --clear` no longer deletes bat's own files. Left out: `--build --acknowledgements` (BL-847) and an entry named `cache` (BL-848).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 23d78e60 da3ff34c 17af94f6 8374a2f7.
- 2026-12-24: Doing -> Done. snip view cache --build, --clear, --no-custom-assets and the automatic build work over snip-assets.bin (ADR-0355); measured against bat 0.27.0 on Windows and Linux.
