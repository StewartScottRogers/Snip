using System.Text.RegularExpressions;

namespace Snip.GoRegex;

/// <summary>Gives .NET's <see cref="Regex"/> a runner that finds matches with a <see cref="GoRegexMachine"/>.</summary>
/// <param name="program">The program to run.</param>
internal sealed class GoRegexRunnerFactory(GoRegexProgram program) : RegexRunnerFactory
{
    /// <inheritdoc/>
    protected override RegexRunner CreateInstance() => new Runner(program);

    private sealed class Runner(GoRegexProgram program) : RegexRunner
    {
        private readonly GoRegexMachine _machine = new(program);

        protected override void Scan(ReadOnlySpan<char> text)
        {
            ReadOnlySpan<int> captures = _machine.Match(text, runtextpos + (IsInsidePair(text, runtextpos) ? 1 : 0));
            for (int slot = 0; slot < captures.Length; slot += 2)
            {
                if (captures[slot] >= 0)
                {
                    Capture(slot / 2, captures[slot], captures[slot + 1]);
                }
            }

            runtextpos = captures.IsEmpty ? text.Length : captures[1];
        }

        // After an empty match .NET moves on by one UTF-16 unit, which can be half a code point.
        private static bool IsInsidePair(ReadOnlySpan<char> text, int position) =>
            position > 0 && position < text.Length && char.IsSurrogatePair(text[position - 1], text[position]);
    }
}
