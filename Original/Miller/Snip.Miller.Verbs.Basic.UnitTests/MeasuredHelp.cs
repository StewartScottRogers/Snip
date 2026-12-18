namespace Snip.Miller.Verbs.Basic;

/// <summary>Each verb's <c>mlr {verb} --help</c> output, captured from mlr 6.24.0 (Windows x64) on 2026-12-18.</summary>
internal static class MeasuredHelp
{
    public static string Cat { get; } = """
        Usage: mlr cat [options]
        Passes input records directly to output. Most useful for format conversion.
        Options:
        -n          Prepend field "n" to each record with record-counter starting at 1.
        -N {name}   Prepend field {name} to each record with record-counter starting at
                    1.
        --start {n} First record to number (default 1).
        --step {n}  Number every {n}th record from --start (default 1). Other records
                    get an empty counter field.
        -g {a,b,c}  Optional group-by-field names for counters, e.g. a,b,c.
        --filename  Prepend current filename to each record.
        --filenum   Prepend current filenum (1-up) to each record.
        -h|--help   Show this message.
        --start and --step use field n unless -N supplies a name. With -g, numbering is per group.

        """.ReplaceLineEndings("\n");

    public static string Cut { get; } = """
        Usage: mlr cut [options]
        Passes through input records with specified fields included/excluded.
        Options:
        -f {a,b,c}      Comma-separated field names to include or exclude, e.g. a,b,c.
        -o              Retain fields in the order specified by -f rather than in
                        input-record order.
        -x|--complement Exclude, rather than include, the field names specified by -f.
        -r              Treat field names as regular expressions. "ab", "a.*b" will
                        match any field name containing the substring "ab" or matching
                        "a.*b", respectively; anchors of the form "^ab$", "^a.*b$" may
                        be used.
        -h|--help       Show this message.
        Examples:
          mlr cut -f hostname,status
          mlr cut -x -f hostname,status
          mlr cut -r -f '^status$,sda[0-9]'
          mlr cut -r -f '^status$,"sda[0-9]"'
          mlr cut -r -f '^status$,"sda[0-9]"i' (this is case-insensitive)

        """.ReplaceLineEndings("\n");

    public static string HavingFields { get; } = """
        Usage: mlr having-fields [options]
        Conditionally passes through records depending on each record's field names.
        Options:
        --at-least {comma-separated names}   Pass records that have at least these field
                                             names.
        --which-are {comma-separated names}  Pass records whose field names are exactly
                                             these.
        --at-most {comma-separated names}    Pass records that have at most these field
                                             names.
        --all-matching {regular expression}  Pass records where all field names match
                                             the regex.
        --any-matching {regular expression}  Pass records where any field name matches
                                             the regex.
        --none-matching {regular expression} Pass records where no field name matches
                                             the regex.
        -h|--help                            Show this message.
        Examples:
          mlr having-fields --which-are amount,status,owner
          mlr having-fields --any-matching 'sda[0-9]'
          mlr having-fields --any-matching '"sda[0-9]"'
          mlr having-fields --any-matching '"sda[0-9]"i' (this is case-insensitive)

        """.ReplaceLineEndings("\n");

    public static string Head { get; } = """
        Usage: mlr head [options]
        Passes through the first n records, optionally by category.
        Without -g, ceases consuming more input (i.e. is fast) when n records have been read.
        Options:
        -g {a,b,c} Optional group-by-field names for head counts, e.g. a,b,c.
        -n {n}     Head-count to print. Default 10. A negative count, e.g. -n -2, passes
                   through all but the last n records, optionally by category.
        -h|--help  Show this message.

        """.ReplaceLineEndings("\n");

    public static string Label { get; } = """
        Usage: mlr label [options] {new1,new2,new3,...}
        Given n comma-separated names, renames the first n fields of each record to
        have the respective name. (Fields past the nth are left with their original
        names.) Particularly useful with --inidx or --implicit-csv-header, to give
        useful names to otherwise integer-indexed fields.

        Options:
        -h|--help Show this message.

        """.ReplaceLineEndings("\n");

    public static string Rename { get; } = """
        Usage: mlr rename [options] {old1,new1,old2,new2,...}
        Renames specified fields.
        Options:
        -r        Treat old field names as regular expressions. "ab", "a.*b" will match
                  any field name containing the substring "ab" or matching "a.*b",
                  respectively; anchors of the form "^ab$", "^a.*b$" may be used. New
                  field names may be plain strings, or may contain capture groups of the
                  form "\1" through "\9". Wrapping the regex in double quotes is
                  optional, but is required if you wish to follow it with 'i' to
                  indicate case-insensitivity.
        -g        Do global replacement within each field name rather than first-match
                  replacement.
        -h|--help Show this message.
        Examples:
        mlr rename old_name,new_name
        mlr rename old_name_1,new_name_1,old_name_2,new_name_2
        mlr rename -r 'Date_[0-9]+,Date'  Rename all such fields to be "Date"
        mlr rename -r '"Date_[0-9]+",Date' Same
        mlr rename -r 'Date_([0-9]+).*,\1' Rename all such fields to be of the form 20151015
        mlr rename -r '"name"i,Name'       Rename "name", "Name", "NAME", etc. to "Name"

        """.ReplaceLineEndings("\n");

    public static string Reorder { get; } = """
        Usage: mlr reorder [options]
        Moves specified names to start of record, or end of record.
        Options:
        -e         Put specified field names at record end: default is to put them at
                   record start.
        -f {a,b,c} Field names to reorder.
        -r {a,b,c} Treat field names as regular expressions. Matched fields are moved to
                   start or end, grouped by the order the regexes are given; within each
                   group, fields keep their record order. Example: -r '^YYY,^XXX' puts
                   all YYY-prefixed fields first, then all XXX-prefixed fields, then the
                   rest.
        -b {x}     Put field names specified with -f before field name specified by {x},
                   if any. If {x} isn't present in a given record, the specified fields
                   will not be moved.
        -a {x}     Put field names specified with -f after field name specified by {x},
                   if any. If {x} isn't present in a given record, the specified fields
                   will not be moved.
        -h|--help  Show this message.

        Examples:
        mlr reorder    -f a,b sends input record "d=4,b=2,a=1,c=3" to "a=1,b=2,d=4,c=3".
        mlr reorder -e -f a,b sends input record "d=4,b=2,a=1,c=3" to "d=4,c=3,a=1,b=2".
        mlr reorder -r '^YYY,^XXX' puts YYY-prefixed fields first, then XXX-prefixed fields, then rest.

        """.ReplaceLineEndings("\n");

    public static string Sort { get; } = """
        Usage: mlr sort {flags}
        Sorts records primarily by the first specified field, secondarily by the second
        field, and so on.  (Any records not having all specified sort keys will appear
        at the end of the output, in the order they were encountered, regardless of the
        specified sort order.) The sort is stable: records that compare equal will sort
        in the order they were encountered in the input record stream.

        Options:
        -f {a,b,c}      Lexical ascending sort on the specified field names.
        -r {a,b,c}      Lexical descending sort on the specified field names.
        -c {a,b,c}      Case-folded lexical ascending sort on the specified field names.
        -cr {a,b,c}     Case-folded lexical descending sort on the specified field
                        names.
        -n {a,b,c}      Numerical ascending sort on the specified field names; nulls
                        sort last.
        -nf {a,b,c}     Same as -n.
        -nr {a,b,c}     Numerical descending sort on the specified field names; nulls
                        sort first.
        -t {a,b,c}      Natural ascending sort on the specified field names.
        -b              Move sort fields to start of record, as in reorder -b.
        -tr|-rt {a,b,c} Natural descending sort on the specified field names.
        -h|--help       Show this message.

        Example:
          mlr sort -f a,b -nr x,y,z
        which is the same as:
          mlr sort -f a -f b -nr x -nr y -nr z

        """.ReplaceLineEndings("\n");

    public static string Tail { get; } = """
        Usage: mlr tail [options]
        Passes through the last n records, optionally by category.
        Options:
        -g {a,b,c} Optional group-by-field names for tail counts, e.g. a,b,c.
        -n {n}     Tail-count to print. Default 10. A leading '+' means start at the nth
                   record rather than print the last n: e.g. -n +3 passes through all
                   but the first 2 records, optionally by category.
        -h|--help  Show this message.

        """.ReplaceLineEndings("\n");

    public static string Uniq { get; } = """
        Usage: mlr uniq [options]
        Prints distinct values for specified field names. With -c, same as
        count-distinct. For uniq, -f is a synonym for -g. Output fields are
        written in the order in which they are named with -g or -f, not in the
        order in which they appear in the input records.
        To deduplicate records by one or more fields while keeping all other
        fields, use head: e.g. "mlr head -n 1 -g hash" keeps the first record
        for each distinct value of the hash field, with all fields intact.

        Options:
        -g {d,e,f} Group-by field names for uniq counts.
        -f {d,e,f} Synonym for -g.
        -x {a,b,c} Field names to exclude for uniq; use each record's other fields
                   instead.
        -c         Show repeat counts in addition to unique values.
        -n         Show only the number of distinct values.
        -o {name}  Field name for output count. Default "count".
        -a         Output each unique record only once. Incompatible with -g. With -c,
                   produces unique records, with repeat counts for each. With -n,
                   produces only one record which is the unique-record count. With
                   neither -c nor -n, produces unique records.
        -h|--help  Show this message.

        """.ReplaceLineEndings("\n");
}
