using Snip.Command.Abstractions;

namespace Snip.Gdu;

/// <summary>
/// Runs gdu's cobra subcommands as gdu 6.0.0 does: <c>help [command]</c> prints that command's help,
/// <c>completion</c> its own help, and <c>completion &lt;shell&gt;</c> the shell's completion script.
/// A bad flag prints <c>Error: </c> and pflag's message and exits 1.
/// </summary>
internal static class GduSubcommandRun
{
    /// <summary>Runs <paramref name="target"/>, which is <c>help</c>, <c>completion</c> or a shell's completion command.</summary>
    /// <param name="target">The subcommand and its arguments.</param>
    /// <param name="invocation">The run's streams.</param>
    /// <param name="environment">The machine: its processor count, which gdu's root help names, and its terminal.</param>
    /// <returns>gdu's exit code.</returns>
    public static int Run(GduCommandTarget target, SnipInvocation invocation, GduEnvironment environment)
    {
        GduSubcommandFlags flags = GduSubcommandFlags.Parse(target.Arguments, target.Kind == GduCommandKind.CompletionShell);
        if (flags.Error is not null)
        {
            return GduExit.Failure(environment, invocation, flags.Error);
        }

        string? text = target.Kind switch
        {
            GduCommandKind.Help => flags.Help ? GduHelpTexts.Help : HelpTopic(flags.Arguments, environment.ProcessorCount),
            GduCommandKind.Completion => GduHelpTexts.Completion,
            _ => ShellText(target.Shell!, flags),
        };
        if (text is null)
        {
            return GduExit.Failure(environment, invocation, $"unknown command {GoQuoted(flags.Arguments[0])} for \"gdu completion {target.Shell}\"");
        }

        invocation.Output.Write(text);
        return GduExit.Success;
    }

    // cobra's help command finds its topic as the root finds a command; a word that names none is the root.
    private static string HelpTopic(IReadOnlyList<string> topic, int processorCount)
    {
        GduCommandTarget target = GduCommandFinder.Find(topic);
        return target.Kind switch
        {
            GduCommandKind.Help => GduHelpTexts.Help,
            GduCommandKind.Completion => GduHelpTexts.Completion,
            GduCommandKind.CompletionShell => GduHelpTexts.Shell(target.Shell!),
            _ => GduHelpTexts.Root(processorCount),
        };
    }

    // A shell's command takes no arguments (cobra.NoArgs), checked after its help flag.
    private static string? ShellText(string shell, GduSubcommandFlags flags)
    {
        if (flags.Help)
        {
            return GduHelpTexts.Shell(shell);
        }

        return flags.Arguments.Count > 0 ? null : GduHelpTexts.Script(shell, !flags.NoDescriptions);
    }

    private static string GoQuoted(string text) => Report.Json.GoQuotedText.Quote(text);
}
