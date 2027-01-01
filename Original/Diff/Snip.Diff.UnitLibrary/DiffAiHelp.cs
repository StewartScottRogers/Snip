namespace Snip.Diff;

/// <summary>The <c>snip --ai-help diff</c> section.</summary>
internal static class DiffAiHelp
{
    /// <summary>Gets the Markdown.</summary>
    public static string Text { get; } = """
        ## snip diff (GNU diff 3.12)

        `snip diff [OPTION]... OLD NEW` compares two files or two directories and writes what GNU diff writes. It writes no file.

        - No option, or `--normal`: the normal format (`2c2`, then `<` and `>` lines).
        - `-u`, `-U NUM`, `--unified[=NUM]`: the unified format; `-c`, `-C NUM`, `--context[=NUM]`: the context format; with 3 or
          NUM lines of context (`-NUM` gives it too).
        - `-e`, `--ed`: an ed script. `-f`, `--forward-ed`: the same in order. `-n`, `--rcs`: the RCS format.
        - `-y`, `--side-by-side`: both files in two columns, marked `|` changed, `<` deleted, `>` added. `-W NUM`, `--width=NUM`:
          the width, 130 by default, at most 1000000. `--left-column`: write a common line once. `--suppress-common-lines`.
        - `-p`, `--show-c-function`: head each hunk with its C function. `-F RE`, `--show-function-line=RE`: with the line RE matches.
        - `-r`, `--recursive`: compare the directories found in the directories too.
        - `-q`, `--brief`: say only that files differ. `-s`, `--report-identical-files`: say when they are the same.
        - `-N`, `--new-file`: compare a file that is not there as an empty one. `-P`, `--unidirectional-new-file`: only a first one.
        - `-x PAT`, `--exclude=PAT`: leave out names in directories that match PAT. `-X FILE`, `--exclude-from=FILE`: PAT per line.
        - `-S FILE`, `--starting-file=FILE`: start a directory comparison at that name. `--ignore-file-name-case`,
          `--no-ignore-file-name-case`: whether names that differ in case are the same.
        - `--from-file=FILE`: compare FILE to every operand. `--to-file=FILE`: every operand to FILE.
        - `--no-dereference`: compare symbolic links by the words they hold, not the files they lead to. Standard input beside a
          link ends with exit code 2.
        - `-l`, `--paginate`: pass each comparison's output through `/usr/bin/pr`, headed by its command line. Windows has none, so
          there a run with something to paginate ends with exit code 2. The MCP server refuses it: it starts a program.
        - `-L LABEL`, `--label=LABEL`: the name to show for a file, once for each.
        - `-i`, `--ignore-case`: ignore the case of letters. `-w`, `--ignore-all-space`: ignore white space.
        - `-b`, `--ignore-space-change`: ignore how much white space. `-Z`, `--ignore-trailing-space`: at line ends.
        - `-E`, `--ignore-tab-expansion`: tabs or spaces. `--strip-trailing-cr`: a CR before a newline.
        - `-B`, `--ignore-blank-lines`: ignore changes of empty lines. `-I RE`, `--ignore-matching-lines=RE`: of lines RE matches.
          RE is a basic regular expression, as grep reads it.
        - `-t`, `--expand-tabs`: write tabs as spaces. `-T`, `--initial-tab`: put a tab before each line. `--tabsize=NUM`.
          `--suppress-blank-empty`: no white space before an empty line.
        - `-d`, `--minimal`: take longer to find fewer changes. `--horizon-lines=NUM`. `--binary`: accepted.
        - `-a`, `--text`: compare binary files line by line.
        - `-D NAME`, `--ifdef=NAME`: both files merged, what differs inside `#ifdef NAME` lines.
        - `--old-group-format=GFMT`, `--new-group-format`, `--changed-group-format`, `--unchanged-group-format`: write both files as
          groups of lines. In GFMT `%<`, `%>` and `%=` are the first file's, the second's and the common lines; `%(A=B?T:E)`,
          `%dn` and the other numbers, `%c'C'` and `%%` as GNU diff's manual has them.
        - `--line-format=LFMT`, `--old-line-format`, `--new-line-format`, `--unchanged-line-format`: how each of those lines is
          written: `%L` the line, `%l` without its newline, `%dn` its number.
        - A format's widths and precisions add up to at most 1000000. Through the API and the MCP server a run that pads to more
          than 100000000 columns in all ends with exit code 2. These options compare two files, not two folders.
        - `--color[=never|always|auto]`: colour the normal, context, unified and side by side formats; `auto`, which `--color`
          alone means, only on a terminal. `--palette=PALETTE`: the colours, `rs=0:hd=1:ad=32:de=31:ln=36` by default.
        - `--`: what follows is an operand.
        - `-` as an operand is standard input. A directory beside a file means the file of that name in it.
        - `--help`: the options taken. `-v`, `--version`: one line, "snip diff, following GNU diff 3.12". Both exit 0.
        - Exit codes: 0 the same, 1 different, 2 trouble (also an option not yet ported).
        - Files with a NUL byte near their start are binary unless `-a`: only whether they differ is said.
        - Not yet ported: `--speed-large-files` (`-H`).

        Examples:

        ```
        snip diff old.txt new.txt
        snip diff -u old.txt new.txt
        snip diff -c -p old.c new.c
        snip diff -y -W 80 --suppress-common-lines old.txt new.txt
        snip diff -uB -I "^#" old.conf new.conf
        snip diff --color=always -u old.txt new.txt
        snip diff -D NEW_API old.h new.h
        snip diff --unchanged-line-format= --old-line-format="-%dn:%L" --new-line-format="+%dn:%L" old.txt new.txt
        snip diff -rq old-folder new-folder
        snip diff -ruN -x "*.log" old-folder new-folder
        ```
        """.ReplaceLineEndings("\n");
}
