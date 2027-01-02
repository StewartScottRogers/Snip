using System.Globalization;
using Snip.Jq.Evaluator.Core;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq;

/// <summary>
/// One file's tests, translated from <c>run_jq_tests</c> in jq-1.8.2's <c>src/jq_test.c</c>. A test is a program, its
/// input and the outputs it must give, a line each, ended by a blank or comment line; after <c>%%FAIL</c> it is a
/// program that must not compile and the error message it must give (<c>%%FAIL IGNORE MSG</c>: any message).
/// </summary>
/// <param name="lines">The file's lines.</param>
/// <param name="compiler">Compiles each program.</param>
/// <param name="context">What each program runs with.</param>
/// <param name="streams">Standard output and standard error.</param>
internal sealed class JqTestFile(JqTestLines lines, JqCompiler compiler, JqRunContext context, JqStreams streams)
{
    private enum OutputCheck
    {
        Right,
        Wrong,
        Missing,
        Malformed,
    }

    private const string FailMarker = "%%FAIL\n";
    private const string FailIgnoringMessageMarker = "%%FAIL IGNORE MSG\n";
    private const string CompileErrorStart = "jq: error";

    /// <summary>How much of a compile error jq keeps to compare.</summary>
    private const int LongestErrorMessage = 4095;

    private static readonly JqDumpOptions Compact = new() { Pretty = false };

    private readonly JqCompilation equality = compiler.Compile(".[0] == .[1]", []);
    private int toSkip;
    private int stillToSkip;
    private int toTake;
    private int stillToTake;
    private int tests;
    private int passed;
    private int invalid;
    private bool mustFail;
    private bool checkMessage;

    /// <summary>Whether compile errors are kept to be compared instead of written: from a <c>%%FAIL</c> to the next compile that must fail.</summary>
    private bool keepsErrors;

    private string errorMessage = string.Empty;

    /// <summary>Runs the tests and writes their results.</summary>
    /// <param name="skip">How many tests to pass over first; below 1, none.</param>
    /// <param name="take">How many tests to run at most; below 0, all.</param>
    /// <returns>0 when every test run passed, 1 when not, 2 when <paramref name="skip"/> passed the end.</returns>
    public int Run(int skip, int take)
    {
        toSkip = Math.Max(skip, 0);
        stillToSkip = skip;
        toTake = take;
        stillToTake = take;
        string? line = lines.Read();
        while (line is not null && ReadTest(line))
        {
            line = lines.Read();
        }

        return Summarize();
    }

    private static string WithoutLineEnd(string line) => line.EndsWith('\n') ? line[..^1] : line;

    /// <summary>Takes in the test, if any, that <paramref name="line"/> begins.</summary>
    /// <returns>Whether to read on.</returns>
    private bool ReadTest(string line)
    {
        if (IsBlankOrComment(line) || ReadFailMarker(line) || Skips())
        {
            return true;
        }

        return !ReachesLimit() && RunTest(WithoutLineEnd(line));
    }

    /// <summary>Passes over the test whose program was just read, while there are tests to skip.</summary>
    private bool Skips()
    {
        if (stillToSkip > 0)
        {
            stillToSkip--;
            DiscardTest();
            return true;
        }

        if (stillToSkip == 0)
        {
            Write($"Skipped {toSkip} tests\n");
            stillToSkip = -1;
        }

        return false;
    }

    private bool ReachesLimit()
    {
        if (stillToTake == 0)
        {
            Write($"Hit the number of tests limit ({toTake}), breaking\n");
            return true;
        }

        stillToTake -= stillToTake > 0 ? 1 : 0;
        return false;
    }

    private static bool IsBlankOrComment(string line)
    {
        string rest = line.TrimStart(' ', '\t');
        return rest.Length == 0 || rest[0] is '#' or '\n';
    }

    private static string Dump(JqValue value) => JqValueDumper.Dump(value, Compact);

    /// <summary><c>jv_parse</c>: the text's one JSON value, or <see langword="null"/> when it is not exactly one.</summary>
    private JqValue? Parse(string text)
    {
        JqJsonParser parser = new(JqParserOptions.None, context.Cancellation);
        parser.SetBuffer(System.Text.Encoding.UTF8.GetBytes(text), isPartial: false);
        JqValue? value = parser.Next().Value;
        JqReadResult rest = parser.Next();
        return rest.Value is null && rest.ErrorMessage is null ? value : null;
    }

    private int Summarize()
    {
        int skipped = stillToSkip > 0 ? toSkip - stillToSkip : toSkip;
        Write($"{passed} of {tests} tests passed ({invalid} malformed, {skipped} skipped)\n");
        if (stillToSkip > 0)
        {
            Write($"WARN: skipped past the end of file, exiting with status 2\n");
            return 2;
        }

        return passed == tests ? 0 : 1;
    }

    private bool ReadFailMarker(string line)
    {
        if (line is not (FailMarker or FailIgnoringMessageMarker))
        {
            return false;
        }

        mustFail = true;
        checkMessage = line == FailMarker;
        keepsErrors = true;
        return true;
    }

    /// <summary>Reads past the rest of a test.</summary>
    private void DiscardTest()
    {
        string? line = lines.Read();
        while (line is not null && !IsBlankOrComment(line))
        {
            line = lines.Read();
        }

        mustFail = false;
        checkMessage = false;
    }

    private void FailAsMalformed()
    {
        invalid++;
        DiscardTest();
    }

    /// <summary>Runs one test.</summary>
    /// <returns>Whether to go on: not when the file ends before the test's input.</returns>
    private bool RunTest(string program)
    {
        tests++;
        Write($"Test #{tests + toSkip}: '{program}' at line number {lines.Number}\n");
        JqCompilation compilation = compiler.Compile(program, []);
        if (!compilation.Succeeded)
        {
            ReportCompileErrors(compilation.RenderErrors("\n"));
        }

        if (mustFail)
        {
            CheckFailure(program, compilation.Succeeded);
            return true;
        }

        if (!compilation.Succeeded)
        {
            Write($"*** Test program failed to compile at line {lines.Number}: {program}\n");
            FailAsMalformed();
            return true;
        }

        return RunInput(program, compilation);
    }

    private void ReportCompileErrors(string rendered)
    {
        if (!keepsErrors)
        {
            streams.WriteError(rendered);
            return;
        }

        // The last message jq's error callback is given that is an error: not the count of them that follows.
        string messages = rendered[..(rendered.LastIndexOf('\n', rendered.Length - 2) + 1)];
        string last = messages[Math.Max(messages.LastIndexOf(CompileErrorStart, StringComparison.Ordinal), 0)..^1];
        errorMessage = last[..Math.Min(last.Length, LongestErrorMessage)];
    }

    private void CheckFailure(string program, bool compiled)
    {
        keepsErrors = false;
        if (compiled)
        {
            Write($"*** Test program compiled successfully, but should fail at line number {lines.Number}: {program}\n");
            FailAsMalformed();
            return;
        }

        if (MatchErrorMessage(program) is not { } unmatched)
        {
            FailAsMalformed();
            return;
        }

        if (checkMessage && unmatched.Length > 0)
        {
            Write($"*** Erroneous program failed with extra message '{unmatched.Split('\n')[0]}' at line {lines.Number}: {program}\n");
            invalid++;
        }
        else
        {
            passed++;
        }

        mustFail = false;
        checkMessage = false;
    }

    /// <summary>Reads the rest of a <c>%%FAIL</c> test, matching its lines against the error message.</summary>
    /// <returns>What of the message no line matched, or <see langword="null"/> when a line differs from it.</returns>
    private string? MatchErrorMessage(string program)
    {
        string rest = errorMessage;
        for (string? line = lines.Read(); line is not null && !IsBlankOrComment(line); line = lines.Read())
        {
            if (!checkMessage)
            {
                continue;
            }

            string expected = WithoutLineEnd(line);
            if (!rest.StartsWith(expected, StringComparison.Ordinal))
            {
                Write($"*** Erroneous program failed with '{rest.Split('\n')[0]}', but expected '{expected}' at line number {lines.Number}: {program}\n");
                return null;
            }

            rest = AfterMatched(rest, expected.Length);
        }

        return rest;
    }

    /// <summary>The message after its first <paramref name="length"/> characters and the line end that follows them, if one does.</summary>
    private static string AfterMatched(string message, int length)
    {
        string rest = message[length..];
        return rest.StartsWith('\n') ? rest[1..] : rest;
    }

    private bool RunInput(string program, JqCompilation compilation)
    {
        string? line = lines.Read();
        if (line is null)
        {
            invalid++;
            return false;
        }

        JqValue? input = Parse(line);
        if (input is null)
        {
            Write($"*** Input is invalid on line {lines.Number}: {line}\n");
            FailAsMalformed();
            return true;
        }

        using IEnumerator<JqValue> outputs = compilation.Run(input, context).GetEnumerator();
        CheckOutputs(program, outputs);
        return true;
    }

    private void CheckOutputs(string program, IEnumerator<JqValue> outputs)
    {
        bool pass = true;
        for (string? line = ReadLineOfTest(); line is not null; line = ReadLineOfTest())
        {
            OutputCheck check = CheckOutput(program, line, outputs);
            if (check is OutputCheck.Malformed or OutputCheck.Missing)
            {
                return;
            }

            pass &= check == OutputCheck.Right;
        }

        passed += pass && GivesNoMore(program, outputs) ? 1 : 0;
    }

    /// <summary>The next line of the test being read, or <see langword="null"/> once a blank line, a comment or the file's end ends it.</summary>
    private string? ReadLineOfTest() => lines.Read() is { } line && !IsBlankOrComment(line) ? line : null;

    /// <summary>Checks the program's next output against one line. A malformed line or a missing output ends the test.</summary>
    private OutputCheck CheckOutput(string program, string line, IEnumerator<JqValue> outputs)
    {
        JqValue? expected = Parse(line);
        if (expected is null)
        {
            Write($"*** Expected result is invalid on line {lines.Number}: {line}\n");
            FailAsMalformed();
            return OutputCheck.Malformed;
        }

        if (NextOutput(outputs) is not { } actual)
        {
            Write($"*** Insufficient results for test at line number {lines.Number}: {program}\n");
            return OutputCheck.Missing;
        }

        return IsRight(program, line, expected, actual) ? OutputCheck.Right : OutputCheck.Wrong;
    }

    /// <summary>jq's two checks of an output: both are made, and each says what it found.</summary>
    private bool IsRight(string program, string line, JqValue expected, JqValue actual) =>
        IsExpected(program, expected, actual) & SurvivesReparsing(line, expected);

    private bool GivesNoMore(string program, IEnumerator<JqValue> outputs)
    {
        if (NextOutput(outputs) is not { } extra)
        {
            return true;
        }

        Write($"*** Superfluous result: {Dump(extra)} for test at line number {lines.Number}, {program}\n");
        invalid++;
        return false;
    }

    /// <summary>The next output, or <see langword="null"/> once the program ended, halted or failed.</summary>
    private static JqValue? NextOutput(IEnumerator<JqValue> outputs)
    {
        try
        {
            return outputs.MoveNext() ? outputs.Current : null;
        }
        catch (Exception exception) when (exception is JqError or JqHalt)
        {
            return null;
        }
    }

    private bool IsExpected(string program, JqValue expected, JqValue actual)
    {
        if (AreEqual(expected, actual))
        {
            return true;
        }

        Write($"*** Expected {Dump(expected)}, but got {Dump(actual)} for test at line number {lines.Number}: {program}\n");
        return false;
    }

    /// <summary>Whether the expected value, written and read again, still equals itself, which jq checks of each one.</summary>
    private bool SurvivesReparsing(string line, JqValue expected)
    {
        JqValue reparsed = Parse(Dump(expected))!;
        if (AreEqual(expected, reparsed))
        {
            return true;
        }

        Write($"*** Expected result should be equal after reparsing, but got {Dump(reparsed)} for test at line {lines.Number}: {line}\n");
        return false;
    }

    /// <summary>jq's <c>jv_equal</c>, asked as its <c>==</c> operator.</summary>
    private bool AreEqual(JqValue left, JqValue right) => ((JqBoolean)equality.Run(new JqArray([left, right]), context).Single()).Value;

    private void Write(FormattableString text) => streams.WriteOutput(text.ToString(CultureInfo.InvariantCulture));
}
