namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>One stepper on one field, as mlr 6.24.0's step keeps it.</summary>
internal interface IStepper
{
    /// <summary>Computes the stepper's output for the window's current record, if there is one.</summary>
    /// <param name="window">The group's window.</param>
    void Process(RecordWindow window);

    /// <summary>Records that a record lacked the field, as the steppers with memory of earlier values do; the others ignore it.</summary>
    void ClearPrevious();
}
