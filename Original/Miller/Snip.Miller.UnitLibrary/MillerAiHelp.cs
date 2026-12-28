using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.VerbWiring;

namespace Snip.Miller;

/// <summary><c>snip data</c>'s section of <c>snip --ai-help</c>: what it runs, its main flags, verbs and exit codes. The lists of verbs and formats come from their catalogues.</summary>
internal static class MillerAiHelp
{
    /// <summary>Writes the Markdown section.</summary>
    /// <param name="portedVerbNames">The verbs snip has ported.</param>
    /// <returns>The section.</returns>
    public static string Text(IEnumerable<string> portedVerbNames) => $"""
        ## snip data (Miller 6.24.0)

        Usage: `snip data [main flags] <verb> [verb flags] [then <verb> [verb flags] ...] [file]...` - mlr's own
        command line, output bytes and exit codes. With no file it reads standard input; `-n` reads none.
        A verb is required: a file name where the verb belongs is reported as an unknown verb. Verbs chain
        with `then`; main flags may also follow the chain after `--`. Output lines end in LF on every
        platform, as mlr's do.

        Main flags:
        - Formats: `--icsv --itsv --ijson --ijsonl --idkvp --inidx --ixtab --ipprint --imd --ibox --idcf --irecutils` (input),
          `--ocsv --otsv --ojson --ojsonl --odkvp --onidx --oxtab --opprint --omd --obox --odcf --orecutils` (output), `--csv`,
          `--tsv`, `--json`, `--box`, `--dkvpx`, `--dcf`, `--recutils`, `-i <format>`, `-o <format>`, `--io <format>`, and savers of two letters (`--c2j`, `--c2p`,
          `--t2j`, `--j2c`, ...; `u` is box: `--c2u`, `--u2j`). Default DKVP in and out.
        - Format names for `-i`: {Names(RecordReaderCatalogue.PortedFormatNames)}; for `-o`: {Names(RecordWriterCatalogue.PortedFormatNames)}.
        - Recutils input: a name repeated in a record becomes `name_2`, or with `--recutils-arrays` one array.
        - USV and ASV: `--iusv`, `--iasv` (input), `--ousv`, `--oasv` (output), `--usv`, `--asv` (both). Flags only: `-i`, `-o` and
          `--io` take neither name. `--iusvlite`, `--asvlite` and the rest with `lite` at the end mean the same.
        - Separators: `--fs --ifs --ofs --ps --ips --ops --rs --irs --ors` (names such as `comma`,
          `semicolon`, `tab`, `space`), `--ifs-regex`, `--ips-regex`, `--repifs`.
        - CSV/TSV: `--implicit-csv-header`/`--hi`, `--headerless-csv-output`/`--ho`, `-N`,
          `--allow-ragged-csv-input`, `--lazy-quotes`, `--csv-trim-leading-space`, `--quote-all`.
        - JSON: `--jvstack`, `--no-jvstack`, `--jlistwrap`, `--no-jlistwrap`, `--jvquoteall`.
        - PPRINT, XTAB, Markdown: `--barred`, `--barred-unicode`, `--barred-input`, `--right`,
          `--right-align-numeric`, `--xvright`, `--md-aligned`.
        - Fixed-width PPRINT input, whose names and values may hold spaces: `--fw`, or `--fixed spec` (`widths:4,5`,
          `left-align`, `left-align-multi-word` (what `--fw` means), `right-align`, `right-align-multi-word`).
        - Flatten: `--flatsep`, `--no-auto-flatten`, `--no-auto-unflatten`.
        - Compressed input: `--gzin`, `--zin`, `--bz2in` and `--zstdin`, for every file, standard input and `join`'s left file; without a flag a
          file whose name ends in `.gz`, `.z`, `.bz2` or `.zst` is decompressed. A zstd frame with a window over 512 MiB or one that
          needs a dictionary is refused.
          `file://path` reads `path`; `http://` and `https://` are refused, exit 2, since Snip never touches the network.
        - Input through a command: `--prepipe cmd` gives each file (or standard input, or `join`'s left file) to `cmd` as its standard
          input and reads what it writes; `--prepipex cmd` puts the file's name after `cmd`, quoted. Also `--prepipe-gunzip`,
          `--prepipe-zcat`, `--prepipe-zstdcat`, `--prepipe-bz2`. The command runs through `/bin/sh -c`, or `%COMSPEC% /c` on Windows
          (`sh -c` inside MSYS2). Its exit code is ignored. Once `head` is done a command is
          read for 10 seconds at most, then stopped. Under `cmd.exe`, `--prepipex` refuses a name that holds any of `%!&|<>^"`, exit 1.
        - Comments: `--pass-comments`, `--skip-comments`, `--pass-comments-with x`, `--skip-comments-with x`.
        - Other: `-n`, `--from file`, `--mfrom files --`, `--files file`, `-s file`, `--norc`, `--profile name`,
          `--tz`, `--seed`, `-S`, `-A`, `-O`, `--no-dedupe-field-names`, `--records-per-batch`.
        - Time zones: `--tz`, `TZ` and the DSL take IANA names such as `Asia/Tokyo` on Linux and macOS; on Windows only `UTC`
          is known, as in mlr.exe, unless `ZONEINFO` or `GOROOT` names a time-zone database (not in an MCP call). A `TZ` that
          names no zone is an error (exit 1).
        - `.mlrrc`: `MLRRC` (or `$HOME/.mlrrc`, then `./.mlrrc`) is read as mlr reads it; `MLRRC=__none__`
          reads none.
        - `--ofmt fmt` (`--ofmte n`, `--ofmtf n`, `--ofmtg n` for `%.ne`, `%.nf`, `%.ng`), or `MLR_OFMT` without it, formats every float, those
          read unchanged from the input too, wherever it becomes text: `--ofmt %.3f`. Ints and strings stay. In JSON a float whose text
          would not be a number is written unformatted, and so is every float in YAML. The format, a width and a precision are at most 1100.
        - Colour: at a terminal names are bold and underlined, and the output elsewhere is plain. `-C` (`--always-color`) colours everywhere, files
          written by `tee`, `split`, redirects and `-I` and maps turned into text included; `-M` (`--no-color`) nowhere; the last one counts, also
          among a verb's flags. Without either, `NO_COLOR` or `MLR_NO_COLOR` is as `-M`, else `MLR_ALWAYS_COLOR` as `-C` (not in the .NET API and
          the MCP server). `--key-color`, `--value-color` and `--help-color`, or `MLR_KEY_COLOR`, `MLR_VALUE_COLOR` and `MLR_HELP_COLOR`, take
          names and codes joined by `-`: `red`, `bold-170`, `plain`. NIDX and YAML are never coloured. For output another program reads, leave `-C` out.
        - `--no-shell`, or `MLR_NO_SHELL` set to `1`, `true` or `yes`, starts no program for the whole run: `system` and
          `exec` give `(error)`, and `| command`, `tee -p` and `--prepipe` end with exit 1. The DSL cannot undo it.
        - `-x`, or `MLR_FAIL_ON_DATA_ERROR` set, before the verb: ends with exit 1 at the first record with a field that holds an error, instead of
          writing `(error)`, and names its place and field, and for most functions the reason. Not for `tee`, `split` and redirects.
        - Information: `--version`, `--bare-version`, `-h`/`--help`, `snip data help`, `snip data version`,
          `snip data <verb> --help`, `--list-color-names`, `--list-color-codes`. Lists: `-l` (verbs), `-f` (DSL
          functions), `-k` (DSL keywords). Usages of all: `-L`, `-F`, `-K`, and `-g` (main flags), which stops with
          exit 2 at the first flag not yet ported.
        - `snip data help <topic>`: `topics` (Miller's whole list), `verb <name>...`, `function <name>...`,
          `keyword <name>...`, `flag <name>...` (with its dashes), `list-function-classes`, `list-functions-in-class <class>...`,
          `usage-functions-by-class`, `basic-examples`, `file-formats`, `mlrrc`, `type-arithmetic-info`,
          `type-arithmetic-info-extended`, `list-separator-aliases`, `list-separator-regex-aliases`, `flags` (as `-g`) and its
          sections (`csv/tsv-only-flags`, `separator-flags`, ...; `topics` names them), which stop as `-g` does.
        - `snip data help <name>...` prints the help of every main flag (with its dashes), verb, function and keyword of exactly that name;
          `snip data help find <text>...` of each with the text in its name, not in its description. Both mind upper and lower case, and stop
          with exit 2 at a main flag not yet ported. A name not found is a message on standard output, exit 0. After flags alone, `find` also says
          "No help found", as mlr does.
        - Wildcards on Windows: outside MSYS2 and Git Bash (`MSYSTEM` unset) snip itself, as mlr.exe, turns every argument that is a pattern of `*`, `?` or
          `[a-z]` into the names it matches, quoted or not, and an expression or separator too. Letter case counts, hidden files match, and a pattern without a match stays.
          `'...'` holds one argument also in `cmd.exe`. Not in the .NET API and the MCP server, where a pattern is a file name.
        - In place: `-I` replaces each named file with the output of its own run (`NR`, `FILENUM` and `@` variables start anew), print text and passed
          comments included; standard output gets only `put -v` trees and what `tee`, `emit` or `fmtnum` sends there. A run that fails keeps its
          file as it was and stops, exit 1; files before it stay rewritten. `.gz` and `.z` files are compressed again. Refused: no file, `-n`, `--prepipe`,
          `.bz2`, `.zst`, `file://`, folders, JSON that is not UTF-8, and a verb that writes the file itself. A link is replaced by a file.
        - `--nr-progress-mod <n>` writes `NR=... FNR=... FILENAME=...` to standard error for every nth record read, none for `seqgen` or `-n`.
          `--time` ends a run that succeeded with a standard error line: the seconds, then the command line.
        - `--load <file>`, `--mload <file>... --` and `--no-auto-unsparsify` are accepted and do nothing, as in mlr: no file is read.
        - `--errors-json`, or `MLR_ERRORS_JSON` set to `1`, `true` or `yes`, writes a command-line error to standard error as a JSON object:
          `error`, `kind` (`unknown-verb`, `unknown-flag`, `verb-option-error`, `dsl-parse-error` or `generic`), and where they apply
          `token`, `verb`, `hint` and `did_you_mean`. A verb's usage and `cannot parse DSL expression.` still come first as text.
          Errors while records are read stay text.
        - `snip data help ... --as-json`, or `MLR_HELP_JSON` set to `1`, `true` or `yes`, prints JSON, as mlr does: with no topic
          the whole catalogue of verbs, functions, flags and keywords (about 300 KB); `verb`, `function`, `flag` or `keyword`
          with names gives those entries (`[]` for unknown ones); `snip data help --as-json --index` gives name and summary
          of everything; another topic exits 1. The catalogue is mlr's, so it also lists what is not yet ported.
        - Not yet ported (exit 2, "not yet ported from Miller"): `snip data help auxents` and `snip data help terminals`.

        Verbs ported: {string.Join(", ", MillerVerbCatalogue.MillerVerbNames.Intersect(portedVerbNames))}.

        `put` and `filter` run Miller's DSL, with `-f`, `-e`, `-s`, `-q`, `-x`, `-v`, `-S`, `-w`, `-z` and redirects
        `> >> |` to files and commands.

        Examples:
        - `snip data --icsv --ojson cat in.csv`
        - `snip data --icsv --opprint head -n 1 then put '$c=$a+$b' in.csv`
        - `snip data --c2p sort -nr x then head -n 3 in.csv`
        - `snip data -I --csv sort -f a one.csv two.csv` (rewrites both files)

        Exit codes:
        - 0: success (also no records out, help and version).
        - 1: every error mlr reports, as `mlr: ...` or `mlr <verb>: ...` on standard error: an unknown flag
          or verb, a bad flag value, a DSL parse or runtime error, an input that cannot be opened (the
          operating system's text) or is malformed; on Windows also when the program reading the output
          (as `head -1`) of records went before the end; for help that is 0.
        - 2: a part of Miller not yet ported; or where mlr itself panics (`head -n` with no value).
        - 141: on Linux and macOS, the program reading the output went before the end.
        """;

    private static string Names(IEnumerable<string> formatNames) =>
        string.Join(", ", formatNames.Order(StringComparer.Ordinal).Select(name => $"`{name}`"));
}
