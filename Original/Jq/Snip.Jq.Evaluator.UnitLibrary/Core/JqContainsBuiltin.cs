using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>contains(b)</c> (<c>jv_contains</c>): a string holds b as a substring, an array holds something containing
/// each of b's elements, an object holds each of b's keys with a value containing b's, and any other value equals b.
/// The two must be of one kind (<c>true</c> and <c>false</c> are two kinds). Past <see cref="JqDepthLimit.Maximum"/>
/// levels it raises <c>Containment check too deep</c>.
/// </summary>
internal sealed class JqContainsBuiltin : JqCancellableBuiltin
{
    /// <inheritdoc/>
    public override string Name => "contains";

    /// <inheritdoc/>
    public override int Arity => 1;

    /// <inheritdoc/>
    public override JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments, CancellationToken cancellation)
    {
        JqValue wanted = arguments[0];
        return SameKind(input, wanted)
            ? Contains(input, wanted, cancellation) ? JqValue.True : JqValue.False
            : throw JqTypeErrors.For(input, wanted, "cannot have their containment checked");
    }

    private static bool SameKind(JqValue left, JqValue right)
    {
        return left.Kind == right.Kind && (left is not JqBoolean boolean || boolean.Value == ((JqBoolean)right).Value);
    }

    // Each open search asks its questions in turn until one gets the answer that settles it: a "no" for the elements or
    // keys that must all be held, a "yes" for the places one element may be held in. Else its answer is the other one.
    private static bool Contains(JqValue whole, JqValue part, CancellationToken cancellation)
    {
        Stack<Search> open = new();
        bool? answer = Ask(new Question(whole, part, 0, InAnyElement: false), open, cancellation);
        while (open.TryPeek(out Search search))
        {
            cancellation.ThrowIfCancellationRequested();
            if (answer != search.SettledBy && search.Questions.MoveNext())
            {
                answer = Ask(search.Questions.Current, open, cancellation);
            }
            else
            {
                open.Pop();
                answer = answer == search.SettledBy ? search.SettledBy : !search.SettledBy;
            }
        }

        return answer == true;
    }

    // Null opens a search, whose answer comes later.
    private static bool? Ask(Question question, Stack<Search> open, CancellationToken cancellation)
    {
        if (question.InAnyElement)
        {
            IEnumerable<Question> places = ((JqArray)question.Whole!).Elements.Select(element => new Question(element, question.Part, question.Depth + 1, InAnyElement: false));
            open.Push(new Search(true, places.GetEnumerator()));
            return null;
        }

        JqDepthLimit.Check(question.Depth, "Containment check too deep");
        return question.Whole is { } whole && SameKind(whole, question.Part) ? AskSameKind(whole, question, open, cancellation) : false;
    }

    private static bool? AskSameKind(JqValue whole, Question question, Stack<Search> open, CancellationToken cancellation) => whole switch
    {
        JqObject value => AskAll(Members(value, (JqObject)question.Part, question.Depth + 1), open),
        JqArray => AskAll(((JqArray)question.Part).Elements.Select(wanted => new Question(whole, wanted, question.Depth, InAnyElement: true)), open),
        JqString text => JqTextSearch.IndexOf(text.Value, ((JqString)question.Part).Value, 0, cancellation) >= 0,
        _ => JqValueEquality.AreEqual(whole, question.Part, cancellation),
    };

    private static bool? AskAll(IEnumerable<Question> questions, Stack<Search> open)
    {
        open.Push(new Search(false, questions.GetEnumerator()));
        return null;
    }

    private static IEnumerable<Question> Members(JqObject whole, JqObject part, int depth)
    {
        return part.Keys.Select(key =>
        {
            whole.TryGetValue(key, out JqValue? member);
            part.TryGetValue(key, out JqValue? wanted);
            return new Question(member, wanted!, depth, InAnyElement: false);
        });
    }

    // Whole is null for a key the object lacks.
    private readonly record struct Question(JqValue? Whole, JqValue Part, int Depth, bool InAnyElement);

    private readonly record struct Search(bool SettledBy, IEnumerator<Question> Questions);
}
