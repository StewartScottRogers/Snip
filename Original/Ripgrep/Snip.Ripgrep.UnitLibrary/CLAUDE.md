# Snip.Ripgrep.UnitLibrary

`snip search`: the ripgrep port's command (https://github.com/BurntSushi/ripgrep). Wiring only: it composes the Ripgrep part libraries beside it and returns ripgrep's own exit codes. Packed as `Snippy.Ripgrep`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Parts

- `RipgrepCommand`: parses, answers `--help`, `--version`, `--generate` and `--type-list`, refuses what is not ported
  (`RipgrepUnportedOptions`) and otherwise starts a `RipgrepRun`, which searches or lists files and gives the exit code.
- `Selecting/`: which files. `HaystackWalk` visits, `EntryRules` decides, `WalkedIgnoreRules` holds the ignore rules.
- `Searching/`: reading files (`FileSearcher`), printing each line as it is found (`MatchReporter`, `FilePrinter`), what comes between and
  after files (`ResultWriter`), and holding output back as rg does (`HeldOutputStream`, ADR-0317).
- `Logging/`: the messages of `--debug` and `--trace` (ADR-0322). `LogSource` lists each with its place in rg's source. The log is null
  without them: write `log?.Write(...)`, and work nothing out before it.
- `Assets/`: rg 16.0.0's own texts, captured from the pinned Windows binary. U+240D stands for a carriage return.

## Rules (ADR-0176)

- The shared walk gets no ignore rules, because `-g` and `-t` can keep what an ignore file skips. Leave `WalkOptions.Ignore` null.
- An option whose part is missing is refused by name with exit 2, and `RipgrepAiHelp` says so. Never accept and ignore one.
  When its part lands, remove it from both.
- With one thread (`-j1`, `--sort`, one file) rg words missing paths differently and separates files differently. Test both.
- A write to standard output that fails is an `OutputGoneException`, never an `IOException`: lines are printed while the file is read.
- Read the machine only through `RipgrepEnvironment`; tests replace it (`RipgrepFixture`).
- Pin an expected text only after running the pinned rg.exe, with standard input redirected from nothing.

## Licence and attribution

ripgrep is dual-licensed `Unlicense OR MIT`, confirmed from `COPYING`, `UNLICENSE`, `LICENSE-MIT` and `Cargo.toml` (`license = "Unlicense OR MIT"`) at tag 16.0.0 (ADR-0003). Snip takes it under MIT, the same licence as Snip's own code, so **ripgrep's source may be read and translated** to C#; the pinned 16.0.0 binary, not the source, decides the correct output and exit codes (ADR-0002). Evidence and the measured inventory are in `Documentation/Product/Upstreams/Ripgrep.md`.

Whatever ships code derived from ripgrep must carry this notice, followed by the full permission text of ripgrep's `LICENSE-MIT`:

> The MIT License (MIT)
>
> Copyright (c) 2015 Andrew Gallant

The ripgrep release binary also links PCRE2 (for `-P`); Snip ports none of PCRE2's code, so it carries no PCRE2 notice.
