using Snip.Jq.Builtins.Dates;
using Snip.Jq.Builtins.Math;
using Snip.Jq.Builtins.Paths;
using Snip.Jq.Builtins.Strings;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Core;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.Modules;
using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;
using Snip.Jq.Options;

namespace Snip.Jq;

/// <summary>
/// One run of <c>snip json</c> once its command line is read, translated from <c>main</c> and <c>process</c> in
/// jq-1.8.2's <c>src/main.c</c>: the colours, the program (its text or <c>-f</c> file), the module settings, the
/// compile, then each input through the program, and jq's exit code. Standard output is never a terminal here, so
/// there is no colour without <c>-C</c> and the program defaults to <c>.</c>.
/// </summary>
/// <param name="system">The environment, files and platform.</param>
/// <param name="commandLine">The options read.</param>
/// <param name="standardInput">Standard input.</param>
/// <param name="streams">Standard output and standard error.</param>
/// <param name="cancellation">Stops the run.</param>
internal sealed class JqRun(JqSystem system, JqCommandLine commandLine, TextReader standardInput, JqStreams streams, CancellationToken cancellation)
{
    /// <summary>jq's <c>JQ_OK_NULL_KIND</c>: the last output was <c>false</c> or <c>null</c>.</summary>
    private const int OkNullKind = -1;

    /// <summary>jq's <c>JQ_OK_NO_OUTPUT</c>: the program gave no output.</summary>
    private const int OkNoOutput = -4;

    /// <summary>The program when none is given and standard input or output is not a terminal, which here is always.</summary>
    private const string DefaultProgram = ".";

    private const int SystemError = 2;
    private const int CompileError = 3;
    private const int UnknownError = 5;

    /// <summary>What a shell reports for a program that <c>abort</c> ended, as jq does when its stack cannot grow: 128 and SIGABRT's number.</summary>
    private const int Aborted = 134;

    /// <summary>The exit code of the same abort in jq's Windows build, <c>0xC0000409</c>.</summary>
    private const int AbortedOnWindows = -1073740791;

    private readonly JqInputs inputs = new(commandLine.InputFiles, commandLine.ToInputOptions(), standardInput, system, commandLine.Binary, streams.WriteError, cancellation);
    private JqOutputOptions output = new();
    private bool halted;

    /// <summary>jq's <c>last_result</c>: -1 before any input gave output, 0 when the last that did ended in <c>false</c> or <c>null</c>, 1 otherwise.</summary>
    private int lastResult = -1;

    /// <summary>Runs the program over the inputs.</summary>
    /// <returns>jq's exit code.</returns>
    public int Run()
    {
        if (!JqColours.TryParse(system.ReadVariable("JQ_COLORS"), out JqColours colours))
        {
            streams.WriteError("Failed to set $JQ_COLORS\n");
        }

        output = commandLine.ToOutputOptions(commandLine.WritesColour(colourByDefault: false) ? colours : null);
        if (!commandLine.FromFile)
        {
            return Run(commandLine.Program ?? DefaultProgram, system.Files.ResolvePath("."));
        }

        if (commandLine.Program is null)
        {
            streams.WriteError(JqUsageText.ShortUsage);
            return SystemError;
        }

        return RunProgramFile(commandLine.Program);
    }

    /// <summary>
    /// The end of <c>main</c>: without <c>-e</c> a negative result exits 0; with it the result's absolute value, or what
    /// <paramref name="lastResult"/> says when there was no output (a <c>halt_error(-4)</c> counts as none, as in jq).
    /// </summary>
    private static int ExitCode(bool exitStatus, int result, int lastResult)
    {
        if (!exitStatus)
        {
            return Math.Max(result, 0);
        }

        return result != OkNoOutput ? AbsoluteValue(result)
            : lastResult switch { -1 => -OkNoOutput, 0 => -OkNullKind, _ => 0 };
    }

    /// <summary>C's <c>abs</c>, which leaves the least integer as it is where <see cref="Math.Abs(int)"/> throws.</summary>
    private static int AbsoluteValue(int value) => value < 0 ? unchecked(-value) : value;

    private int RunProgramFile(string path)
    {
        JqModuleFileContent content = system.Files.Load(path);
        if (content.Bytes is null)
        {
            streams.WriteError($"jq: Could not open {path}: {content.OpenFailure}\n");
            return SystemError;
        }

        if (content.Bytes.Contains((byte)0))
        {
            streams.WriteError("jq: program file contains NUL bytes\n");
            return SystemError;
        }

        string directory = Path.GetDirectoryName(path) is { Length: > 0 } name ? name : ".";
        return Run(JqUtf8.Decode(content.Bytes), system.Files.ResolvePath(directory));
    }

    private int Run(string program, string programOrigin)
    {
        JqObject environment = new(system.ReadEnvironment().Select(variable => new KeyValuePair<string, JqValue>(variable.Key, new JqString(variable.Value))));
        JqModuleSettings modules = ModuleSettings(programOrigin);
        JqProcessHost host = new(environment, inputs, output.Dump, streams, cancellation);
        Dictionary<string, JqValue> variables = GlobalVariables();
        JqCompilation compilation = new JqCompiler(Catalogue(modules, host), modules).Compile(program, variables.Keys);
        if (!compilation.Succeeded)
        {
            streams.WriteError(compilation.RenderErrors("\n"));
            return CompileError;
        }

        JqRunContext context = new() { Inputs = inputs, Environment = environment, Variables = variables, GeneratorLimit = system.GeneratorLimit, Cancellation = cancellation };
        try
        {
            int result = commandLine.NullInput ? Process(compilation, JqValue.Null, context) : ProcessInputs(compilation, context);
            return ExitCode(commandLine.ExitStatus, inputs.Failures > 0 ? SystemError : result, lastResult);
        }
        catch (JqStackExhausted exhausted)
        {
            streams.WriteError(exhausted.Message + "\n");
            return system.Windows ? AbortedOnWindows : Aborted;
        }
        finally
        {
            inputs.Dispose();
        }
    }

    /// <summary>The main loop: each input through the program until the inputs end, a file fails to open, a parse error (not ignored under <c>--seq</c>) or a halt.</summary>
    private int ProcessInputs(JqCompilation compilation, JqRunContext context)
    {
        int result = OkNoOutput;
        for (JqReadResult read = NextInput(); read.Outcome != JqReadOutcome.End; read = NextInput())
        {
            if (read.Outcome == JqReadOutcome.Value)
            {
                result = Process(compilation, read.Value!, context);
                RecordLastResult(result);
            }
            else if (!ReportParseError(read.ErrorMessage!))
            {
                return UnknownError;
            }
        }

        return result;
    }

    private JqModuleSettings ModuleSettings(string programOrigin)
    {
        return new JqModuleSettings(system.Files)
        {
            SearchPaths = commandLine.LibraryPaths?.Select(system.Files.ResolvePath).ToArray() ?? JqModuleSettings.DefaultSearchPaths,
            JqOrigin = system.JqOrigin,
            ProgramOrigin = programOrigin,
            Home = system.Home,
        };
    }

    /// <summary>The next input, or the end once a file failed to open or the program halted.</summary>
    private JqReadResult NextInput() => inputs.Failures == 0 && !halted ? inputs.Next() : JqReadResult.End;

    /// <summary>jq's <c>last_result</c> update after one input: only when the program gave output.</summary>
    private void RecordLastResult(int result)
    {
        if (result is <= 0 and not OkNoOutput)
        {
            lastResult = result == OkNullKind ? 0 : 1;
        }
    }

    /// <summary>Reports an input parse error; it stops the run, unless <c>--seq</c> ignores it.</summary>
    /// <returns>Whether reading goes on.</returns>
    private bool ReportParseError(string message)
    {
        string verb = commandLine.Seq ? "ignoring parse error" : "parse error";
        streams.WriteError($"jq: {verb}: {message}\n");
        return commandLine.Seq;
    }

    /// <summary><c>process</c>: runs the program on one input, writes its results and reports how it ended.</summary>
    private int Process(JqCompilation compilation, JqValue input, JqRunContext context)
    {
        int result = OkNoOutput;
        try
        {
            foreach (JqValue value in compilation.Run(input, context))
            {
                if (!JqResultWriter.TryFormat(value, output, out string text, cancellation))
                {
                    return ReportError(new JqError(JqResultWriter.NulWithRawOutput0Message));
                }

                streams.WriteOutput(text);
                FlushWhenUnbuffered();
                result = IsFalseOrNull(value) ? OkNullKind : 0;
            }
        }
        catch (JqHalt halt)
        {
            halted = true;
            streams.WriteError(JqMessageText.HaltMessage(halt, "\n", cancellation));
            return halt.Code;
        }
        catch (JqError error)
        {
            return ReportError(error);
        }

        return result;
    }

    private static bool IsFalseOrNull(JqValue value) => value.Kind == JqValueKind.Null || value is JqBoolean { Value: false };

    private void FlushWhenUnbuffered()
    {
        if (commandLine.Unbuffered)
        {
            streams.FlushOutput();
        }
    }

    private int ReportError(JqError error)
    {
        string kind = error.IsString ? string.Empty : " (not a string)";
        streams.WriteError($"jq: error (at {inputs.Position}){kind}: {error.Describe(cancellation)}\n");
        return UnknownError;
    }

    private JqBuiltinCatalogue Catalogue(JqModuleSettings modules, JqProcessHost host)
    {
        JqBuiltinCatalogue catalogue = new();
        JqCoreBuiltins.Register(catalogue, host);
        JqStringBuiltins.Register(catalogue);
        JqMathBuiltins.Register(catalogue);
        JqPathBuiltins.Register(catalogue);
        JqDateBuiltins.Register(
            catalogue, system.Clock, JqDatePlatforms.FromRuntimeIdentifier(system.RuntimeIdentifier), system.ReadVariable("TZ"), ZoneSource(), TimeLocale());
        JqModuleBuiltins.Register(catalogue, modules, host);
        return catalogue;
    }

    private string? TimeLocale() =>
        JqTimeLocale.FromVariables(system.ReadVariable("LC_ALL"), system.ReadVariable("LC_TIME"), system.ReadVariable("LANG"));

    private JqZoneSource? ZoneSource() => system.ReadZoneFile is { } read ? new JqZoneSource(read, system.ReadVariable("TZDIR")) : null;

    /// <summary>The named arguments, then <c>$ARGS</c>, then <c>$JQ_BUILD_CONFIGURATION</c> unless one was named so.</summary>
    private Dictionary<string, JqValue> GlobalVariables()
    {
        JqObject named = commandLine.NamedArguments;
        Dictionary<string, JqValue> variables = new(StringComparer.Ordinal);
        foreach (string name in named.Keys)
        {
            named.TryGetValue(name, out JqValue? value);
            variables[name] = value!;
        }

        variables["ARGS"] = commandLine.ToArgsValue();
        variables.TryAdd("JQ_BUILD_CONFIGURATION", new JqString(JqUsageText.BuildConfiguration(system.RuntimeIdentifier).TrimEnd('\n')));
        return variables;
    }
}
