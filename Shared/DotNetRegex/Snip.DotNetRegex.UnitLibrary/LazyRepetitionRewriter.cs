using System.Text;
using System.Text.RegularExpressions;

namespace Snip.DotNetRegex;

/// <summary>
/// Writes lazy repetitions of what can match no text another way for .NET's engine that backtracks, which in .NET 10 loses count in them and can
/// throw <see cref="IndexOutOfRangeException"/> while matching (ADR-0449). The atom gets an assertion that is always true, which keeps .NET from
/// joining the repetition to one around or inside it, and a repetition without an upper bound gets the highest that .NET does not take for none.
/// </summary>
public static class LazyRepetitionRewriter
{
    private const string AlwaysTrue = @"(?=[\s\S]|\z)";
    private const string MostTurns = "2147483646";
    private static readonly Regex BoundaryOrBackReference = new(@"^\\[bBGZk0-9]", RegexOptions.CultureInvariant);
    private static readonly string[] LookAroundOpenings = ["(?=", "(?!", "(?<=", "(?<!"];

    /// <summary>Rewrites an expression; one without such a repetition stays as it is.</summary>
    /// <param name="expression">A valid .NET expression without <c>(?#</c> comments, which <see cref="PatternAtomReader"/> does not read.</param>
    /// <param name="options">Its options.</param>
    public static string Rewrite(string expression, RegexOptions options) =>
        new Writing([.. PatternAtomReader.ReadTokens(expression, options)]).Run();

    /// <summary>
    /// Appends the lazy quantifier of a repetition of what can match no text to a pattern that ends with what it repeats, rewriting both.
    /// </summary>
    /// <param name="pattern">The pattern so far.</param>
    /// <param name="atomStart">Where what is repeated starts in it.</param>
    /// <param name="quantifier">The lazy .NET quantifier, with its <c>?</c>.</param>
    public static void AppendRepetition(StringBuilder pattern, int atomStart, string quantifier)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(quantifier);
        pattern.Insert(atomStart, "(?:").Append(AlwaysTrue).Append(')').Append(quantifier switch
        {
            "*?" => $"{{0,{MostTurns}}}?",
            "+?" => $"{{1,{MostTurns}}}?",
            _ => quantifier.Replace(",}", $",{MostTurns}}}", StringComparison.Ordinal),
        });
    }

    /// <summary>An open group.</summary>
    private sealed class Group(int start, bool conditional)
    {
        public int Start { get; } = start;

        public bool Conditional { get; } = conditional;

        public bool HasBar { get; set; }
    }

    /// <summary>One pass over the pieces of an expression, writing it again.</summary>
    private sealed class Writing(List<PatternToken> tokens)
    {
        private readonly StringBuilder output = new();
        private readonly Stack<Group> groups = [];
        private readonly EmptyMatchTracker emptiness = new();
        private int atomStart;
        private int index;
        private bool conditionComes;

        public string Run()
        {
            for (; index < tokens.Count; index++)
            {
                Write(tokens[index]);
            }

            return output.ToString();
        }

        private void Write(PatternToken token)
        {
            if (token.Atom is PatternAtom atom)
            {
                Piece(atom);
            }
            else if (IsIgnored(token))
            {
                output.Append(token.Text);
            }
            else
            {
                WriteStructure(token.Text);
            }
        }

        // What has no atom and is no structure: white space and comments under (?x).
        private static bool IsIgnored(PatternToken token) =>
            token.Atom is null && (token.Text[0] == '#' || string.IsNullOrWhiteSpace(token.Text));

        private void Piece(PatternAtom atom)
        {
            emptiness.Piece(atom.IsAnchor || MayMatchNoText(atom.Text));
            atomStart = output.Length;
            output.Append(atom.Text);
        }

        // Boundaries, \G and \Z, and back-references, which match what their group did.
        private static bool MayMatchNoText(string atom) => BoundaryOrBackReference.IsMatch(atom);

        private void WriteStructure(string text)
        {
            switch (text[0])
            {
                case '(':
                    Open(text);
                    break;
                case ')':
                    Close();
                    break;
                case '|':
                    Bar();
                    break;
                default:
                    Repeat(text);
                    break;
            }
        }

        private void Open(string text)
        {
            // Options alone, as (?i), open no group.
            if (!text.EndsWith(')'))
            {
                emptiness.Open(conditionComes || LookAroundOpenings.Contains(text));

                // The reader gives "(?" alone for a conditional, whose condition is the group that follows.
                conditionComes = text == "(?";
                groups.Push(new Group(output.Length, conditionComes));
            }

            output.Append(text);
        }

        private void Close()
        {
            Group group = groups.Pop();

            // A conditional without a second branch matches no text when its condition fails.
            if (group.Conditional && !group.HasBar)
            {
                emptiness.Bar();
            }

            emptiness.Close();
            output.Append(')');
            atomStart = group.Start;
        }

        private void Bar()
        {
            if (groups.TryPeek(out Group? group))
            {
                group.HasBar = true;
            }

            emptiness.Bar();
            output.Append('|');
        }

        private void Repeat(string quantifier)
        {
            bool isLazy = TryTakeLazyMark(out string between);
            if (isLazy && emptiness.LastMayBeEmpty)
            {
                output.Append(between);
                AppendRepetition(output, atomStart, quantifier + "?");
            }
            else
            {
                output.Append(quantifier).Append(between).Append(isLazy ? "?" : string.Empty);
            }

            emptiness.Repeat(quantifier);
        }

        /// <summary>Takes the <c>?</c> that makes the quantifier just read lazy, and what <c>(?x)</c> passes over before it.</summary>
        private bool TryTakeLazyMark(out string between)
        {
            int next = NextNotIgnored();
            bool isLazy = next < tokens.Count && tokens[next].Text == "?";
            between = isLazy ? string.Concat(tokens.Take(next).Skip(index + 1).Select(token => token.Text)) : string.Empty;
            index = isLazy ? next : index;
            return isLazy;
        }

        private int NextNotIgnored()
        {
            int next = index + 1;
            while (next < tokens.Count && IsIgnored(tokens[next]))
            {
                next++;
            }

            return next;
        }
    }
}
