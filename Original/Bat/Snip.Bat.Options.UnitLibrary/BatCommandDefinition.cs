namespace Snip.Bat.Options;

/// <summary>One clap command of bat: bat itself (with FILE arguments) or its cache subcommand.</summary>
/// <param name="UsageName">The words after the program name on a usage line: empty for bat, "cache " for the subcommand.</param>
/// <param name="TakesFiles">True when the command takes FILE arguments.</param>
/// <param name="Arguments">The arguments, in bat's own order.</param>
internal sealed record BatCommandDefinition(string UsageName, bool TakesFiles, IReadOnlyList<BatArgumentSpec> Arguments)
{
    /// <summary>Finds the argument with a long name or alias, or null.</summary>
    /// <param name="name">The long name without "--".</param>
    /// <returns>The argument, or null.</returns>
    public BatArgumentSpec? FindLong(string name) => Arguments.FirstOrDefault(argument => argument.AnswersToLong(name));

    /// <summary>Finds the argument with a short name, or null.</summary>
    /// <param name="name">The short name.</param>
    /// <returns>The argument, or null.</returns>
    public BatArgumentSpec? FindShort(char name) => Arguments.FirstOrDefault(argument => argument.Short == name);

    /// <summary>Gets the footer clap writes after an error: the subcommand keeps clap's help hint, bat's own command drops it.</summary>
    public string ErrorFooter => TakesFiles ? string.Empty : "\nFor more information, try '--help'.\n";
}
