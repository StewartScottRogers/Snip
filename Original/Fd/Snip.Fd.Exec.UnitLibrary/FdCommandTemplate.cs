namespace Snip.Fd.Exec;

/// <summary>
/// One <c>--exec</c> or <c>--exec-batch</c> command: its arguments as templates, with
/// <c>{}</c> appended as a last argument when none holds a placeholder, as fd does.
/// </summary>
public sealed class FdCommandTemplate
{
    /// <summary>fd's message when a batch command holds more than one placeholder.</summary>
    public const string OnePlaceholderOnlyMessage = "Only one placeholder allowed for batch commands";

    /// <summary>fd's message when a batch command's program is a placeholder.</summary>
    public const string FixedExecutableMessage = "First argument of --exec-batch must be a fixed executable, not a placeholder";

    private FdCommandTemplate(IReadOnlyList<FdArgumentTemplate> arguments) => Arguments = arguments;

    /// <summary>The program and its arguments, as templates.</summary>
    public IReadOnlyList<FdArgumentTemplate> Arguments { get; }

    /// <summary>The template for an <c>--exec</c> command, run once per result.</summary>
    /// <param name="commandLine">The program and its arguments; at least one.</param>
    /// <returns>The command's template.</returns>
    public static FdCommandTemplate ForEachResult(IReadOnlyList<string> commandLine) =>
        new(WithPathWhenNoPlaceholder(ParseArguments(commandLine)));

    /// <summary>The template for an <c>--exec-batch</c> command, run once per batch of results.</summary>
    /// <param name="commandLine">The program and its arguments; at least one.</param>
    /// <returns>The command's template.</returns>
    /// <exception cref="FdExecTemplateException">More than one placeholder, or the program is one.</exception>
    public static FdCommandTemplate ForBatch(IReadOnlyList<string> commandLine)
    {
        List<FdArgumentTemplate> arguments = ParseArguments(commandLine);
        if (arguments.Sum(argument => argument.PlaceholderCount) > 1)
        {
            throw new FdExecTemplateException(OnePlaceholderOnlyMessage);
        }

        if (arguments[0].PlaceholderCount > 0)
        {
            throw new FdExecTemplateException(FixedExecutableMessage);
        }

        return new FdCommandTemplate(WithPathWhenNoPlaceholder(arguments));
    }

    /// <summary>The command line for one result.</summary>
    /// <param name="path">The result's path.</param>
    /// <param name="expander">Expands each placeholder.</param>
    /// <returns>The program and its arguments.</returns>
    public IReadOnlyList<string> ExpandFor(string path, FdPlaceholderExpander expander) =>
        [.. Arguments.Select(argument => argument.Render(path, expander))];

    /// <summary>
    /// The command line for a batch: the argument holding the placeholder is repeated once per
    /// path, in order, and every other argument is kept once.
    /// </summary>
    /// <param name="paths">The batch's paths.</param>
    /// <param name="expander">Expands each placeholder.</param>
    /// <returns>The program and its arguments.</returns>
    public IReadOnlyList<string> ExpandForBatch(IReadOnlyList<string> paths, FdPlaceholderExpander expander)
    {
        ArgumentNullException.ThrowIfNull(paths);
        List<string> commandLine = [];
        foreach (FdArgumentTemplate argument in Arguments)
        {
            if (argument.PlaceholderCount == 0)
            {
                commandLine.Add(argument.Render(string.Empty, expander));
                continue;
            }

            commandLine.AddRange(paths.Select(path => argument.Render(path, expander)));
        }

        return commandLine;
    }

    private static List<FdArgumentTemplate> ParseArguments(IReadOnlyList<string> commandLine)
    {
        ArgumentNullException.ThrowIfNull(commandLine);
        ArgumentOutOfRangeException.ThrowIfZero(commandLine.Count, nameof(commandLine));
        return [.. commandLine.Select(FdArgumentTemplate.Parse)];
    }

    private static List<FdArgumentTemplate> WithPathWhenNoPlaceholder(List<FdArgumentTemplate> arguments)
    {
        if (arguments.All(argument => argument.PlaceholderCount == 0))
        {
            arguments.Add(FdArgumentTemplate.Parse("{}"));
        }

        return arguments;
    }
}
