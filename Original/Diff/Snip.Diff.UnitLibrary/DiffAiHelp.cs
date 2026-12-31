namespace Snip.Diff;

/// <summary>The <c>snip --ai-help diff</c> section.</summary>
internal static class DiffAiHelp
{
    /// <summary>Gets the Markdown.</summary>
    public static string Text { get; } = """
        ## snip diff (GNU diff 3.12)

        `snip diff [OPTION]... OLD NEW` compares two files or two directories and writes what GNU diff writes. It only reads.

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
        - `--`: what follows is an operand.
        - `-` as an operand is standard input. A directory beside a file means the file of that name in it.
        - Exit codes: 0 the same, 1 different, 2 trouble (also an option not yet ported).
        - Files with a NUL byte near their start are binary: only whether they differ is said.
        - Not yet ported: `--color`, `-D` and the group and line formats, `-l`, `--no-dereference`,
          `--speed-large-files`, `--help` and `--version`.

        Examples:

        ```
        snip diff old.txt new.txt
        snip diff -u old.txt new.txt
        snip diff -c -p old.c new.c
        snip diff -y -W 80 --suppress-common-lines old.txt new.txt
        snip diff -uB -I "^#" old.conf new.conf
        snip diff -rq old-folder new-folder
        snip diff -ruN -x "*.log" old-folder new-folder
        ```
        """;
}
