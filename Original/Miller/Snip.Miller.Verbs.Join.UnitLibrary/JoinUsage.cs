namespace Snip.Miller.Verbs.Join;

/// <summary>The usage text mlr 6.24.0 prints for <c>mlr join --help</c>, measured byte for byte.</summary>
public static class JoinUsage
{
    /// <summary>Gets the usage text, with <c>\n</c> line endings and a final newline.</summary>
    public static string Text { get; } = ("""
        Usage: mlr join [options]
        Joins records from specified left file name with records from all file names
        at the end of the Miller argument list.
        Functionality is essentially the same as the system "join" command, but for
        record streams.
        Options:
        -f {left file name}                  Left file name for join.
        -j {a,b,c}                           Comma-separated join-field names for
                                             output.
        -l {a,b,c}                           Comma-separated join-field names for left
                                             input file; defaults to -j values if
                                             omitted.
        -r {a,b,c}                           Comma-separated join-field names for right
                                             input file(s); defaults to -j values if
                                             omitted.
        --lk|--left-keep-field-names {a,b,c} If supplied, this means keep only the
                                             specified field names from the left file.
                                             Automatically includes the join-field
                                             name(s). Helpful for when you only want a
                                             limited subset of information from the left
                                             file. Tip: you can use --lk "": this means
                                             the left file becomes solely a row-selector
                                             for the input files.
        --lp {text}                          Additional prefix for non-join output field
                                             names from the left file. Applies to paired
                                             and unpaired output records.
        --rp {text}                          Additional prefix for non-join output field
                                             names from the right file(s). Applies to
                                             paired and unpaired output records.
        --rp-list {prefix1,prefix2,...}      Prefixes for non-join fields by right input
                                             file, in command-line order. The last
                                             prefix is used for any remaining files.
        --np                                 Do not emit paired records.
        --ul                                 Emit unpaired records from the left file.
        --ur                                 Emit unpaired records from the right
                                             file(s).
        --ignore-empty                       Treat records with empty-string values in
                                             any join-field as if that join-field were
                                             absent, on both the left and right files.
                                             Such records are never paired -- not even
                                             with one another -- and are treated as
                                             unpaired, subject to --np/--ul/--ur as
                                             usual.
        -s|--sorted-input                    Require sorted input: records must be
                                             sorted lexically by their join-field names,
                                             else not all records will be paired. The
                                             only likely use case for this is with a
                                             left file which is too big to fit into
                                             system memory otherwise.
        -u                                   Enable unsorted input. (This is the default
                                             even without -u.) In this case, the entire
                                             left file will be loaded into memory.
        --prepipe {command}                  Shell command to prepipe the left-file
                                             input through. As in main input options;
                                             see mlr --help for details. If you wish to
                                             use a prepipe command for the main input as
                                             well as here, it must be specified there as
                                             well as here.
        --prepipex {command}                 Shell command to prepipe the left-file
                                             input through (no shell quoting). As in
                                             main input options; see mlr --help for
                                             details.
        -h|--help                            Show this message.
        File-format options default to those for the right file names on the Miller
        argument list, but may be overridden for the left file as follows. Please see
        the main "mlr --help" for more information on syntax for these arguments:
          -i {format name} for the left-file format, e.g. 'csv' or 'json'. Or, flags
             like --icsv, --ijson, etc.: '--icsv' is the same as '-i csv', and so on.
          --irs {record-separator character}
          --ifs {field-separator character}
          --ips {pair-separator character}
          --repifs
          --implicit-csv-header
          --implicit-tsv-header
          --no-implicit-csv-header
          --no-implicit-tsv-header
        For example, if you have 'mlr --csv ... join -l foo ... ' then the left-file format will
        be specified CSV as well unless you override with 'mlr --csv ... join --ijson -l foo' etc.
        Likewise, if you have 'mlr --csv --implicit-csv-header ...' then the join-in file will be
        expected to be headerless as well unless you put '--no-implicit-csv-header' after 'join'.
        Please use "mlr --usage-separator-options" for information on specifying separators.
        Please see https://miller.readthedocs.io/en/latest/reference-verbs#join for more information
        including examples.
        """ + "\n").ReplaceLineEndings("\n");
}
