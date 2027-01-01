namespace Snip.Csvkit;

/// <summary><c>snip csv</c>'s section of <c>snip --ai-help</c>: every csvkit tool, its options and the exit codes.</summary>
internal static class CsvkitAiHelp
{
    /// <summary>The Markdown section.</summary>
    public const string Text = """
        ## snip csv (csvkit 2.2.0)

        Usage: `snip csv <tool> [arguments]` - the first operand is the csvkit executable's own name
        (`csvcut`, not `cut`) and the rest are that tool's own arguments, output and exit codes:
        `snip csv csvcut -c 1,3 data.csv` behaves as `csvcut -c 1,3 data.csv`. Messages name the tool
        (`csvcut: error: ...`). With no `FILE`, or `-`, a tool reads standard input; through the .NET API and the MCP server, a
        left-out standard input counts as a terminal, so a tool with no `FILE` answers as at a terminal where nothing is typed. No tool, or a name
        that is not a csvkit tool: a usage line naming the tools on standard error, exit 2.

        Tools:
        - `csvclean`: report and fix common errors. `--length-mismatch`, `--empty-columns`,
          `-a`/`--enable-all-checks`, `--omit-error-rows`, `--label LABEL`, `--header-normalize-space`,
          `--join-short-rows`, `--separator`, `--fill-short-rows`, `--fillvalue`. Exits 1 when it found an error.
        - `csvcut`: select columns. `-n`/`--names`, `-c`/`--columns`, `-C`/`--not-columns`,
          `-x`/`--delete-empty-rows`.
        - `csvformat`: write another CSV dialect. `-E`/`--skip-header`, `-D`/`--out-delimiter`,
          `-T`/`--out-tabs`, `-A`/`--out-asv`, `-Q`/`--out-quotechar`, `-U`/`--out-quoting`,
          `-B`/`--out-no-doublequote`, `-P`/`--out-escapechar`, `-M`/`--out-lineterminator`.
        - `csvgrep`: filter rows by column values. `-n`/`--names`, `-c`/`--columns` (required),
          `-m`/`--match`, `-r`/`--regex`, `-f`/`--file`, `-i`/`--invert-match`, `-a`/`--any-match`.
        - `csvjoin`: SQL-like join of `FILE ...`. `-c`/`--columns`, `--outer`, `--left`, `--right`.
        - `csvjson`: CSV to JSON or GeoJSON. `-i`/`--indent`, `-k`/`--key`, `--lat`, `--lon`, `--type`,
          `--geometry`, `--crs`, `--no-bbox`, `--stream`.
        - `csvlook`: a Markdown-compatible fixed-width table. `--max-rows`, `--max-columns`,
          `--max-column-width`, `--max-precision`, `--no-number-ellipsis`.
        - `csvsort`: sort rows. `-n`/`--names`, `-c`/`--columns`, `-r`/`--reverse`, `-i`/`--ignore-case`.
        - `csvstack`: stack rows of `FILE ...`. `-g`/`--groups`, `-n`/`--group-name`, `--filenames`.
        - `csvstat`: statistics per column. `--csv`, `--json`, `-i`/`--indent`, `-n`/`--names`,
          `-c`/`--columns`, one of `--type`, `--nulls`, `--non-nulls`, `--unique`, `--min`, `--max`, `--sum`,
          `--mean`, `--median`, `--stdev`, `--len`, `--max-precision`, `--freq`, `--count`; `--freq-count`,
          `--decimal-format` (default `%.3f`), `-G`/`--no-grouping-separator`.
        - `in2csv`: convert to CSV. `-f`/`--format` (`csv`, `dbf`, `fixed`, `geojson`, `json`, `ndjson`, `xls` of
          Excel 5.0 and later, `xlsx`), `-s`/`--schema`, `-k`/`--key`, `-n`/`--names`,
          `--sheet`, `--write-sheets`, `--use-sheet-names`, `--reset-dimensions`, `--encoding-xls`.
        - `csvsql`: print `CREATE TABLE` for `FILE ...`, load them into a database, or query them with SQL.
          `-i`/`--dialect`, `--db URL`, `--query` (SQL or a file of it; repeatable, the last result is printed;
          without `--db` it runs in memory on the files), `--insert`, `--prefix`, `--before-insert`, `--after-insert`,
          `--sql-delimiter`, `--tables`, `--no-constraints`, `--unique-constraint`, `--no-create`,
          `--create-if-not-exists`, `--overwrite`, `--db-schema`, `--chunk-size`, `--min-col-len`,
          `--col-len-multiplier`, `--engine-option NAME VALUE`.
        - `sql2csv`: run one SQL query on a database and print its rows as CSV. `--db URL` (default an empty
          database in memory), `--query` (else `FILE` or standard input holds the SQL), `-e`/`--encoding`,
          `-H`/`--no-header-row`, `--engine-option NAME VALUE`, `--execution-option NAME VALUE`. It never commits: rows it
          inserts, updates or deletes are undone, but a CREATE or DROP stays, as in csvkit.
        - `csvpy`: load `FILE` as a CSV reader, a `--dict` reader or an `--agate` table, reporting its errors. Snip has no
          Python shell, so a file that loads ends in a message saying so and exit 1. `--no-number-ellipsis`.

        Databases (`--db`): only sqlite works, `sqlite:///relative.db`, `sqlite:////absolute.db` (Windows:
        `sqlite:///C:/dir/x.db`) or `sqlite://` in memory; any other database ends in exit 1. A file that does not exist is
        created. csvsql commits once, after its last query, so a run that fails keeps no rows it inserted. As in csvkit, a
        table created or dropped before the first row went in stays so: `--overwrite` CAN LOSE THE FIRST TABLE'S OLD ROWS when
        a later step fails. Back the file up first. A write runs the table's triggers.
        Through the MCP server database files can be read but are never created or changed.

        On Windows only, as csvkit does there, every argument has `~`, `%NAME%`, `$NAME` and `${NAME}` expanded, then is
        replaced by the paths it matches as a wildcard (`*`, `?`, `[...]`, `**`); one that matches nothing is kept.
        Text in single quotes keeps its `%` and `$`. Elsewhere the shell expands arguments.

        Common options (a tool may drop some): `-d`/`--delimiter`, `-t`/`--tabs`, `-q`/`--quotechar`,
        `-u`/`--quoting`, `-b`/`--no-doublequote`, `-p`/`--escapechar`, `-z`/`--maxfieldsize`,
        `-e`/`--encoding` (default the whole of `PYTHONIOENCODING`, so
        `utf-8:replace` or an empty value is an unknown encoding, else `utf-8-sig`; it decodes files and piped standard input, while input given as text, as
        through the MCP server, is taken as it is), `-L`/`--locale`, `-S`/`--skipinitialspace`,
        `--blanks`, `--null-value`, `--date-format`, `--datetime-format`, `--no-leading-zeroes`,
        `-H`/`--no-header-row`, `-K`/`--skip-lines`, `-v`/`--verbose`, `-l`/`--linenumbers`, `--add-bom`, `--zero`,
        `-V`/`--version` (`<tool> 2.2.0`), `-h`/`--help`. The tools that infer types (csvjoin, csvjson, csvlook,
        csvsort, csvstat, in2csv, csvsql, csvpy) add `-y`/`--snifflimit` and `-I`/`--no-inference`. Column lists take names,
        1-based indices (0-based with `--zero`) and ranges (`3-5`). Long options may be abbreviated to a unique prefix.

        Exit codes:
        - 0: success, `-h`, `-V` and `-n` listings.
        - 1: an error ended the run (`<ExceptionType>: <message>` on standard error, a full traceback with `-v`),
          or csvclean found an error.
        - 2: an argument error (`usage: <tool> ...` then `<tool>: error: ...`), no tool or an unknown tool.
        """;
}
