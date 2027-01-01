namespace Snip.Jq;

/// <summary><c>snip json</c>'s section of <c>snip --ai-help</c>: the options it takes and its exit codes.</summary>
internal static class JqAiHelp
{
    /// <summary>The Markdown section.</summary>
    public const string Text = """
        ## snip json (jq 1.8.2)

        Usage: `snip json [options] <filter> [file]...` - jq's own language, options, output and exit
        codes, as jq runs with standard input and output not a terminal. With no file, or `-`, it reads
        standard input; with no filter the filter is `.`. On Windows output and messages end lines in
        CR LF unless `-b` is given, as the Windows jq build does; elsewhere LF.

        Options:
        - Input: `-n`, `--null-input` (run once on `null`; `input`/`inputs` still read); `-R`,
          `--raw-input` (each line a string); `-s`, `--slurp` (all inputs as one array, or one string
          with `-R`); `--stream`, `--stream-errors`; `--seq` (application/json-seq).
        - Output: `-c`, `--compact-output`; `--tab`; `--indent n` (-1 to 7); `-r`, `--raw-output`;
          `-j`, `--join-output`; `--raw-output0`; `-a`, `--ascii-output`; `-S`, `--sort-keys`;
          `-C`, `--color-output` (colours from `JQ_COLORS`); `-M`, `--monochrome-output`;
          `--unbuffered`; `-b`, `--binary`.
        - Program and variables: `-f`, `--from-file file`; `-L dir`, `-Ldir`, `--library-path dir`
          (modules for `import`/`include`; default `~/.jq`, `$ORIGIN/../lib/jq`, `$ORIGIN/../lib`);
          `--arg name value`; `--argjson name json`; `--slurpfile name file`; `--rawfile name file`;
          `--args` and `--jsonargs` (the remaining operands are `$ARGS.positional`).
        - `-e`, `--exit-status`: the exit code follows the last output.
        - `-h`, `--help`; `-V`, `--version`; `--build-configuration`; `--` ends the options.
        - Environment: `JQ_COLORS`; `HOME` (and on Windows `USERPROFILE`) for `~/.jq`; `env` and `$ENV`.

        - `snip json --run-tests [--skip 1] [--take 1] [<file>]...`: jq's test runner, over test files
          or standard input: blocks of a program, its input and its expected outputs, or `%%FAIL`, a
          program and its compile error. Exit 0 when all pass, 1 when one fails or a file cannot be
          opened, 2 when the skip passes the end. Only `-L` and `-b` before it change anything; arguments after it are
          the runner's. The closing `Test jq...` headings are jq's; no test of Snip runs under them.

        Not yet ported (exit 2, "not yet ported from jq"): `--debug-dump-disasm` and `--debug-trace`.

        Exit codes:
        - 0: success; with `-e`, the last output was neither `false` nor `null`.
        - 1: with `-e`, the last output was `false` or `null`.
        - 2: a usage error, or an input file, `-f` file or argument file could not be opened;
          on Windows also when the program reading the output (as `head -1`) went before the end.
        - 3: the program does not compile (`jq: error: ...`, `jq: 1 compile error`).
        - 4: with `-e`, there was no output.
        - 5: a runtime error (`jq: error (at <stdin>:0): ...`), an input parse error, or `halt_error`.
        - n: `halt_error(n)`; for a negative n, 0, or with `-e` its absolute value.
        - 134, on Windows -1073740791: the program recursed too deep (`jq: error: cannot allocate memory`).
        - 141: on Linux and macOS, the program reading the output went before the end.
        """;
}
