# ripgrep (`snip search`)

Upstream: <https://github.com/BurntSushi/ripgrep>, pinned at 16.0.0 in `UpstreamVersions.json`.

## Licence

ripgrep is dual-licensed, `Unlicense OR MIT`, confirmed at tag 16.0.0 on 2026-12-17 from:

- `COPYING`: "This project is dual-licensed under the Unlicense and MIT licenses. You may use this
  code under the terms of either license."
- `UNLICENSE`: the Unlicense, a public-domain dedication.
- `LICENSE-MIT`: The MIT License (MIT), "Copyright (c) 2015 Andrew Gallant".
- `Cargo.toml`: `license = "Unlicense OR MIT"`.

GitHub's detection names only the Unlicense. Snip takes ripgrep under the MIT licence, the same
licence as Snip's own code. The attribution this requires is in
`Original/Ripgrep/Snip.Ripgrep.UnitLibrary/CLAUDE.md`. The release binary links PCRE2 for `-P`;
Snip ports no PCRE2 code.

## How the port is made

**The port may read ripgrep's source** and translate it to C#. ADR-0003 asks for the licence to be
confirmed first, and it is, above. The ripgrep 16.0.0 binary, not the source, decides what the
correct output and exit codes are (ADR-0002).

ripgrep's regular expressions use the Rust `regex` crate's syntax, the same as fd's. Snip already
translates that syntax to .NET's for `snip find` (ADR-0031, in `Snip.Fd.Filters`); one upstream
never references another (ADR-0004), so the translator moves to `Shared/` before the matcher uses it.

## How it was measured

On 2026-12-17 with the pinned ripgrep 16.0.0 release (`rg.exe`, Windows x64,
`ripgrep 16.0.0 (rev 669cb4c755)`, `features:+pcre2`, from the cache `Get-UpstreamBinaries.ps1`
fills), output to a file, on a git repository holding `src/main.rs`, `docs/readme.md`,
`.hidden/s.rs`, `ignored/skip.rs`, a binary `bin.dat` (a NUL byte at offset 3) and a `.gitignore`
of `ignored/`. ripgrep searches in parallel, so the order of files in its output is not stable;
the lines below are as printed for one file. The option list is ripgrep's own `rg --help` (1,691
lines); behaviour named "measured" was run, the rest is as `--help` states it.

On Windows ripgrep prints paths with `\` (`src\main.rs`) even when `MSYSTEM` is set, and with `/`
on Linux and macOS. In `--json` the path is `"src\\main.rs"` on Windows.

## Usage

```
rg [OPTIONS] PATTERN [PATH ...]
rg [OPTIONS] -e PATTERN ... [PATH ...]
rg [OPTIONS] -f PATTERNFILE ... [PATH ...]
rg [OPTIONS] --files [PATH ...]
rg [OPTIONS] --type-list
command | rg [OPTIONS] PATTERN
```

With no option and a pattern, ripgrep searches the current directory recursively, leaving out
hidden entries, entries an ignore file ignores and binary files, and prints `path:line` for each
matching line when output is not a terminal (measured: `rg hello` gives
`src\main.rs:    println!("hello");`). With stdin piped and no path, it searches stdin and prints
the line alone (measured). `--` ends the options.

## Options

`-h` prints short descriptions, `--help` long ones; both start with the version line and the
author. Most switches have a `--no-` negation that turns them back off; the negations in 16.0.0
are: `--no-auto-hybrid-regex`, `--no-binary`, `--no-block-buffered`, `--no-byte-offset`,
`--no-column`, `--no-config`, `--no-context-separator`, `--no-crlf`, `--no-encoding`,
`--no-filename`, `--no-fixed-strings`, `--no-follow`, `--no-glob-case-insensitive`, `--no-heading`,
`--no-hidden`, `--no-ignore` and its seven `--no-ignore-*` forms, `--no-ignore-file-case-insensitive`,
`--no-ignore-messages`, `--no-include-zero`, `--no-invert-match`, `--no-json`,
`--no-line-buffered`, `--no-line-number`, `--no-max-columns-preview`, `--no-messages`, `--no-mmap`,
`--no-multiline`, `--no-multiline-dotall`, `--no-one-file-system`, `--no-pcre2`,
`--no-pcre2-unicode`, `--no-pre`, `--no-require-git`, `--no-search-zip`, `--no-sort-files`,
`--no-stats`, `--no-text`, `--no-trim`, `--no-unicode`. Measured: `--` followed by a single short
flag's letter is that short flag (`--x` acts as `-x`, `--w` as `-w`), but `--nope` is an error.

| Group (as `--help` names it) | Options | Part library |
|---|---|---|
| Input | `-e/--regexp`, `-f/--file`, `--in`, `--in0`, `--pre`, `--pre-glob`, `-z/--search-zip` | Options; `--pre` and `-z` run child processes in Searcher |
| Search | `-s/--case-sensitive`, `--crlf`, `--dfa-size-limit`, `-E/--encoding`, `--engine`, `-F/--fixed-strings`, `-i/--ignore-case`, `-v/--invert-match`, `-x/--line-regexp`, `--max-bytes`, `-m/--max-count`, `--mmap`, `-U/--multiline`, `--multiline-dotall`, `--no-unicode`, `--null-data`, `-P/--pcre2`, `--regex-size-limit`, `-S/--smart-case`, `--stop-on-nonmatch`, `-a/--text`, `-j/--threads`, `-w/--word-regexp`, `--auto-hybrid-regex`, `--no-pcre2-unicode` | Matcher (pattern rules), Searcher (lines, encoding, binary, counts) |
| Filter | `--binary`, `-L/--follow`, `-g/--glob`, `--glob-case-insensitive`, `-G/--glob-not`, `-./--hidden`, `--iglob`, `--ignore-file`, `--ignore-file-case-insensitive`, `-d/--max-depth`, `--max-filesize`, `--no-ignore`, `--no-ignore-dot`, `--no-ignore-exclude`, `--no-ignore-files`, `--no-ignore-global`, `--no-ignore-parent`, `--no-ignore-vcs`, `--no-require-git`, `--one-file-system`, `-t/--type`, `-T/--type-not`, `--type-add`, `--type-clear`, `-u/--unrestricted` | Command wiring over `Snip.Walk`, `Snip.Ignore`, `Snip.Globset`; file types in Options |
| Output | `-A/--after-context`, `-B/--before-context`, `--block-buffered`, `-b/--byte-offset`, `--color`, `--colors`, `--column`, `-C/--context`, `--context-separator`, `--field-context-separator`, `--field-match-separator`, `--heading`, `-h/--help`, `--hostname-bin`, `--hyperlink-format`, `--include-zero`, `--line-buffered`, `-n/--line-number`, `-N/--no-line-number`, `-M/--max-columns`, `--max-columns-preview`, `-0/--null`, `-o/--only-matching`, `--path-separator`, `--passthru`, `-p/--pretty`, `-q/--quiet`, `-r/--replace`, `--sort`, `--sortr`, `--trim`, `--vimgrep`, `-H/--with-filename`, `-I/--no-filename`, `--sort-files` | Printer (context lines are found by Searcher) |
| Output modes | `-c/--count`, `--count-matches`, `-l/--files-with-matches`, `--files-without-match`, `--json` | Printer |
| Logging | `--debug`, `--no-ignore-messages`, `--no-messages`, `--stats`, `--trace` | Printer (`--stats`), command wiring (messages) |
| Other behaviours | `--files`, `--generate`, `--no-config`, `--pcre2-version`, `--type-list`, `-V/--version` | Command wiring |

Measured behaviour:

| Command | ripgrep 16.0.0 | Exit |
|---|---|---|
| `rg hello` | `src\main.rs:    println!("hello");` | 0 |
| `rg zzz` | nothing | 1 |
| `rg -c hello` | `src\main.rs:1` | 0 |
| `rg -l hello` | `src\main.rs` | 0 |
| `rg --files` | every searchable file, one per line, hidden and ignored ones left out | 0 |
| `rg -q hello` / `rg -q zzz` | nothing | 0 / 1 |
| `rg -t rust hello` | the match in `src\main.rs` | 0 |
| `rg --vimgrep hello` | `src\main.rs:2:15:    println!("hello");` | 0 |
| `rg -A1 Readme docs` | `docs\readme.md:# Readme` then `docs\readme.md-Hello world` | 0 |
| `rg -uu hello` | adds `.hidden\s.rs:secret hello` and `ignored\skip.rs:hello skip` | 0 |
| `rg hel` on `bin.dat` | left out: a NUL byte makes a file binary and an implicitly searched binary file is skipped | 0 |
| `rg --binary hel` | `bin.dat: binary file matches (found "\0" byte around offset 3)` | 0 |
| `rg -a hel` | `bin.dat:hel` NUL `lo` | 0 |
| `rg --json hello src` | one JSON object per line: `begin`, `match` (`path`, `lines`, `line_number`, `absolute_offset`, `submatches` with `start` and `end`), `end` (with per-file `stats`), then `summary` (`elapsed_total`, `stats`); timings vary per run | 0 |
| `rg --stats zzz src` | an empty line, then `0 matches`, `0 matched lines`, `0 files contained matches`, `1 files searched`, `0 bytes printed`, `2 bytes searched`, `<s> seconds spent searching`, `<s> seconds total` (one file holding `a`) | 1 |
| `rg -P 'hel(?=lo)' src` | the match: PCRE2 look-around | 0 |
| `rg --color=always hello src` | `ESC[0mESC[36msrc\a.txtESC[0m:ESC[0mESC[1mESC[31mhelloESC[0m` | 0 |
| `rg --type-list` | 231 lines, `ada: *.adb, *.ads` first | 0 |
| `rg --pcre2-version` | `PCRE2 10.45 is available (JIT is available)` | 0 |

## Control characters in paths

Measured at a pseudo-terminal: rg writes U+FFFD for each C0 control (a tab included), DEL and C1 control of a path, and for a byte 80 to 9F
that is not UTF-8. Format and bidirectional characters stay. A pipe or a file gets the bytes as they are, also with `--color=always`; so do
`--json` and the lines found. In a hyperlink's address the same characters are percent-encoded. In messages rg replaces them only in a path that
starts the message, when standard error is a terminal.

Snip does the same on standard output. In messages at a terminal it replaces them everywhere, also in the second path of
`PATH: IO error for operation on PATH`, in arguments and logs, and in what a `--pre` program wrote (ADR-0452). Standard output and standard
error are asked about separately. The .NET API and the MCP server get every byte.

## Names that are not UTF-8

Measured on Linux against rg 16.0.0 (ADR-0473). rg searches such a file under its own bytes, writes those bytes in results, `--json`
(as `bytes`) and hyperlinks, writes U+FFFD in messages, gives `--pre` and `-z` programs the name's bytes, and refuses a pattern,
`-g`, `--iglob`, `--pre-glob`, `--type-add` or `-r` value that is not UTF-8. `snip search` does the same; `KnownDifferences.txt`
says what it does not.

## Exit codes

| Exit | When (measured) |
|---|---|
| 0 | At least one line matched (or, for `--files`, `--type-list`, `--help`, `--version`, the listing was printed). |
| 1 | Nothing matched, and no error (`rg zzz`, `rg -q zzz`, `rg --stats zzz src`). |
| 2 | An error, even when other lines matched: `rg hello src nosuch` prints the match, then `rg: nosuch: The system cannot find the file specified. (os error 2)`, and exits 2. |

Error messages start `rg: ` and go to stderr (all exit 2, measured):

| Command | stderr |
|---|---|
| `rg` | `rg: ripgrep requires at least one pattern to execute a search` |
| `rg '('` | `rg: regex parse error:` then the parser's caret diagram (`    (?:()`, `    ^`) |
| `rg --nope x` | `rg: unrecognized flag --nope` |
| `rg -e` | `rg: missing value for flag -e: missing argument for option '-e'` |
| `rg hello -m x` | `rg: error parsing flag -m: value is not a valid number: invalid digit found in string` |
| `rg --sort=nope hello` | `rg: error parsing flag --sort: choice 'nope' is unrecognized` (`--generate=nope` likewise) |
| `rg -t nosuchtype hello` | `rg: unrecognized file type: nosuchtype` |
| `rg hello nosuchdir` (only path) | `rg: nosuchdir: IO error for operation on nosuchdir: The system cannot find the file specified. (os error 2)` |

The OS error text is Windows'; on Linux and macOS it is `No such file or directory (os error 2)`.

## Environment variables

| Variable | Effect |
|---|---|
| `RIPGREP_CONFIG_PATH` | A file of extra arguments, one per line, read before the command line (measured: a file holding `--fixed-strings` makes `hel.o` a literal, exit 1). A missing file prints `rg: failed to read the file specified in RIPGREP_CONFIG_PATH: <path>: ... (os error 2)` and the search goes on (measured, exit 0). `--no-config` ignores it. |
| `RIPGREP_THREADS` | The thread count when `-j` is not given; `0` chooses by heuristics (`--help`). |
| `NO_COLOR` | Any value turns off colour in `--color=auto` (`--help`); measured: `--color=always` still colours. |
| `TERM` | Unset or `dumb` turns off colour in `--color=auto` (`--help`). |
| `WSL_DISTRO_NAME` | Fills `{wslprefix}` in `--hyperlink-format` (`--help`). |
| `PATH` | Finds the `--pre` command, `--hostname-bin` and, for `-z`, the decompression binaries for gzip, bzip2, xz, LZ4, LZMA, Brotli and Zstd files (`--help`; a missing one is not reported without `--debug`). |
