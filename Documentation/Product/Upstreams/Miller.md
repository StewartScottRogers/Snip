# Miller (`snip data`)

Upstream: <https://github.com/johnkerl/miller>, pinned at v6.24.0 in `UpstreamVersions.json`.

## Licence

Miller is under the BSD 2-Clause licence, confirmed at tag v6.24.0 on 2026-12-17 from:

- `LICENSE.txt`: "BSD 2-Clause License", "SPDX-License-Identifier: BSD-2-Clause", "Copyright (c)
  2015- John Kerl", "All rights reserved.", then the two conditions (keep the notice in source;
  reproduce it in the documentation of a binary) and the warranty disclaimer, closing with John
  Kerl's statement that the licence comes from him, not his employer.

The repository has no `LICENSE`, `NOTICE` or `NOTICE.txt` at that tag. GitHub's detection asserts
no licence (`NOASSERTION` in `UpstreamVersions.json`); the text itself is the standard BSD 2-Clause
licence with an SPDX line and one closing paragraph added.

Snip takes Miller under the BSD 2-Clause licence, which is compatible with Snip's own MIT licence.
The attribution this requires is in `Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md`; because the
licence's second condition covers binary forms, the notice also goes in the documentation of any
package that ships `Snippy.Miller`.

### The YAML module mlr reads and writes YAML with

mlr's YAML comes from the Go module `go.yaml.in/yaml/v3`, not from Miller's own source.
`go.mod` at tag v6.24.0 requires `go.yaml.in/yaml/v3 v3.0.6`, and the pinned `mlr.exe` carries the same
module path and version in its build information. Its licence was confirmed on 2026-12-22, before its source was
read, from the module file the Go proxy serves for v3.0.6
(<https://proxy.golang.org/go.yaml.in/yaml/v3/@v/v3.0.6.zip>). `LICENSE` there names two licences:

- **MIT** for the files ported from the C library libyaml: `apic.go`, `emitterc.go`, `parserc.go`,
  `readerc.go`, `scannerc.go`, `writerc.go`, `yamlh.go`, `yamlprivateh.go`. "Copyright (c) 2006-2010 Kirill Simonov",
  "Copyright (c) 2006-2011 Kirill Simonov".
- **Apache-2.0** for "all the remaining project files" (`decode.go`, `resolve.go`, `yaml.go` and the rest).
  "Copyright (c) 2011-2019 Canonical Ltd".

`NOTICE` holds "Copyright 2011-2016 Canonical Ltd." and the Apache-2.0 notice.

Both allow a derived work that keeps their notices, and both are compatible with Snip's MIT licence. Snip takes the MIT
files under MIT and the rest under Apache-2.0, which also asks that a changed file says it was changed, and that the
text of `NOTICE` goes with the derived work. All of these notices are in
`Original/Miller/Snip.Miller.Yaml.UnitLibrary/CLAUDE.md`, with which file came from which licence. They
are also in `THIRD-PARTY-NOTICES.txt`, which every package and release archive carries.

### The modules behind -s files, strftime, strptime and column widths

Versions from `go.mod` at tag v6.24.0, the same as the pinned `mlr.exe` names. Licences confirmed on 2026-12-23 (BL-643) from the licence
files in the module files the Go proxy serves. Each is **MIT**, and its notice is in `THIRD-PARTY-NOTICES.txt`.

| Module | Version | Copyright line | Read at | Does Snip hold any of it? |
| --- | --- | --- | --- | --- |
| `github.com/kballard/go-shellquote` | v0.0.0-20180428030007-95032a82bc51 | Copyright (C) 2014 Kevin Ballard | <https://proxy.golang.org/github.com/kballard/go-shellquote/@v/v0.0.0-20180428030007-95032a82bc51.zip> | Its three error texts and its character sets, yes. `MillerShellWords` is built differently; whether the source was read is not known. |
| `github.com/lestrrat-go/strftime` | v1.2.1 | Copyright (c) 2016 lestrrat | <https://proxy.golang.org/github.com/lestrrat-go/strftime/@v/v1.2.1.zip> | None found: `MillerStrftimeFormatter` has the same letters, measured on mlr (ADR-0095), and its own arithmetic. Whether the source was read is not known. |
| `github.com/rivo/uniseg` | v0.4.7 | Copyright (c) 2019 Oliver Kuederle | <https://proxy.golang.org/github.com/rivo/uniseg/@v/v0.4.7.zip> | None found: `DisplayWidth` and `TerminalWidth` hold a short list of wide ranges and use .NET's categories and segmentation; ADR-0112 did not port uniseg's tables. Where the list came from is not known. |

`pkg/pbnjay-strptime`, a copy inside Miller's own source, is **MIT**, not Miller's BSD-2-Clause: the header of `strptime.go` at tag v6.24.0
(<https://raw.githubusercontent.com/johnkerl/miller/v6.24.0/pkg/pbnjay-strptime/strptime.go>) says "Copyright (c) 2013 Jeremy Jay" and
gives the MIT text. Snip translated its rules (ADR-0110), and its notice is in `THIRD-PARTY-NOTICES.txt`.

### The module behind surv

mlr's `surv` calls `github.com/kshedden/statmodel` v0.0.0-20210519035403-ee97d3e48df1 (the version in `go.mod` at tag v6.24.0) for the
Kaplan-Meier curve. Its `LICENSE` at that commit, read on 2026-12-23 before its source
(<https://raw.githubusercontent.com/kshedden/statmodel/ee97d3e48df1/LICENSE>), is the **BSD 3-Clause** text with "Copyright ©2018 Kerby
Shedden". Snip translated the unweighted part of `duration/survfunc.go` (`SurvivalCurve`, ADR-0262), and the notice is in
`THIRD-PARTY-NOTICES.txt`.

### The case conversion of the case verb

mlr's `case` verb converts with the `cases` package of the Go module `golang.org/x/text`, v0.44.0 in `go.mod` at tag v6.24.0. Its
licence was confirmed on 2026-12-23 (BL-631), before its source was read, from
<https://raw.githubusercontent.com/golang/text/v0.44.0/LICENSE>: **BSD-3-Clause**, "Copyright 2009 The Go Authors." Its notice is in
`THIRD-PARTY-NOTICES.txt`.

### Unicode's width data

Six classes hold a list of the characters two columns wide: `DisplayWidth` and `TerminalWidth` (Miller), `DisplayWidth` (bat),
`NameWidth` (eza), `FzfDisplayWidth` (fzf) and `TerminalCellWidth` (`Shared/TerminalDevices`, for fzf and gdu). Compared on 2026-12-23,
47 of the 62 ranges in `TerminalCellWidth` are exactly the wide and fullwidth runs of Unicode 15.0.0's `EastAsianWidth.txt`
(<https://www.unicode.org/Public/15.0.0/ucd/EastAsianWidth.txt>), and equally of 15.1.0's and 16.0.0's; the other 15 are simplified blocks. So Snip
holds data that follows Unicode's. Which version or copy it was made from is **not known**.

The data is under the **Unicode License V3**, "Copyright © 1991-2026 Unicode, Inc.", read on 2026-12-23 at
<https://www.unicode.org/license.txt>. Its notice is in `THIRD-PARTY-NOTICES.txt`.

## How the port is made

**The port may read Miller's source** (Go) and translate it to C#. ADR-0003 asks for the licence to
be confirmed first, and it is, above; the BSD 2-Clause licence allows a derived work that keeps its
notice. The Miller 6.24.0 binary, not the source, decides what the correct output and exit codes are
(ADR-0002).

Miller's command line is `mlr [main flags] verb [verb flags] [then verb [verb flags] ...] [files]`.
Main flags (formats, separators, flatten, colour) go to `Snip.Miller.Options`; each verb parses its
own flags. `put` and `filter` take a DSL program, parsed by `Snip.Miller.Dsl.Parser`, run by
`Snip.Miller.Dsl.Evaluator` and calling `Snip.Miller.Dsl.Functions`. Records are read and written
by `Snip.Miller.Formats`.

## Measurements

Measured on 2026-12-17 with the pinned Miller release (`mlr.exe`, Windows x64, from the cache
`Get-UpstreamBinaries.ps1` fills; `mlr --version` prints `mlr 6.24.0`), output to a file, from Git
Bash with `MSYS_NO_PATHCONV=1`. `in.csv` is `a,b` / `1,2` / `3,4`.

### Runs

| Command line | Output | Exit |
|---|---|---|
| `--icsv --ojson cat in.csv` | a JSON array of `{"a": 1, "b": 2}` and `{"a": 3, "b": 4}`, two-space indent, one field per line (numbers inferred) | 0 |
| `--icsv cat in.csv` | `a=1,b=2`, `a=3,b=4` (output defaults to DKVP) | 0 |
| `--icsv --opprint head -n 1 then put '$c=$a+$b' in.csv` | `a b c` / `1 2 3` | 0 |
| `--c2p cat in.csv` | `a b` / `1 2` / `3 4` | 0 |
| `--icsv --ojson filter '$a==99' in.csv` | nothing (no records is still success) | 0 |
| `--icsv filter -x '$a==1' in.csv` | `a=3,b=4` | 0 |
| `--icsv nothing in.csv` | nothing | 0 |
| `--icsv put stop in.csv` | both records unchanged (`stop` is a bare-word field name read as absent) | 0 |
| `-n put 'end{print 1/0}'` | `+Inf` | 0 |
| `--icsv --ifs ';' --ojson cat in.csv` | one field `"a,b"` per record | 0 |
| `--version` | `mlr 6.24.0` | 0 |
| `--help` | usage text, starting `Usage: mlr [flags] [verb] [verb-dependent options ...] {zero or more file names}` | 0 |
| `-l` | the verb list, one per line | 0 |
| `help verb head` | `head`, then `Usage: mlr head [options]` and its help | 0 |
| (no arguments) | the same usage text, on stderr | 1 |

### Errors

Every error measured exits 1 and writes `mlr: ...` (or `mlr <verb>: ...`) lines to stderr and
nothing to stdout.

| Command line | Stderr | Exit |
|---|---|---|
| `--icsv --ojson nosuchverb in.csv` | `mlr: verb "nosuchverb" not found. Please use "mlr -l" for a list.` | 1 |
| `--icsv --ojson cat then nosuch in.csv` | `mlr: verb "nosuch" not found. Please use "mlr -l" for a list.` | 1 |
| `--c2p in.csv` | `mlr: verb "in.csv" not found. Please use "mlr -l" for a list.` (a file needs a verb before it) | 1 |
| `--icsv head -n 1 then` | `mlr: 'then' must have a verb after it.` | 1 |
| `--nosuchflag cat in.csv` | `mlr: option "--nosuchflag" not recognized. Please run "mlr --help" for usage information.` | 1 |
| `--icsv sort -q a in.csv` | `mlr sort: option "-q" not recognized` | 1 |
| `--icsv head -n in.csv` | `mlr head: could not scan flag "in.csv" argument "in.csv" as int` | 1 |
| `--icsv cat missing.csv` | `mlr: open missing.csv: The system cannot find the file specified.` (the OS text; Linux and macOS give `no such file or directory`) | 1 |
| `--icsv put '$x=' in.csv` | `mlr: cannot parse DSL expression.` then `mlr: parse error: unexpected EOF ("")` | 1 |
| `-n put 'end{emit nosuch(1)}'` | `mlr: function name not found: nosuch` | 1 |
| `-n put 'end{print asserting_int("x")}'` | `mlr: is_int type-assertion failed at NR=0 FNR=0 FILENAME=(stdin)` | 1 |
| `--icsv cat rag.csv` (header `a,b`, data `1,2,3`) | `mlr: CSV header/data length mismatch 2 != 3 at filename rag.csv row 2` | 1 |
| `--ijson cat in.csv` | `mlr: invalid character 'a' looking for beginning of value` | 1 |

### Wildcards and single quotes on Windows

mlr.exe expands its own arguments (`pkg/platform/getargs_windows.go`), measured on 2026-12-24 with arguments passed exactly and no shell. It does
nothing when `MSYSTEM` holds any text. `snip data` does the same for the snip executable only (ADR-0399).

| Argument | What mlr reads |
|---|---|
| `*.csv`, `?.csv`, `[ab]*`, `[^a-z]*` | The matches in the order of their UTF-8 bytes, so `B2.csv` before `a.csv`. Letter case counts. `.hidden.csv` and hidden files match. `"*.csv"` in quotes expands too |
| `sub/*.csv`, `./*.csv`, `*/c.csv` | `sub\c.csv`, `a.csv`, and `one\c.csv` then `two\c.csv` |
| `nomatch*`, `[a` (malformed) | The argument as it is |
| `--ifs *`, `put "*"`, `-*` | Expanded like a file name; a match such as `-n` is then an option |
| `'$c = 1'`, `'*.csv'` | One argument without its quotes, also when `cmd.exe` split it at the spaces; then expanded |
| `it's.csv` | The file, after `mlr: internal error: could not parse Windows raw command line: Unterminated single-quoted string` on standard error |

### Exit codes

| Exit | Means |
|---|---|
| 0 | Success, including no records out, `--help`, `--version`, `-l` and `help ...`. |
| 1 | Every error: no arguments, an unknown flag, verb or function, a bad flag value, a DSL parse or runtime error, a file that cannot be opened, malformed input. |

With the main flag `-x`, or `MLR_FAIL_ON_DATA_ERROR` set, a field that holds an error when its record is written also ends the run with exit 1:
`mlr: data error at NR=2 FNR=2 FILENAME=in.csv`, `mlr: field c: ` with the reason, `mlr: exiting due to data error`. The records before it are
written. snip does the same, except that the errors of some functions have no reason yet (`mlr: field c`) and that records written by `tee`,
`split` and redirects are not checked (ADR-0374).

The DSL has no `exit` statement in 6.24.0 (`exit 3` is a parse error), so no other exit code was
found.

### Control characters at a terminal

At a terminal mlr writes C0 controls but tab, line feed and carriage return as `^[`, and DEL as `^?`, in names and values; `--pass-terminal-escapes`
turns that off (BL-709). It sends the rest as it is: C1 controls (U+0080 to U+009F), NIDX values, passed comments, messages on standard error,
and what `print`, `eprint`, `dump` and redirects write.

At a terminal snip goes further (ADR-0415, BL-941). C1 controls in names and values are `\u009b`, and a raw byte 80 to 9F is `\x9b`. NIDX values
and passed comments are treated as the values of the other formats, without colours, and `--pass-terminal-escapes` turns all of that off. YAML
output escapes control characters itself, as mlr's does. Messages, on standard error and `fmtnum`'s complaint about a format on standard output,
show C0 controls but tab and line feed (a carriage return just before a line feed stays), DEL and C1 in the same notation, whatever the flag says.
Each stream is asked about by itself. `print`, `eprint`, `dump`, redirects and separators stay as in mlr. A pipe and a file always get mlr's bytes.

### Options

`mlr help flags` lists the main flags by section (`mlr help list-flag-sections`). Each is
`Snip.Miller.Options`' work; aliases follow `|`.

| Section | Flags |
|---|---|
| Comments-in-data | `--pass-comments`, `--pass-comments-with`, `--skip-comments`, `--skip-comments-with` |
| Compressed-data | `--bz2in`, `--gzin`, `--zin`, `--zstdin`, `--prepipe`, `--prepipex`, `--prepipe-bz2`, `--prepipe-gunzip`, `--prepipe-zcat`, `--prepipe-zstdcat` |
| CSV/TSV-only | `--allow-ragged-csv-input` \| `--ragged` \| `--allow-ragged-tsv-input`, `--csv-trim-leading-space`, `--headerless-csv-output` \| `--ho` \| `--headerless-tsv-output`, `--implicit-csv-header` \| `--headerless-csv-input` \| `--hi` \| `--implicit-tsv-header`, `--lazy-quotes`, `--no-auto-unsparsify`, `--no-implicit-csv-header` \| `--no-implicit-tsv-header`, `--quote-all`, `-N` |
| DKVP-only | `--incr-key` |
| File-format | `--csv` \| `-c` \| `--c2c`, `--csvlite`, `--tsv` \| `-t` \| `--t2t`, `--tsvlite`, `--json` \| `-j` \| `--j2j`, `--jsonl` \| `--l2l`, `--dkvp` \| `--d2d`, `--dkvpx`, `--nidx` \| `--n2n`, `--xtab` \| `--x2x`, `--xvright`, `--pprint` \| `--p2p`, `--md` \| `--markdown`, `--yaml` \| `--y2y`, `--box`, `--dcf`, `--recutils`, `--recutils-arrays`, `--asv` \| `--asvlite`, `--usv` \| `--usvlite`, `--io`, `-i`, `-o`; the `--i*` input-only and `--o*` output-only forms of each (`--icsv`, `--ojsonl`, `--imd` \| `--imarkdown`, `--obox`, ...); `--igen` with `--gen-field-name`, `--gen-start`, `--gen-step`, `--gen-stop` |
| Flatten-unflatten | `--flatsep` \| `--jflatsep`, `--no-auto-flatten`, `--no-auto-unflatten` |
| Format-conversion keystroke-savers | `--X2Y` for X, Y in c, t, j, l, d, n, x, p, m (in only from Markdown to non-Markdown), y (`--c2j`, `--t2p`, ...); `-p` (`--nidx --fs space --repifs`); `-T` (`--nidx --fs tab`) |
| JSON-only | `--jlistwrap` \| `--jl`, `--no-jlistwrap`, `--jvquoteall`, `--jvstack`, `--no-jvstack`, `--yarray` \| `--ya`, `--no-yarray` |
| Legacy (accepted as no-ops, per `mlr help flags`) | `--jknquoteint`, `--jquoteall`, `--json-fatal-arrays-on-input`, `--json-map-arrays-on-input`, `--json-skip-arrays-on-input`, `--jsonx`, `--ojsonx`, `--mmap`, `--no-mmap`, `--quote-minimal`, `--quote-none`, `--quote-numeric`, `--quote-original`, `--vflatsep` |
| Markdown-only | `--md-aligned` \| `--markdown-aligned`, `--omd-aligned` \| `--omarkdown-aligned` |
| Miscellaneous | `--errors-json`, `--fflush`, `--no-fflush`, `--files`, `--from`, `--mfrom`, `--load`, `--mload`, `--hash-records`, `--no-hash-records`, `--infer-int-as-float` \| `-A`, `--infer-none` \| `-S`, `--infer-octal` \| `-O`, `--no-dedupe-field-names`, `--no-shell`, `--norc`, `--nr-progress-mod`, `--ofmt`, `--ofmte`, `--ofmtf`, `--ofmtg`, `--profile` \| `-P`, `--records-per-batch`, `--s-no-comment-strip`, `--seed`, `--tz`, `-I` (in place), `-n` (no input), `-s` (flags from a file), `-x` |
| Output-colorization | `--always-color` \| `-C`, `--no-color` \| `-M`, `--key-color`, `--value-color`, `--pass-color`, `--fail-color`, `--help-color`, `--list-color-codes`, `--list-color-names`, `--pass-terminal-escapes` |
| PPRINT-only | `--barred` \| `--barred-output`, `--barred-input`, `--barred-unicode`, `--fixed`, `--fw`, `--right`, `--right-align-numeric` |
| Profiling | `--cpuprofile`, `--time`, `--traceprofile` |
| Separator | `--fs`, `--ifs`, `--ofs`, `--ifs-regex`, `--ps`, `--ips`, `--ops`, `--ips-regex`, `--rs`, `--irs`, `--ors`, `--repifs` |

Snip's three own options (`--help`, `--version`, `--ai-help`) belong to `snip`, so `snip data
--help` and `snip data --version` must print Miller's text, not Snip's.

### Verbs

`mlr -l` lists 74 verbs: altkv, bar, bootstrap, bootstrap-ci, case, cat, check, clean-whitespace,
count-distinct, count, count-similar, cut, decimate, describe, fill-down, fill-empty, filter,
flatten, format-values, fraction, gap, grep, group-by, group-like, gsub, having-fields, head,
histogram, json-parse, json-stringify, join, label, latin1-to-utf8, least-frequent, merge-fields,
most-frequent, nest, nothing, put, rank, regularize, remove-empty-columns, rename, reorder, repeat,
reshape, sample, sec2gmtdate, sec2gmt, seqgen, shuffle, skip-trivial-records, sort,
sort-within-records, sparkline, sparsify, split, ssub, stats1, stats2, step, sub, summary, surv,
tac, tail, tee, template, top, utf8-to-latin1, unflatten, uniq, unspace, unsparsify.

Snip has all 74, from these libraries (ADR-0233):

| Library | Verbs |
|---|---|
| `Snip.Miller.Verbs.Basic` | cat, head, tail, cut, having-fields, label, rename, reorder, sort, uniq |
| `Snip.Miller.Verbs.Join` | join |
| `Snip.Miller.Verbs.Reshape` | reshape, nest, unsparsify, fill-down, fill-empty, sec2gmt |
| `Snip.Miller.Verbs.Stats` | stats1, stats2, count, count-distinct, merge-fields, top, step |
| `Snip.Miller.Dsl.Evaluator` | put, filter |
| `Snip.Miller.Verbs.Records` | check, decimate, gap, grep, group-by, group-like, repeat, seqgen, skip-trivial-records, tac |
| `Snip.Miller.Verbs.Fields` | altkv, case, regularize, remove-empty-columns, sort-within-records, sparsify, template, unspace |
| `Snip.Miller.Verbs.Summaries` | summary, describe |
| `Snip.Miller.Verbs.BootstrapCi` | bootstrap-ci |
| `Snip.Miller.Verbs.Charts` | bar, histogram, sparkline |
| `Snip.Miller.Verbs.Nesting` | flatten, json-parse, json-stringify, unflatten |
| `Snip.Miller.Verbs.Output` | split, tee |
| `Snip.Miller.Verbs.Sampling` | bootstrap, sample, shuffle |
| `Snip.Miller.Verbs.Tallies` | count-similar, fraction, rank, most-frequent, least-frequent, surv |
| `Snip.Miller.Verbs.Values` | sub, gsub, ssub, clean-whitespace, format-values, sec2gmtdate, latin1-to-utf8, utf8-to-latin1 |
| `Snip.Miller.UnitLibrary` | nothing |

### DSL

`mlr help list-functions` lists 266 built-in functions (`Snip.Miller.Dsl.Functions`).
`mlr help list-keywords` lists: all, begin, bool, break, call, continue, do, dump, edump, elif,
else, emit1, emit, emitf, emitp, end, eprint, eprintn, false, filter, float, for, func, funct, if,
in, int, map, num, print, printn, return, stderr, stdout, str, subr, tee, true, unset, var, while,
ENV, FILENAME, FILENUM, FNR, IFS, IPS, IRS, M_E, M_PI, NF, NR, OFS, OPS, ORS.

### Environment variables

| Variable | Effect (measured or from `mlr help ...` text) |
|---|---|
| `MLRRC` | Path of a `.mlrrc` to read instead of `$HOME/.mlrrc` and `./.mlrrc`; `__none__` reads none. Measured: `./.mlrrc` holding `--ojson` turns `--icsv head -n 1 in.csv` into JSON output; `MLRRC=__none__` gives DKVP again. |
| `HOME` | Where `$HOME/.mlrrc` is looked for when `MLRRC` is unset. |
| `MLR_NO_COLOR`, `MLR_ALWAYS_COLOR` | Set to `true`: colour off even to a terminal / colour on even to a pipe. Measured: `-C` on the command line still colours with `MLR_NO_COLOR=1`. |
| `MLR_KEY_COLOR`, `MLR_VALUE_COLOR`, `MLR_PASS_COLOR`, `MLR_FAIL_COLOR`, `MLR_HELP_COLOR` | Colours for keys, values, filter pass/fail and help. Measured: `MLR_KEY_COLOR=red` with `-C` writes keys as `ESC[1;31m"a"ESC[0m`; the default key colour is `ESC[1mESC[4m` (bold, underline). |
| `NO_COLOR` | Named in `mlr help flags` as turning colour off; `-C` still colours with it set (measured). |
| `MLR_NO_SHELL` | Same as `--no-shell`. |
| `MLR_ERRORS_JSON` | Same as `--errors-json`. |
| `MLR_HELP_JSON` | Set to `1`, `true` or `yes` (also `True`, `TRUE`, `Yes`, `YES`): `help` prints JSON, as with `--as-json` anywhere after `help` (ADR-0551). `-l` and the other shorthands stay text. |
| `TZ` | The time zone for the DSL's local-time functions, as `--tz`. A value that names no zone stops the run: `mlr: TZ environment variable appears malformed: "No/Such_Zone"`, exit 1. On Windows the pinned binary has no time-zone database unless `ZONEINFO` or `GOROOT` names one: `strftime_local(0, "%Y-%m-%d %H", "Asia/Tokyo")` gives `(error)` and `--tz Asia/Tokyo` stops the run, so other time-zone cases are measured on Linux (ADR-0267). Snip reads both variables as mlr does (ADR-0498). |
| `ENV` (DSL) | The DSL's map of the process environment. |
