---
id: BL-808
title: Give snip view bat's syntax mappings for Linux and Unix
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Syntax.UnitLibrary/Selection/Mapping/BatBuiltinMappings.cs, Original/Bat/Snip.Bat.Syntax.UnitTests/Selection/Mapping/BatBuiltinMappingsTests.cs, Original/Bat/Snip.Bat.UnitLibrary/BatSyntaxes.cs, Original/Bat/Snip.Bat.UnitTests/MeasuredBatLanguageTable.cs]
requirement: none
created: 2026-12-23
completed:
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

- [ ] `BatDifferentialTests` passes on Linux with the pinned bat, with new rows that compare `-f --style=plain` for a `.service` file, a `.ksh` file and `/etc/os-release`.
- [ ] Unit tests in Snip.Bat.Syntax.UnitTests pin the rules and their order for Windows, Linux and macOS, on every platform.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 6452f927 8d669ff2 45a3a303.
