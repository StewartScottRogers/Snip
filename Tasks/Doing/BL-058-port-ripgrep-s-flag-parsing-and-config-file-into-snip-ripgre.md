---
id: BL-058
title: Port ripgrep's flag parsing and config file into Snip.Ripgrep.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary/Flags, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests/Flags]
requirement: none
created: 2026-12-17
completed:
---
# BL-058 — Port ripgrep's flag parsing and config file into Snip.Ripgrep.Options

## Goal

Snip.Ripgrep.Options parses every ripgrep 16.0.0 flag listed in Documentation/Product/Upstreams/Ripgrep.md, with ripgrep's defaults, negations, validation, error texts and the RIPGREP_CONFIG_PATH config file.

## Context

ADR-0002. The flag list, the `--no-` negations, the `--x`-acts-as-`-x` quirk, the error texts and the environment variables are measured in Documentation/Product/Upstreams/Ripgrep.md. ripgrep's source may be read (MIT; Original/Ripgrep/Snip.Ripgrep.UnitLibrary/CLAUDE.md): crates/core/flags/defs.rs and parse.rs. Produce one immutable settings record the other parts read. File types are BL-059's, so keep -t, -T, --type-add and --type-clear as raw values here.

## Acceptance criteria

- [ ] Every option in the Options table of Documentation/Product/Upstreams/Ripgrep.md, and every negation listed there, parses into the settings record, each covered by a unit test under Original/Ripgrep/Snip.Ripgrep.Options.UnitTests/Flags.
- [ ] Each parse error in the error table of Documentation/Product/Upstreams/Ripgrep.md (unknown flag, missing value, invalid number, unrecognized choice, no pattern) produces that exact text and exit code 2 in a unit test.
- [ ] A RIPGREP_CONFIG_PATH file's lines are read before the command line, a missing file reports `rg: failed to read the file specified in RIPGREP_CONFIG_PATH: ...` and the parse goes on, and --no-config ignores the file, each in a unit test that reads it through a file-system seam.
- [ ] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 0fa04962 1ff555d6 3f0173c3 5970ef41.
