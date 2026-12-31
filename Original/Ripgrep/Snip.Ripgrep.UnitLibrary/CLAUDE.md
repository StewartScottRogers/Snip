# Snip.Ripgrep.UnitLibrary

`snip search`: the ripgrep port's command (https://github.com/BurntSushi/ripgrep). Wiring only: it composes the Ripgrep part libraries beside it and returns ripgrep's own exit codes. Packed as `Snippy.Ripgrep`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Parts

- `RipgrepCommand`: parses, answers `--help`, `--version`, `--generate` and `--type-list`, and otherwise starts a `RipgrepRun`,
  which searches or lists files and gives the exit code.
- `Selecting/`: which files. `HaystackWalk` visits, `EntryRules` decides, `WalkedIgnoreRules` holds the ignore rules.
- `Searching/`: reading files (`FileSearcher`), printing each line as it is found (`MatchReporter`, `FilePrinter`), what comes between and
  after files (`ResultWriter`), and holding output back as rg does (`HeldOutputStream`, ADR-0317).
- `Logging/`: the messages of `--debug` and `--trace` (ADR-0322). `LogSource` lists each with its place in rg's source. The log is null
  without them: write `log?.Write(...)`, and work nothing out before it.
- `Assets/`: rg 16.0.0's own texts, captured from the pinned Windows binary. U+240D stands for a carriage return.

## Rules (ADR-0176)

- The shared walk gets no ignore rules, because `-g` and `-t` can keep what an ignore file skips. Leave `WalkOptions.Ignore` null.
- Every option of rg's is ported. Never accept one and ignore it, unless it changes no results in rg either (`--dfa-size-limit`).
- With one thread (`-j1`, `--sort`, one file) rg words missing paths differently and separates files differently. Test both.
- A write to standard output that fails is never an `IOException` above `HeldOutputStream`, because lines are printed while the
  file is read: `OutputGoneException` for a gone reader, `OutputUnwritableException` for a full disk and the like (ADR-0599).
- Read the machine only through `RipgrepEnvironment`; tests replace it (`RipgrepFixture`).
- Pin an expected text only after running the pinned rg.exe, with standard input redirected from nothing.
- rg maps no file on macOS (`InputSettings`), so what it prints there can differ beside empty matches, after `-m` and with NUL or
  stray bytes. Measure such a text with `--no-mmap` too, and pin each platform's in its own test (`RipgrepMappedFileTests`).

## Names that are not UTF-8 (ADR-0473)

Off Windows a path holds such a byte as `PathBytes` does. Never give it to a .NET file function: ask `RipgrepPathFiles`.

## Paths with `..` (ADR-0494)

Off Windows .NET drops `..` from a path's text, so never give one to a .NET file function: ask `RipgrepPathFiles` (`Reached`).

## Licence and attribution

ripgrep is dual-licensed `Unlicense OR MIT`, confirmed from `COPYING`, `UNLICENSE`, `LICENSE-MIT` and `Cargo.toml` (`license = "Unlicense OR MIT"`) at tag 16.0.0 (ADR-0003). Snip takes it under MIT, the same licence as Snip's own code, so **ripgrep's source may be read and translated** to C#; the pinned 16.0.0 binary, not the source, decides the correct output and exit codes (ADR-0002). Evidence and the measured inventory are in `Documentation/Product/Upstreams/Ripgrep.md`.

Whatever ships code derived from ripgrep must carry this notice, followed by the full permission text of ripgrep's `LICENSE-MIT`:

> The MIT License (MIT)
>
> Copyright (c) 2015 Andrew Gallant

The ripgrep release binary also links PCRE2 (for `-P`); Snip ports none of PCRE2's code, so it carries no PCRE2 notice.
