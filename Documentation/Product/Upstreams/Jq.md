# jq (`snip json`)

Upstream: <https://github.com/jqlang/jq>, pinned at jq-1.8.2 in `UpstreamVersions.json`.

## Licence

GitHub's licence detection asserts nothing for jq (`NOASSERTION`), because `COPYING` holds several
notices. Read at tag jq-1.8.2 on 2026-12-17 (`https://raw.githubusercontent.com/jqlang/jq/jq-1.8.2/COPYING`,
176 lines), it says:

- jq itself: "jq is copyright (C) 2012 Stephen Dolan", followed by the standard MIT permission and
  warranty text. jq's code is under the MIT licence.
- jq's documentation (`docs/` in the source tree, which includes the manual) is under Creative
  Commons CC BY 3.0.
- Code jq incorporates, each under its own notice: David M. Gay's `dtoa.c` and `g_fmt.c`
  (Lucent Technologies, permissive notice), the decNumber library (ICU licence, IBM and others),
  Heimdal's `heimbase.h` and `dll.c` (Kungliga Tekniska Högskolan, BSD-2-Clause) and NetBSD's
  `strptime()` (The NetBSD Foundation, BSD-2-Clause).

Snip takes jq under the MIT licence, the same licence as Snip's own code. The attribution this
requires is in `Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md`.

## How the port is made

**The port may read jq's own source** (C and the jq-language `src/builtin.jq`) and translate it to
C#: the MIT licence allows a derived work that keeps its copyright and permission notice. The
bundled third-party code is not translated: number formatting, decimal literals, `strptime` and
thread support are written from the C# base class library and the measured behaviour, so no
dtoa, decNumber, Heimdal or NetBSD code is carried. A part task that must read one of those files
records that file's notice in the attribution first. The manual (CC BY 3.0) may be read and
quoted with attribution. The jq-1.8.2 binary, not the source, decides what the correct output and
exit codes are (ADR-0002). How the work is split across part libraries is ADR-0081.

## Measurements

Measured on 2026-12-17 with the pinned jq-1.8.2 release (`jq.exe`, Windows x64, from the cache
`Get-UpstreamBinaries.ps1` fills; `jq --version` prints `jq-1.8.2`), standard input redirected from
a file, output to a pipe, run from Git Bash with `MSYS_NO_PATHCONV=1`.

The Windows build writes its output and its messages in text mode: every newline reaches stdout
and stderr as CR LF, unless `-b`/`--binary` is given (`jq -n 1 -b` writes `1` LF). On Linux and
macOS jq writes LF. Tests pin each platform's answer separately.

### Options

`jq --help` (exit 0) lists, verbatim:

| Option | Meaning |
|---|---|
| `-n`, `--null-input` | use `null` as the single input value |
| `-R`, `--raw-input` | read each line as string instead of JSON |
| `-s`, `--slurp` | read all inputs into an array and use it as the single input value |
| `-c`, `--compact-output` | compact instead of pretty-printed output |
| `-r`, `--raw-output` | output strings without escapes and quotes |
| `--raw-output0` | implies `-r` and output NUL after each output |
| `-j`, `--join-output` | implies `-r` and output without newline after each output |
| `-a`, `--ascii-output` | output strings by only ASCII characters using escape sequences |
| `-S`, `--sort-keys` | sort keys of each object on output |
| `-C`, `--color-output` | colorize JSON output |
| `-M`, `--monochrome-output` | disable colored output |
| `--tab` | use tabs for indentation |
| `--indent n` | use n spaces for indentation (max 7 spaces) |
| `--unbuffered` | flush output stream after each output |
| `--stream` | parse the input value in streaming fashion |
| `--stream-errors` | implies `--stream` and report parse error as an array |
| `--seq` | parse input/output as application/json-seq |
| `-f`, `--from-file` | load the filter from a file |
| `-L`, `--library-path dir` | search modules from the directory (also `-Ldir`) |
| `--arg name value` | set `$name` to the string value |
| `--argjson name value` | set `$name` to the JSON value |
| `--slurpfile name file` | set `$name` to an array of JSON values read from the file |
| `--rawfile name file` | set `$name` to string contents of file |
| `--args` | consume remaining arguments as positional string values |
| `--jsonargs` | consume remaining arguments as positional JSON values |
| `-e`, `--exit-status` | set exit status code based on the output |
| `-b`, `--binary` | open input/output streams in binary mode |
| `-V`, `--version` | show the version (`jq-1.8.2`) |
| `--build-configuration` | show jq's build configuration (one line, exit 0) |
| `-h`, `--help` | show the help |
| `--` | terminates argument processing |

Short options combine: `-abcSjMr .` runs (exit 0). Named arguments are `$ARGS.named`, positional
ones `$ARGS.positional`: `--args '$ARGS' a b` prints `{"positional":["a","b"],"named":{}}`.

### Behaviour measured

| Command line (standard input) | Output | Exit |
|---|---|---|
| no arguments (a file, not a terminal, on stdin; empty) | nothing: the filter defaults to `.` | 0 |
| `.` (`{"a":1}`) | `{`, `  "a": 1`, `}` (two-space indent) | 0 |
| `-c .` (`{"a":1}`) | `{"a":1}` | 0 |
| `-c .` (`100000000000000000001 1.000 1e1000 0.1`) | `100000000000000000001`, `1.000`, `1E+1000`, `0.1`: number literals keep their text (canonical decimal form) | 0 |
| `-c '.+0'` (same input) | `1e+20`, `1`, `1.7976931348623157e+308`, `0.1`: arithmetic gives doubles, printed to 17 significant digits | 0 |
| `-c .` (`1 {`) | `1`, then stderr `jq: parse error: Unfinished JSON term at EOF at line 1, column 3` | 5 |
| `-e .` (`false` or `null`) | the value | 1 |
| `-e empty`, `-e .` (empty input) | nothing | 4 |
| `-e -n 'null,1'` / `-e -n '1,null'` | both values; the last output decides | 0 / 1 |
| `'.+'` | stderr `jq: error: syntax error, unexpected end of file at <top-level>, line 1, column 2:`, the program line indented four spaces, a caret line, `jq: 1 compile error` | 3 |
| `foo` | stderr `jq: error: foo/0 is not defined at <top-level>, line 1, column 1:`, program, `^^^`, `jq: 1 compile error` | 3 |
| `-n 'import "x" as x; 1'` | stderr `jq: error: module not found: x`, a blank line, `jq: 1 compile error` | 3 |
| `'error("x")'` (`1`) | stderr `jq: error (at <stdin>:0): x` | 5 |
| `halt_error` (`1`) / (`"bye\n"`) | stderr `1` LF / `bye` LF (a string is written raw) | 5 |
| `'"x"\|halt_error(7)'` | stderr `x` | 7 |
| `halt_error(-3)` / `-e 'halt_error(-3)'` (`1`) | stderr `1` | 0 / 3 |
| `halt` | nothing | 0 |
| `. missing.json` | stderr `jq: error: Could not open file missing.json: No such file or directory` | 2 |
| `--bogus .`, `-z .` | stderr `jq: Unknown option --bogus` (or `-z`), `Use jq --help for help with command-line options,`, `or see the jq manpage, or online docs at https://jqlang.org` | 2 |
| `--indent 8 .` | stderr `jq: --indent takes a number between -1 and 7` and the two usage lines | 2 |
| `--indent` | `jq: --indent takes one parameter` and the two usage lines | 2 |
| `--arg x` | `jq: --arg takes two parameters (e.g. --arg varname value)` and the two usage lines | 2 |
| `--argjson x '{' .`, `--jsonargs '$ARGS' 1 '{'` | `jq: invalid JSON text passed to --argjson` (or `--jsonargs`) and the two usage lines | 2 |
| `--slurpfile x nofile .` | `jq: Bad JSON in --slurpfile x nofile: Could not open nofile: No such file or directory` | 2 |
| `-L` | `-L takes a parameter: (e.g. -L /search/path or -L/search/path)` and the two usage lines | 2 |
| `-f nofile` | `jq: Could not open nofile: No such file or directory` | 2 |
| `--seq .` (`1` with no RS) | nothing; stderr `jq: ignoring parse error: Unfinished abandoned text at EOF at line 1, column 1` | 0 |
| `--stream -c .` (`{"a":[1,2]}`) | `[["a",0],1]`, `[["a",1],2]`, `[["a",1]]`, `[["a"]]` | 0 |
| `-s -c .` (`1 2`) / `-R .` (`a`) | `[1,2]` / `"a"` | 0 |
| `-n -a '"\u00e9"'` | `"\u00e9"` | 0 |
| `-C -c .` (`{"a":1}`) | `ESC[1;39m{ESC[0m ESC[1;34m"a"ESC[0m ESC[1;39m:ESC[0m ESC[0;39m1ESC[0m ESC[1;39m}ESC[0m` (spaces added here for reading; the output has none; null is `0;90`) | 0 |
| `-n -c '[1,2]\|.[5]'`, `-c input_filename`, `-c '$__loc__'` | `null`, `"<stdin>"`, `{"file":"<top-level>","line":1}` | 0 |

### Exit codes

| Code | When |
|---|---|
| 0 | success; with `-e`, the last output was neither `false` nor `null` |
| 1 | with `-e`, the last output was `false` or `null` |
| 2 | usage error, or an input file or `-f` file cannot be opened |
| 3 | compile error in the program |
| 4 | with `-e`, no output was produced |
| 5 | a runtime error, an input parse error, or `halt_error` with no code |
| *n* | `halt_error(n)`, n truncated to an integer; for a negative n, 0 without `-e` and its absolute value with it |

### Environment and files

| Name | Effect, as measured |
|---|---|
| `JQ_COLORS` | colours for `-C`, colon-separated SGR codes in the order null:false:true:numbers:strings:arrays:objects:object keys. `JQ_COLORS=0;31` turns null red; an invalid value writes `Failed to set $JQ_COLORS` to stderr and keeps the defaults. |
| `NO_COLOR` | measured with output to a pipe: no colour either way, and `-C` still colours. It only changes the default when stdout is a terminal, which the headless port does not have. |
| `HOME` (and `USERPROFILE` on Windows) | `~/.jq`, when a file, is loaded as a library of definitions: `HOME=h jq -n hello` with `def hello: "hi";` in `h/.jq` prints `"hi"`. |
| `$ENV`, `env` | the process environment as an object. |

`JQ_LIBRARY_PATH`, `JQ_ORIGIN` and `JQ_BUILD_CONFIGURATION` appear as strings in the binary but were
not measured as environment variables; the module search path task measures them before relying
on them.
