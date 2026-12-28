using Snip.RustRegex;

namespace Snip.Ripgrep.Matcher.Pcre2.Backtracking;

/// <summary>Matches one character out of a class.</summary>
/// <param name="characters">The class.</param>
internal sealed class Pcre2CharacterInstruction(CharacterClass characters) : Pcre2Instruction
{
    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine) => machine.Take(characters);
}

/// <summary>Matches one thing some number of times, with one frame for all of them.</summary>
/// <param name="least">The least number of times.</param>
/// <param name="most">The greatest number of times.</param>
/// <param name="kind">How many times are tried first.</param>
internal abstract class Pcre2RepeatInstruction(int least, int most, Pcre2RepetitionKind kind) : Pcre2Instruction
{
    /// <summary>The greatest number of times.</summary>
    public int Most { get; } = most;

    /// <summary>Takes the thing once.</summary>
    /// <param name="machine">What is matching.</param>
    /// <returns>Whether it was there.</returns>
    public abstract bool TakeOne(Pcre2Machine machine);

    /// <summary>Where the last of the things taken starts, to give it back.</summary>
    /// <param name="machine">What is matching.</param>
    /// <param name="position">Where the things taken end.</param>
    /// <param name="shortest">Where those that have to be taken end.</param>
    public abstract int Before(Pcre2Machine machine, int position, int shortest);

    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        if (!TakeLeast(machine))
        {
            return false;
        }

        if (kind == Pcre2RepetitionKind.Lazy)
        {
            if (least < Most)
            {
                machine.Push(new Pcre2Frame(Pcre2FrameKind.TakeMore, machine.Next, machine.Position, least, this));
            }

            return true;
        }

        TakeRest(machine);
        return true;
    }

    private bool TakeLeast(Pcre2Machine machine)
    {
        machine.Spend(least);
        for (int count = 0; count < least; count++)
        {
            if (!TakeOne(machine))
            {
                return false;
            }
        }

        return true;
    }

    private void TakeRest(Pcre2Machine machine)
    {
        int shortest = machine.Position;
        for (int count = least; count < Most && TakeOne(machine); count++)
        {
        }

        machine.Spend(machine.Position - shortest);
        if (kind == Pcre2RepetitionKind.Greedy && machine.Position > shortest)
        {
            machine.Push(new Pcre2Frame(Pcre2FrameKind.GiveBack, machine.Next, machine.Position, shortest, this));
        }
    }
}

/// <summary>Matches one character of a class some number of times.</summary>
/// <param name="characters">The class.</param>
/// <param name="least">The least number of times.</param>
/// <param name="most">The greatest number of times.</param>
/// <param name="kind">How many times are tried first.</param>
internal sealed class Pcre2CharacterRepeatInstruction(CharacterClass characters, int least, int most, Pcre2RepetitionKind kind)
    : Pcre2RepeatInstruction(least, most, kind)
{
    /// <inheritdoc/>
    public override bool TakeOne(Pcre2Machine machine) => machine.Take(characters);

    /// <inheritdoc/>
    public override int Before(Pcre2Machine machine, int position, int shortest) => machine.Previous(position);
}

/// <summary>Matches one grapheme cluster, as <c>\X</c> does.</summary>
/// <param name="isUnicode">Whether the pattern matches characters.</param>
internal sealed class Pcre2GraphemeClusterInstruction(bool isUnicode) : Pcre2Instruction
{
    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        int start = machine.Position;
        bool isTaken = machine.TakeCluster(isUnicode);
        machine.Spend(machine.Position - start);
        return isTaken;
    }
}

/// <summary>Matches some number of grapheme clusters, and gives them back whole, as rg does.</summary>
/// <param name="isUnicode">Whether the pattern matches characters.</param>
/// <param name="least">The least number of times.</param>
/// <param name="most">The greatest number of times.</param>
/// <param name="kind">How many times are tried first.</param>
internal sealed class Pcre2GraphemeClusterRepeatInstruction(bool isUnicode, int least, int most, Pcre2RepetitionKind kind)
    : Pcre2RepeatInstruction(least, most, kind)
{
    /// <inheritdoc/>
    public override bool TakeOne(Pcre2Machine machine) => machine.TakeCluster(isUnicode);

    /// <inheritdoc/>
    public override int Before(Pcre2Machine machine, int position, int shortest) => machine.PreviousCluster(position, shortest, isUnicode);
}
/// <summary>Matches what <c>\R</c> does: the end of a line in any of its spellings, a carriage return and line feed as one.</summary>
/// <param name="characters">The characters that end a line.</param>
internal sealed class Pcre2LineBreakInstruction(CharacterClass characters) : Pcre2Instruction
{
    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        if (!machine.IsAt(machine.Position, "\r\n"))
        {
            return machine.Take(characters);
        }

        machine.Position += 2;
        return true;
    }
}

/// <summary>Matches what a group captured, once more.</summary>
/// <param name="groups">The group's number, or the numbers of the groups of one name, of which the first that captured counts.</param>
/// <param name="ignoresCase">Whether case is ignored.</param>
/// <param name="isCaselessRestricted">Whether a letter of ASCII and one outside it are then never the same.</param>
/// <param name="isUnicode">Whether letters outside ASCII have a case.</param>
internal sealed class Pcre2BackReferenceInstruction(IReadOnlyList<int> groups, bool ignoresCase, bool isCaselessRestricted, bool isUnicode) : Pcre2Instruction
{
    /// <inheritdoc/>
    public override bool Run(Pcre2Machine machine)
    {
        if (machine.FirstCaptured(groups) is not MatchSpan captured)
        {
            return false;
        }

        machine.Spend(captured.Length);
        int end = captured.Index + captured.Length;
        for (int index = captured.Index; index < end;)
        {
            if (!machine.TryRead(out int here, out int length) || !IsSame(machine.CodePointAt(index, out int width), here))
            {
                return false;
            }

            machine.Position += length;
            index += width;
        }

        return true;
    }

    private bool IsSame(int captured, int here) => captured == here || (ignoresCase && IsOtherForm(captured, here));

    private bool IsOtherForm(int captured, int here) =>
        (isUnicode || (char.IsAscii((char)captured) && here < 0x80))
        && (!isCaselessRestricted || (captured < 0x80) == (here < 0x80))
        && CaseFolding.FormsOf(captured).Contains(here);
}
