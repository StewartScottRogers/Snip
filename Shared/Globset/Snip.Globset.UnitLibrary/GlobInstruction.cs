namespace Snip.Globset;

/// <summary>What one <see cref="GlobInstruction"/> does.</summary>
internal enum GlobOperation
{
    /// <summary>Consume one byte that is in the instruction's set, then go to the next instruction.</summary>
    Consume,

    /// <summary>Go to both the next instruction and the target.</summary>
    Split,

    /// <summary>Go to the target.</summary>
    Jump,

    /// <summary>Go nowhere: this way through the glob does not match.</summary>
    Fail,

    /// <summary>The whole glob has matched.</summary>
    Match,
}

/// <summary>One step of a <see cref="GlobProgram"/>.</summary>
/// <param name="Operation">What the step does.</param>
/// <param name="Bytes">The bytes a <see cref="GlobOperation.Consume"/> accepts; null for every other operation.</param>
/// <param name="Target">The instruction a <see cref="GlobOperation.Split"/> or <see cref="GlobOperation.Jump"/> goes to.</param>
internal readonly record struct GlobInstruction(GlobOperation Operation, ByteSet? Bytes = null, int Target = 0);
