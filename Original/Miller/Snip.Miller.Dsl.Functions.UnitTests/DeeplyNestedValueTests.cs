using Snip.Miller.Dsl.Functions.BooleanFunctions;
using Snip.Miller.Dsl.Functions.HigherOrderFunctions;
using Snip.Miller.Dsl.Functions.TypingFunctions;
using static Snip.Miller.Dsl.Functions.CollectionsFunctions.CollectionsCalls;

namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// Values nested 100,000 deep, which mlr 6.24.0 reads; a function that called itself for each level would end the
/// process in a stack overflow, which nothing can catch. Multi-line text grows with the square of the depth, so its
/// cases go 3,000 deep; the walk is the same at any depth.
/// </summary>
[TestClass]
public sealed class DeeplyNestedValueTests
{
    private const int Levels = 100_000;
    private const int LevelsOfMultilineText = 3_000;

    [TestMethod]
    public void Depth_DeepArrays_CountsEveryLevel() => Assert.AreEqual(Levels, Call("depth", Arrays(Levels)).IntValue);

    [TestMethod]
    public void Leafcount_DeepMaps_CountsTheOneLeaf() => Assert.AreEqual(1, Call("leafcount", Maps(Levels, "b")).IntValue);

    [TestMethod]
    public void Flatten_DeepArrays_JoinsEveryPosition()
    {
        MillerMap flat = Call("flatten", Arrays(Levels), MillerValue.FromString(".")).MapValue;

        Assert.IsTrue(flat.Names.Single() == PositionsJoined());
        Assert.AreEqual(7, flat.Get(PositionsJoined()).IntValue);
    }

    [TestMethod]
    public void Unflatten_DeepName_NestsAsManyArrays()
    {
        MillerMap flat = new();
        flat.Put("a." + PositionsJoined(), MillerValue.FromInt(7));

        MillerValue nested = Call("unflatten", MillerValue.FromMap(flat), MillerValue.FromString("."));

        Assert.AreEqual(Levels, LevelsOfSingleElementArrays(nested.MapValue.Get("a")));
    }

    [TestMethod]
    public void Arrayify_DeepMapsKeyedOne_GivesAsManyArrays() =>
        Assert.AreEqual(Levels, LevelsOfSingleElementArrays(Call("arrayify", Maps(Levels, "1"))));

    [TestMethod]
    public void JsonParseAndStringify_DeepValues_GiveTheTextBack()
    {
        foreach (string text in new[] { Repeat("[") + "7" + Repeat("]"), Repeat("{\"b\": ") + "7" + Repeat("}") })
        {
            MillerValue stringified = Call("json_stringify", Json(text));

            Assert.IsTrue(text == stringified.OutputText, "The text was not written as it was read.");
        }
    }

    [TestMethod]
    public void JsonStringify_DeepArraysHoldingAbsent_GivesError() =>
        Assert.AreSame(MillerValue.Error, Call("json_stringify", Arrays(Levels, MillerValue.Absent)));

    [TestMethod]
    public void JsonStringify_MultilineDeepArrays_IndentsEveryLevel() =>
        AssertIndented(Call("json_stringify", Arrays(LevelsOfMultilineText), MillerValue.True).OutputText);

    [TestMethod]
    public void Equal_DeepArrays_ComparesTheInnermostElements()
    {
        Assert.AreSame(MillerValue.True, ComparisonFunctions.Relate(Arrays(Levels), Arrays(Levels), MillerRelation.Equal));
        Assert.AreSame(MillerValue.False, ComparisonFunctions.Relate(Arrays(Levels), Arrays(Levels, MillerValue.FromInt(8)), MillerRelation.Equal));
        Assert.AreSame(MillerValue.True, ComparisonFunctions.Relate(Arrays(Levels), Arrays(Levels + 1), MillerRelation.NotEqual));
    }

    [TestMethod]
    public void Equal_DeepMaps_AreEqual() =>
        Assert.AreSame(MillerValue.True, ComparisonFunctions.Relate(Maps(Levels, "b"), Maps(Levels, "b"), MillerRelation.Equal));

    [TestMethod]
    public void DistinctCountAndMode_DeepArrays_GroupByTheirText()
    {
        MillerValue mode = MillerValue.FromArray([Arrays(Levels), Arrays(Levels, MillerValue.FromInt(8)), Arrays(Levels, MillerValue.FromInt(8))]);

        Assert.AreEqual(2, Call("distinct_count", mode).IntValue);
        Assert.IsTrue(Call("json_stringify", Call("mode", mode)).OutputText.Contains('8', StringComparison.Ordinal));
    }

    /// <summary>Two lines a level but for the innermost, which is one: with the indentation, <c>2n² + 1</c> characters where <c>n</c> arrays hold a digit.</summary>
    [TestMethod]
    public void Minlen_DeepArrays_CountsTheirText() =>
        Assert.AreEqual((2L * Levels * Levels) + 1, Call("minlen", MillerValue.FromArray([Arrays(Levels)])).IntValue);

    [TestMethod]
    [DataRow("string")]
    [DataRow("splitax")]
    [DataRow("mode")]
    [DataRow("clean_whitespace")]
    public void TextFunctions_DeepArrays_IndentEveryLevel(string name)
    {
        MillerValue deep = Arrays(LevelsOfMultilineText);
        MillerValue result = name switch
        {
            "splitax" => Call(name, deep, MillerValue.FromString(";")).ArrayValue.Single(),
            "mode" => Call("string", Call(name, MillerValue.FromArray([deep]))),
            _ => Call(name, deep),
        };

        AssertIndented(result.OutputText);
    }

    [TestMethod]
    public void RegexMatch_DeepArrays_MatchesTheirText() =>
        Assert.AreSame(MillerValue.True, Call("=~", Arrays(LevelsOfMultilineText), MillerValue.FromString("7")));

    [TestMethod]
    public void Any_CallbackReturningDeepArrays_NamesThemInTheMessage()
    {
        MillerValue deep = Arrays(LevelsOfMultilineText);

        string message = HigherOrderCalls.FailureOf(() => HigherOrderCalls.CallWith("any", MillerValue.FromArray([deep]), arguments => arguments[0]));

        AssertIndented(message["mlr: any: function returned non-boolean \"".Length..^"\".".Length]);
    }

    [TestMethod]
    [DataRow("c")]
    [DataRow("t")]
    public void Sort_DeepArraysByText_PutsThemInOrder(string flags)
    {
        MillerValue unsorted = MillerValue.FromArray([Arrays(Levels, MillerValue.FromInt(8)), Arrays(Levels)]);

        MillerValue sorted = Call("sort", unsorted, MillerValue.FromString(flags));

        Assert.IsTrue(Call("json_stringify", sorted.ArrayValue[0]).OutputText.Contains('7', StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("fmtnum")]
    [DataRow("fmtifnum")]
    public void NumberFormat_DeepArrays_FormatsTheInnermostElement(string name)
    {
        MillerValue formatted = Call(name, Arrays(Levels), MillerValue.FromString("%03d"));

        Assert.IsTrue(Call("json_stringify", formatted).OutputText.Contains("[007]", StringComparison.Ordinal) || Call("max", formatted).OutputText == "007");
    }

    [TestMethod]
    public void Latin1Conversions_DeepArrays_ConvertTheInnermostElement()
    {
        const string LoneByte = "\udce9";

        MillerValue utf8 = Call("latin1_to_utf8", Arrays(Levels, MillerValue.FromString(LoneByte)));
        MillerValue latin1 = Call("utf8_to_latin1", utf8);

        Assert.AreEqual("é", Call("flatten", utf8, MillerValue.FromString(".")).MapValue.Get(PositionsJoined()).OutputText);
        Assert.AreEqual(LoneByte, Call("flatten", latin1, MillerValue.FromString(".")).MapValue.Get(PositionsJoined()).OutputText);
    }

    [TestMethod]
    [DataRow("min")]
    [DataRow("max")]
    public void MinAndMax_DeepArrays_GiveTheInnermostElement(string name) => Assert.AreEqual(7, Call(name, Arrays(Levels)).IntValue);

    /// <summary>.NET has no string of 20 billion characters, so the text is refused before memory is taken for it.</summary>
    [TestMethod]
    public void String_TextTooLongForDotNet_Throws() =>
        Assert.ThrowsExactly<MillerTextTooLongException>(() => Call("string", Arrays(Levels)));

    /// <summary>
    /// Calls every function with maps and arrays nested in turn, in each argument's place and in all of them at once, so
    /// that one added later with a walk that calls itself ends this test run. The stack is small, so 24,000 levels are
    /// enough to overflow it; with fewer, their multi-line text would be made rather than refused.
    /// </summary>
    [TestMethod]
    public void EveryFunction_DeepArgument_Returns()
    {
        MillerValue deep = MillerValue.FromInt(7);
        for (int level = 0; level < 24_000; level += 2)
        {
            deep = MillerValue.FromArray([Maps(1, "b", deep)]);
        }

        Exception? failure = null;
        Thread caller = new(() => failure = FailureOf(() => CallEveryFunction(deep)), maxStackSize: 256 * 1024);

        caller.Start();
        caller.Join();

        Assert.IsNull(failure);
    }

    private static Exception? FailureOf(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    private static void CallEveryFunction(MillerValue deep)
    {
        MillerFunctionRegistry registry = MillerFunctionRegistrars.CreateRegistry();
        foreach (string name in registry.ImplementedNames)
        {
            for (int count = 1; count <= 3; count++)
            {
                if (registry.Resolve(name, count) is { Implementation: { } function } resolution)
                {
                    CallWithDeepArguments(name, function, count, deep, resolution.Descriptor!.Class == MillerFunctionClass.HigherOrder);
                }
            }
        }
    }

    private static void CallWithDeepArguments(string name, MillerFunction function, int count, MillerValue deep, bool takesCallback)
    {
        MillerFunctionContext context = MillerFunctionContextTests.CreateContext();
        Dictionary<int, MillerFunctionCallback> callbacks = takesCallback ? new() { [1] = _ => deep } : [];
        for (int place = 0; place <= count; place++)
        {
            int only = place;
            MillerValue[] arguments = [.. Enumerable.Range(0, count).Select(index => only == count || index == only ? deep : MillerValue.FromString("%d"))];
            CallUnlessRefused(function, new MillerFunctionCall(name, arguments, callbacks, context));
        }
    }

    /// <summary>Calls a function; the exceptions are those that end a Miller run with a message.</summary>
    private static void CallUnlessRefused(MillerFunction function, MillerFunctionCall call)
    {
        try
        {
            Assert.IsNotNull(function(call), call.Name);
        }
        catch (Exception exception) when (exception is MillerTextTooLongException or HigherOrderFunctionException or MillerTypeAssertionException)
        {
            Assert.IsNotEmpty(exception.Message);
        }
    }

    private static MillerValue Arrays(int levels, MillerValue? innermost = null)
    {
        MillerValue value = innermost ?? MillerValue.FromInt(7);
        for (int level = 0; level < levels; level++)
        {
            value = MillerValue.FromArray([value]);
        }

        return value;
    }

    private static MillerValue Maps(int levels, string key, MillerValue? innermost = null)
    {
        MillerValue value = innermost ?? MillerValue.FromInt(7);
        for (int level = 0; level < levels; level++)
        {
            MillerMap map = new();
            map.Put(key, value);
            value = MillerValue.FromMap(map);
        }

        return value;
    }

    private static int LevelsOfSingleElementArrays(MillerValue value)
    {
        int levels = 0;
        for (; value.Kind == MillerValueKind.Array; levels++)
        {
            value = value.ArrayValue.Single();
        }

        Assert.AreEqual(7, value.IntValue);
        return levels;
    }

    private static void AssertIndented(string text)
    {
        string[] lines = text.Split('\n');
        Assert.HasCount((2 * LevelsOfMultilineText) - 1, lines);
        Assert.AreEqual("[", lines[0]);
        Assert.AreEqual(new string(' ', 2 * (LevelsOfMultilineText - 1)) + "[7]", lines[LevelsOfMultilineText - 1]);
        Assert.AreEqual("]", lines[^1]);
    }

    private static string PositionsJoined() => string.Join('.', Enumerable.Repeat("1", Levels));

    private static string Repeat(string text) => string.Concat(Enumerable.Repeat(text, Levels));
}
