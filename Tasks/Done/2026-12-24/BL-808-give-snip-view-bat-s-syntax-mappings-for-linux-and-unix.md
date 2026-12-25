---
id: BL-808
title: Give snip view bat's syntax mappings for Linux and Unix
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Mapping/BatBuiltinMappings.cs, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Mapping/MappingPlatform.cs, Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Mapping/SyntaxMapping.cs, Original/Bat/Snip.Bat.Syntax.UnitTests/Selection, Original/Bat/Snip.Bat.UnitLibrary/BatAssets.cs, Original/Bat/Snip.Bat.UnitLibrary/BatSettings.cs, Original/Bat/Snip.Bat.UnitLibrary/BatSystem.cs, Original/Bat/Snip.Bat.UnitTests/BatTestSystem.cs, Original/Bat/Snip.Bat.UnitTests/BatCommandColourTests.cs, Original/Bat/Snip.Bat.UnitTests/BatCommandInformationTests.cs, Original/Bat/Snip.Bat.UnitTests/BatCommandMappingPlatformTests.cs, Conformance/Bat/Snip.Conformance.Bat.IntegrationTests/BatDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-808 — Give snip view bat's syntax mappings for Linux and Unix

## Goal

On Linux and macOS `snip view` maps file names to languages with the builtin rules bat 0.27.0 has there, and lists them.

## Context

Found by BL-804, which ran the bat differential tests on Linux for the first time. `BatBuiltinMappings` holds only bat's `common` rules, the ones a Windows build compiles in. bat also compiles in `unix-family` and `linux` on Linux, and `unix-family` and `bsd-family` on macOS (`src/syntax_mapping/builtins` at v0.27.0, MIT or Apache-2.0, which may be read).

Measured on Ubuntu 26.04 with bat 0.27.0. Five of the six rows of `BatDifferentialTests.LanguageTable_MatchesBat` fail, all for this cause; the `--wrap=word -r 1:20` row passes:

- `--list-languages -n --terminal-width=80 -r 1:6`: bat goes on after `httpd.conf` with `/etc/apache2/**/*.conf, /etc/apache2/sites-*/**/*`; snip ends the entry there.
- The same for `--decorations=always --terminal-width=40 -r 1:19`, `--decorations=always --terminal-width=1 -r 1:24`, `-f --terminal-width=80 -r 1:6` and `-f --terminal-width=1 -r 1:24`.

Colours differ too, not only the list. With `-f --style=plain`, `/etc/os-release`, `/etc/profile`, `a.service` (`[Unit]`) and `a.ksh` come out otherwise than bat's. In the whole list the lines of Apache Conf, Bash, Email, TOML, YAML, log and nginx differ for this reason. SystemVerilog's also differs (snip gives it `v`), because snip leaves Verilog out for want of a licence; that one is not this task.

Some rules name a variable or a home folder (`${HOME}/.config/containers/**/*.conf`), so measure with each set and unset, and measure the order in which bat merges the folders.

## Acceptance criteria

- [x] `BatDifferentialTests` passes on Linux with the pinned bat, with new rows that compare `-f --style=plain` for a `.service` file, a `.ksh` file and `/etc/os-release`.
- [x] Unit tests in Snip.Bat.Syntax.UnitTests pin the rules and their order for Windows, Linux and macOS, on every platform.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- `touches` widened: `BatSyntaxes.cs` no longer exists (`BatAssets.cs` wires the rules now), the operating system reaches the rules through
  `BatSystem`, and the differential rows belong in `BatDifferentialTests.cs`. No task in Doing named any of these files.
- The order was read in bat's `build/syntax_mapping.rs`: the files of all the folders sorted by name, equal names in the order common,
  unix-family, bsd-family, linux. The unit tests' expected lists were generated from bat's rule files, not from the C# table.
- Linux was measured with the pinned bat (x86_64 musl) in a container: with HOME, XDG_CONFIG_HOME and PARU_CONF unset, set, empty, and set to a
  value that makes an invalid glob. **macOS was read from bat's source and not measured.**
- Fixed on the spot: a variable whose value makes an invalid glob (`HOME=a[`) leaves out only its own rules, as in bat; before, the glob's error was not caught.
- Snip bundles no INI syntax, for want of a licence (ADR-0044), so a `.service` file keeps the plain text colour unless the user adds one: a known
  difference already in `KnownDifferences.txt`. The differential row for `.service` therefore gives both programs the same INI syntax of
  the user's and compares the colours, which shows the mapping itself.
- The rules only compare names: nothing in the home folder is read or listed. The differential tests set HOME and XDG_CONFIG_HOME themselves.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 6452f927 8d669ff2 45a3a303.
- 2026-12-24: Doing -> Done. snip view maps file names with bat 0.27.0's own rules on Windows, Linux and macOS; the bat differential tests pass on Linux and Windows, macOS is read from bat's source.
