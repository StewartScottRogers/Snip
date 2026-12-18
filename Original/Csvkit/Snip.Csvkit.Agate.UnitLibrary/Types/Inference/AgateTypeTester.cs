using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.Types.Inference;

/// <summary>
/// agate's <c>TypeTester</c> (<c>agate/type_tester.py</c>): infers each column's data type by removing, row
/// by row, every type a value does not cast to, then taking the first type left in preference order.
/// </summary>
public sealed class AgateTypeTester
{
    private readonly IReadOnlyDictionary<string, AgateDataType> force;
    private readonly int? limit;
    private readonly Action<string> warn;

    /// <summary>
    /// Ports <c>TypeTester.__init__</c> (type_tester.py, lines 59-74): the types given, or when none are,
    /// <c>Boolean</c>, <c>Number</c>, <c>TimeDelta</c>, <c>Date</c>, <c>DateTime</c> and <c>Text</c> over
    /// <paramref name="nullValues"/>.
    /// </summary>
    /// <param name="force">Column names whose type is given instead of inferred, or <see langword="null"/> for none.</param>
    /// <param name="limit">How many rows to test; 0 makes every column <c>Text</c>; <see langword="null"/> tests them all.</param>
    /// <param name="types">The types to test, in order of preference; <see langword="null"/> or empty for the defaults.</param>
    /// <param name="nullValues">The default types' null values, or <see langword="null"/> for <see cref="AgateNullValues.Default"/>.</param>
    /// <param name="timeProvider">The clock the default <c>Date</c> and <c>DateTime</c> read; the system clock when omitted.</param>
    /// <param name="warn">Receives the text of each <c>RuntimeWarning</c>; ignored when omitted.</param>
    public AgateTypeTester(
        IReadOnlyDictionary<string, AgateDataType>? force = null,
        int? limit = null,
        IReadOnlyList<AgateDataType>? types = null,
        IEnumerable<string>? nullValues = null,
        TimeProvider? timeProvider = null,
        Action<string>? warn = null)
    {
        this.force = force ?? new Dictionary<string, AgateDataType>(StringComparer.Ordinal);
        this.limit = limit;
        this.warn = warn ?? (static _ => { });
        PossibleTypes = types is { Count: > 0 } ? types : DefaultTypes(nullValues, timeProvider);
    }

    /// <summary>Gets <c>_possible_types</c>: the types tested, in order of preference.</summary>
    public IReadOnlyList<AgateDataType> PossibleTypes { get; }

    /// <summary>
    /// Ports <c>TypeTester.run</c> (type_tester.py, lines 76-131). A column whose every hypothesis was removed
    /// gets no type, so the result is then shorter than <paramref name="columnNames"/>, as agate's is.
    /// </summary>
    /// <param name="rows">The rows; a row shorter than the columns leaves its missing columns untested.</param>
    /// <param name="columnNames">The column names.</param>
    /// <returns>The column types.</returns>
    /// <exception cref="Csv.PythonException">What a type's <c>cast</c> raises other than <c>CastError</c>.</exception>
    public IReadOnlyList<AgateDataType> Run(IReadOnlyList<IReadOnlyList<string?>> rows, IReadOnlyList<string> columnNames) =>
        Run(rows, columnNames, TestText);

    /// <summary>
    /// Ports <c>TypeTester.run</c> over values that need not be strings (a float a reader gives under
    /// <c>QUOTE_NONNUMERIC</c>, or a value from JSON, a workbook or a dBASE file), each tested by <paramref name="test"/>.
    /// </summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="rows">The rows; a row shorter than the columns leaves its missing columns untested.</param>
    /// <param name="columnNames">The column names.</param>
    /// <param name="test">Whether a value casts to a type (<c>column_type.test(value)</c>).</param>
    /// <returns>The column types.</returns>
    /// <exception cref="Csv.PythonException">What a type's <c>cast</c> raises other than <c>CastError</c>.</exception>
    public IReadOnlyList<AgateDataType> Run<T>(IReadOnlyList<IReadOnlyList<T>> rows, IReadOnlyList<string> columnNames, Func<AgateDataType, T, bool> test)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(columnNames);
        ArgumentNullException.ThrowIfNull(test);
        int numColumns = columnNames.Count;
        List<int> forceIndices = ForceIndices(columnNames);
        if (limit == 0)
        {
            AgateText text = new();
            return [.. Enumerable.Repeat<AgateDataType>(text, numColumns)];
        }

        List<HashSet<AgateDataType>> hypotheses = [.. Enumerable.Range(0, numColumns).Select(_ => new HashSet<AgateDataType>(PossibleTypes, ReferenceEqualityComparer.Instance))];
        foreach (IReadOnlyList<T> row in SampleRows(rows))
        {
            RemoveFailedHypotheses(row, hypotheses, forceIndices, test);
        }

        return SelectTypes(columnNames, hypotheses, forceIndices);
    }

    private static bool TestText(AgateDataType type, string? value) => type.Test(value);

    private static List<AgateDataType> DefaultTypes(IEnumerable<string>? nullValues, TimeProvider? timeProvider) =>
    [
        new AgateBoolean(nullValues: nullValues),
        new AgateNumber(nullValues: nullValues),
        new AgateTimeDelta(nullValues),
        new AgateDate(nullValues: nullValues, timeProvider: timeProvider),
        new AgateDateTime(nullValues: nullValues, timeProvider: timeProvider),
        new AgateText(nullValues: nullValues),
    ];

    /// <summary>Lines 88-92: each forced name's first index, or a <c>RuntimeWarning</c> when no column has it.</summary>
    private List<int> ForceIndices(IReadOnlyList<string> columnNames)
    {
        List<int> forceIndices = [];
        foreach (string name in force.Keys)
        {
            int index = columnNames.ToList().IndexOf(name);
            if (index < 0)
            {
                warn($"\"{name}\" does not match the name of any column in this table.");
                continue;
            }

            forceIndices.Add(index);
        }

        return forceIndices;
    }

    /// <summary>Lines 94-100: <c>rows[:self._limit]</c> when the limit is set (a negative one counts from the end), else every row.</summary>
    private IEnumerable<IReadOnlyList<T>> SampleRows<T>(IReadOnlyList<IReadOnlyList<T>> rows)
    {
        if (limit is not int stop)
        {
            return rows;
        }

        int end = stop < 0 ? Math.Max(rows.Count + stop, 0) : Math.Min(stop, rows.Count);
        return rows.Take(end);
    }

    /// <summary>
    /// Lines 103-114: for each column not forced and with more than one hypothesis left, removes every type
    /// that the row's value (when the row reaches the column) does not cast to.
    /// </summary>
    private static void RemoveFailedHypotheses<T>(IReadOnlyList<T> row, List<HashSet<AgateDataType>> hypotheses, List<int> forceIndices, Func<AgateDataType, T, bool> test)
    {
        for (int i = 0; i < hypotheses.Count; i++)
        {
            HashSet<AgateDataType> h = hypotheses[i];
            if (forceIndices.Contains(i) || h.Count == 1 || row.Count <= i)
            {
                continue;
            }

            T value = row[i];
            h.RemoveWhere(columnType => !test(columnType, value));
        }
    }

    /// <summary>Lines 116-131: the forced type, or the first possible type still a hypothesis.</summary>
    private List<AgateDataType> SelectTypes(IReadOnlyList<string> columnNames, List<HashSet<AgateDataType>> hypotheses, List<int> forceIndices)
    {
        List<AgateDataType> columnTypes = [];
        for (int i = 0; i < columnNames.Count; i++)
        {
            if (forceIndices.Contains(i))
            {
                columnTypes.Add(force[columnNames[i]]);
                continue;
            }

            AgateDataType? chosen = PossibleTypes.FirstOrDefault(hypotheses[i].Contains);
            if (chosen is not null)
            {
                columnTypes.Add(chosen);
            }
        }

        return columnTypes;
    }
}
