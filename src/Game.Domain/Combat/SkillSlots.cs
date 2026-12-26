using System.Numerics;
using Game.Domain.Combat.Effects;
using Game.Domain.Content;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Combat;

/// <summary>
/// A combatant's equipped skills: a fixed number of slots (the run's count comes from
/// <see cref="Shared.Config.GameConfig.SkillSlotCount"/>), each empty or holding a <see cref="SkillDefinition"/> with
/// its own cooldown. <see cref="TryUse"/> runs a ready skill's effects through the encounter and starts its cooldown,
/// scaled by the user's <c>stat.skill_cooldown_factor</c> at that moment. Presentation calls <see cref="Tick"/> every
/// physics frame. Allocates nothing per tick or use (beyond what the effects themselves record).
/// </summary>
public sealed class SkillSlots
{
    private readonly Combatant _user;
    private readonly Encounter _encounter;
    private readonly SkillDefinition?[] _skills;
    private readonly double[] _remaining;
    private readonly double[] _total;

    /// <summary>Empty slots for <paramref name="user"/>, using skills in <paramref name="encounter"/>.</summary>
    /// <param name="user">Who uses the skills; must have <c>stat.skill_cooldown_factor</c>.</param>
    /// <param name="encounter">Runs the skills' effects.</param>
    /// <param name="count">How many slots; 1 or more.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is less than 1.</exception>
    /// <exception cref="ArgumentException">The user lacks the cooldown stat.</exception>
    public SkillSlots(Combatant user, Encounter encounter, int count)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(encounter);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        // Fails early (ArgumentException) instead of at the first use.
        _ = user.Stats.Definition(CoreStats.SkillCooldownFactor);

        _user = user;
        _encounter = encounter;
        _skills = new SkillDefinition?[count];
        _remaining = new double[count];
        _total = new double[count];
    }

    /// <summary>How many slots.</summary>
    public int Count => _skills.Length;

    /// <summary>The skill in <paramref name="slot"/>, or null when it is empty.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="slot"/> isn't a slot.</exception>
    public SkillDefinition? this[int slot] => _skills[CheckSlot(slot)];

    /// <summary>Puts <paramref name="skill"/> in <paramref name="slot"/> (null empties it), ready to use.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="slot"/> isn't a slot.</exception>
    public void Equip(int slot, SkillDefinition? skill)
    {
        _skills[CheckSlot(slot)] = skill;
        _remaining[slot] = 0;
        _total[slot] = 0;
    }

    /// <summary>Seconds until the skill in <paramref name="slot"/> is ready; 0 when ready or empty.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="slot"/> isn't a slot.</exception>
    public float Remaining(int slot) => (float)_remaining[CheckSlot(slot)];

    /// <summary>How far the cooldown in <paramref name="slot"/> is, from 0 (just used) to 1 (ready).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="slot"/> isn't a slot.</exception>
    public float Readiness(int slot)
    {
        CheckSlot(slot);
        return _total[slot] <= 0 ? 1f : (float)Math.Clamp(1.0 - (_remaining[slot] / _total[slot]), 0.0, 1.0);
    }

    /// <summary>Whether the skill in <paramref name="slot"/> can be used now (equipped, off cooldown, user alive).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="slot"/> isn't a slot.</exception>
    public bool IsReady(int slot) => _skills[CheckSlot(slot)] is not null && _remaining[slot] <= 0 && !_user.IsDead;

    /// <summary>Counts every cooldown down by <paramref name="deltaSeconds"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="deltaSeconds"/> is negative or not finite.</exception>
    public void Tick(float deltaSeconds)
    {
        if (!(float.IsFinite(deltaSeconds) && deltaSeconds >= 0f))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Must be finite and not negative.");
        }

        for (var i = 0; i < _remaining.Length; i++)
        {
            _remaining[i] = Math.Max(0.0, _remaining[i] - deltaSeconds);
        }
    }

    /// <summary>
    /// Uses the skill in <paramref name="slot"/> if it is ready: runs its effects from <paramref name="position"/>
    /// going <paramref name="aim"/> (see <see cref="SkillTargeting"/>), then starts its cooldown.
    /// </summary>
    /// <param name="slot">The slot.</param>
    /// <param name="position">The user's position.</param>
    /// <param name="aim">The user's aim; a unit vector, or zero.</param>
    /// <returns>Whether it was used (presentation then plays the skill's <see cref="SkillDefinition.Animation"/>).</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="slot"/> isn't a slot.</exception>
    public bool TryUse(int slot, Vector2 position, Vector2 aim)
    {
        if (!IsReady(slot))
        {
            return false;
        }

        var skill = _skills[slot]!;
        var target = skill.Targeting == SkillTargeting.Self ? _user.Id : default;
        _ = _encounter.ApplyEffects(skill.Effects, new EffectContext(_user.Id, _user.Team, skill.Key, target, position, aim));
        var cooldown = (double)skill.CooldownSeconds * _user.Stats.Value(CoreStats.SkillCooldownFactor);
        _remaining[slot] = cooldown;
        _total[slot] = cooldown;
        return true;
    }

    private int CheckSlot(int slot)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(slot);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(slot, _skills.Length);
        return slot;
    }
}
