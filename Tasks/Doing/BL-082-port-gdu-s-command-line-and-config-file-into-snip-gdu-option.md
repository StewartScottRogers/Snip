---
id: BL-082
title: Port gdu's command line and config file into Snip.Gdu.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Options.UnitLibrary, Original/Gdu/Snip.Gdu.Options.UnitTests, Snip.slnx]
requirement: none
created: 2026-12-17
completed:
---
# BL-082 — Port gdu's command line and config file into Snip.Gdu.Options

## Goal

Snip.Gdu.Options parses gdu 6.0.0's command line and its YAML config file into an options record, with gdu's exact error messages and exit code 1.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md, BL-022), so its Go source at tag v6.0.0 may be read and translated; the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is gdu's non-interactive mode (Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md). Create Snip.Gdu.Options.UnitLibrary and its .UnitTests with the new-project skill (one line in Snip.slnx). gdu uses cobra/pflag: --flag value, --flag=value, bundled short flags (-npa), list flags split on commas, bool flags accept =true/=false, positional directories anywhere. Errors are one stderr line, Error: <message>, exit 1 (Gdu.md, Errors table: unknown flag: --bogus; invalid argument "x" for "-t, --top" flag: strconv.ParseInt: parsing "x": invalid syntax; --interactive and --non-interactive cannot be used at once). The config file is --config-file, else .gdu.yaml in the home directory (USERPROFILE on Windows, HOME elsewhere), keys are the long option names (configuration.md at the tag); a missing file prints gdu: ignoring the config file: ... and carries on. Parse only the YAML gdu's keys need, by hand. Take the home directory and file reader as injected seams, never Environment directly in a unit. Translate cmd/gdu/main.go's flag definitions.

## Acceptance criteria

- [ ] Every option in gdu 6.0.0's --help (Gdu.md, Options table) is recognised in its long and short forms with pflag's value syntax, and lands in a typed field.
- [ ] Each error in Gdu.md's Errors table that comes from the command line or a time filter value (--max-age, --min-age, --since, --until) is pinned by a unit test with gdu's exact message.
- [ ] The config file is read through injected seams before the command line, which overrides it; a missing --config-file gives gdu's ignoring message, pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Options.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 13388d18 745fbb3d ad261236 7aec4c8f.
