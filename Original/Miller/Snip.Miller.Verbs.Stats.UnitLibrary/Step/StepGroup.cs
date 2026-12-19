namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>One step group: its record window and its steppers by value field and stepper name.</summary>
/// <param name="window">The group's record window.</param>
internal sealed class StepGroup(RecordWindow window)
{
    private readonly Dictionary<string, Dictionary<string, IStepper>> steppersByField = new(StringComparer.Ordinal);

    /// <summary>Gets the group's record window.</summary>
    public RecordWindow Window { get; } = window;

    /// <summary>Gets a stepper, making it on first use.</summary>
    /// <param name="valueFieldName">The value field.</param>
    /// <param name="stepperName">The stepper's name as given.</param>
    /// <param name="make">Makes the stepper.</param>
    /// <returns>The stepper.</returns>
    public IStepper GetOrAdd(string valueFieldName, string stepperName, Func<IStepper> make)
    {
        if (!this.steppersByField.TryGetValue(valueFieldName, out Dictionary<string, IStepper>? steppers))
        {
            steppers = new Dictionary<string, IStepper>(StringComparer.Ordinal);
            this.steppersByField.Add(valueFieldName, steppers);
        }

        if (!steppers.TryGetValue(stepperName, out IStepper? stepper))
        {
            stepper = make();
            steppers.Add(stepperName, stepper);
        }

        return stepper;
    }

    /// <summary>Gets a stepper made earlier.</summary>
    /// <param name="valueFieldName">The value field.</param>
    /// <param name="stepperName">The stepper's name as given.</param>
    /// <returns>The stepper.</returns>
    public IStepper Get(string valueFieldName, string stepperName) => this.steppersByField[valueFieldName][stepperName];

    /// <summary>Tells a field's steppers that a record lacked the field, once per stepper name given (as Go does for a name given twice).</summary>
    /// <param name="valueFieldName">The value field.</param>
    /// <param name="stepperNames">The stepper names, as given to <c>-a</c>.</param>
    public void ClearPrevious(string valueFieldName, IEnumerable<string> stepperNames)
    {
        if (!this.steppersByField.TryGetValue(valueFieldName, out Dictionary<string, IStepper>? steppers))
        {
            return;
        }

        foreach (string stepperName in stepperNames.Where(steppers.ContainsKey))
        {
            steppers[stepperName].ClearPrevious();
        }
    }
}
