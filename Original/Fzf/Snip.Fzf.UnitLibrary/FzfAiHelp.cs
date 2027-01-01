namespace Snip.Fzf;

/// <summary><c>snip fuzzy</c>'s section of <c>snip --ai-help</c>: its modes, options and exit codes.</summary>
internal static class FzfAiHelp
{
    /// <summary>The Markdown section.</summary>
    public const string Text = """
        ## snip fuzzy (fzf 0.76.0)

        Usage: `COMMAND | snip fuzzy [options]` or `snip fuzzy [options]` - fzf's own options, output and exit codes.
        **Scripts and agents: use `-f`/`--filter QUERY`**, e.g. `printf 'a\nb\n' | snip fuzzy -f a`: it reads candidates from
        standard input, prints the matching lines best first and exits, with no terminal.
        Without `-f` it is fzf's interactive finder: a person types a query on the terminal and picks; Enter prints the
        selection, Esc or Ctrl-C aborts. Candidates come from standard input when it is not a terminal, else from the shell
        command in `FZF_DEFAULT_COMMAND`, else from walking the current directory (`--walker`, `--walker-root`, `--walker-skip`).
        Without a terminal (the .NET API and the MCP server never have one) it prints fzf's error and exits 2, unless
        `-1`/`--select-1` or `-0`/`--exit-0` settles the outcome first. Options are read from
        `FZF_DEFAULT_OPTS_FILE` and `FZF_DEFAULT_OPTS` before the command line.
        With `-f` candidates come from the same places. The .NET API and the MCP server take a left-out standard input as a
        terminal, so there `-f` matches the files of the working folder; an empty text is empty piped input and matches nothing.
        `--bind 'start:reload:COMMAND'` reads the output of a shell command in
        place of all of them; under `-f` placeholders such as `{q}` in it are not replaced.

        Query syntax (extended search): space-separated terms must all match; `|` between terms means OR;
        `'term` exact, `^term` prefix, `term$` suffix, `!term` inverse. Smart case: a query with an
        uppercase letter is case-sensitive.

        Options that change the output:
        - `-f`, `--filter <query>`: filter mode, no terminal needed.
        - `-e`, `--exact`: exact rather than fuzzy terms. `+x`, `--no-extended`: no query syntax.
        - `-i`, `--ignore-case`; `+i`, `--no-ignore-case`; `--smart-case` (default).
        - `--literal`: do not normalize latin letters with accents.
        - `--scheme <default|path|history>`: scoring scheme; also resets the tiebreak.
        - `--algo <v1|v2>`: fuzzy matching algorithm; `v2` (default) finds the best match, `v1` the first.
        - `-n`, `--nth <ranges>`: match only these fields. `--with-nth <ranges>`: show only these fields.
          `--accept-nth <ranges>`: print only these fields. `-d`, `--delimiter <str>`: field delimiter
          (default: AWK-style whitespace). `--with-nth` and `--accept-nth` also take a template such as
          `{n}: {1} - {3..}`: `{1}` is a field without its delimiter, `{n}` the line's position from 0.
        - `+s`, `--no-sort`: keep input order; under `-f` without `--tac` or `--sync`, each match is printed as soon as its line has been read, so an input that never ends works.
          `--tiebreak <length|chunk|pathname|begin|end|index>`, or several of these with commas between them.
        - `--tac`: reverse input order. `--tail <n>`: keep only the last n input lines (ignored by `-f --no-sort` without `--tac` or `--sync`).
        - `--header-lines <n>`: the first n lines are a header, not candidates.
        - `--read0` / `--print0`: NUL-separated input / output. `--print-query`: print the query first.
        - `--ansi`: strip ANSI colour codes before matching.
        - `--bench <duration>` (such as `500ms` or `3s`), with `-f`: reads all candidates, searches them again and again for that long and
          prints one line of timings in place of the matches, exit 0. There is no upper limit: it runs as long as asked unless cancelled.
        - `--threads <n>`: the most threads that match under `-f`, never more than the processors; the matches are the same. Without it, one.
        - `--version`, `--help`, `--man`: fzf's version line, help text and manual page source (roff,
          starting `.ig`; snip never pipes it to `man`); the last of these wins.
        - `--bash`, `--zsh`, `--fish`, `--nushell`: print fzf's key bindings and completion script for that
          shell, byte for byte as fzf 0.76.0 prints it (the script calls `fzf`, not `snip fuzzy`), exit 0.
          They join the last-wins rule of `--version`/`--help`/`--man`, and win over `-f`.
        Interactive options (`--height`, `--layout`, `--bind`, `--preview`, `-m`/`--multi`, `-q`/`--query`, `--history`,
        `--expect`, `--color` and the rest) work as in fzf; `--ambidouble` (`--no-ambidouble`) draws characters of ambiguous width two columns wide, and `--tty-default <device>` or
        `--no-tty-default` choose the finder's terminal on Linux and macOS; under `-f` interactive options are checked and ignored, except `start:reload`, `--with-shell`, `--walker`, `--walker-root` and `--walker-skip`.
        Not supported: `--listen` and `--listen-unsafe` exit 2 in the interactive finder, because snip never opens a network port.
        On Linux and macOS, inside tmux or Zellij (`TMUX` or `ZELLIJ` set), `--tmux`/`--popup` given after any `--height` open the
        finder in a popup: `snip` runs `tmux` or `zellij` and itself again inside it. A tmux popup is used where fzf opens a
        floating pane (tmux 3.7 or above), and in a popup `change-border-label` and `toggle-zoom` leave the native border as it is.
        On Windows the finder draws in the current terminal.

        Exit codes: 0 at least one match, 1 no match, 2 an error (the message on stderr, no prefix),
        130 the finder was aborted; `become` gives its command's exit code.
        """;
}
