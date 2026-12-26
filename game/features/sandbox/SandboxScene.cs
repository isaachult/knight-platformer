using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Adapters;
using Game.App;
using Game.Definitions.Sandbox;
using Game.Domain;
using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Content;
using Game.Domain.Shared;
using Game.Features.Camera;
using Game.Features.Combat;
using Game.Features.Dev;
using Game.Features.Enemies;
using Game.Features.Hud;
using Game.Features.Player;
using Game.Features.Projectiles;
using Godot;

namespace Game.Features.Sandbox;

/// <summary>
/// The POC 1 test arena: a 3D arena with a fixed camera, the player and the enemies spawned from
/// <see cref="Settings"/>, one <see cref="Encounter"/> ticked every physics frame, a dev damage zone
/// (<see cref="DamageZone"/>) for testing dodges, and the dev tools (<see cref="DevTools"/>, debug builds only;
/// <c>dev_respawn</c> spawns the enemies again). When the player is defeated (<see cref="PlayerDied"/>), the
/// arena restarts after <see cref="SandboxSettingsResource.RestartDelaySeconds"/>.
/// </summary>
public partial class SandboxScene : Node3D, ISceneRoot
{
    private static readonly CombatantId PlayerCombatantId = new(1);

    // Enemies count up from here, so their IDs never meet the player's; respawns keep counting.
    private const int FirstEnemyId = 100;
    private const string ScenarioFlag = "--scenario";

    private readonly List<EnemyBody> _enemies = [];
    private Services? _services;
    private Encounter? _encounter;
    private Combatant? _player;
    private int _nextEnemyId = FirstEnemyId;
    private IDisposable? _playerDied;
    private double _restartIn = -1;

    /// <summary>What to spawn: <c>res://content/sandbox/sandbox_settings.tres</c>.</summary>
    [Export]
    public SandboxSettingsResource Settings { get; set; } = null!;

    /// <summary>The player's body in the scene.</summary>
    [Export]
    public PlayerBody Player { get; set; } = null!;

    /// <summary>A hazard that hurts the player while inside, for testing dodges before enemies exist.</summary>
    [Export]
    public Hitbox DamageZone { get; set; } = null!;

    /// <summary>The enemy body scene every enemy kind uses (sized and tuned by its content).</summary>
    [Export]
    public PackedScene EnemyScene { get; set; } = null!;

    /// <summary>Hit flash, hitstop, shake and damage numbers for the player and the enemies.</summary>
    [Export]
    public HitFeedback Feedback { get; set; } = null!;

    /// <summary>The HUD: health, stamina, the defeated message.</summary>
    [Export]
    public GameHud Hud { get; set; } = null!;

    /// <summary>Builds the projectiles that effects ask for (<see cref="SpawnRequested"/>).</summary>
    public ProjectileSpawner Projectiles { get; private set; } = null!;

    /// <summary>The scene's camera.</summary>
    [Export]
    public CameraRig Camera { get; set; } = null!;

    /// <inheritdoc />
    public void Bind(Services services) => _services = services;

    public override void _EnterTree()
    {
        if (Projectiles is null)
        {
            Projectiles = new ProjectileSpawner { Name = "Projectiles" };
            AddChild(Projectiles);
        }

        // Not bound when the scene runs alone (F6): fall back to the composition root's services.
        _services ??= GameRoot.Services;
        _playerDied = _services?.Events.Subscribe<PlayerDied>(OnPlayerDied);
    }

    public override void _ExitTree()
    {
        _playerDied?.Dispose();
        _playerDied = null;
    }

    public override void _Process(double delta)
    {
        if (_restartIn < 0)
        {
            return;
        }

        _restartIn -= delta;
        if (_restartIn < 0)
        {
            _services?.Scenes.Reload();
        }
    }

    public override void _Ready()
    {
        if (_services is not null)
        {
            SpawnPlayer(_services);
            SpawnEnemies(_services);
            if (_services.IsDebug)
            {
                var services = _services;
                AddChild(new DevTools
                {
                    Name = nameof(DevTools),
                    Services = services,
                    Camera = Camera,
                    Player = _player,
                    RespawnEnemies = () => SpawnEnemies(services),
                });
            }
        }

        GD.Print(string.Create(CultureInfo.InvariantCulture, $"{DomainInfo.GameTitle}: main scene ready (sandbox)"));
        StartScenario();
    }

    public override void _PhysicsProcess(double delta) => _encounter?.Tick((float)delta);

    private void SpawnPlayer(Services services)
    {
        var definition = ResolvePlayer(services);
        var combatant = CombatantFactory.CreatePlayer(PlayerCombatantId, definition, services.Content, services.Config);
        _encounter = new Encounter(services.Config, services.Events);
        _encounter.Add(combatant);
        Projectiles.Bind(_encounter, services.Content, services.Events);
        _player = combatant;
        Player.Attach(combatant, _encounter, services.InputDevices);
        Player.HealCharges = new HealCharges(combatant, services.Config.HealChargeCount);
        Player.Lure = new Lure(combatant, definition.LureTag);
        Player.AimAssist = services.AimAssist;
        Player.AimTargets = _enemies;
        if (Hud is null)
        {
            services.Log.Error("Sandbox: Hud is not set; no HUD.");
        }
        else
        {
            Hud.Track(combatant, Player.HealCharges, Player.Lure);
        }
        if (Feedback?.Settings is { } feedback)
        {
            Player.KnockbackHalfLife = feedback.KnockbackHalfLife;
            if (Player.Hurtbox is not null)
            {
                Feedback.Watch(Player.Hurtbox, Player.Visual, isPlayer: true);
            }
        }
        else
        {
            services.Log.Error("Sandbox: Feedback (with its settings) is not set; hits have no feedback.");
        }
        EquipWeapon(services, combatant);
        EquipSkills(services, combatant);
        Hud?.TrackSkills(Player.Skills);

        // A dev tool like DevTools: release builds don't get it.
        if (DamageZone is null)
        {
            services.Log.Error("Sandbox: DamageZone is not set.");
        }
        else if (services.IsDebug)
        {
            DamageZone.Configure(
                _encounter,
                default,
                new Hit(Team.Enemy, Settings.DamageZoneDamage),
                Settings.DamageZoneRepeatSeconds);
        }
        else
        {
            DamageZone.QueueFree();
        }
    }

    // `-- --scenario <name>` runs a scripted fight and quits (debug builds; CI). Unknown names fail at once.
    private void StartScenario()
    {
        var args = OS.GetCmdlineUserArgs();
        var at = Array.IndexOf(args, ScenarioFlag);
        if (at < 0 || _services is null || !_services.IsDebug)
        {
            return;
        }

        var name = at + 1 < args.Length ? args[at + 1] : string.Empty;
        if (_player is null)
        {
            _services.Log.Error("Scenario: the sandbox has no player (see the errors above).");
            GetTree().Quit(1);
            return;
        }

        if (name != SandboxScenario.ScenarioName)
        {
            _services.Log.Error(string.Create(CultureInfo.InvariantCulture, $"Unknown scenario '{name}' (known: {SandboxScenario.ScenarioName})."));
            GetTree().Quit(1);
            return;
        }

        AddChild(new SandboxScenario
        {
            Name = nameof(SandboxScenario),
            Services = _services,
            Player = Player,
            PlayerId = _player.Id,
            PlayerCombatant = _player,
            Enemies = _enemies,
        });
    }

    private void OnPlayerDied(PlayerDied died)
    {
        if (died.Player == PlayerCombatantId && _restartIn < 0)
        {
            _restartIn = Math.Max(0f, Settings?.RestartDelaySeconds ?? 0f);
        }
    }

    // Removes any enemies there are and spawns the settings' list. Unknown IDs log an error and are skipped.
    private void SpawnEnemies(Services services)
    {
        if (_encounter is null || _player is null || Settings is null)
        {
            return;
        }

        if (EnemyScene is null)
        {
            services.Log.Error("Sandbox: EnemyScene is not set; no enemies.");
            return;
        }

        foreach (var old in _enemies)
        {
            if (old.Combatant is { } combatant)
            {
                _ = _encounter.Remove(combatant.Id);
            }

            // Freed at the end of the frame; until then it must not hit or block anyone.
            old.Despawn();
            old.QueueFree();
        }

        _enemies.Clear();
        foreach (var spawn in Settings.Enemies)
        {
            if (spawn is null)
            {
                continue;
            }

            if (!ContentId<EnemyDefinition>.TryParse(spawn.Enemy, out var id) || !services.Content.TryGet(id, out var enemy))
            {
                services.Log.Error(string.Create(CultureInfo.InvariantCulture, $"Sandbox settings: enemy '{spawn.Enemy}' is not a loaded enemy; skipped."));
                continue;
            }

            var body = EnemyScene.Instantiate<EnemyBody>();
            AddChild(body);
            body.GlobalPosition = spawn.Position.FromPlane();
            var combatant = CombatantFactory.CreateEnemy(new CombatantId(_nextEnemyId++), enemy, services.Content, services.Config);
            _encounter.Add(combatant);
            body.Spawn(combatant, enemy, _encounter);
            if (Feedback?.Settings is { } feedback)
            {
                body.KnockbackHalfLife = feedback.KnockbackHalfLife;
                Feedback.Watch(body.Hurtbox, body.Visual, isPlayer: false, enemy.Size);
            }

            // After Spawn: sizing moves the model and shapes, which shouldn't be interpolated.
            body.ResetPhysicsInterpolation();
            body.SetTarget(Player, _player);
            body.Lure = Player.Lure;
            _enemies.Add(body);
        }
    }

    // The settings' weapon, if any; an unknown ID logs an error and leaves the player unarmed.
    private void EquipWeapon(Services services, Combatant combatant)
    {
        var text = Settings?.Weapon;
        if (string.IsNullOrEmpty(text) || Player.Weapon is null)
        {
            return;
        }

        if (ContentId<WeaponDefinition>.TryParse(text, out var id) && services.Content.TryGet(id, out var weapon))
        {
            Player.Weapon.Equip(weapon, combatant, _encounter!);
            return;
        }

        services.Log.Error(string.Create(CultureInfo.InvariantCulture, $"Sandbox settings: weapon '{text}' is not a loaded weapon; the player is unarmed."));
    }

    // The settings' skills, in slot order; an unknown ID logs an error and leaves its slot empty.
    private void EquipSkills(Services services, Combatant combatant)
    {
        var slots = new SkillSlots(combatant, _encounter!, services.Config.SkillSlotCount);
        Player.Skills = slots;
        var skills = Settings?.Skills ?? [];
        if (skills.Count > slots.Count)
        {
            services.Log.Error(string.Create(CultureInfo.InvariantCulture, $"Sandbox settings: {skills.Count} skills for {slots.Count} slots; the rest are left out."));
        }

        for (var i = 0; i < skills.Count && i < slots.Count; i++)
        {
            var text = skills[i];
            if (string.IsNullOrEmpty(text))
            {
                continue;
            }

            if (ContentId<SkillDefinition>.TryParse(text, out var id) && services.Content.TryGet(id, out var skill))
            {
                slots.Equip(i, skill);
            }
            else
            {
                services.Log.Error(string.Create(CultureInfo.InvariantCulture, $"Sandbox settings: skill '{text}' is not a loaded skill; slot {i + 1} is empty."));
            }
        }
    }

    // The settings' player, or the default one (required content, so always there) with an error logged.
    private PlayerDefinition ResolvePlayer(Services services)
    {
        var text = Settings?.Player;
        if (ContentId<PlayerDefinition>.TryParse(text, out var id) && services.Content.TryGet(id, out var player))
        {
            return player;
        }

        services.Log.Error(string.Create(
            CultureInfo.InvariantCulture,
            $"Sandbox settings: player '{text}' is not a loaded player; using {PlayerDefinition.DefaultId}."));
        return services.Content.Get(PlayerDefinition.DefaultId);
    }
}
