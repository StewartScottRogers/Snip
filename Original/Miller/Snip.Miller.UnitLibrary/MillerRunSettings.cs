using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>What the runs of one command share: with <c>-I</c>, the run of the whole command line and that of each file.</summary>
/// <param name="FloatFormat">How the command writes floats. As in mlr, a format stays for the later files of <c>-I</c> until one of their runs sets another.</param>
/// <param name="ErrorReasons">Whether error values carry their reasons, as <c>-x</c> needs.</param>
/// <param name="RunColours">The colours of what is written anywhere but at the end of a chain.</param>
/// <param name="OutputColours">Which colours the flags and the variables give. mlr reads the variables once, so a program that changes them through <c>ENV</c> changes no colour.</param>
/// <param name="ProgramError">Standard error for what the user's own program writes, which keeps every character; the run's own messages go to the invocation's.</param>
internal sealed record MillerRunSettings(MillerFloatOutputFormat FloatFormat, MillerErrorReasons ErrorReasons, MillerRunColours RunColours, MillerOutputColours OutputColours, TextWriter ProgramError);
