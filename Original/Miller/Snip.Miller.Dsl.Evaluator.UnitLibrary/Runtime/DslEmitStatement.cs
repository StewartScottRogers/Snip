namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// One <c>emit</c> or <c>emitp</c> statement (mlr 6.24.0's <c>EmitXStatementNode</c>,
/// <c>pkg/dsl/cst/emit_emitp.go</c>): it turns named values (<c>emit @a</c>, lashed
/// <c>emit (@a, @b)</c>) or the entries of a map (<c>emit @*</c>, <c>emit {...}</c>) into new records,
/// split by the names after the emittables (<c>emit @a, "x", "y"</c>), and sends them into the record
/// stream ahead of the current record.
/// </summary>
internal sealed class DslEmitStatement
{
    private readonly IReadOnlyList<string> names;
    private readonly IReadOnlyList<DslEvaluable> namedEvaluables;
    private readonly DslEvaluable? emittableMap;
    private readonly IReadOnlyList<DslEvaluable> indexEvaluables;
    private readonly bool isEmitP;
    private readonly bool isLashed;

    /// <summary>Initializes a new instance of the <see cref="DslEmitStatement"/> class for named emittables.</summary>
    /// <param name="names">The emittables' names, which key their values in the records.</param>
    /// <param name="namedEvaluables">The emittables, one per name.</param>
    /// <param name="indexEvaluables">The names after the emittables; empty when the emit is not indexed.</param>
    /// <param name="isEmitP">Whether this is <c>emitp</c>, which keeps each value under its name.</param>
    public DslEmitStatement(IReadOnlyList<string> names, IReadOnlyList<DslEvaluable> namedEvaluables, IReadOnlyList<DslEvaluable> indexEvaluables, bool isEmitP)
    {
        this.names = names;
        this.namedEvaluables = namedEvaluables;
        this.indexEvaluables = indexEvaluables;
        this.isEmitP = isEmitP;
        this.isLashed = names.Count > 1;
    }

    /// <summary>Initializes a new instance of the <see cref="DslEmitStatement"/> class for a map whose entries are emitted.</summary>
    /// <param name="emittableMap">The map: <c>@*</c>, <c>$*</c>, <c>all</c> or a map literal.</param>
    /// <param name="indexEvaluables">The names after the emittable; empty when the emit is not indexed.</param>
    /// <param name="isEmitP">Whether this is <c>emitp</c>.</param>
    public DslEmitStatement(DslEvaluable emittableMap, IReadOnlyList<DslEvaluable> indexEvaluables, bool isEmitP)
    {
        this.names = [];
        this.namedEvaluables = [];
        this.emittableMap = emittableMap;
        this.indexEvaluables = indexEvaluables;
        this.isEmitP = isEmitP;
    }

    /// <summary>Runs the statement.</summary>
    /// <param name="state">The running program's state.</param>
    /// <returns>Always <see langword="null"/>: an emit never leaves its block.</returns>
    public DslBlockExit? Execute(DslState state)
    {
        if (this.emittableMap is null)
        {
            this.Emit(this.names, [.. this.namedEvaluables.Select(evaluable => evaluable(state))], state);
            return null;
        }

        MillerValue parent = this.emittableMap(state);
        if (parent.Kind == MillerValueKind.Map)
        {
            MillerMap entries = parent.MapValue;
            this.Emit([.. entries.Names], [.. entries.Select(entry => entry.Value)], state);
        }

        return null;
    }

    private void Emit(IReadOnlyList<string> emittableNames, IReadOnlyList<MillerValue> values, DslState state)
    {
        if (this.indexEvaluables.Count > 0)
        {
            this.EmitIndexed(emittableNames, values, state);
        }
        else if (this.isEmitP)
        {
            EmitPNonIndexed(emittableNames, values, state, this.isLashed);
        }
        else if (this.isLashed && values[0].Kind != MillerValueKind.Map)
        {
            EmitMerged(emittableNames, values, state);
        }
        else
        {
            EmitNonIndexed(emittableNames, values, state);
        }
    }

    // emit @a: a map of maps is split into one record per map, as far down as it nests.
    private static void EmitNonIndexed(IReadOnlyList<string> emittableNames, IReadOnlyList<MillerValue> values, DslState state)
    {
        for (int position = 0; position < values.Count; position++)
        {
            MillerValue value = values[position];
            if (value.Kind == MillerValueKind.Absent)
            {
                continue;
            }

            if (value.Kind != MillerValueKind.Map)
            {
                state.EmitRecord(RecordOf(emittableNames[position], value));
            }
            else if (IsNested(value.MapValue))
            {
                DslCallStack.Run(
                    (Map: value.MapValue, State: state),
                    static step => EmitNonIndexed([.. step.Map.Names], [.. step.Map.Select(entry => entry.Value)], step.State));
            }
            else
            {
                state.EmitRecord(value.MapValue.Copy());
            }
        }
    }

    // emitp @a, @b: each value under its own name, in one record when lashed and in one record each when not.
    private static void EmitPNonIndexed(IReadOnlyList<string> emittableNames, IReadOnlyList<MillerValue> values, DslState state, bool isLashed)
    {
        MillerMap record = new();
        for (int position = 0; position < values.Count; position++)
        {
            if (values[position].Kind == MillerValueKind.Absent)
            {
                continue;
            }

            record.Put(emittableNames[position], values[position].DeepCopy());
            if (!isLashed)
            {
                state.EmitRecord(record);
                record = new();
            }
        }

        if (isLashed)
        {
            state.EmitRecord(record);
        }
    }

    // emit (@a, @b) whose first value is not a map: one record of the values, maps merged in.
    private static void EmitMerged(IReadOnlyList<string> emittableNames, IReadOnlyList<MillerValue> values, DslState state)
    {
        MillerMap record = new();
        for (int position = 0; position < values.Count; position++)
        {
            MillerValue value = values[position];
            if (value.Kind == MillerValueKind.Map)
            {
                Merge(record, value.MapValue);
            }
            else if (value.Kind != MillerValueKind.Absent)
            {
                record.Put(emittableNames[position], value.DeepCopy());
            }
        }

        state.EmitRecord(record);
    }

    private void EmitIndexed(IReadOnlyList<string> emittableNames, IReadOnlyList<MillerValue> values, DslState state)
    {
        if (!values.All(IsMap))
        {
            return;
        }

        MillerValue[] indices = [.. this.indexEvaluables.Select(evaluable => evaluable(state))];
        if (indices.Any(IsAbsentOrError))
        {
            return;
        }

        string[] indexNames = [.. indices.Select(state.Text.Of)];
        MillerMap[] maps = [.. values.Select(value => value.MapValue)];
        this.EmitIndexedMaps(emittableNames, maps, indexNames, state);
    }

    private void EmitIndexedMaps(IReadOnlyList<string> emittableNames, MillerMap[] maps, string[] indexNames, DslState state)
    {
        if (this.isLashed)
        {
            EmitIndexedLashed(new MillerMap(), emittableNames, maps, indexNames, state, this.isEmitP);
        }
        else if (this.isEmitP)
        {
            EmitPIndexed(new MillerMap(), emittableNames, maps, indexNames, state);
        }
        else
        {
            EmitIndexedNonLashed(new MillerMap(), emittableNames, maps, indexNames, state);
        }
    }

    private static bool IsMap(MillerValue value) => value.Kind == MillerValueKind.Map;

    // mlr skips an indexed emit whose names include absent or an error.
    private static bool IsAbsentOrError(MillerValue value) => value.Kind is MillerValueKind.Absent or MillerValueKind.Error;

    // emit @sum, "a", "b": one record per entry at the first name's level; past it, mlr goes on as emitp does.
    private static void EmitIndexedNonLashed(MillerMap template, IReadOnlyList<string> emittableNames, IReadOnlyList<MillerMap> maps, IReadOnlyList<string> indexNames, DslState state)
    {
        for (int position = 0; position < maps.Count; position++)
        {
            foreach (KeyValuePair<string, MillerValue> entry in maps[position])
            {
                MillerMap record = WithIndex(template, indexNames[0], entry.Key);
                if (entry.Value.Kind != MillerValueKind.Map)
                {
                    record.Put(emittableNames[position], entry.Value.DeepCopy());
                    state.EmitRecord(record);
                }
                else if (indexNames.Count == 1)
                {
                    Merge(record, entry.Value.MapValue);
                    state.EmitRecord(record);
                }
                else
                {
                    EmitPIndexed(record, [emittableNames[position]], [entry.Value.MapValue], [.. indexNames.Skip(1)], state);
                }
            }
        }
    }

    // emitp @sum, "a", "b": one record per entry, each value kept under the emittable's name.
    private static void EmitPIndexed(MillerMap template, IReadOnlyList<string> emittableNames, IReadOnlyList<MillerMap> maps, IReadOnlyList<string> indexNames, DslState state)
    {
        for (int position = 0; position < maps.Count; position++)
        {
            foreach (KeyValuePair<string, MillerValue> entry in maps[position])
            {
                MillerMap record = WithIndex(template, indexNames[0], entry.Key);
                if (indexNames.Count == 1 || entry.Value.Kind != MillerValueKind.Map)
                {
                    record.Put(emittableNames[position], entry.Value.DeepCopy());
                    state.EmitRecord(record);
                }
                else
                {
                    DslCallStack.Run(
                        (Record: record, Name: emittableNames[position], Map: entry.Value.MapValue, IndexNames: indexNames, State: state),
                        static step => EmitPIndexed(step.Record, [step.Name], [step.Map], [.. step.IndexNames.Skip(1)], step.State));
                }
            }
        }
    }

    // emit (@count, @sum), "a": the first map's keys drive the records; the others are looked up by them.
    private static void EmitIndexedLashed(MillerMap template, IReadOnlyList<string> emittableNames, IReadOnlyList<MillerMap?> maps, IReadOnlyList<string> indexNames, DslState state, bool isEmitP)
    {
        foreach (string key in maps[0]!.Names)
        {
            MillerMap record = WithIndex(template, indexNames[0], key);
            MillerValue[] nextValues = [.. maps.Select(map => map?.Get(key) ?? MillerValue.Absent)];
            MillerMap?[] nextMaps = [.. nextValues.Select(value => value.Kind == MillerValueKind.Map ? value.MapValue : null)];
            if (indexNames.Count > 1 && nextMaps[0] is not null)
            {
                EmitIndexedLashedOneLevelDown(record, emittableNames, nextMaps, indexNames, state, isEmitP);
                continue;
            }

            for (int position = 0; position < nextValues.Length; position++)
            {
                PutLashedValue(record, emittableNames[position], nextValues[position], isEmitP);
            }

            state.EmitRecord(record);
        }
    }

    private static void EmitIndexedLashedOneLevelDown(MillerMap record, IReadOnlyList<string> emittableNames, IReadOnlyList<MillerMap?> maps, IReadOnlyList<string> indexNames, DslState state, bool isEmitP) =>
        DslCallStack.Run(
            (Record: record, Names: emittableNames, Maps: maps, IndexNames: indexNames, State: state, IsEmitP: isEmitP),
            static step => EmitIndexedLashed(step.Record, step.Names, step.Maps, [.. step.IndexNames.Skip(1)], step.State, step.IsEmitP));

    private static void PutLashedValue(MillerMap record, string name, MillerValue value, bool isEmitP)
    {
        if (value.Kind == MillerValueKind.Absent)
        {
            return;
        }

        if (!isEmitP && value.Kind == MillerValueKind.Map)
        {
            Merge(record, value.MapValue);
            return;
        }

        record.Put(name, value.DeepCopy());
    }

    private static MillerMap WithIndex(MillerMap template, string indexName, string key)
    {
        MillerMap record = template.Copy();
        record.Put(indexName, MillerValue.FromString(key));
        return record;
    }

    private static MillerMap RecordOf(string name, MillerValue value)
    {
        MillerMap record = new();
        record.Put(name, value.DeepCopy());
        return record;
    }

    private static void Merge(MillerMap record, MillerMap map)
    {
        foreach (KeyValuePair<string, MillerValue> entry in map)
        {
            record.Put(entry.Key, entry.Value.DeepCopy());
        }
    }

    // Go's Mlrmap.IsNested looks at the first value only.
    private static bool IsNested(MillerMap map) => map.Count > 0 && map.First().Value.Kind == MillerValueKind.Map;
}
