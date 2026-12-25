using Snip.Command.Abstractions;
using Snip.Gdu.Options;
using Snip.SideEffects;

namespace Snip.Gdu;

/// <summary>
/// cobra's hidden <c>__complete</c> and <c>__completeNoDesc</c>, which gdu's completion scripts call with
/// the words typed so far: prints one completion per line, then <c>:</c> and the directive the script
/// obeys, and names the directive on standard error. Ported from cobra v1.10.2's <c>completions.go</c>;
/// gdu registers no completions of its own, so only commands and flag names are ever completed.
/// </summary>
internal sealed class GduDynamicCompletion
{
    private const string DebugFileVariable = "BASH_COMP_DEBUG_FILE";
    private static readonly string[] DescriptionVariables = ["GDU_COMPLETION_DESCRIPTIONS", "COBRA_COMPLETION_DESCRIPTIONS"];
    private static readonly HashSet<string> FalseTexts = new(StringComparer.Ordinal) { "0", "f", "F", "false", "FALSE", "False" };

    private static readonly Answer FilesOnly = new([], false, null);
    private static readonly Answer Nothing = new([], true, null);

    private readonly GduCommandTarget _completed;
    private readonly GduCobraCommand _command;
    private readonly int _processorCount;

    private GduDynamicCompletion(GduCommandTarget completed, int processorCount)
    {
        _completed = completed;
        _processorCount = processorCount;
        _command = GduCobraCommand.For(completed, processorCount);
    }

    private bool CompletesItself => IsDynamicCompletion(_completed.Kind);

    /// <summary>Completes the command line in <paramref name="target"/>'s arguments, whose last word is the one being typed.</summary>
    /// <param name="target">The <c>__complete</c> or <c>__completeNoDesc</c> command and its arguments.</param>
    /// <param name="invocation">The run's streams.</param>
    /// <param name="environment">The machine: its processor count and environment variables.</param>
    /// <returns>gdu's exit code: 0, or 1 when there is no word to complete.</returns>
    public static int Run(GduCommandTarget target, SnipInvocation invocation, GduEnvironment environment)
    {
        if (target.Arguments.Count == 0)
        {
            return GduExit.Failure(environment, invocation, "requires at least 1 arg(s), only received 0");
        }

        GduCommandTarget completed = GduCommandFinder.Find([.. target.Arguments.SkipLast(1)]);
        Answer answer = new GduDynamicCompletion(completed, environment.ProcessorCount).Complete(target.Arguments[^1]);
        if (answer.Error is not null)
        {
            ReportError(answer.Error, invocation, environment);
        }

        // cobra has one completion command with two names: completing it by its other name changes the name it answers by.
        GduCommandKind calledAs = IsDynamicCompletion(completed.Kind) ? completed.Kind : target.Kind;
        Print(answer, ShowsDescriptions(calledAs, environment), invocation);
        return GduExit.Success;
    }

    private static bool IsDynamicCompletion(GduCommandKind kind) =>
        kind is GduCommandKind.DynamicCompletion or GduCommandKind.DynamicCompletionWithoutDescriptions;

    private static bool ShowsDescriptions(GduCommandKind calledAs, GduEnvironment environment)
    {
        string? setting = DescriptionVariables.Select(environment.ReadVariable).FirstOrDefault(value => !string.IsNullOrEmpty(value));
        return calledAs == GduCommandKind.DynamicCompletion && (setting is null || !FalseTexts.Contains(setting));
    }

    private static void Print(Answer answer, bool withDescriptions, SnipInvocation invocation)
    {
        foreach ((string text, string description) in answer.Completions)
        {
            invocation.Output.Write(withDescriptions ? $"{text}\t{description}\n" : $"{text}\n");
        }

        (int directive, string name) = answer.WithoutFiles ? (4, "ShellCompDirectiveNoFileComp") : (0, "ShellCompDirectiveDefault");
        invocation.Output.Write($":{directive}\n");
        invocation.Error.Write($"Completion ended with directive: {name}\n");
    }

    // cobra's CompDebug also appends the line to the file the scripts log to; it ignores a file it cannot open.
    // Where file writes are refused it is left alone too: the file is the environment's, not an option of the call (ADR-0213).
    private static void ReportError(string message, SnipInvocation invocation, GduEnvironment environment)
    {
        string line = $"[Debug] [Error] {message}\n";
        string? debugFile = environment.ReadVariable(DebugFileVariable);
        if (!string.IsNullOrEmpty(debugFile) && !SideEffectGate.IsRefusing)
        {
            try
            {
                File.AppendAllText(debugFile, line);
            }
            catch (Exception failure) when (GduOutputFile.IsFileFailure(failure))
            {
                // As in gdu, the message still goes to standard error.
            }
        }

        environment.WriteErrorLines(invocation, [$"[Debug] [Error] {message}"]);
    }

    private Answer Complete(string lastWord)
    {
        // The completion command parses no flags itself, so it only offers their names.
        if (CompletesItself)
        {
            return IsFlagName(lastWord) ? new Answer(FlagNames(lastWord, []), true, null) : FilesOnly;
        }

        GduFlagAtCursor cursor = GduFlagAtCursor.Read(_command, _completed.Arguments, lastWord);
        GduParsedFlags flags = ParseFlags(cursor.Arguments);
        if (flags.Error is not null)
        {
            return FilesOnly with { Error = $"Error while parsing flags from args [{string.Join(' ', cursor.Arguments)}]: {flags.Error}" };
        }

        return cursor.Error is not null && !flags.EndedByTerminator
            ? FilesOnly with { Error = cursor.Error }
            : CompleteParsed(cursor, flags);
    }

    private Answer CompleteParsed(GduFlagAtCursor cursor, GduParsedFlags flags)
    {
        if (flags.SetFlags.Contains("help"))
        {
            return Nothing;
        }

        // After "--" the word is no flag's name, whatever it starts with.
        if (flags.EndedByTerminator)
        {
            return CompleteWord(cursor, flags);
        }

        if (cursor.Flag is not null)
        {
            return FilesOnly;
        }

        return IsFlagName(cursor.ToComplete)
            ? new Answer(FlagNames(cursor.ToComplete, flags.SetFlags), true, null)
            : CompleteWord(cursor, flags);
    }

    private Answer CompleteWord(GduFlagAtCursor cursor, GduParsedFlags flags)
    {
        IReadOnlyList<(string Name, string Description)> offered = OfferedCommands(cursor, flags);
        return new Answer(
            [.. offered.Where(command => command.Name.StartsWith(cursor.ToComplete, StringComparison.Ordinal))],
            _completed.Kind != GduCommandKind.Root || offered.Count > 0,
            null);
    }

    // "help" offers the subcommands of the command its arguments name; any other command its own, as its first word.
    private IReadOnlyList<(string Name, string Description)> OfferedCommands(GduFlagAtCursor cursor, GduParsedFlags flags)
    {
        if (_completed.Kind == GduCommandKind.Help)
        {
            return GduCobraCommand.For(GduCommandFinder.Find(flags.Arguments), _processorCount).Subcommands;
        }

        bool isFirstWord = cursor.Flag is null && flags.Arguments.Count == 0 && flags.SetFlags.Count == 0;
        return isFirstWord ? _command.Subcommands : [];
    }

    private static bool IsFlagName(string word) => word.StartsWith('-') && !word.Contains('=', StringComparison.Ordinal);

    // A flag already given is not offered again unless it takes several values.
    private List<(string Text, string Description)> FlagNames(string prefix, IReadOnlyCollection<string> setFlags) =>
        [.. _command.Flags
            .Where(flag => flag.IsRepeatable || !setFlags.Contains(flag.Name))
            .SelectMany(flag => new[] { (Text: "--" + flag.Name, flag.Usage), (Text: "-" + flag.Shorthand, flag.Usage) })
            .Where(name => name.Text.Length > 1 && name.Text.StartsWith(prefix, StringComparison.Ordinal))];

    private GduParsedFlags ParseFlags(IReadOnlyList<string> arguments)
    {
        if (_completed.Kind == GduCommandKind.Root)
        {
            return GduCommandLine.ParseSetFlags(arguments);
        }

        GduSubcommandFlags flags = GduSubcommandFlags.Parse(arguments, _completed.Kind == GduCommandKind.CompletionShell);
        return new GduParsedFlags(flags.SetFlags, flags.Arguments, flags.EndedByTerminator, flags.Error);
    }

    /// <summary>What a completion request is answered with.</summary>
    /// <param name="Completions">The completions, each with its description.</param>
    /// <param name="WithoutFiles">Whether the shell must not complete file names when there is no completion.</param>
    /// <param name="Error">cobra's message, printed before the answer, else null.</param>
    private sealed record Answer(IReadOnlyList<(string Text, string Description)> Completions, bool WithoutFiles, string? Error);
}
