namespace Snip.Diff;

/// <summary>The <c>snip --ai-help diff</c> section.</summary>
internal static class DiffAiHelp
{
    /// <summary>Gets the Markdown.</summary>
    public static string Text { get; } = """
        ## snip diff (GNU diff 3.12)

        `snip diff [OPTION]... OLD NEW` compares two files or two directories and writes what GNU diff writes. It only reads.

        - No option, or `--normal`: the normal format (`2c2`, then `<` and `>` lines).
        - `-u`, `-U NUM`, `--unified[=NUM]`: the unified format, with 3 or NUM lines of context.
        - `-r`, `--recursive`: compare the directories found in the directories too.
        - `-q`, `--brief`: say only that files differ. `-s`, `--report-identical-files`: say when they are the same.
        - `-N`, `--new-file`: compare a file that is not there as an empty one. `-P`, `--unidirectional-new-file`: only a first one.
        - `-x PAT`, `--exclude=PAT`: leave out names in directories that match PAT. `-X FILE`, `--exclude-from=FILE`: PAT per line.
        - `-L LABEL`, `--label=LABEL`: the name to show for a file, once for each.
        - `-i`, `--ignore-case`: ignore the case of letters. `-w`, `--ignore-all-space`: ignore white space.
        - `-b`, `--ignore-space-change`: ignore how much white space. `-Z`, `--ignore-trailing-space`: at line ends.
        - `-E`, `--ignore-tab-expansion`: tabs or spaces. `--strip-trailing-cr`: a CR before a newline.
        - `-a`, `--text`: compare binary files line by line.
        - `--`: what follows is an operand.
        - `-` as an operand is standard input. A directory beside a file means the file of that name in it.
        - Exit codes: 0 the same, 1 different, 2 trouble (also an option not yet ported).
        - Files with a NUL byte near their start are binary: only whether they differ is said.
        - Not yet ported: every other option of GNU diff, such as `-c`, `-y`, `-B`, `-I`, `-S` and `--no-dereference`.

        Examples:

        ```
        snip diff old.txt new.txt
        snip diff -u old.txt new.txt
        snip diff -rq old-folder new-folder
        snip diff -ruN -x "*.log" old-folder new-folder
        ```
        """;
}
