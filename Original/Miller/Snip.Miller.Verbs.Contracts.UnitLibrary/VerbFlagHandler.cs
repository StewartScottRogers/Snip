namespace Snip.Miller.Verbs.Contracts;

/// <summary>Takes one of a verb's flags: records it in the verb's settings, reading its value from the cursor if it has one.</summary>
/// <typeparam name="TSettings">What the verb's flags are read into.</typeparam>
/// <param name="settings">What the verb's flags are read into.</param>
/// <param name="flag">The flag as written.</param>
/// <param name="cursor">The command line, positioned after the flag.</param>
/// <returns><see langword="null"/>, or the result that stops the run when the flag is wrong.</returns>
public delegate VerbParseResult? VerbFlagHandler<in TSettings>(TSettings settings, string flag, VerbArgumentCursor cursor);
