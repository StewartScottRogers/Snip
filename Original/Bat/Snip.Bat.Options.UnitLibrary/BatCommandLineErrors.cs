using System.Text;

namespace Snip.Bat.Options;

/// <summary>Writes clap's error messages for bat, measured byte for byte against bat 0.27.0.</summary>
/// <param name="programName">The executable's name as clap prints it on usage lines (bat.exe on Windows).</param>
/// <param name="definition">The command the error is about.</param>
internal sealed class BatCommandLineErrors(string programName, BatCommandDefinition definition)
{
    /// <summary>An argument clap does not know.</summary>
    /// <param name="argument">The argument as given ("--bogus", "-x").</param>
    /// <param name="suggestion">The similar argument clap suggests, or null.</param>
    /// <param name="used">The arguments to show on the usage line.</param>
    /// <param name="filesGiven">True when FILE arguments were given.</param>
    /// <returns>The error.</returns>
    public BatCommandLineException UnknownArgument(string argument, (string Name, BatArgumentSpec Spec)? suggestion, IReadOnlyList<BatArgumentSpec> used, bool filesGiven)
    {
        StringBuilder message = new($"error: unexpected argument '{argument}' found\n\n");
        List<BatArgumentSpec> shown = [.. used];
        if (suggestion is { } similar)
        {
            message.Append($"  tip: a similar argument exists: '--{similar.Name}'\n\n");
            AddIfAbsent(shown, similar.Spec);
        }
        else if (definition.TakesFiles)
        {
            message.Append($"  tip: to pass '{argument}' as a value, use '-- {argument}'\n\n");
        }

        return Error(message.Append(Usage(shown, filesGiven)));
    }

    /// <summary>A value given to a flag that takes none.</summary>
    /// <param name="spec">The flag.</param>
    /// <param name="value">The value.</param>
    /// <param name="used">The arguments to show on the usage line.</param>
    /// <returns>The error.</returns>
    public BatCommandLineException UnexpectedValue(BatArgumentSpec spec, string value, IReadOnlyList<BatArgumentSpec> used)
    {
        List<BatArgumentSpec> shown = [.. used];
        AddIfAbsent(shown, spec);
        return Error(new StringBuilder($"error: unexpected value '{value}' for '{spec.Display}' found; no more were expected\n\n").Append(Usage(shown, false)));
    }

    /// <summary>An option given without its value.</summary>
    /// <param name="spec">The option.</param>
    /// <returns>The error.</returns>
    public BatCommandLineException ValueRequired(BatArgumentSpec spec) =>
        Error(new StringBuilder($"error: a value is required for '{spec.Display}' but none was supplied\n").Append(PossibleValuesLine(spec)));

    /// <summary>An empty FILE argument, which clap takes for none given.</summary>
    /// <returns>The error.</returns>
    public BatCommandLineException FileRequired() =>
        Error(new StringBuilder("error: a value is required for '[FILE]...' but none was supplied\n"));

    /// <summary>A value an option does not accept.</summary>
    /// <param name="spec">The option.</param>
    /// <param name="value">The value.</param>
    /// <param name="reason">The value parser's reason, or null when the value is not one of the possible values.</param>
    /// <returns>The error.</returns>
    public BatCommandLineException InvalidValue(BatArgumentSpec spec, string value, string? reason)
    {
        StringBuilder message = new($"error: invalid value '{value}' for '{spec.Display}'");
        return Error(reason is null ? message.Append('\n').Append(PossibleValuesLine(spec)) : message.Append($": {reason}\n"));
    }

    /// <summary>An argument that cannot be repeated, given twice.</summary>
    /// <param name="spec">The argument.</param>
    /// <returns>The error.</returns>
    public BatCommandLineException MultipleTimes(BatArgumentSpec spec) =>
        Error(new StringBuilder($"error: the argument '{spec.Display}' cannot be used multiple times\n\n").Append(Usage([], false)));

    /// <summary>Arguments that cannot be used together.</summary>
    /// <param name="spec">The first of them given.</param>
    /// <param name="conflicts">The arguments given that it cannot be used with.</param>
    /// <param name="used">Every visible argument given.</param>
    /// <param name="filesGiven">True when FILE arguments were given.</param>
    /// <returns>The error.</returns>
    public BatCommandLineException Conflict(BatArgumentSpec spec, IReadOnlyList<BatArgumentSpec> conflicts, IReadOnlyList<BatArgumentSpec> used, bool filesGiven)
    {
        StringBuilder message = new($"error: the argument '{spec.Display}' cannot be used with");
        message.Append(conflicts.Count == 1 ? $" '{conflicts[0].Display}'\n\n" : ":\n" + string.Concat(conflicts.Select(conflict => $"  {conflict.Display}\n")) + "\n");
        return Error(message.Append(Usage([.. used.Except(conflicts)], filesGiven)));
    }

    /// <summary>Arguments that others given need, not given themselves.</summary>
    /// <param name="missing">The arguments not given.</param>
    /// <param name="used">Every visible argument given.</param>
    /// <returns>The error.</returns>
    public BatCommandLineException MissingRequired(IReadOnlyList<BatArgumentSpec> missing, IReadOnlyList<BatArgumentSpec> used) =>
        Error(new StringBuilder("error: the following required arguments were not provided:\n")
            .Append(string.Concat(missing.Select(spec => $"  {spec.Display}\n")) + "\n")
            .Append(Usage([.. missing, .. used], false)));

    private static void AddIfAbsent(List<BatArgumentSpec> shown, BatArgumentSpec spec)
    {
        if (!shown.Contains(spec))
        {
            shown.Add(spec);
        }
    }

    private static string PossibleValuesLine(BatArgumentSpec spec) =>
        spec.PossibleValues.Count == 0 ? string.Empty : $"  [possible values: {string.Join(", ", spec.PossibleValues)}]\n";

    private BatCommandLineException Error(StringBuilder message) => new(message.Append(definition.ErrorFooter).ToString());

    private string Usage(IReadOnlyList<BatArgumentSpec> shown, bool filesGiven)
    {
        string prefix = $"Usage: {programName} {definition.UsageName}";
        string arguments = string.Join(' ', shown.Select(spec => spec.Display));
        return definition.TakesFiles ? prefix + MainUsageTail(arguments, filesGiven) : prefix + (shown.Count == 0 ? "[OPTIONS]" : arguments) + "\n";
    }

    private string MainUsageTail(string arguments, bool filesGiven)
    {
        string files = filesGiven ? "<FILE>..." : "[FILE]...";
        if (arguments.Length > 0)
        {
            return $"{arguments} {files}\n";
        }

        return filesGiven ? files + "\n" : $"[OPTIONS] [FILE]...\n       {programName} <COMMAND>\n";
    }
}
