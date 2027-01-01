using System.Globalization;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.Modules;
using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;
using Snip.Jq.Options;

namespace Snip.Jq;

/// <summary>
/// <c>--run-tests</c>, translated from <c>jq_testsuite</c> in jq-1.8.2's <c>src/jq_test.c</c>: the arguments after it
/// are <c>--skip n</c>, <c>--take n</c> and test files, run in order; with no file the tests come from standard input
/// (ADR-0600). The programs are compiled with no <c>--arg</c> variables, no inputs and no search path but <c>-L</c>'s.
/// </summary>
/// <param name="system">The environment, files and platform.</param>
/// <param name="commandLine">The options read before <c>--run-tests</c>.</param>
/// <param name="standardInput">Standard input.</param>
/// <param name="streams">Standard output and standard error.</param>
/// <param name="cancellation">Stops the run.</param>
internal sealed class JqTestSuite(JqSystem system, JqCommandLine commandLine, TextReader standardInput, JqStreams streams, CancellationToken cancellation)
{
    /// <summary>
    /// What jq writes after every file passed: the headings of its self-tests of its C API. Snip has no such API, so
    /// it writes them and runs nothing under them (ADR-0600).
    /// </summary>
    private const string SelfTestHeadings = """
        Test jq_state: .[]
        Test jq_state: .[] | if .%2 == 0 then halt_error else . end
        Test jq_compile_args with array args
          subtest: 42
          subtest: $val
          subtest: $x + $y
          subtest: $a + $b + $c
          subtest: $x * $y
        Test jq recompile on same state
        Test jq exhaust and reuse

        """;

    private const int Failed = 1;
    private const int FileBlockLength = 65536;

    /// <summary>What a shell reports for a program that <c>abort</c> ended: 128 and SIGABRT's number.</summary>
    private const int Aborted = 134;

    /// <summary>The exit code of the same abort in jq's Windows build, <c>0xC0000409</c>.</summary>
    private const int AbortedOnWindows = -1073740791;

    private int skip = -1;
    private int take = -1;

    /// <summary>Runs the tests.</summary>
    /// <param name="arguments">The arguments after <c>--run-tests</c>.</param>
    /// <returns>jq's exit code: 0 when every test passed, 1 when one failed or a file could not be opened, 2 when <c>--skip</c> passed the end.</returns>
    public int Run(IReadOnlyList<string> arguments)
    {
        try
        {
            int status = RunArguments(arguments);
            if (status == 0)
            {
                streams.WriteOutput(SelfTestHeadings.ReplaceLineEndings("\n"));
            }

            return status;
        }
        catch (JqStackExhausted exhausted)
        {
            streams.WriteError(exhausted.Message + "\n");
            return system.Windows ? AbortedOnWindows : Aborted;
        }
    }

    /// <summary>C's <c>atoi</c>: leading white space, a sign and digits; anything else ends the number.</summary>
    private static int ToInteger(string text)
    {
        string trimmed = text.TrimStart(' ', '\t', '\n', '\v', '\f', '\r');
        int sign = trimmed.StartsWith('-') ? -1 : 1;
        long value = 0;
        foreach (char digit in trimmed.Skip(trimmed.StartsWith('-') || trimmed.StartsWith('+') ? 1 : 0))
        {
            if (!char.IsAsciiDigit(digit))
            {
                break;
            }

            value = Math.Min((value * 10) + (digit - '0'), int.MaxValue);
        }

        return (int)value * sign;
    }

    private int RunArguments(IReadOnlyList<string> arguments)
    {
        bool ranFile = false;
        int status = 0;
        for (int index = 0; index < arguments.Count && status == 0; index++)
        {
            status = RunArgument(arguments, ref index, ref ranFile);
        }

        return status != 0 || ranFile ? status : RunTests(StandardInputBlocks());
    }

    private int RunArgument(IReadOnlyList<string> arguments, ref int index, ref bool ranFile)
    {
        string argument = arguments[index];
        if (argument is "--skip" or "--take")
        {
            return SetLimit(argument, arguments.ElementAtOrDefault(++index));
        }

        ranFile = true;
        return RunFile(argument);
    }

    private int SetLimit(string option, string? value)
    {
        if (value is null)
        {
            streams.WriteError(string.Create(CultureInfo.InvariantCulture, $"{option} requires an argument\n"));
            return Failed;
        }

        if (option == "--skip")
        {
            skip = ToInteger(value);
        }
        else
        {
            take = ToInteger(value);
        }

        return 0;
    }

    private int RunFile(string path)
    {
        JqInputFile file = system.Files.OpenInput(path);
        if (file.Content is not null)
        {
            using Stream content = file.Content;
            IEnumerable<ReadOnlyMemory<byte>> blocks = FileBlocks(content);
            return RunTests(system.Windows ? JqTextModeInput.TranslateBlocks(blocks) : blocks);
        }

        // Elsewhere than Windows fopen opens a directory and the first read of it fails, so jq finds no test in it.
        if (file.OpenFailure == "Is a directory")
        {
            return RunTests([]);
        }

        streams.WriteError($"fopen: {file.OpenFailure}\n");
        return Failed;
    }

    /// <summary>A file's blocks; a failure to read ends it, as <c>fgets</c> ends it for jq.</summary>
    private static IEnumerable<ReadOnlyMemory<byte>> FileBlocks(Stream content)
    {
        byte[] block = new byte[FileBlockLength];
        for (int length = ReadBlock(content, block); length > 0; length = ReadBlock(content, block))
        {
            yield return block.AsMemory(0, length);
        }
    }

    private static int ReadBlock(Stream content, byte[] block)
    {
        try
        {
            return content.Read(block, 0, block.Length);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }

    private IEnumerable<ReadOnlyMemory<byte>> StandardInputBlocks()
    {
        IEnumerable<ReadOnlyMemory<byte>> blocks = JqInputs.Blocks(standardInput);
        return system.Windows && !commandLine.Binary ? JqTextModeInput.TranslateBlocks(blocks) : blocks;
    }

    private int RunTests(IEnumerable<ReadOnlyMemory<byte>> blocks)
    {
        JqObject environment = new(system.ReadEnvironment().Select(variable => new KeyValuePair<string, JqValue>(variable.Key, new JqString(variable.Value))));
        JqModuleSettings modules = new(system.Files)
        {
            SearchPaths = commandLine.LibraryPaths?.Select(system.Files.ResolvePath).ToArray() ?? [],
            Home = system.Home,
        };
        JqBuiltinCatalogue catalogue = JqBuiltinSet.Catalogue(system, modules, new JqTestProcessHost(environment));
        catalogue.Register(new JqTestUnsetOrigin("get_jq_origin"));
        catalogue.Register(new JqTestUnsetOrigin("get_prog_origin"));
        JqCompiler compiler = new(catalogue, modules);
        JqRunContext context = new() { Environment = environment, GeneratorLimit = system.GeneratorLimit, Cancellation = cancellation };
        using JqTestLines lines = new(blocks);
        return new JqTestFile(lines, compiler, context, streams).Run(skip, take);
    }
}
