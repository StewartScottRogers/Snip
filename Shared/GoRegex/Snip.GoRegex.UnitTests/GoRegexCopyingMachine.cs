using System.Text;

namespace Snip.GoRegex;

/// <summary>
/// Runs a program over a text as Go's <c>regexp</c> does: every way through the program advances together, one code point
/// at a time, the preferred ones first (a Pike machine). It takes time in proportion to the text and to the program,
/// whatever the pattern, and the leftmost match by the first choices wins. This is the machine as it was before BL-856, which
/// copies every group for every thread: the tests hold <see cref="GoRegexMachine"/> to its answers.
/// </summary>
/// <param name="program">The program.</param>
internal sealed class GoRegexCopyingMachine(GoRegexProgram program)
{
    private const int NoRune = -1;

    private readonly Stack<int[]> _spareCaptures = new();
    private readonly Stack<PendingStep> _pending = new();
    private readonly int[] _captures = new int[2 * program.GroupCount];
    private ThreadList _running = new(program.Instructions.Length);
    private ThreadList _following = new(program.Instructions.Length);
    private bool _matched;

    /// <summary>Finds the first match that starts at a position or after it.</summary>
    /// <param name="text">The whole text.</param>
    /// <param name="position">Where to start looking.</param>
    /// <returns>Where each group starts and ends, two entries a group and -1 for one that took no part, valid until the next call; empty when nothing matches.</returns>
    public ReadOnlySpan<int> Match(ReadOnlySpan<char> text, int position)
    {
        _matched = false;
        while (Skip(text, ref position))
        {
            (int rune, int length) = RuneAt(text, position);
            if (!_matched)
            {
                Start(text, position, rune);
            }

            Advance(text, position, rune, length);
            (_running, _following) = (_following, _running);
            if (length == 0)
            {
                break;
            }

            position += length;
        }

        return _matched ? _captures : [];
    }

    /// <summary>Tells whether there is more to do, moving to the next place a match can start when no thread runs.</summary>
    private bool Skip(ReadOnlySpan<char> text, ref int position)
    {
        if (_running.Count > 0)
        {
            return true;
        }

        if (_matched || (program.IsAnchored && position > 0))
        {
            return false;
        }

        int distance = program.Prefix.Length == 0 ? 0 : text[position..].IndexOf(program.Prefix);
        position += distance;
        return distance >= 0;
    }

    private void Start(ReadOnlySpan<char> text, int position, int rune)
    {
        int[] captures = SpareCaptures();
        Array.Fill(captures, -1);
        captures[0] = position;
        Follow(_running, program.Start, captures, new(position, position == 0 ? NoRune : text[position - 1], rune));
        _spareCaptures.Push(captures);
    }

    private void Advance(ReadOnlySpan<char> text, int position, int rune, int length)
    {
        Place next = new(position + length, rune, RuneAt(text, position + length).Rune);
        for (int index = 0; index < _running.Count; index++)
        {
            (int step, int[]? captures) = _running[index];
            if (captures is null)
            {
                continue;
            }

            GoRegexInstruction instruction = program.Instructions[step];
            if (instruction.Operation == GoRegexOperation.Match)
            {
                Accept(captures, position);
                Drop(index);
                break;
            }

            if (instruction.Set.Contains(rune))
            {
                Follow(_following, instruction.Next, captures, next);
            }

            _spareCaptures.Push(captures);
        }

        _running.Clear();
    }

    private void Accept(int[] captures, int position)
    {
        captures.CopyTo(_captures, 0);
        _captures[1] = position;
        _matched = true;
    }

    /// <summary>Ends the thread that matched and those less preferred.</summary>
    private void Drop(int from)
    {
        for (int index = from; index < _running.Count; index++)
        {
            if (_running[index].Captures is int[] captures)
            {
                _spareCaptures.Push(captures);
            }
        }
    }

    /// <summary>Adds a thread for each step that takes a code point or matches and can be reached from a step without taking one (Go's <c>add</c>), on a stack of its own, as a long pattern reaches deep.</summary>
    private void Follow(ThreadList threads, int step, int[] captures, Place place)
    {
        _pending.Push(new(step, NoRune, 0));
        while (_pending.TryPop(out PendingStep pending))
        {
            if (pending.Slot == NoRune)
            {
                Explore(threads, pending.Step, captures, place);
            }
            else
            {
                captures[pending.Slot] = pending.Position;
            }
        }
    }

    private void Explore(ThreadList threads, int step, int[] captures, Place place)
    {
        while (step != 0 && threads.TryAdd(step))
        {
            GoRegexInstruction instruction = program.Instructions[step];
            if (instruction.Operation is GoRegexOperation.Take or GoRegexOperation.Match)
            {
                int[] own = SpareCaptures();
                captures.CopyTo(own, 0);
                threads.SetCaptures(own);
                return;
            }

            step = Pass(instruction, captures, place);
        }
    }

    /// <summary>Goes through a step that takes no code point.</summary>
    /// <returns>The step after it, or 0 where an assertion does not hold.</returns>
    private int Pass(GoRegexInstruction instruction, int[] captures, Place place)
    {
        switch (instruction.Operation)
        {
            case GoRegexOperation.Choose:
                _pending.Push(new(instruction.Argument, NoRune, 0));
                return instruction.Next;
            case GoRegexOperation.Capture:
                _pending.Push(new(0, instruction.Argument, captures[instruction.Argument]));
                captures[instruction.Argument] = place.Position;
                return instruction.Next;
            case GoRegexOperation.Assert:
                return place.Holds((GoRegexAssertion)instruction.Argument) ? instruction.Next : 0;
            default:
                return instruction.Next;
        }
    }

    private int[] SpareCaptures() => _spareCaptures.TryPop(out int[]? spare) ? spare : new int[_captures.Length];

    /// <summary>Reads the code point at a position; a lone surrogate reads as U+FFFD, as Go reads a byte that is not UTF-8.</summary>
    private static (int Rune, int Length) RuneAt(ReadOnlySpan<char> text, int position)
    {
        if (position >= text.Length)
        {
            return (NoRune, 0);
        }

        if (!char.IsSurrogate(text[position]))
        {
            return (text[position], 1);
        }

        Rune.DecodeFromUtf16(text[position..], out Rune rune, out int length);
        return (rune.Value, length);
    }

    /// <summary>A step to explore, or a capture slot to put back once all that follows from it is explored.</summary>
    private readonly record struct PendingStep(int Step, int Slot, int Position);

    /// <summary>A place between two code points, -1 where the text ends.</summary>
    private readonly record struct Place(int Position, int Before, int After)
    {
        public bool Holds(GoRegexAssertion assertion) => assertion switch
        {
            GoRegexAssertion.TextStart => Before == NoRune,
            GoRegexAssertion.TextEnd => After == NoRune,
            GoRegexAssertion.LineStart => Before is NoRune or '\n',
            GoRegexAssertion.LineEnd => After is NoRune or '\n',
            GoRegexAssertion.WordBoundary => IsWord(Before) != IsWord(After),
            _ => IsWord(Before) == IsWord(After),
        };

        private static bool IsWord(int rune) => rune == '_' || (rune <= char.MaxValue && char.IsAsciiLetterOrDigit((char)rune));
    }

    /// <summary>The threads at one place in the text, most preferred first, no two at the same step (Go's sparse <c>queue</c>).</summary>
    private sealed class ThreadList(int stepCount)
    {
        private readonly int[] _indexOfStep = new int[stepCount];
        private readonly (int Step, int[]? Captures)[] _threads = new (int Step, int[]? Captures)[stepCount];

        public int Count { get; private set; }

        public (int Step, int[]? Captures) this[int index] => _threads[index];

        /// <summary>Notes a step as reached, without a thread.</summary>
        /// <returns>Whether it had not been reached yet.</returns>
        public bool TryAdd(int step)
        {
            int index = _indexOfStep[step];
            if (index < Count && _threads[index].Step == step)
            {
                return false;
            }

            _indexOfStep[step] = Count;
            _threads[Count++] = (step, null);
            return true;
        }

        /// <summary>Gives the step noted last a thread.</summary>
        public void SetCaptures(int[] captures) => _threads[Count - 1].Captures = captures;

        public void Clear() => Count = 0;
    }
}
