using System;
using System.Globalization;
using Game.Domain.Combat;
using Godot;

namespace Game.Features.Hud;

/// <summary>
/// The in-game HUD: the player's health (bar and numbers) and stamina (bar), the lure's battery, the heal charges
/// left (with a bar while one is being used), one box per skill slot with its cooldown, and a message when the
/// player is defeated. Plain <see cref="Control"/> nodes, scaled with the window by the project's
/// <c>canvas_items</c> stretch; captions are translation keys (<c>ui.hud.*</c>, a skill's <c>&lt;id&gt;.name</c>).
/// Reads what it tracks every frame; texts are rebuilt only when their numbers change, and the skill boxes are
/// built once in <see cref="TrackSkills"/>, so a frame allocates nothing.
/// </summary>
public partial class GameHud : CanvasLayer
{
    private const string SkillNameNode = "Name";
    private const string SkillBarNode = "Bar";
    private const string NameKeySuffix = ".name";

    private Combatant? _player;
    private SkillSlots? _skills;
    private HealCharges? _healCharges;
    private Lure? _lure;
    private bool _nodesSet;
    private ProgressBar[] _skillBars = [];
    private int _shownHealth = -1;
    private int _shownMaxHealth = -1;
    private int _shownCharges = -1;
    private int _shownMaxCharges = -1;

    /// <summary>The health bar.</summary>
    [Export]
    public ProgressBar HealthBar { get; set; } = null!;

    /// <summary>The health numbers (<c>60 / 100</c>).</summary>
    [Export]
    public Label HealthText { get; set; } = null!;

    /// <summary>The stamina bar.</summary>
    [Export]
    public ProgressBar StaminaBar { get; set; } = null!;

    /// <summary>The lure's row; hidden when there is no lure.</summary>
    [Export]
    public Control LureRow { get; set; } = null!;

    /// <summary>The lure's battery bar.</summary>
    [Export]
    public ProgressBar LureBar { get; set; } = null!;

    /// <summary>The heal charges' row; hidden when there are none to track.</summary>
    [Export]
    public Control HealChargeRow { get; set; } = null!;

    /// <summary>The heal charges left (<c>2 / 3</c>).</summary>
    [Export]
    public Label HealChargeText { get; set; } = null!;

    /// <summary>How far the heal charge being used is; shown only while one is.</summary>
    [Export]
    public ProgressBar HealChargeBar { get; set; } = null!;

    /// <summary>Holds one copy of <see cref="SkillSlotTemplate"/> per skill slot.</summary>
    [Export]
    public Container SkillRow { get; set; } = null!;

    /// <summary>
    /// A hidden skill box, copied once per slot: a <see cref="Label"/> named <c>Name</c> and a
    /// <see cref="ProgressBar"/> named <c>Bar</c> (the cooldown fill, full when ready).
    /// </summary>
    [Export]
    public Control SkillSlotTemplate { get; set; } = null!;

    /// <summary>Shown while the player is defeated.</summary>
    [Export]
    public Control DefeatedMessage { get; set; } = null!;

    /// <summary>How see-through a bar is while it can't be used (a skill cooling down, a locked lure).</summary>
    [Export(PropertyHint.Range, "0,1,0.05")]
    public float UnavailableAlpha { get; set; } = 0.45f;

    /// <summary>
    /// Shows <paramref name="player"/>'s health and stamina, and, when given, its heal charges and lure. Skill slots
    /// come separately (<see cref="TrackSkills"/>), so the rest shows even if equipping skills fails.
    /// </summary>
    public void Track(Combatant player, HealCharges? healCharges = null, Lure? lure = null)
    {
        ArgumentNullException.ThrowIfNull(player);
        _player = player;
        _healCharges = healCharges;
        _lure = lure;
        _shownHealth = -1;
        _shownCharges = -1;
    }

    /// <summary>Shows one box per slot of <paramref name="skills"/> (null hides the skill row).</summary>
    public void TrackSkills(SkillSlots? skills)
    {
        _skills = skills;
        if (_nodesSet)
        {
            BuildSkillSlots();
        }
    }

    public override void _Ready()
    {
        if (HealthBar is null || HealthText is null || StaminaBar is null || DefeatedMessage is null
            || LureRow is null || LureBar is null || HealChargeRow is null || HealChargeText is null
            || HealChargeBar is null || SkillRow is null || SkillSlotTemplate is null)
        {
            GD.PushError("GameHud: every exported node must be set in the scene.");
            SetProcess(false);
            return;
        }

        DefeatedMessage.Visible = false;
        SkillSlotTemplate.Visible = false;
        _nodesSet = true;
        BuildSkillSlots();
    }

    public override void _Process(double delta)
    {
        if (_player is null)
        {
            return;
        }

        var health = _player.Health;
        var maxHealth = _player.MaxHealth;
        if (health != _shownHealth || maxHealth != _shownMaxHealth)
        {
            _shownHealth = health;
            _shownMaxHealth = maxHealth;
            HealthBar.MaxValue = Math.Max(1, maxHealth);
            HealthBar.Value = health;
            HealthText.Text = string.Create(CultureInfo.InvariantCulture, $"{health} / {maxHealth}");
        }

        StaminaBar.MaxValue = Math.Max(1f, _player.MaxStamina);
        StaminaBar.Value = _player.Stamina;
        ShowLure();
        ShowHealCharges();
        ShowSkills();
        DefeatedMessage.Visible = _player.IsDead;
    }

    private void ShowLure()
    {
        LureRow.Visible = _lure is not null;
        if (_lure is null)
        {
            return;
        }

        LureBar.Value = _lure.Charge;
        SetAvailable(LureBar, !_lure.IsLocked);
    }

    private void ShowHealCharges()
    {
        HealChargeRow.Visible = _healCharges is not null;
        if (_healCharges is null)
        {
            return;
        }

        var count = _healCharges.Count;
        var max = _healCharges.Max;
        if (count != _shownCharges || max != _shownMaxCharges)
        {
            _shownCharges = count;
            _shownMaxCharges = max;
            HealChargeText.Text = string.Create(CultureInfo.InvariantCulture, $"{count} / {max}");
        }

        HealChargeBar.Visible = _healCharges.IsUsing;
        HealChargeBar.Value = _healCharges.Progress;
    }

    private void ShowSkills()
    {
        if (_skills is null)
        {
            return;
        }

        for (var i = 0; i < _skillBars.Length; i++)
        {
            var bar = _skillBars[i];
            var equipped = _skills[i] is not null;
            bar.Value = equipped ? _skills.Readiness(i) : 0f;
            SetAvailable(bar, _skills.IsReady(i));
        }
    }

    // One box per slot, copied from the template; any boxes from an earlier Track are freed first.
    private void BuildSkillSlots()
    {
        foreach (var child in SkillRow.GetChildren())
        {
            if (child != SkillSlotTemplate)
            {
                child.QueueFree();
            }
        }

        if (_skills is null)
        {
            _skillBars = [];
            SkillRow.Visible = false;
            return;
        }

        _skillBars = new ProgressBar[_skills.Count];
        for (var i = 0; i < _skills.Count; i++)
        {
            var box = (Control)SkillSlotTemplate.Duplicate();
            box.Visible = true;
            SkillRow.AddChild(box);
            var name = box.GetNode<Label>(SkillNameNode);
            var skill = _skills[i];
            name.Text = skill is null ? HudKeys.EmptySkillSlot : skill.Id.Key.Value + NameKeySuffix;
            var bar = box.GetNode<ProgressBar>(SkillBarNode);
            bar.MaxValue = 1;
            _skillBars[i] = bar;
        }

        SkillRow.Visible = _skillBars.Length > 0;
    }

    private void SetAvailable(CanvasItem item, bool available)
    {
        var color = item.SelfModulate;
        color.A = available ? 1f : UnavailableAlpha;
        item.SelfModulate = color;
    }
}
