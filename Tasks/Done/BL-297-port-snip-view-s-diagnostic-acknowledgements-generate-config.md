---
id: BL-297
title: Port snip view's --diagnostic, --acknowledgements, --generate-config-file and the cache subcommand
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Original/Bat/Snip.Bat.Options.UnitLibrary, Original/Bat/Snip.Bat.Options.UnitTests, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Assets, Original/Bat/Snip.Bat.Syntax.UnitTests/Assets/Extra, CommandLine/Composition/Snip.Composition.UnitLibrary/CommandCatalogue.cs, CommandLine/Composition/Snip.Composition.UnitTests/AllWithoutSideEffectsTests.cs, Documentation/Product/Upstreams/Bat.md, Documentation/Planning/Decisions, THIRD-PARTY-NOTICES.txt]
requirement: none
created: 2026-12-18
completed: 2026-12-23
---
# BL-297 — Port snip view's --diagnostic, --acknowledgements, --generate-config-file and the cache subcommand

## Goal

snip view --diagnostic, --acknowledgements, --generate-config-file and snip view cache (no arguments, -h, --help, --clear, --build) do what bat 0.27.0 does, or the parts that cannot (cache --build of custom assets) are recorded in an ADR and answer not yet ported.

## Context

BL-111 (ADR-0134) answers each of these with "not yet ported" (BatRun, BatCommand). Measured: bat cache with no arguments prints the cache help (Usage: cache [OPTIONS], short form) and -h/--help print it with Usage: bat.exe cache [OPTIONS] (long form). --acknowledgements prints bat's NOTICE and every embedded asset's notice (4,332 lines): Snip embeds fewer assets (ADR-0044), so its text is Snip's own list built from Snip.Bat.Syntax's and Snip.Bat.Themes' acknowledgements. --generate-config-file and cache --clear write into the user profile: put them behind BatSystem's seams. Translate main.rs, config.rs and assets.rs at a1a7917.

## Acceptance criteria

- [x] snip view cache, cache -h and cache --help print bat 0.27.0's bytes, pinned by unit tests.
- [x] --generate-config-file writes bat's default config through a fake file seam with bat's messages, pinned by unit tests.
- [x] --diagnostic and --acknowledgements print what an ADR decides, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

- ADR-0239 records the decisions. `cache --build` (BL-645) and the system-wide config file (BL-644) are tasks of their own.
- `touches` widened: the cache subcommand's own rules (required `--build`, help ending the parse) and usage lines are in Snip.Bat.Options; two `NOTICE` files that bat prints were missing from Snip.Bat.Syntax; the MCP tool's summary names what is refused (CommandCatalogue) and AllWithoutSideEffectsTests checks it. No task in Doing named them.
- Measured against the pinned bat with its config and cache directories in a temporary directory: the same bytes, exit codes and files for `cache`, `-h`, `--help`, `--clear` and its errors, and for `--generate-config-file`; `--diagnostic` differs only as ADR-0239 decides.
- `THIRD-PARTY-NOTICES.txt` (BL-614, done meanwhile) gained entries for the two `NOTICE` files, which its test asked for after the rebase, and for the crates translated here: bugreport, shell-escape and sysinfo.
- Measuring showed that clap gives the full usage line for an unknown short option or a stray value. The parser gave the arguments so far, and one unit test row (`cache -b -- a`) pinned that; both now follow bat.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 8edd7077 5775ec2c 3df3b89a e2545c4f.
- 2026-12-23: Doing -> Done. ported; quality gates pass, 72 of 72 bat differential tests pass; BL-644 and BL-645 filed
