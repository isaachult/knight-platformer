using System.Globalization;

namespace Game.Domain.Shared.Stats;

/// <summary>
/// Base stats plus granted modifiers, with computed values (decision 0005):
/// <c>clamp((base + ΣFlat) × max(0, 1 + ΣPercentAdd) × Π max(0, 1 + m), min, max)</c>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Modifiers are summed in a fixed order (source kind, source ID ordinal, instance, then their
/// order within the grant), so results are bit-identical whatever order grants were added in.</item>
/// <item>Every grant gets a unique <see cref="ModifierSource"/> instance. A grant can be the child of
/// another; removing a grant removes its children.</item>
/// <item><see cref="SourceKind.Timed"/> grants have a duration and expire in <see cref="Tick"/>.</item>
/// <item>Each change to a computed value is reported through the optional callback, so the owner can
/// apply rules such as the max-HP rule (drop clamps current HP, rise keeps it).</item>
/// </list>
/// Values are computed on demand; there is no cache to go stale.
/// <para>The value-change callback must not change the sheet: calling <see cref="AddGrant"/>,
/// <see cref="RemoveBySource"/>, <see cref="RemoveAllOfKind"/>, <see cref="Refresh"/> or <see cref="Tick"/>
/// from inside it throws <see cref="InvalidOperationException"/>. React after the call returns.</para>
/// </remarks>
public sealed class StatSheet
{
    /// <summary>
    /// A timed grant expires once its remaining time is at most this many seconds (1e-5). Remaining time
    /// is kept as a double, and this absorbs the float error of summing frame deltas such as 0.1f.
    /// </summary>
    public const double ExpiryEpsilon = 1e-5;

    private static readonly Comparer<StatId> StatOrder = Comparer<StatId>.Create(StatId.Compare);
    private static readonly Comparer<ModifierSource> SourceOrder = Comparer<ModifierSource>.Create(ModifierSource.Compare);
    private static readonly Comparer<Entry> EntryOrder = Comparer<Entry>.Create(CompareEntries);

    // A cached delegate: List.Sort(IComparer) allocates a delegate per call, List.Sort(Comparison) doesn't.
    private static readonly Comparison<Grant> GrantOrder = static (left, right) => ModifierSource.Compare(left.Source, right.Source);

    private readonly Dictionary<StatId, StatDefinition> _definitions = [];
    private readonly Dictionary<StatId, float> _baseValues = [];
    private readonly Dictionary<StatId, List<Entry>> _modifiersByStat = [];
    private readonly Dictionary<ModifierSource, Grant> _grants = [];
    private readonly List<Grant> _timedBuffer = [];
    private readonly List<ModifierSource> _expiredBuffer = [];
    private readonly IReadOnlyList<ModifierSource> _expiredView;
    private readonly IReadOnlyList<StatId> _statIds;
    private readonly PercentRange _percentRange;
    private readonly Action<StatValueChange>? _onValueChanged;
    private int _nextInstance = 1;
    private bool _notifying;

    /// <summary>Creates a sheet for the given stats.</summary>
    /// <param name="definitions">Every stat this sheet knows; IDs must be unique.</param>
    /// <param name="baseValues">Base values that differ from the definitions' defaults (e.g. an enemy's max health).</param>
    /// <param name="percentRange">Allowed percent values; <see cref="PercentRange.Default"/> if omitted.</param>
    /// <param name="onValueChanged">Called once per stat whose computed value changed, in stat ID order.</param>
    public StatSheet(
        IEnumerable<StatDefinition> definitions,
        IReadOnlyDictionary<StatId, float>? baseValues = null,
        PercentRange? percentRange = null,
        Action<StatValueChange>? onValueChanged = null)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        foreach (var definition in definitions)
        {
            ArgumentNullException.ThrowIfNull(definition);
            if (!_definitions.TryAdd(definition.Id, definition))
            {
                throw new ArgumentException($"Stat {definition.Id} is defined twice.", nameof(definitions));
            }

            _baseValues.Add(definition.Id, definition.DefaultValue);
        }

        foreach (var (stat, value) in baseValues ?? new Dictionary<StatId, float>())
        {
            RequireKnown(stat);
            if (!float.IsFinite(value))
            {
                throw new ArgumentException($"Base value for {stat} must be finite.", nameof(baseValues));
            }

            _baseValues[stat] = value;
        }

        _expiredView = _expiredBuffer.AsReadOnly();
        StatId[] sortedIds = [.. _definitions.Keys];
        Array.Sort(sortedIds, StatOrder);
        _statIds = Array.AsReadOnly(sortedIds);
        _percentRange = percentRange ?? PercentRange.Default;
        _onValueChanged = onValueChanged;
    }

    /// <summary>The stats this sheet knows, in ID order. The same list every call; don't cast it and modify it.</summary>
    public IReadOnlyList<StatId> StatIds => _statIds;

    /// <summary>Number of active grants (including children).</summary>
    public int GrantCount => _grants.Count;

    /// <summary>The computed value of a stat.</summary>
    public float Value(StatId stat)
    {
        var definition = RequireKnown(stat);

        double flat = 0;
        double percentAdd = 0;
        double multiplier = 1;
        if (_modifiersByStat.TryGetValue(stat, out var entries))
        {
            foreach (var entry in entries)
            {
                var value = (double)entry.Applied.Modifier.Value;
                switch (entry.Applied.Modifier.Op)
                {
                    case ModifierOp.Flat:
                        flat += value;
                        break;
                    case ModifierOp.PercentAdd:
                        percentAdd += value;
                        break;
                    case ModifierOp.PercentMult:
                        multiplier *= Math.Max(0, 1 + value);
                        break;
                    default:
                        throw new InvalidOperationException($"Unknown modifier op {entry.Applied.Modifier.Op}.");
                }
            }
        }

        var result = (_baseValues[stat] + flat) * Math.Max(0, 1 + percentAdd) * multiplier;
        return Math.Clamp((float)result, definition.Min, definition.Max);
    }

    /// <summary>The base value of a stat (before modifiers and clamping).</summary>
    public float BaseValue(StatId stat)
    {
        _ = RequireKnown(stat);
        return _baseValues[stat];
    }

    /// <summary>The definition of a stat.</summary>
    public StatDefinition Definition(StatId stat) => RequireKnown(stat);

    /// <summary>The modifiers currently applied to a stat, in summation order.</summary>
    public IReadOnlyList<AppliedModifier> ModifiersFor(StatId stat)
    {
        _ = RequireKnown(stat);
        return _modifiersByStat.TryGetValue(stat, out var entries)
            ? [.. entries.Select(e => e.Applied)]
            : [];
    }

    /// <summary>True if the grant is still active.</summary>
    public bool HasSource(ModifierSource source) => _grants.ContainsKey(source);

    /// <summary>Seconds left on a timed grant, or null if the grant isn't active or isn't timed.</summary>
    public float? RemainingDuration(ModifierSource source) =>
        _grants.TryGetValue(source, out var grant) && grant.Remaining is { } remaining ? (float)remaining : null;

    /// <summary>The live grants with this content ID, in summation order (several copies are several instances).</summary>
    public IReadOnlyList<ModifierSource> GrantsOf(ContentKey id)
    {
        var found = new List<ModifierSource>();
        foreach (var source in _grants.Keys)
        {
            if (source.Id == id)
            {
                found.Add(source);
            }
        }

        found.Sort(SourceOrder);
        return found;
    }

    /// <summary>
    /// Adds a grant: a set of modifiers from one source, as one unique instance.
    /// </summary>
    /// <param name="kind">What granted it. <see cref="SourceKind.Timed"/> requires <paramref name="duration"/>; other kinds forbid it.</param>
    /// <param name="id">The granting content (run effect, status, upgrade...).</param>
    /// <param name="modifiers">The modifiers; may be empty (a grant that only parents others).</param>
    /// <param name="parent">An active grant this one belongs to; removing the parent removes this grant.</param>
    /// <param name="duration">Seconds until a timed grant expires; must be positive.</param>
    /// <returns>The handle (unique source) for removing the grant.</returns>
    public ModifierSource AddGrant(
        SourceKind kind,
        ContentKey id,
        IEnumerable<Modifier> modifiers,
        ModifierSource? parent = null,
        float? duration = null)
    {
        ArgumentNullException.ThrowIfNull(modifiers);
        RequireNotNotifying();
        if (kind == SourceKind.None || !Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown source kind.");
        }

        if (!id.IsValid)
        {
            throw new ArgumentException("Source ID must be a valid content key.", nameof(id));
        }

        ValidateDuration(kind, duration);
        if (parent is { } parentSource && !_grants.ContainsKey(parentSource))
        {
            throw new ArgumentException($"Parent grant {parentSource} is not active.", nameof(parent));
        }

        var list = modifiers.ToList();
        foreach (var modifier in list)
        {
            _percentRange.Validate(modifier);
            _ = RequireKnown(modifier.Stat);
        }

        var source = new ModifierSource(kind, id, checked(_nextInstance++));
        var before = Snapshot(list.Select(m => m.Stat));

        var grant = new Grant(source, parent, duration);
        _grants.Add(source, grant);
        if (parent is { } p)
        {
            _grants[p].Children.Add(source);
        }

        for (var i = 0; i < list.Count; i++)
        {
            var entry = new Entry(new AppliedModifier(list[i], source), i);
            grant.Entries.Add(entry);
            Insert(entry);
        }

        Report(before);
        return source;
    }

    /// <summary>Removes exactly this grant and, recursively, its children.</summary>
    /// <returns>False if the grant wasn't active.</returns>
    public bool RemoveBySource(ModifierSource source)
    {
        RequireNotNotifying();
        if (!_grants.ContainsKey(source))
        {
            return false;
        }

        var removed = new List<Grant>();
        CollectSubtree(source, removed);
        var before = Snapshot(removed.SelectMany(g => g.Entries).Select(e => e.Applied.Modifier.Stat));

        foreach (var grant in removed)
        {
            Detach(grant);
        }

        Report(before);
        return true;
    }

    /// <summary>
    /// Removes every grant of this kind (e.g. all <see cref="SourceKind.RunEffect"/> grants at run end), with
    /// their children, and reports the net value changes once.
    /// </summary>
    /// <returns>The number of grants removed, children included.</returns>
    public int RemoveAllOfKind(SourceKind kind)
    {
        RequireNotNotifying();
        var removed = new List<Grant>();
        foreach (var grant in _grants.Values)
        {
            if (grant.Source.Kind == kind && !removed.Contains(grant))
            {
                CollectSubtree(grant.Source, removed);
            }
        }

        var before = Snapshot(removed.SelectMany(g => g.Entries).Select(e => e.Applied.Modifier.Stat));
        foreach (var grant in removed.Distinct())
        {
            Detach(grant);
        }

        Report(before);
        return removed.Distinct().Count();
    }

    /// <summary>
    /// Sets a timed grant's remaining time to the larger of its current remaining time and
    /// <paramref name="duration"/> (e.g. reapplying a status). Keeps the same instance; no value changes,
    /// so no callback.
    /// </summary>
    /// <returns>False if the grant isn't active.</returns>
    /// <exception cref="InvalidOperationException">The grant isn't timed.</exception>
    public bool Refresh(ModifierSource source, float duration)
    {
        RequireNotNotifying();
        if (!float.IsFinite(duration) || duration <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be positive and finite.");
        }

        if (!_grants.TryGetValue(source, out var grant))
        {
            return false;
        }

        if (grant.Remaining is not { } remaining)
        {
            throw new InvalidOperationException($"Grant {source} isn't timed, so it can't be refreshed.");
        }

        grant.Remaining = Math.Max(remaining, duration);
        return true;
    }

    /// <summary>
    /// Advances timed grants by <paramref name="deltaSeconds"/>. A grant expires when its remaining
    /// time is at most <see cref="ExpiryEpsilon"/>; expiring removes it and its children.
    /// </summary>
    /// <returns>
    /// The grants that expired by time, in summation order. A timed child that ran out together with its
    /// parent is listed too, even though it is removed with the parent; children that were only removed
    /// with an expiring parent are not. The list is reused: it is valid until the next call to
    /// <see cref="Tick"/>, so copy it to keep it. Iterate it by index (no interface enumerator).
    /// </returns>
    public IReadOnlyList<ModifierSource> Tick(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "Delta must be finite and not negative.");
        }

        RequireNotNotifying();
        var timed = _timedBuffer;
        timed.Clear();
        foreach (var grant in _grants.Values)
        {
            if (grant.Remaining is not null)
            {
                timed.Add(grant);
            }
        }

        timed.Sort(GrantOrder);
        var expired = _expiredBuffer;
        expired.Clear();
        foreach (var grant in timed)
        {
            grant.Remaining -= deltaSeconds;
            if (grant.Remaining <= ExpiryEpsilon)
            {
                expired.Add(grant.Source);
            }
        }

        foreach (var source in expired)
        {
            // An expired grant may already be gone as the child of another expired grant.
            _ = RemoveBySource(source);
        }

        timed.Clear();
        return _expiredView;
    }

    private static void ValidateDuration(SourceKind kind, float? duration)
    {
        if (kind == SourceKind.Timed)
        {
            if (duration is not { } seconds || !float.IsFinite(seconds) || seconds <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(duration), "A timed grant needs a positive, finite duration.");
            }
        }
        else if (duration is not null)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"Only {SourceKind.Timed} grants have a duration, not {kind}."),
                nameof(duration));
        }
    }

    private static int CompareEntries(Entry left, Entry right)
    {
        var bySource = ModifierSource.Compare(left.Applied.Source, right.Applied.Source);
        return bySource != 0 ? bySource : left.OrderInGrant.CompareTo(right.OrderInGrant);
    }

    private StatDefinition RequireKnown(StatId stat) =>
        _definitions.TryGetValue(stat, out var definition)
            ? definition
            : throw new ArgumentException($"Stat {stat} is not defined on this sheet.", nameof(stat));

    private void Insert(Entry entry)
    {
        var stat = entry.Applied.Modifier.Stat;
        if (!_modifiersByStat.TryGetValue(stat, out var entries))
        {
            entries = [];
            _modifiersByStat.Add(stat, entries);
        }

        var index = entries.BinarySearch(entry, EntryOrder);
        entries.Insert(index < 0 ? ~index : index, entry);
    }

    private void CollectSubtree(ModifierSource source, List<Grant> into)
    {
        var grant = _grants[source];
        into.Add(grant);
        foreach (var child in grant.Children)
        {
            CollectSubtree(child, into);
        }
    }

    private void Detach(Grant grant)
    {
        _ = _grants.Remove(grant.Source);
        if (grant.Parent is { } parent && _grants.TryGetValue(parent, out var parentGrant))
        {
            _ = parentGrant.Children.Remove(grant.Source);
        }

        foreach (var entry in grant.Entries)
        {
            var entries = _modifiersByStat[entry.Applied.Modifier.Stat];
            _ = entries.Remove(entry);
        }
    }

    private List<(StatId Stat, float Value)> Snapshot(IEnumerable<StatId> stats) =>
        _onValueChanged is null
            ? []
            : [.. stats.Distinct().Order(StatOrder).Select(s => (s, Value(s)))];

    private void RequireNotNotifying()
    {
        if (_notifying)
        {
            throw new InvalidOperationException("The value-change callback must not change the sheet.");
        }
    }

    private void Report(List<(StatId Stat, float Value)> before)
    {
        if (_onValueChanged is null)
        {
            return;
        }

        _notifying = true;
        try
        {
            foreach (var (stat, oldValue) in before)
            {
                var newValue = Value(stat);
                if (BitConverter.SingleToInt32Bits(newValue) != BitConverter.SingleToInt32Bits(oldValue))
                {
                    _onValueChanged(new StatValueChange(stat, oldValue, newValue));
                }
            }
        }
        finally
        {
            _notifying = false;
        }
    }

    private sealed record Entry(AppliedModifier Applied, int OrderInGrant);

    private sealed class Grant(ModifierSource source, ModifierSource? parent, double? remaining)
    {
        public ModifierSource Source { get; } = source;

        public ModifierSource? Parent { get; } = parent;

        public double? Remaining { get; set; } = remaining;

        public List<ModifierSource> Children { get; } = [];

        public List<Entry> Entries { get; } = [];
    }
}
