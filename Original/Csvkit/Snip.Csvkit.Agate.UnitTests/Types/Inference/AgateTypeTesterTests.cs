using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;
using Snip.Csvkit.Agate.UnitTests.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.UnitTests.Types.Inference;

/// <summary>Pins agate 1.14.2's <c>TypeTester.__init__</c> and <c>TypeTester.run</c> (<c>agate/type_tester.py</c>, lines 59-131).</summary>
[TestClass]
public sealed class AgateTypeTesterTests
{
    private static readonly PythonStructTimeTests.FixedTimeProvider Clock = new(new DateTimeOffset(2024, 7, 1, 10, 0, 0, TimeSpan.Zero));

    /// <summary>Lines 67-74: the default types, in order of preference.</summary>
    [TestMethod]
    public void PossibleTypes_NoTypes_AreTheDefaultsInPreferenceOrder()
    {
        AgateTypeTester tester = new(timeProvider: Clock);

        CollectionAssert.AreEqual(
            new[] { typeof(AgateBoolean), typeof(AgateNumber), typeof(AgateTimeDelta), typeof(AgateDate), typeof(AgateDateTime), typeof(AgateText) },
            tester.PossibleTypes.Select(type => type.GetType()).ToArray());
    }

    /// <summary>Line 63: an empty <c>types</c> is falsy, so the defaults are used, over the given null values.</summary>
    [TestMethod]
    public void PossibleTypes_EmptyTypes_AreTheDefaultsOverTheNullValues()
    {
        AgateTypeTester tester = new(types: [], nullValues: ["-"]);

        Assert.HasCount(6, tester.PossibleTypes);
        Assert.IsTrue(tester.PossibleTypes.All(type => type.NullValues.SequenceEqual(["-"])));
    }

    /// <summary>
    /// Lines 102-131: each column keeps the first type in preference order that every value casts to; a
    /// mixed column falls back to <c>Text</c>, and a column of null values stays <c>Boolean</c>.
    /// </summary>
    [TestMethod]
    [DataRow(typeof(AgateBoolean), "yes", "no", "true")]
    [DataRow(typeof(AgateBoolean), "1", "0", "1")]
    [DataRow(typeof(AgateNumber), "1", "2.5", "-3")]
    [DataRow(typeof(AgateNumber), "1,234.5", "$5", "12%")]
    [DataRow(typeof(AgateTimeDelta), "1:24", "4 days", "32m")]
    [DataRow(typeof(AgateDate), "2015-01-01", "1/2/2015", "Jan 1 2015")]
    [DataRow(typeof(AgateDateTime), "2015-01-01 12:30", "2015-01-01", "2015-01-01T12:30:45")]
    [DataRow(typeof(AgateText), "1", "abc", "2")]
    [DataRow(typeof(AgateText), "2015-01-01", "4 days", "3")]
    [DataRow(typeof(AgateBoolean), "", "NA", "null")]
    [DataRow(typeof(AgateNumber), "n/a", "3", "None")]
    public void Run_Column_InfersItsType(Type expected, string first, string second, string third)
    {
        AgateTypeTester tester = new(timeProvider: Clock);

        IReadOnlyList<AgateDataType> types = tester.Run([[first], [second], [third]], ["a"]);

        Assert.HasCount(1, types);
        Assert.IsInstanceOfType(types[0], expected);
    }

    /// <summary>Lines 102-114 test each column on its own; line 113 leaves a column a short row does not reach untested.</summary>
    [TestMethod]
    public void Run_SeveralColumnsAndShortRows_InfersEachColumn()
    {
        AgateTypeTester tester = new(timeProvider: Clock);

        IReadOnlyList<AgateDataType> types = tester.Run([["1", "abc", "yes"], ["2"], ["3", "def"]], ["a", "b", "c"]);

        CollectionAssert.AreEqual(
            new[] { typeof(AgateNumber), typeof(AgateText), typeof(AgateBoolean) },
            types.Select(type => type.GetType()).ToArray());
    }

    /// <summary>Lines 96-98: a limit of 0 makes every column a <c>Text()</c> with the default null values.</summary>
    [TestMethod]
    public void Run_LimitZero_GivesTextForEveryColumn()
    {
        AgateTypeTester tester = new(limit: 0, nullValues: ["-"], timeProvider: Clock);

        IReadOnlyList<AgateDataType> types = tester.Run([["1", "2"]], ["a", "b"]);

        Assert.HasCount(2, types);
        Assert.IsTrue(types.All(type => type is AgateText && type.NullValues.SequenceEqual(AgateNullValues.Default)));
    }

    /// <summary>Lines 94-95: <c>rows[:limit]</c>, a negative limit counting from the end.</summary>
    [TestMethod]
    [DataRow(1, typeof(AgateNumber))]
    [DataRow(5, typeof(AgateText))]
    [DataRow(-1, typeof(AgateNumber))]
    [DataRow(-2, typeof(AgateBoolean))]
    [DataRow(-5, typeof(AgateBoolean))]
    public void Run_Limit_TestsTheSlicedRows(int limit, Type expected)
    {
        AgateTypeTester tester = new(limit: limit, timeProvider: Clock);

        IReadOnlyList<AgateDataType> types = tester.Run([["2"], ["abc"]], ["a"]);

        Assert.IsInstanceOfType(types[0], expected);
    }

    /// <summary>
    /// Lines 88-92 and 119-121: a forced column takes its type untested; a forced name no column has gives
    /// a <c>RuntimeWarning</c>.
    /// </summary>
    [TestMethod]
    public void Run_Force_TakesTheForcedTypeAndWarnsOfUnknownNames()
    {
        AgateText forced = new();
        List<string> warnings = [];
        Dictionary<string, AgateDataType> force = new(StringComparer.Ordinal) { ["b"] = forced, ["z"] = new AgateNumber() };
        AgateTypeTester tester = new(force: force, timeProvider: Clock, warn: warnings.Add);

        IReadOnlyList<AgateDataType> types = tester.Run([["2", "3"]], ["a", "b"]);

        Assert.IsInstanceOfType<AgateNumber>(types[0]);
        Assert.AreSame(forced, types[1]);
        CollectionAssert.AreEqual(new[] { "\"z\" does not match the name of any column in this table." }, warnings);
    }

    /// <summary>A forced name no column has, with no warning sink, is ignored.</summary>
    [TestMethod]
    public void Run_UnknownForceWithoutWarn_IgnoresIt()
    {
        AgateTypeTester tester = new(force: new Dictionary<string, AgateDataType>(StringComparer.Ordinal) { ["z"] = new AgateText() }, timeProvider: Clock);

        IReadOnlyList<AgateDataType> types = tester.Run([["1"]], ["a"]);

        Assert.IsInstanceOfType<AgateBoolean>(types[0]);
    }

    /// <summary>
    /// Lines 109-110: a column with one hypothesis is never tested, so that type stays even when a value
    /// does not cast to it.
    /// </summary>
    [TestMethod]
    public void Run_OneHypothesisLeft_IsNoLongerTested()
    {
        AgateTypeTester tester = new(types: [new AgateNumber()]);

        IReadOnlyList<AgateDataType> types = tester.Run([["abc"], ["1"]], ["a"]);

        Assert.IsInstanceOfType<AgateNumber>(types[0]);
    }

    /// <summary>Lines 125-129: a column whose every hypothesis was removed gets no type, so the result is shorter.</summary>
    [TestMethod]
    public void Run_EveryHypothesisRemoved_LeavesTheColumnOut()
    {
        AgateNumber number = new();
        AgateTypeTester tester = new(types: [new AgateBoolean(), number]);

        IReadOnlyList<AgateDataType> types = tester.Run([["abc", "2"]], ["a", "b"]);

        Assert.HasCount(1, types);
        Assert.AreSame(number, types[0]);
    }

    /// <summary><c>run</c> needs its rows and column names.</summary>
    [TestMethod]
    public void Run_Null_Throws()
    {
        AgateTypeTester tester = new(types: [new AgateText()]);

        Assert.ThrowsExactly<ArgumentNullException>(() => tester.Run(null!, ["a"]));
        Assert.ThrowsExactly<ArgumentNullException>(() => tester.Run([], null!));
    }
}
