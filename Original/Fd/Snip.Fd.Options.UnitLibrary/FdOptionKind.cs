namespace Snip.Fd.Options;

/// <summary>How an fd option takes its values, as clap defines it.</summary>
internal enum FdOptionKind
{
    /// <summary>A switch with no value; a repeat moves it to the end of the used options.</summary>
    Flag,

    /// <summary>One value; a repeat replaces it and moves it to the end of the used options.</summary>
    SingleValue,

    /// <summary>One value, only when attached with <c>=</c>, or none; a repeat replaces it and moves it to the end of the used options.</summary>
    OptionalAttachedValue,

    /// <summary>One value per occurrence, appended.</summary>
    AppendedValue,

    /// <summary>A command: every following argument up to <c>;</c>, appended per occurrence.</summary>
    Command,
}
