namespace Snip.Miller.Verbs.Join;

/// <summary>What <c>mlr join</c>'s flags asked for (Go's <c>tJoinOptions</c>), as <see cref="JoinVerb.Parse"/> read them.</summary>
public sealed class JoinOptions
{
    /// <summary>Gets the left file's name (<c>-f</c>).</summary>
    public string LeftFileName { get; internal set; } = string.Empty;

    /// <summary>Gets the join-field names for output records (<c>-j</c>).</summary>
    public IReadOnlyList<string> OutputJoinFieldNames { get; internal set; } = [];

    /// <summary>Gets the join-field names of left records (<c>-l</c>, else <c>-j</c>).</summary>
    public IReadOnlyList<string> LeftJoinFieldNames { get; internal set; } = [];

    /// <summary>Gets the join-field names of right records (<c>-r</c>, else <c>-j</c>).</summary>
    public IReadOnlyList<string> RightJoinFieldNames { get; internal set; } = [];

    /// <summary>Gets the left fields to keep (<c>--lk</c>), the join fields always among them; <see langword="null"/> keeps every field.</summary>
    public IReadOnlyList<string>? LeftKeepFieldNames { get; internal set; }

    /// <summary>Gets the prefix for left records' non-join fields (<c>--lp</c>).</summary>
    public string LeftPrefix { get; internal set; } = string.Empty;

    /// <summary>Gets the prefixes for right records' non-join fields by file number (<c>--rp</c>, <c>--rp-list</c>); the last serves every later file.</summary>
    public IReadOnlyList<string> RightPrefixes { get; internal set; } = [];

    /// <summary>Gets a value indicating whether paired records are emitted (unset by <c>--np</c>).</summary>
    public bool EmitPairables { get; internal set; } = true;

    /// <summary>Gets a value indicating whether unpaired left records are emitted (<c>--ul</c>).</summary>
    public bool EmitLeftUnpairables { get; internal set; }

    /// <summary>Gets a value indicating whether unpaired right records are emitted (<c>--ur</c>).</summary>
    public bool EmitRightUnpairables { get; internal set; }

    /// <summary>Gets a value indicating whether a record with an empty join field never pairs (<c>--ignore-empty</c>).</summary>
    public bool IgnoreEmptyJoinFields { get; internal set; }

    /// <summary>Gets a value indicating whether the whole left file is read into memory first (the default, <c>-u</c>); unset by <c>-s</c>.</summary>
    public bool AllowUnsortedInput { get; internal set; } = true;

    /// <summary>
    /// Gets the <c>--prepipe</c> or <c>--prepipex</c> command, or <see langword="null"/>. mlr 6.24.0
    /// accepts it and never runs it (its left-file reader has the prepipe commented out), so the
    /// left file is read as it is; Snip does the same.
    /// </summary>
    public string? Prepipe { get; internal set; }

    /// <summary>Gets a value indicating whether <see cref="Prepipe"/> came from <c>--prepipex</c>.</summary>
    public bool PrepipeIsRaw { get; internal set; }

    /// <summary>
    /// Gets the main input flags given after <c>join</c> for the left file (<c>-i csv</c>,
    /// <c>--ifs ;</c>, <c>--implicit-csv-header</c> and the rest), in order, each with its
    /// arguments. They apply on top of the main options.
    /// </summary>
    public IReadOnlyList<string> LeftFileFormatFlags { get; internal set; } = [];
}
