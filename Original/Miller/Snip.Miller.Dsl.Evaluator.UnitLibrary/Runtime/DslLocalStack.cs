namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// Miller's local-variable stack (<c>pkg/runtime/stack.go</c>): a frame set per function call, each
/// a stack of frames, one per curly-braced block. A name is found in the innermost frame of the
/// current frame set that has it; a function never sees its caller's locals.
/// </summary>
/// <param name="text">Gives a value's text for type-gate messages.</param>
internal sealed class DslLocalStack(DslValueText text)
{
    private readonly List<List<Dictionary<string, DslLocalVariable>>> frameSets = [[NewFrame()]];

    private List<Dictionary<string, DslLocalVariable>> Head => this.frameSets[^1];

    /// <summary>Starts a function call's frame set.</summary>
    public void PushFrameSet() => this.frameSets.Add([NewFrame()]);

    /// <summary>Ends the current function call's frame set.</summary>
    public void PopFrameSet() => this.frameSets.RemoveAt(this.frameSets.Count - 1);

    /// <summary>Starts a block's frame.</summary>
    public void PushFrame() => this.Head.Add(NewFrame());

    /// <summary>Ends the current block's frame.</summary>
    public void PopFrame() => this.Head.RemoveAt(this.Head.Count - 1);

    /// <summary>Finds a local's value.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The value, or <see langword="null"/> when no frame in scope has the name.</returns>
    public MillerValue? Get(string name) => this.Find(name)?.Value;

    /// <summary>Declares a typed local in the current frame (<c>int x = 1</c>, a parameter).</summary>
    /// <param name="name">The name.</param>
    /// <param name="typeName">The declared type.</param>
    /// <param name="value">The first value.</param>
    /// <exception cref="MillerDslException">The frame already has the name, or the value has another type.</exception>
    public void DefineTyped(string name, string typeName, MillerValue value)
    {
        Dictionary<string, DslLocalVariable> frame = this.Head[^1];
        if (frame.ContainsKey(name))
        {
            throw new DslRuntimeException($"mlr: variable {name} has already been defined in the same scope");
        }

        frame[name] = this.NewVariable(name, typeName, value);
    }

    /// <summary>Sets a local in the current frame, defining it untyped there when the frame lacks it (a loop variable).</summary>
    /// <param name="name">The name.</param>
    /// <param name="value">The value.</param>
    public void SetAtScope(string name, MillerValue value) => this.SetIn(this.Head[^1], name, value);

    /// <summary>Sets a local where it is found, or defines it untyped in the current frame.</summary>
    /// <param name="name">The name.</param>
    /// <param name="value">The value.</param>
    public void Set(string name, MillerValue value) => this.SetIn(this.FrameHaving(name) ?? this.Head[^1], name, value);

    /// <summary>Writes inside a local's map or array, making the local a map when it is not defined.</summary>
    /// <param name="name">The name.</param>
    /// <param name="indices">The indices, at least one.</param>
    /// <param name="value">The value.</param>
    public void SetIndexed(string name, IReadOnlyList<MillerValue> indices, MillerValue value)
    {
        DslLocalVariable? variable = this.Find(name);
        if (variable is not null)
        {
            variable.Value = DslIndexing.PutIndexed(variable.Value, indices, value);
            return;
        }

        MillerValue leading = indices[0];
        if (leading.Kind is not (MillerValueKind.String or MillerValueKind.Int))
        {
            throw new DslRuntimeException("mlr: map indices must be int or string; got " + leading.TypeName);
        }

        MillerValue map = MillerValue.FromMap(new MillerMap());
        DslIndexing.PutIndexedOnMap(map.MapValue, indices, value);
        this.Set(name, map);
    }

    /// <summary>Makes a local absent where it is found.</summary>
    /// <param name="name">The name.</param>
    public void Unset(string name)
    {
        DslLocalVariable? variable = this.Find(name);
        if (variable is not null)
        {
            variable.Value = MillerValue.Absent;
        }
    }

    /// <summary>Removes inside a local's map or array.</summary>
    /// <param name="name">The name.</param>
    /// <param name="indices">The indices, at least one.</param>
    public void UnsetIndexed(string name, IReadOnlyList<MillerValue> indices)
    {
        DslLocalVariable? variable = this.Find(name);
        if (variable is not null)
        {
            variable.Value = DslIndexing.RemoveIndexed(variable.Value, indices);
        }
    }

    private static Dictionary<string, DslLocalVariable> NewFrame() => new(StringComparer.Ordinal);

    private static MillerValue CopyForBind(MillerValue value) => value.DeepCopy();

    private Dictionary<string, DslLocalVariable>? FrameHaving(string name)
    {
        List<Dictionary<string, DslLocalVariable>> head = this.Head;
        for (int position = head.Count - 1; position >= 0; position--)
        {
            if (head[position].ContainsKey(name))
            {
                return head[position];
            }
        }

        return null;
    }

    private DslLocalVariable? Find(string name) => this.FrameHaving(name)?[name];

    private void SetIn(Dictionary<string, DslLocalVariable> frame, string name, MillerValue value)
    {
        if (frame.TryGetValue(name, out DslLocalVariable? variable))
        {
            variable.Gate.Check(value, text);
            variable.Value = CopyForBind(value);
            return;
        }

        frame[name] = this.NewVariable(name, "any", value);
    }

    private DslLocalVariable NewVariable(string name, string typeName, MillerValue value)
    {
        DslTypeGate gate = new(name, typeName);
        gate.Check(value, text);
        return new DslLocalVariable(gate) { Value = CopyForBind(value) };
    }
}
