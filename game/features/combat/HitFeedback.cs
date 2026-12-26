using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Definitions.Combat;
using Game.Domain.Combat.Contracts;
using Game.Features.Camera;
using Godot;

namespace Game.Features.Combat;

/// <summary>
/// Makes hits on the hurtboxes it watches feel like hits: the model flashes, the game stops for a moment
/// (hitstop), the camera shakes, and a damage number rises from the target (screen-space labels from a small
/// pool). Knockback is the bodies' own (<see cref="Knockback"/>). Everything is tuned in <see cref="Settings"/>.
/// </summary>
/// <remarks>
/// Hitstop slows <see cref="Engine.TimeScale"/> and counts real time, so it ends even at time scale 0; leaving
/// the tree restores the time scale. Allocation-free per hit after warm-up (number texts are cached).
/// </remarks>
public partial class HitFeedback : Node
{
    // Highest damage whose text is cached; bigger numbers make a string (rare).
    private const int CachedNumberTexts = 1000;

    // Theme names, cached (a string literal would make a new StringName per call).
    private static readonly StringName FontSize = "font_size";
    private static readonly StringName FontColor = "font_color";
    private static readonly StringName OutlineSize = "outline_size";
    private static readonly StringName OutlineColor = "font_outline_color";

    private readonly List<Watched> _watched = [];
    private readonly List<DamageNumber> _numbers = [];
    private readonly string?[] _numberTexts = new string?[CachedNumberTexts];
    private StandardMaterial3D? _flashMaterial;
    private CanvasLayer? _numberLayer;
    private int _nextNumber;
    private ulong _hitstopEnd;
    private bool _inHitstop;
    private ulong _lastTicks;

    /// <summary>The numbers: <c>res://content/combat/hit_feedback.tres</c>.</summary>
    [Export]
    public HitFeedbackSettingsResource Settings { get; set; } = null!;

    /// <summary>The camera to shake; optional.</summary>
    [Export]
    public CameraRig? Camera { get; set; }

    /// <summary>
    /// Gives feedback for hits on <paramref name="hurtbox"/>: <paramref name="model"/>'s meshes flash, and
    /// <paramref name="isPlayer"/> picks the player's hurt feedback (else the player landed the hit), and
    /// <paramref name="size"/> scales the damage number's height (the body's size).
    /// </summary>
    public void Watch(Hurtbox hurtbox, Node3D model, bool isPlayer, float size = 1f)
    {
        ArgumentNullException.ThrowIfNull(hurtbox);
        ArgumentNullException.ThrowIfNull(model);
        _ = _watched.RemoveAll(w => !IsInstanceValid(w.Hurtbox));
        var watched = new Watched(hurtbox, isPlayer, size);
        CollectMeshes(model, watched.Meshes, watched.Flashers);
        hurtbox.HitTaken += (result, _) => OnHit(watched, result);
        _watched.Add(watched);
    }

    public override void _Ready()
    {
        if (Settings is null)
        {
            GD.PushError("HitFeedback: Settings must be set.");
            SetProcess(false);
            return;
        }

        // Hitstop slows the game; the feedback itself runs on real time.
        ProcessMode = ProcessModeEnum.Always;
        _flashMaterial = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = Settings.FlashColor,
        };
        _numberLayer = new CanvasLayer { Name = "DamageNumbers" };
        AddChild(_numberLayer);
        for (var i = 0; i < Math.Max(1, Settings.NumberPoolSize); i++)
        {
            var label = new Label
            {
                AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                HorizontalAlignment = HorizontalAlignment.Center,
                Visible = false,
            };
            label.AddThemeFontSizeOverride(FontSize, Settings.NumberFontSize);
            label.AddThemeConstantOverride(OutlineSize, Math.Max(1, Settings.NumberFontSize / 6));
            label.AddThemeColorOverride(OutlineColor, Colors.Black);
            _numberLayer.AddChild(label);
            _numbers.Add(new DamageNumber(label));
        }

        _lastTicks = Time.GetTicksUsec();
    }

    public override void _Process(double delta)
    {
        var now = Time.GetTicksUsec();
        var real = (float)((now - _lastTicks) / 1_000_000.0);
        _lastTicks = now;
        if (_inHitstop && now >= _hitstopEnd)
        {
            _inHitstop = false;
            Engine.TimeScale = 1.0;
        }

        foreach (var watched in _watched)
        {
            if (watched.FlashLeft > 0f)
            {
                watched.FlashLeft -= real;
                if (watched.FlashLeft <= 0f)
                {
                    SetOverlay(watched, null);
                }
            }
        }

        UpdateNumbers(real);
    }

    public override void _ExitTree()
    {
        if (_inHitstop)
        {
            Engine.TimeScale = 1.0;
            _inHitstop = false;
        }
    }

    private static void CollectMeshes(Node node, List<MeshInstance3D> meshes, List<IHitFlash> flashers)
    {
        if (node is MeshInstance3D mesh)
        {
            meshes.Add(mesh);
        }

        if (node is IHitFlash flasher)
        {
            flashers.Add(flasher);
        }

        foreach (var child in node.GetChildren())
        {
            CollectMeshes(child, meshes, flashers);
        }
    }

    private void OnHit(Watched watched, HitResult result)
    {
        if (!IsInstanceValid(watched.Hurtbox))
        {
            return;
        }

        if (Settings.FlashSeconds > 0f)
        {
            watched.FlashLeft = Settings.FlashSeconds;
            SetOverlay(watched, _flashMaterial);
        }

        var stop = watched.IsPlayer ? Settings.HurtHitstopSeconds : Settings.HitstopSeconds;
        if (stop > 0f)
        {
            // An end time, not a countdown, so it lasts its full length from the hit.
            var end = Time.GetTicksUsec() + (ulong)(stop * 1_000_000f);
            _hitstopEnd = _inHitstop ? Math.Max(_hitstopEnd, end) : end;
            _inHitstop = true;
            Engine.TimeScale = Settings.HitstopTimeScale;
        }

        Camera?.AddShake(watched.IsPlayer ? Settings.HurtShake : Settings.HitShake);
        ShowNumber(watched, result.Damage);
    }

    private void SetOverlay(Watched watched, Material? material)
    {
        foreach (var mesh in watched.Meshes)
        {
            if (IsInstanceValid(mesh))
            {
                mesh.MaterialOverlay = material;
            }
        }

        foreach (var flasher in watched.Flashers)
        {
            if (flasher is not GodotObject node || IsInstanceValid(node))
            {
                flasher.SetFlash(material is null ? null : Settings.FlashColor);
            }
        }
    }

    private void ShowNumber(Watched watched, int damage)
    {
        if (_numbers.Count == 0)
        {
            return;
        }

        var number = _numbers[_nextNumber];
        _nextNumber = (_nextNumber + 1) % _numbers.Count;
        number.Point = watched.Hurtbox.GlobalPosition + (Vector3.Up * (Settings.NumberHeight * watched.Size));
        number.Age = 0f;
        number.Label.Text = NumberText(damage);
        number.Label.AddThemeColorOverride(FontColor, watched.IsPlayer ? Settings.HurtNumberColor : Settings.NumberColor);
        number.Label.ResetSize();
        number.Label.Visible = true;
    }

    private void UpdateNumbers(float real)
    {
        var camera = GetViewport().GetCamera3D();
        var life = Math.Max(Settings.NumberSeconds, 0.01f);
        foreach (var number in _numbers)
        {
            if (!number.Label.Visible)
            {
                continue;
            }

            number.Age += real;
            var t = number.Age / life;
            if (t >= 1f || camera is null)
            {
                number.Label.Visible = false;
                continue;
            }

            var point = number.Point + (Vector3.Up * (Settings.NumberRise * t));
            var label = number.Label;
            label.Visible = !camera.IsPositionBehind(point);
            label.Position = camera.UnprojectPosition(point) - (label.Size / 2f);

            // Fade out over the last half of its life.
            label.Modulate = new Color(1f, 1f, 1f, Math.Clamp(2f * (1f - t), 0f, 1f));
        }
    }

    private string NumberText(int damage)
    {
        if (damage is < 0 or >= CachedNumberTexts)
        {
            return damage.ToString(CultureInfo.InvariantCulture);
        }

        return _numberTexts[damage] ??= damage.ToString(CultureInfo.InvariantCulture);
    }

    private sealed class Watched(Hurtbox hurtbox, bool isPlayer, float size)
    {
        public float Size { get; } = size;

        public Hurtbox Hurtbox { get; } = hurtbox;

        public bool IsPlayer { get; } = isPlayer;

        public List<MeshInstance3D> Meshes { get; } = [];

        public List<IHitFlash> Flashers { get; } = [];

        public float FlashLeft { get; set; }
    }

    private sealed class DamageNumber(Label label)
    {
        public Label Label { get; } = label;

        public Vector3 Point { get; set; }

        public float Age { get; set; }
    }
}
