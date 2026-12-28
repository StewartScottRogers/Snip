namespace Snip.Bat;

/// <summary><c>snip view</c>'s section of <c>snip --ai-help</c>: the options it takes today and its exit codes.</summary>
internal static class BatAiHelp
{
    /// <summary>The Markdown section.</summary>
    public const string Text = """
        ## snip view (bat 0.27.0)

        Usage: `snip view [options] [file]...` - bat's own options, output and exit codes. With no file,
        or `-`, it reads standard input and prints each line as it arrives. Piped or redirected, each file is written as it is, byte for byte.
        The .NET API and the MCP server give text, where bytes that are not UTF-8 read as U+FFFD.
        On Windows the command expands `*`, `?`, `[a-z]` and `**` itself, unless they are in double quotes; the API and the MCP server take them as names.
        At a terminal the default is a pager (`less -R -F -K`), colour (unless `NO_COLOR` is set), a grid with line
        numbers and a header, and wrapped lines; `-pp` prints plain text with no pager, in colour. Control characters in
        a file reach the terminal, except with `-A` or `--sanitize=auto`.
        Options also come from the config file for every user (`C:\ProgramData\bat\config` on Windows, else `/etc/bat/config`),
        then the user's (`--config-file` prints its path), or from `BAT_OPTS` in place of both, and from the
        `BAT_STYLE`, `BAT_TABS`, `BAT_WIDTH` and `BAT_THEME` variables; the command line wins.

        Options:
        - `-A`, `--show-all`: draw non-printable characters (`␊` for a line feed, a tab after one character as `├─┤`);
          `--nonprintable-notation <unicode|caret>`; `--binary <no-printing|as-text>`.
        - `-n`, `--number` and `-b`, `--number-nonblank`: number the lines; piped too, but then only from the command line, not from a config file or `BAT_OPTS`.
        - `--decorations <auto|never|always>`: `always` draws the `--style` components when piped.
        - `--style <components>`: `default`, `full`, `plain`, `auto`, `changes` (Git change markers),
          `header`, `header-filename`, `header-filesize`, `grid`, `rule`, `numbers`, `snip`; a list
          of names with a plus or minus sign before each changes the one before it. `-p`, `--plain` is `--style=plain`.
        - `--terminal-width <width>`: the width decorations and wrapping use, or with a plus or minus sign how much
          more or less than the default (the terminal's; when piped 80, and 79 on Windows); `--wrap <auto|never|character|word>`, `-S`, `--chop-long-lines`.
        - `--tabs <T>`: tab width once decorations or a pager are on (default 4; tabs pass through otherwise).
        - `-r`, `--line-range <N:M>` (repeatable; also `N:`, `:M`, `N:+C`, `N::C`, and `--line-range=-5:` for the last 5 lines):
          print only these lines. `-d`, `--diff` with `--diff-context <N>`: only lines changed
          against the Git index, with N lines around them.
        - `-s`, `--squeeze-blank` and `--squeeze-limit <N>`: squeeze runs of empty lines.
        - `-E`, `--quiet-empty`: print nothing for an empty input.
        - `--strip-ansi <never|always|auto>`, `--sanitize <never|always|auto>`: escape sequences in content.
        - `-l`, `--language`, `-m`, `--map-syntax <glob:syntax>`, `--ignored-suffix`,
          `--fallback-syntax`, `--file-name <name>` (the name a header shows, one per file).
        - `-L`, `--list-languages`: `Name:ext,ext` lines, or once decorations or colour are on (`-n`, `--decorations=always`,
          `--color=always`) a table wrapped to `--terminal-width`.
        - `--list-themes`; `--theme`, `--theme-dark`, `--theme-light`.
          `--theme=auto` (the default) asks the terminal whether its background is dark or light when standard output is
          one; `--theme=auto:always` asks even when the output is piped. With no answer within a second it is dark.
        - `-f`, `--force-colorization`, or `--color=always` (colour only, no decorations): syntax highlighting in the
          theme's colours, 24-bit when `COLORTERM` is `truecolor` or `24bit` and 8-bit otherwise;
          `--italic-text <always|never>`; `-H`, `--highlight-line <N:M>` marks lines, only in colour.
          `--help` and `--list-themes` are coloured too at a terminal and under `--color=always`. Text of a syntax Snip does
          not bundle (such as INI and F#) has the plain text colour.
        - `-V`, `--version`; `-h` and `--help`; `--completion <bash|fish|zsh|ps1>`;
          `--config-file`, `--config-dir`, `--cache-dir` print a path.
        - `--paging=always` sends the output through a pager: `--pager <command>`, else `BAT_PAGER`, else `PAGER`, else less.
          `--paging=auto` (the default) pages at a
          terminal only; `--paging=never`, `-P` and a later `-pp` page nothing. `--help` and `-h` are paged unless
          `--paging=never` or `-P` is given. A pager that is not found gives a warning and the text is printed unpaged.
        - `--pager=builtin`: bat's own pager. At a terminal it shows the text until `q` or Ctrl+C, with less's usual keys (arrows, `j`,
          `k`, `d`, `u`, space, `g`, `G`, Home, End, `/`, `?`, `n`, `p`) and then exits 0, whatever input failed. Elsewhere nothing
          is printed. It needs a user at the keyboard: do not use it from a script.
        - `--set-terminal-title`: when the output is paged, first set the terminal title to `bat: ` and the input names.
        - `-u`, `--unbuffered`: print pieces of a line of standard input as they arrive; no line numbers.
        - `--diagnostic`: a Markdown report of the system, the environment variables bat reads (with their values), the config
          file and the pager, for a bug report; read it before you share it.
        - `--acknowledgements`: the licence notices of bat and of the syntaxes and themes Snip bundles.
        - `--generate-config-file`: write a config file of commented examples; asks on standard input before it replaces one.
        - `snip view cache --build`: read your own `.sublime-syntax` and `.tmTheme` files from `syntaxes` and `themes` in the config
          directory (`--source <dir>` for another one) and keep them in `snip-assets.bin` in the cache directory (`--target <dir>`).
          `-l`, `--list-languages`, `--theme` and `--list-themes` then find them. `--blank` leaves the built-in ones out. Build again
          after changing a file. With such files and no cache yet, any run builds it by itself and says so on stderr.
          `--no-custom-assets` uses the built-in ones only and builds nothing.
        - `snip view cache --clear`: delete `snip-assets.bin`, and nothing else, from the cache directory (`--target <dir>`); bat's own
          cache files are never read, written or deleted. `snip view cache` alone, `-h` or `--help` print its help.
        - Where the working directory has a file or folder named `cache`, there is no `cache` subcommand, as in bat: `cache` is then
          a FILE, and `snip view cache --clear` is an error. Run the subcommand from another directory.

        Not yet ported (exit 2, "not yet ported from bat"): `snip view cache --build --acknowledgements`.

        Exit codes:
        - 0: every input printed.
        - 1: an input could not be read (`[bat error]: 'x': ...` on stderr; the other inputs still
          print), an unknown `-l` language, a bad `-r`, `-H` or `--map-syntax` value,
          a pager that is refused (`bat`, `snip`) or cannot be parsed, a config file or cache that cannot be written, a custom syntax that cannot be read,
          or a cache that another version of Snip built.
        - 2: the command line is not valid (clap's error and usage), or asks for what is not yet ported.
        """;
}
