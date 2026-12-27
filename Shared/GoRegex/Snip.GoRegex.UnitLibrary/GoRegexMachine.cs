using System.Text;

namespace Snip.GoRegex;

/// <summary>
/// Runs a program over a text as Go's <c>regexp</c> does: every way through the program advances together, one code point
/// at a time, the preferred ones first (a Pike machine). It takes time in proportion to the text and to the program,
/// whatever the pattern, and the leftmost match by the first choices wins.
/// </summary>
/// <remarks>
/// Most of what is tried matches nothing, and a large pattern can have thousands of groups. So a program with many groups runs
/// without noting where they are first, and a second time, from where the match found starts, to note them.
/// </remarks>
/// <param name="program">The program.</param>
internal sealed class GoRegexMachine(GoRegexProgram program)
{
    private const int NoRune = -1;

    private readonly Stack<Thread> _pending = new();
    private readonly int[] _captures = new int[2 * program.GroupCount];
    private ThreadList _running = new(program.Instructions.Length);
    private ThreadList _following = new(program.Instructions.Length);
    private bool _matched;
    private GoRegexInstruction[] _instructions = program.Instructions;

    /// <summary>Finds the first match that starts at a position or after it.</summary>
    /// <param name="text">The whole text.</param>
    /// <param name="position">Where to start looking.</param>
    /// <returns>Where each group starts and ends, two entries a group and -1 for one that took no part, valid until the next call; empty when nothing matches.</returns>
    public ReadOnlySpan<int> Match(ReadOnlySpan<char> text, int position)
    {
        if (program.InstructionsWithoutNotes is GoRegexInstruction[] withoutNotes)
        {
            Run(withoutNotes, text, position);
            if (!_matched)
            {
                return [];
            }

            position = _captures[0];
        }

        Run(program.Instructions, text, position);
        return _matched ? _captures : [];
    }

    private void Run(GoRegexInstruction[] instructions, ReadOnlySpan<char> text, int position)
    {
        _instructions = instructions;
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
    }

    /// <summary>Tells whether there is more to do, moving to the next place a match can start when no thread runs.</summary>
    private bool Skip(ReadOnlySpan<char> text, ref int position)
    {
        if (_running.Count > 0)
        {
            return true;
        }

        // The steps reached from the last place, none of which could go on, count as new at the next one and in the next run.
        _running.Clear();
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
        Thread start = new(program.Start, position, GoRegexCaptures.None);
        Follow(_running, start, new(position, position == 0 ? NoRune : text[position - 1], rune));
    }

    private void Advance(ReadOnlySpan<char> text, int position, int rune, int length)
    {
        Place next = new(position + length, rune, RuneAt(text, position + length).Rune);
        for (int index = 0; index < _running.Count; index++)
        {
            Thread thread = _running[index];
            ref readonly GoRegexInstruction instruction = ref _instructions[thread.Step];
            if (instruction.Operation == GoRegexOperation.Match)
            {
                Accept(thread, position);
                break;
            }

            Follow(_following, thread with { Step = instruction.Next }, next);
        }

        _running.Clear();
    }

    private void Accept(Thread thread, int position)
    {
        thread.Captures.CopyTo(_captures);
        _captures[0] = thread.Start;
        _captures[1] = position;
        _matched = true;
    }

    /// <summary>Adds a thread for each step that takes the next code point or matches and can be reached from a thread's step without taking one (Go's <c>add</c>), on a stack of its own, as a long pattern reaches deep.</summary>
    private void Follow(ThreadList threads, Thread thread, Place place)
    {
        _pending.Push(thread);
        while (_pending.TryPop(out Thread pending))
        {
            Explore(threads, pending, place);
        }
    }

    private void Explore(ThreadList threads, Thread thread, Place place)
    {
        (int step, int start, GoRegexCaptures captures) = thread;
        while (step != 0 && threads.Reach(step))
        {
            ref readonly GoRegexInstruction instruction = ref _instructions[step];
            if (instruction.Operation is GoRegexOperation.Take or GoRegexOperation.Match)
            {
                AddIfItCanGoOn(threads, instruction, new(step, start, captures), place);
                return;
            }

            step = Pass(instruction, start, ref captures, place);
        }
    }

    private static void AddIfItCanGoOn(ThreadList threads, in GoRegexInstruction instruction, Thread thread, Place place)
    {
        if (instruction.Operation == GoRegexOperation.Match || instruction.Set.Contains(place.After))
        {
            threads.Add(thread);
        }
    }

    /// <summary>Goes through a step that takes no code point.</summary>
    /// <returns>The step after it, or 0 where an assertion does not hold.</returns>
    private int Pass(in GoRegexInstruction instruction, int start, ref GoRegexCaptures captures, Place place)
    {
        switch (instruction.Operation)
        {
            case GoRegexOperation.Choose:
                _pending.Push(new(instruction.Argument, start, captures));
                return instruction.Next;
            case GoRegexOperation.Capture:
                captures = captures.With(instruction.Argument, place.Position, _captures.Length);
                return instruction.Next;
            case GoRegexOperation.Assert:
                return place.Holds((GoRegexAssertion)instruction.Argument) ? instruction.Next : 0;
            default:
                return instruction.Next;
        }
    }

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

    /// <summary>A way through the program that has come to a step, with where its match starts and the other positions it noted.</summary>
    private readonly record struct Thread(int Step, int Start, GoRegexCaptures Captures);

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

    /// <summary>The threads at one place in the text, most preferred first, and the steps reached there, none of them twice (Go's <c>queue</c>).</summary>
    private sealed class ThreadList(int stepCount)
    {
        private readonly long[] _reachedIn = new long[stepCount];
        private readonly Thread[] _threads = new Thread[stepCount];
        private long _place = 1;

        public int Count { get; private set; }

        public Thread this[int index] => _threads[index];

        /// <summary>Notes a step as reached.</summary>
        /// <returns>Whether it had not been reached yet.</returns>
        public bool Reach(int step)
        {
            if (_reachedIn[step] == _place)
            {
                return false;
            }

            _reachedIn[step] = _place;
            return true;
        }

        public void Add(Thread thread) => _threads[Count++] = thread;

        public void Clear()
        {
            Count = 0;
            _place++;
        }
    }
}
