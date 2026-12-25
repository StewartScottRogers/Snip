namespace Snip.Ripgrep;

/// <summary><c>snip search</c>'s section of <c>snip --ai-help</c>: the options it takes today and its exit codes.</summary>
internal static class RipgrepAiHelp
{
    /// <summary>The Markdown section.</summary>
    public const string Text = """
        ## snip search (ripgrep 16.0.0)

        Usage: `snip search [options] <pattern> [path]...` - rg's own options, output and exit codes.
        The pattern is a regular expression in the Rust regex crate's syntax, matched line by line
        unless `-U` is given, case-sensitive. Without a path it searches standard input when that is a file or pipe that is
        not empty, otherwise the working directory. Hidden files, binary files and files ignored by
        `.gitignore`, `.ignore` or `.rgignore` are skipped; a file named on the command line never is.
        Files are searched on several threads, so their order varies unless `--sort` is given.
        `RIPGREP_CONFIG_PATH` and `RIPGREP_THREADS` are read; `--no-config` skips the config file.

        Patterns:
        - `-e`, `--regexp <pattern>`: a pattern; repeatable. Every positional argument is then a path.
        - `-f`, `--file <file>`: read patterns from a file, one per line; `-` is standard input.
        - `-F`, `--fixed-strings`: patterns are literal text.
        - `-i`, `--ignore-case`; `-S`, `--smart-case`: ignore case, or do so unless a pattern has an uppercase letter; `-s` undoes both.
        - `-w`, `--word-regexp`; `-x`, `--line-regexp`: match whole words, or whole lines.
        - `-v`, `--invert-match`: search for lines that do not match.
        - `-P`, `--pcre2`; `--engine default|pcre2|auto`: PCRE2 syntax (look-around, backreferences), run by .NET's regular expressions.
        - `--no-unicode`, `--crlf`: ASCII-only classes, also with `-P`, until a later `--unicode`; `\r\n` ends a line,
          and is written after one that has no ending of its own.
        - `-U`, `--multiline`: a match may cross lines; `.` matches a line feed only with `--multiline-dotall` or `(?s)`. The file is
          read into memory whole, and one of more than 1,073,741,791 bytes is refused. `-c` then counts matches, not lines.
        - `--null-data`: a NUL byte ends a line, for input and output; no file counts as binary.

        Which files:
        - `-g`, `--glob <glob>`: search only files matching the glob, or with a leading `!` skip them; it
          overrides ignore files and hiddenness. Repeatable, the last match wins. `--iglob` ignores
          case, as `--glob-case-insensitive` makes every `-g` do.
        - `-t`, `--type <type>`; `-T`, `--type-not <type>`: search only, or skip, a file type; `--type-list`
          prints the types; `--type-add <type:glob>` and `--type-clear <type>` change them.
        - `-.`, `--hidden`: include hidden files and directories.
        - `--no-ignore`: ignore no files listed in ignore files; also `--no-ignore-dot`, `--no-ignore-exclude`,
          `--no-ignore-files`, `--no-ignore-global`, `--no-ignore-parent`, `--no-ignore-vcs` and `--no-require-git`.
        - `-u`, `-uu`, `-uuu`: `--no-ignore`, then also `--hidden`, then also `--binary`.
          The last flag wins, so a later `--ignore-vcs`, `--no-hidden` or `--no-binary`, say, undoes that part.
        - `--ignore-file <file>`, `--ignore-file-case-insensitive`: one more ignore file; ignore case in ignore files.
        - `-d`, `--max-depth <n>`; `--max-filesize <size>`; `-L`, `--follow`; `--one-file-system`.
        - `-a`, `--text`; `--binary`: search binary files as text, or as rg searches one that is named.
        - `--in <file>`, `--in0 <file>`: read paths from a file, one per line or NUL-separated; `-` is standard input.
        - `--sort`, `--sortr path|modified|accessed|created|none`: sort files, ascending or descending, on one thread.
        - `-j`, `--threads <n>`: how many threads search.

        What is read:
        - `-E`, `--encoding <label>`: the files' encoding; `auto` (the default) reads UTF-8 and any byte-order mark.
        - `-z`, `--search-zip`: search compressed files, through their decompression programs.
        - `--pre <command>`, `--pre-glob <glob>`: search each file's output from this command instead.
        - `-m`, `--max-count <n>`; `--max-bytes <size>`; `--stop-on-nonmatch`: stop a file's search early.

        What is printed:
        - `-n`, `--line-number`; `--column`; `-b`, `--byte-offset`; `-H`, `--with-filename`; `-I`, `--no-filename`; `--heading`.
        - `-A`, `-B`, `-C <n>`: lines after, before or around each match; `--passthru` prints every line.
        - `-o`, `--only-matching`; `--vimgrep`; `--trim`; `-M`, `--max-columns <n>`; `--max-columns-preview`.
        - `-r`, `--replace <text>`: print each match as this text; `$0` is the match, `$1`, `$name` and
          `${name}` a capture group (empty when there is none) and `$$` a dollar sign.
        - `--color never|auto|always|ansi`: colour the output; `auto` (the default) does on a terminal, unless `NO_COLOR` is
          set or `TERM` is `dumb`. `-p`, `--pretty`: `--color always --heading --line-number`.
        - `--colors <type>:<attribute>:<value>`: change one colour; repeatable. The type is `path`, `line`, `column`, `match` or
          `highlight`, as in `match:fg:green`, `highlight:bg:yellow`, `path:style:bold` and `match:none`.
        - `--hyperlink-format <format>`: while output is coloured, make each path a terminal hyperlink: `default`, `vscode` or
          another of rg's aliases, or a URL with `{path}`, `{line}`, `{column}`, `{host}` and `{wslprefix}`. The default is `none`.
        - `--hostname-bin <command>`: the program whose output fills `{host}`; otherwise the system's hostname does.
        - `-c`, `--count`; `--count-matches`; `--include-zero`; `-l`, `--files-with-matches`; `--files-without-match`.
        - `--files`: list the files that would be searched, and search nothing.
        - `--json`: one JSON message per line. `binary_offset` tells where the first NUL byte found is, or is null.
        - `-q`, `--quiet`; `--stats`; `-0`, `--null`; `--path-separator <byte>`.
        - At a terminal, each control character of a path is shown as U+FFFD; a pipe or a file gets the path as it is.
        - `--context-separator`, `--field-match-separator`, `--field-context-separator <text>`: escapes such as `\t` and `\x7F` work.
        - `--no-messages`, `--no-ignore-messages`: do not print errors about files, or about ignore files.
        - `--debug`: tell on standard error why each file is skipped, which ignore files are read, and how the options were resolved;
          `--trace` tells more. Standard output and the exit code stay the same. The last of the two wins.
        - `-h`, `--help`, `-V`, `--version`, `--generate <kind>`: rg's own texts, which name options not ported here.

        When it is printed:
        - Of one file, of standard input, and with `-j1` or `--sort`, matches are printed while the search goes on, and are not held in
          memory. With `tail -f log | snip search x`, a match is printed before more input is waited for.
        - To a pipe or file, matches of a file are written in blocks of 8 KiB. `--line-buffered` writes each line at once, as is done on a
          terminal; `--block-buffered` always writes blocks, also when standard input is waited for.
        - On several threads each file is printed whole when its search ends, `--line-buffered` or not. So is a file under `-U` whose
          matches may cross lines.

        What a pattern may be:
        - `--regex-size-limit <size>`: refuse patterns that rg would take more bytes for once compiled; a number, or one with `K`, `M` or `G`.
          The default is 100M. The size is worked out rather than measured, so close to the limit rg can decide otherwise.
          Not for `-P`. `--dfa-size-limit` and `--mmap` are accepted and change no results.
        - A pattern that names a NUL byte, as `a\x00`, needs `-a`; it is refused without.
        - Bytes that are not UTF-8 match nothing, also not `.` or `[^a]`, except with `--no-unicode`.

        Exit codes:
        - 0: something matched, and there was no error (with `-q`, whether or not there was one).
        - 1: nothing matched, or, on one thread, the program reading the output (as `head -1`) went
          before a matching file was printed whole, and the output is longer than 8 KiB or `--line-buffered`.
        - 2: an error: an invalid option or pattern, a path that cannot be read, or, without a path,
          no file left to search.

        Example: `snip search -t cs -n "TODO" src` finds TODO in the C# files below `src`, with line numbers.

        """;
}
