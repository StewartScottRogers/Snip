# What `snip diff` takes of GNU diff 3.12

The list is every option in `diff --help` of the pinned GNU diff 3.12, then what that list does not show. It was checked
against `Snip.Diff.UnitLibrary`'s option parser and builder on 2026-12-31. diffutils' source is never opened (ADR-0590).

- **Yes:** the option does what GNU diff does in the cases measured.
- **In part:** it does, except for what the line says.
- **No:** the run ends with exit code 2 and `snip diff: the option '...' is not yet ported from GNU diff.`

"No" means not taken today. It is not a decision that the option stays out.

Long options can be cut short while only one begins so, short options cluster, and options may follow operands, as with
GNU's `getopt_long`.

## Output formats

| Option | Taken | Limit or reason |
|---|---|---|
| `--normal` | Yes | |
| `-q`, `--brief` | Yes | |
| `-s`, `--report-identical-files` | Yes | |
| `-c`, `-C NUM`, `--context[=NUM]` | In part | File times differ as under `-u`; their last two digits only in a locale other than C or POSIX. |
| `-u`, `-U NUM`, `--unified[=NUM]` | In part | File times differ in the cases under "Differences kept": their last two digits on Linux and macOS, standard input's, and a file `-N` takes as empty. |
| `-e`, `--ed` | Yes | |
| `-f`, `--forward-ed` | Yes | |
| `-n`, `--rcs` | Yes | |
| `-y`, `--side-by-side` | In part | Its width is limited, see `-W`; wide and combining characters are counted as under `-t`. |
| `-W NUM`, `--width=NUM` | In part | With `-y`, a width over 1,000,000 ends with exit code 2 (ADR-0594). |
| `--left-column` | Yes | |
| `--suppress-common-lines` | Yes | |
| `-p`, `--show-c-function` | Yes | |
| `-F RE`, `--show-function-line=RE` | In part | The limits on `RE` under `-I`. |
| `--label LABEL` (also `-L`) | Yes | |
| `-t`, `--expand-tabs` | In part | In a UTF-8 locale, wide and combining characters are counted by a short table (ADR-0593). |
| `-T`, `--initial-tab` | Yes | |
| `--tabsize=NUM` | In part | A value over 2147483647 is refused (ADR-0594). |
| `--suppress-blank-empty` | Yes | |
| `-l`, `--paginate` | In part | It runs `/usr/bin/pr`, another program, behind `SideEffectGate`, so the MCP server refuses it. On Windows, where the pinned diff comes with no `pr`, it says so with exit code 2 and starts nothing (ADR-0597). |

## Directories and operands

| Option | Taken | Limit or reason |
|---|---|---|
| `-r`, `--recursive` | In part | Names are listed in character order in every locale (ADR-0592). |
| `--no-dereference` | In part | A link beside standard input ends with exit code 2, as do two targets that read alike and are not UTF-8. On Windows targets are written as the pinned MSYS build writes them (ADR-0597). |
| `-N`, `--new-file` | In part | The time of a missing file under `-u`, in one case (ADR-0592). |
| `--unidirectional-new-file` (also `-P`) | Yes | |
| `--ignore-file-name-case` | Yes | |
| `--no-ignore-file-name-case` | Yes | |
| `-x PAT`, `--exclude=PAT` | Yes | |
| `-X FILE`, `--exclude-from=FILE` | Yes | |
| `-S FILE`, `--starting-file=FILE` | Yes | |
| `--from-file=FILE1` | In part | With a directory and several operands, every operand is compared, where diff stops after the first (ADR-0593). With `-` used more than once, the corners under "Differences kept". |
| `--to-file=FILE2` | In part | As `--from-file`. |

## What is ignored, and how files are read

| Option | Taken | Limit or reason |
|---|---|---|
| `-i`, `--ignore-case` | In part | Case is changed one character at a time (ADR-0592). |
| `-E`, `--ignore-tab-expansion` | Yes | |
| `-Z`, `--ignore-trailing-space` | In part | In a UTF-8 locale, all white space at a line's end is ignored, where diff 3.12 still finds many such lines different, mostly when the first file's has two or more white space characters past where the two part (ADR-0594). |
| `-b`, `--ignore-space-change` | Yes | |
| `-w`, `--ignore-all-space` | Yes | |
| `-B`, `--ignore-blank-lines` | Yes | |
| `-I RE`, `--ignore-matching-lines=RE` | In part | `RE` is a basic regular expression. One over 10,000 characters or nested over 200 deep is refused; one with a back reference, `\<` or `\>` ends the run when a match takes over 5 seconds (ADR-0593). |
| `-a`, `--text` | In part | A text file over 1 GiB or 50 million lines ends with `diff: memory exhausted` (ADR-0591). |
| `--strip-trailing-cr` | Yes | |
| `--binary` | Yes | It changes only what the Windows build's text reading changes: `-e -q` and `-f -q` there compare bytes with it and lines without it (ADR-0593). |

## Merged and formatted output

These refuse two directories, as GNU diff does. In each, a width or precision past `INT_MAX` writes nothing on Windows
too, and the bounds of ADR-0595 apply: 1,000,000 padded columns in a format, conditions 100 deep, and through the .NET API
and the MCP server 100,000,000 padded columns in a run.

| Option | Taken | Limit or reason |
|---|---|---|
| `-D NAME`, `--ifdef=NAME` | In part | The bounds above. |
| `--old-group-format=GFMT` | In part | The bounds above. |
| `--new-group-format=GFMT` | In part | The bounds above. |
| `--changed-group-format=GFMT` | In part | The bounds above. |
| `--unchanged-group-format=GFMT` | In part | The bounds above. |
| `--line-format=LFMT` | In part | The bounds above. |
| `--old-line-format=LFMT` | In part | The bounds above. |
| `--new-line-format=LFMT` | In part | The bounds above. |
| `--unchanged-line-format=LFMT` | In part | The bounds above. |

## Search, colour and help

| Option | Taken | Limit or reason |
|---|---|---|
| `-d`, `--minimal` | Yes | |
| `--horizon-lines=NUM` | Yes | |
| `--speed-large-files` | No | It changes which changes are chosen in large files, a rule that would have to be measured from the binary as ADR-0591's were. It was seen to change the output of one of 80 measured pairs, so accepting it and doing nothing could write other bytes than diff (ADR-0597). |
| `--color[=WHEN]` | Yes | |
| `--palette=PALETTE` | In part | With `--color` given as anything but `never`, a palette over 4096 characters ends with exit code 2, also when `auto` colours nothing (ADR-0595). |
| `--help` | In part | It writes Snip's own help, not GNU's text, which is part of a GPL-3.0 program (ADR-0596). |
| `-v`, `--version` | In part | It writes Snip's own line, not GNU's text, which names another program and its authors (ADR-0596). |

## What `diff --help` does not list

| Option or operand | Taken | Limit or reason |
|---|---|---|
| `-NUM` (as `-5`) | Yes | The old way to give the lines of context. |
| `-h` | No | GNU diff takes it for old scripts and was seen to change nothing. Not ordinary use. |
| `-H` | No | The short form of `--speed-large-files`. |
| `--inhibit-hunk-merge` | No | Not in the help, and what it changes has not been measured. |
| `--sdiff-merge-assist` | No | It is how `sdiff` talks to `diff`, and Snip has no `sdiff`. |
| `--` | Yes | What follows is an operand. |
| `-` | Yes | Standard input. |

## Differences kept

Every `diff:` line of
[`KnownDifferences.txt`](../../Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt), by what it concerns:

| Line about | Concerns | Why |
|---|---|---|
| The last two digits of header times on Linux and macOS | `-u`, `-c` | ADR-0591 |
| The time given for `-` read from a redirected file | `-u`, `-c`, `-` | ADR-0591 |
| `memory exhausted` over 1 GiB or 50 million lines | every comparison of text | ADR-0591 |
| Exit 0, not `SIGPIPE`, when the reader of a pipe stops | every run on Linux and macOS | ADR-0192 |
| `/dev/null` from Git Bash on Windows is named `nul` | `-u`, `-c` headers | ADR-0591 |
| A directory's names are in character order in every locale | directories | ADR-0592 |
| A file name that is not UTF-8 cannot be read on Linux and macOS | directories, operands | ADR-0592 |
| `-i` changes the case of one character at a time | `-i` | ADR-0592 |
| The time of a file `-N` takes as empty beside a directory | `-N` with `-u` or `-c` | ADR-0592 |
| `--from-file` or `--to-file` naming a directory, with several operands | `--from-file`, `--to-file` | ADR-0593 |
| Wide and combining characters | `-t`, `-y` | ADR-0593 |
| A width over 1,000,000 | `-y`, `-W` | ADR-0594 |
| A `--tabsize` over 2147483647 | `--tabsize` | ADR-0594 |
| White space at a line's end in a UTF-8 locale | `-Z` | ADR-0594 |
| A format's width or precision past `INT_MAX` on Windows | `-D`, group and line formats | ADR-0595 |
| The bounds on padding, nesting and palettes | `-D`, group and line formats, `--palette` | ADR-0595 |
| `-h`, `--inhibit-hunk-merge` and `--sdiff-merge-assist` are refused | those options | This document |
| `--speed-large-files` and `-H` are refused | those options | ADR-0597 |
| Windows never ends with 3328 and no message | `-l` | ADR-0597 |
| The status of a `pr` a signal ended | `-l` | ADR-0597 |
| Standard input beside a link | `--no-dereference` | ADR-0597 |
| Link targets that are not UTF-8 | `--no-dereference` | ADR-0597 |
| Dangling links of one name on both sides are both complained of | directories | BL-1035 |
| `--help` and `--version` write Snip's own words | `--help`, `-v`, `--version` | ADR-0596 |
| A missing `-X` file before `--help` | `-X` with `--help` or `--version` | ADR-0596 |
| Standard input used more than once, past one input against several files | `-`, `--from-file`, `--to-file` | BL-1041 |
| An operand with a character no Windows file name may hold | operands on Windows | BL-1041 |
