namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// Everything outside the values that a Miller built-in function reads: the clock, time zones, the
/// <c>TZ</c> environment value, the system and the file system; and the standard output <c>fmtnum</c> writes its
/// complaint to. The host injects each seam.
/// </summary>
/// <param name="timeProvider">The clock <c>systime</c>, <c>sysntime</c>, <c>systimeint</c> and <c>uptime</c> read.</param>
/// <param name="timeZones">Finds a time zone by its <c>TZ</c> name for the local-time functions.</param>
/// <param name="systemRunner">Runs commands and answers <c>hostname</c> and <c>os</c>.</param>
/// <param name="fileStatusReader">Reads a path's status for <c>stat</c>.</param>
public sealed class MillerFunctionContext(TimeProvider timeProvider, IMillerTimeZoneLookup timeZones, IMillerSystemRunner systemRunner, IMillerFileStatusReader fileStatusReader)
{
    /// <summary>Gets the clock.</summary>
    public TimeProvider TimeProvider { get; } = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

    /// <summary>
    /// Gets the clock's timestamp (<see cref="TimeProvider.GetTimestamp"/>) when the context was made, which
    /// the host does as the Miller program starts: <c>uptime</c> and <c>upntime</c> measure from it.
    /// </summary>
    public long StartTimestamp { get; } = timeProvider.GetTimestamp();

    /// <summary>Gets the time-zone lookup.</summary>
    public IMillerTimeZoneLookup TimeZones { get; } = timeZones ?? throw new ArgumentNullException(nameof(timeZones));

    /// <summary>Gets the system-command runner.</summary>
    public IMillerSystemRunner SystemRunner { get; } = systemRunner ?? throw new ArgumentNullException(nameof(systemRunner));

    /// <summary>Gets the file-status reader.</summary>
    public IMillerFileStatusReader FileStatusReader { get; } = fileStatusReader ?? throw new ArgumentNullException(nameof(fileStatusReader));

    /// <summary>
    /// Gets or sets the value of the <c>TZ</c> environment variable the local-time functions use when no
    /// zone argument is given, or <see langword="null"/> when it is unset. The evaluator sets it from the
    /// environment, from <c>mlr --tz</c>, and again when a program assigns <c>ENV["TZ"]</c>.
    /// </summary>
    public string? TzEnvironmentValue { get; set; }

    /// <summary>
    /// Gets or sets the random numbers the <c>urand</c> family draws. It starts as a
    /// <see cref="MillerRandomSource"/> with a seed drawn at random, so each run differs, as Miller's
    /// does; the host replaces it for <c>mlr --seed</c>, and tests replace it with a fixed sequence.
    /// </summary>
    public IMillerRandomSource RandomSource
    {
        get => this.randomSource;
        set => this.randomSource = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Gets or sets the program's standard output, for the text Miller prints there from inside a function, at once
    /// and ahead of the records and <c>print</c> text still held. It drops the text until the host sets it.
    /// </summary>
    public TextWriter StandardOutput
    {
        get => this.standardOutput;
        set => this.standardOutput = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Gets or sets how text a function takes apart becomes a typed value, for <c>splita</c>, <c>splitnv</c>,
    /// <c>splitkv</c>, <c>unformat</c>, <c>clean_whitespace</c>, <c>json_parse</c> and <c>put -s</c>: Miller's own
    /// inference, in which <c>true</c> and <c>false</c> are booleans, until the host sets what <c>mlr -S</c>, <c>-A</c> or <c>-O</c> asks for.
    /// </summary>
    public Func<string, MillerValue> InferType
    {
        get => this.inferType;
        set => this.inferType = value ?? throw new ArgumentNullException(nameof(value));
    }

    private IMillerRandomSource randomSource = new MillerRandomSource(Random.Shared.NextInt64());
    private TextWriter standardOutput = TextWriter.Null;
    private Func<string, MillerValue> inferType = text => MillerValue.InferBooleanOr(text, MillerValue.InferFromText);
}
