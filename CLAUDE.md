# knight-platformer

> **Claude:** if this session's working directory is this project (or anything under
> the workspace's `projects/` or `worktrees/`) rather than the workspace root, tell the
> user first: workspace settings and guardrail hooks are NOT loaded. Suggest restarting
> Claude from the workspace root.

A top-down, room-based action roguelite: a mouse knight fighting through a world ruled by cats.
Godot 4.8 (.NET build), C# on .NET 10. See `docs/design.md`.

## Versions (pinned)
- Godot **4.8 stable, .NET build** (`4.8.stable.mono.official`). `game/Game.csproj` uses
  `Godot.NET.Sdk/4.8.0`; keep the SDK version equal to the editor version.
- .NET SDK **10.0** (`global.json`: 10.0.100, `rollForward: latestFeature`). All projects target `net10.0`.
- NuGet: `nuget.config` allows only nuget.org (source mapping `*`). Every project has a committed
  `packages.lock.json`; after changing a package, run `dotnet restore` and commit the lock files.

## Commands
Run `dotnet` from the repo root and Godot against `game/`.
- Install: .NET 10 SDK (`dotnet --list-sdks` shows 10.0.x) and the Godot 4.8 .NET editor with
  `godot` on PATH. NuGet restore needs network access.
- Restore (CI-style, fails if lock files are stale): `dotnet restore --locked-mode`
- Build: `dotnet build` (builds `Game.sln`; zero warnings, warnings are errors).
  Release build: `dotnet build -c ExportRelease`. There is **no `Release` configuration**: the
  configurations are Godot's `Debug`, `ExportDebug`, `ExportRelease`.
- Run: `godot --path game` (or open `game/` in the Godot editor and press F5).
  Headless smoke run: `godot --headless --path game --quit-after 60`.
  Validate content: `godot --headless --path game -- --validate-content` prints
  `content: N items, E errors, W warnings` and exits 1 on errors.
  Build from Godot: `godot --headless --path game --build-solutions --quit`.
  Scripted fight: `godot --headless --path game -- --scenario sandbox_smoke` (debug builds) plays the sandbox with
  gamepad input until the player has dealt damage, killed an enemy, used each equipped skill, shone the lure and finished
  a heal charge (exit 0), or fails (exit 1) when the player dies or after 1500 physics frames (about 25 s). It uses the sandbox content, so content changes can break it. It prints
  `scenario sandbox_smoke: passed|failed (...)`. `SandboxScenario` (`features/sandbox/`).
- Test: `dotnet test` runs both test projects (xunit.v3 on Microsoft.Testing.Platform, opted in via
  `global.json`). `tests/Game.Domain.Tests` tests the domain; `tests/Game.Tests` tests Godot-side plain
  code by linking files in (`<Compile Include=... Link=...>`, no reference to `game/Game.csproj`).
  Only engine-object-free files may be linked there: Godot value types (`Vector3`, `Mathf`) work
  in plain xUnit, nodes and resources don't. Repo-rule tests may likewise link const-only `game/` files
  into `Game.Domain.Tests` (`InputActions`, checked against `[input]`).
- Lint: `dotnet build` (analyzers and code style run in the build). Any warning or error fails the
  build; suggestions only show in the IDE. IDE0005 reports a whole block of unused usings at (1,1).
  Builds from the Godot editor (Play) or Visual Studio keep IDE style findings as warnings so they
  don't block running the game; CLI `dotnet build` and CI stay strict.
- Format check: `dotnet format --verify-no-changes`. Fix: `dotnet format`.

## Structure
```
Game.sln, global.json, nuget.config, Directory.Build.props   repo root: dotnet entry points
game/                     Godot project: project.godot, Game.csproj (assembly "Game"), scenes/ (boot only)
game/app/                 GameRoot (the one autoload, composition root), Services, SceneRouter, Scenes, ISceneRoot
game/adapters/            Domain <-> Godot conversions (PlaneVectors, ContentLoader, GodotGameLog)
game/content/             Data (.tres): config, camera, combat (hit feedback), enemies/, input, players/, projectiles/, sandbox/, skills/, stats/, weapons/
game/features/            Scenes and nodes per feature (camera/, combat/, dev/, enemies/, errors/, hud/, input/, player/, projectiles/, sandbox/)
game/localization/        Translation CSVs (en.csv)
src/Game.Domain/          Game rules, plain C#, no Godot reference
tests/Game.Domain.Tests/  xUnit tests for Game.Domain (run without the engine)
tests/Game.Tests/         xUnit tests for engine-object-free Godot-side files, linked in by file
docs/                     design, architecture, decision records
```
- Layout decided in `docs/decisions/0003-solution-layout.md`. The full target layout (`game/content/` data,
  `game/definitions/` Resource classes, `game/features/` scenes and nodes) is in
  [docs/architecture.md](docs/architecture.md#solution-layout-decided); details come with #15.
- Godot builds `game/Game.csproj` directly (not the solution), and `Game.Domain` inherits its
  configuration. `Directory.Build.props` therefore gives `ExportRelease` optimisation and
  `ExportDebug` the `DEBUG` symbol in every project. `game/project.godot` sets
  `dotnet/project/solution_directory` to the repo root so the editor finds `Game.sln`.
- Keep `<TargetFramework>` in `game/Game.csproj` itself: the editor rewrites the file (leaving a
  `.csproj.old` copy) if it can't find it there.
- Commit the `*.uid` files Godot creates and save scenes with the editor, so they keep Godot's format.

## Conventions
Follow [docs/architecture.md](docs/architecture.md) and the decision records in `docs/decisions/`.
Key rules: content is data with stable IDs, no design numbers in code, rules in `Game.Domain`,
one autoload (`GameRoot`). A new content type needs a recipe in `docs/recipes/` and tests.
Content IDs are typed: `ContentId<T>.TryParse` (never throws), looked up in the `ContentRegistry`;
each content type is listed once in `game/definitions/ContentTypes.cs`. `GameRoot` loads and
validates content at startup (debug builds refuse to start on errors) and is the only autoload.
Stats are content: `game/content/stats/<name>.tres` (`StatResource`), `StatId` is a global alias for
`ContentId<StatDefinition>`, and every stat the code reads is in `CoreStats.All` (required at load);
see `docs/recipes/how-to-add-a-stat.md`.
The player's base stats are content too: `game/content/players/default.tres` (`PlayerResource` →
`PlayerDefinition`, required), with stat values that override the stats' defaults; see
`docs/recipes/how-to-add-a-player.md`. `CombatantFactory.CreatePlayer` builds the player's combatant from it;
`PlayerBody` (`features/player/`) reads the `stat.move_*` stats every physics frame, so modifiers apply.
The sandbox spawns the player named in `game/content/sandbox/sandbox_settings.tres` (dev only).
- Combat in the scene: a `Hurtbox` (`features/combat/`, an `Area3D` on physics layer 4) says which combatant
  gets hit; a `Hitbox` (layer 3, masks 4) sends its `Hit` through `Encounter.ResolveHit`, which applies teams,
  invulnerability and death. Each target is hit once per entry, or every `repeatSeconds` while inside; a hit
  on an invulnerable target doesn't count, so it lands when the invulnerability ends. Layer bits are in
  `PhysicsLayers` (`game/app/`), named in `project.godot` `[layer_names]`; keep both in step.
  The dodge action calls `Encounter.TryStartDodge`; `PlayerBody` then moves at `dodge_distance / dodge_duration`.
- Weapons are content: `game/content/weapons/<name>.tres` (`WeaponResource` → `WeaponDefinition`: combo steps and a
  heavy attack, each an `AttackDefinition`); see `docs/recipes/how-to-add-a-weapon.md`. The timing rules (wind-up,
  active, recovery, buffering, combo window, dodge cancel during recovery) are `AttackSequence` in the domain;
  `PlayerWeapon` (`features/player/`) turns the attack actions into it and shows its `Hitbox` while active, a new
  swing each attack (a target is hit once per swing while it stays in the box). The sandbox equips the weapon in `sandbox_settings.tres`.
  An attack's hitbox, swing and telegraph meshes are an `AttackArea` (`features/combat/`), used by the player's weapon and by enemies.
- Enemies are content: `game/content/enemies/<name>.tres` (`EnemyResource` → `EnemyDefinition`: base stats, size, one
  attack, notice and attack range, a behaviour kind (melee, ranged, pounce) with its numbers, and tags); see
  `docs/recipes/how-to-add-an-enemy.md`. Behaviour is `EnemyBrain` in the domain (idle, approach, telegraphed wind-up,
  active, recovery, plus lured and distracted for a `LurePull`); `EnemyBody` (`features/enemies/enemy.tscn`, one scene
  scaled by size) follows it. Tags are data: code asks `HasTag` with a tag from data, never a setting word. The sandbox spawns the enemies in `sandbox_settings.tres`; `dev_respawn` (F6) spawns them again.
- Effects (decision 0005): small rules with data (`DealDamageEffect`, `HealEffect`, `RestoreStaminaEffect`,
  `AddModifiersEffect`, `SpawnEffect`) in a validated `EffectList`, run by `Encounter.ApplyEffects(list, context)`; damage
  goes through `ResolveHit`, spawns record `SpawnRequested` for the scene. Editor forms are `EffectResource` subclasses
  (`game/definitions/effects/`), embedded in other content; see `docs/recipes/how-to-add-an-effect.md`. Content that
  holds effects passes on `EffectList.CollectReferences` and `CheckConfig` (`IConfigCheckedContent`: content checked
  against the game config at load). Statuses and triggers come with #168.
- Projectiles are content: `game/content/projectiles/<name>.tres` (`ProjectileResource` → `ProjectileDefinition`: speed,
  lifetime, radius, max hits, stops at walls, on-hit effects); see `docs/recipes/how-to-add-a-projectile.md`. A
  `SpawnEffect` naming one makes the room's `ProjectileSpawner` (`features/projectiles/`) build a `Projectile` node, which
  flies a `ProjectileFlight` and runs its effects on hurtboxes that `Encounter.CheckHit` says it may hit.
- Skills are content: `game/content/skills/<name>.tres` (`SkillResource` → `SkillDefinition`: cooldown, targeting Self or
  Aim, effects, an animation name as the hook); see `docs/recipes/how-to-add-a-skill.md`. `SkillSlots` (domain) holds
  `GameConfig.SkillSlotCount` slots with their cooldowns (times `stat.skill_cooldown_factor`) and runs a used skill's
  effects; `PlayerBody` uses them on `skill_1`/`skill_2`, the sandbox equips its settings' `Skills`.
- Healing: `HealCharges` (domain) gives the player `GameConfig.HealChargeCount` uses; `use_heal_charge` starts one, which
  takes `stat.heal_charge_seconds` (moving at `stat.heal_move_factor`, no attacks) and then restores
  `stat.heal_charge_amount`. Losing health, a dodge or death interrupts it and the charge is kept. `PlayerBody` drives it.
- Lure: `Lure` (domain) is the player's held lure: a battery (`stat.lure_battery_seconds`, refill delay and rate, restart
  share) and a point up to `stat.lure_range` away (`LureAim`); `Lure.TryPull` pulls enemies with the player's `LureTag`
  within `stat.lure_chase_radius` (a `LurePull` to `EnemyBrain`, distracted for `stat.lure_distract_seconds` after).
  `PlayerBody` steps it on `lure` (cursor ground point, or the stick's direction times its tilt), stops the point at the
  first wall (a ray) and shows a `LureDot`; the sandbox hands the lure to each enemy. The player must move before enemies.
- Player sprite (placeholder, #184): `PlayerSprite` (`features/player/`, under the player's `Visual`) is a camera-facing
  `AnimatedSprite3D` that plays still frames with no tweening: `idle`, `run` (one bound in 8 frames, its speed scaled by
  the player's speed), `attack` (frame per attack phase), `dodge`, `heal`, `down`. It mirrors to face left or right with
  the aim. `PlayerPoses` (engine-free, tested) picks the pose. The frames and both `SpriteFrames` (normal, and white
  silhouettes for the hit flash) are drawn by `python3 tools/make_placeholder_mouse.py` (`--sheet` writes
  `build/mouse_sheet.png`); change a pose's numbers there and run it again. `HitFeedback` flashes `IHitFlash` parts
  (the sprite) as well as meshes.
- Hit feedback: a landed hit calls `Hurtbox.TakeHit` (event `HitTaken`, with a push direction away from the
  `Hitbox.Source`). Bodies apply knockback (`Knockback`: a hit's knockback strength is the push's starting speed in m/s,
  fading with a half-life), and `HitFeedback` (`features/combat/`) flashes the model, does hitstop (`Engine.TimeScale`,
  counted in real time, restored on exit), shakes the camera and shows pooled damage numbers. All numbers are in
  `game/content/combat/hit_feedback.tres` (`HitFeedbackSettingsResource`).
- Aim assist (controller only): `PlayerBody` bends the stick's aim toward the `IAimTarget` (enemies) closest in angle
  inside a cone and range (`AimAssist`, `features/input/`). Tuning and the on/off switch are in
  `game/content/input/input_settings.tres`, validated at startup and passed on as `Services.AimAssist`.
- HUD: `GameHud` (`features/hud/hud.tscn`, a `CanvasLayer` of `Control` nodes, top left) shows the tracked
  combatant's health (bar and numbers) and stamina (bar), the lure's battery (dimmed while locked), heal charges left
  (with a bar while one is used), one box per skill slot (copied from a hidden template; name and cooldown fill, dimmed
  until ready), and `ui.hud.defeated` when it is dead; captions are translation keys (`HudKeys` for keys set in code).
  `Track` takes the combatant, heal charges and lure; `TrackSkills` the skill slots, after they are equipped. The dev overlay sits top right. When the player dies (`PlayerDied` on the bus), the sandbox
  restarts after `RestartDelaySeconds` in `sandbox_settings.tres`.
- Scenes: a scene's root implements `ISceneRoot`; the `SceneRouter` calls `Bind(services)` before
  `AddChild`. Subscribe to the bus in `_EnterTree` and dispose in `_ExitTree`. Scenes get services
  through `Bind` (also for a scene run directly with F6, via `Adopt`); `GameRoot.Services` is only a safety
  net for code that isn't handed them. Scene paths are constants in `Scenes`; scenes open or reload
  scenes through `Services.Scenes` (`ISceneNavigator`).
- Dev tools (`features/dev/DevTools`: `dev_*` hotkeys, the FPS overlay) run only when `Services.IsDebug`;
  in release builds the node frees itself, so dev actions do nothing. Dev text isn't translated.
- Communication: signals inside one scene, the event bus across features. Immutable data is a `record`.
  Content is `[GlobalClass]` Resources. Hot-path names are cached `StringName`s and constants classes
  (`Scenes`, `InputActionNames`), never inline strings.
- Player-facing text is a translation key (`ui.<screen>.<thing>`, `<id>.name`, `<id>.desc`) in
  `game/localization/en.csv`; see architecture.md ("Text and localization"). Developer text is not translated.
  Enforced by `TranslationKeysTests` (scene texts are keys, no literal text in code, no missing or unused keys) and
  at startup (`<id>.name`/`.desc` for each item of a content type with `IsShown`).
- Save scenes with the editor, and get `.uid` files for new scripts with `godot --headless --path game --import`;
  commit both.
- Testing: xUnit for the domain and engine-object-free code, plus the CI smoke run. GdUnit4 scene tests
  are deferred to POC 3 (#146).
- Nullable reference types are on everywhere and warnings are errors. Fields that Godot fills in
  (`[Export]` properties, node references assigned in `_Ready`) are declared `= null!;`. Don't
  weaken nullability elsewhere.
- `Game.Domain` must never reference Godot. Two guards enforce it: the `ForbidGodotReferences`
  build target (error `DOMAIN001`) and a test that walks referenced assemblies.
- Build warnings fail the build, including known-vulnerable packages (NU1901-NU1904). Only NU1900
  (vulnerability data couldn't be fetched, e.g. offline) stays a warning.
- Text files are LF (`.gitattributes`); binary assets are marked binary.
- Code uses neutral role names, never story-setting words: `Hub` not Burrow, `HealCharge` not cheese,
  `Lure` not laser pointer. The mapping is in architecture.md ("Setting words and code names").
- Global design numbers live in `game/content/config/game_config.tres` (`GameConfigResource` →
  domain `GameConfig`), never in code; see `docs/recipes/how-to-add-a-config-setting.md`.
- Per-frame code (`Tick`, stat reads, enemy behaviour, projectiles, hit handling) doesn't allocate:
  no LINQ, capturing lambdas or new collections per tick; reuse buffers. Only the GC service calls
  `GC`. See architecture.md ("Performance") and decision 0011.
  Steady-state paths are guarded by `tests/Game.Domain.Tests/Performance` (`Allocations.Measure`):
  a new per-frame path gets a zero-byte test there.
- 3D and frame pacing (decision 0012):
  - Y is up, 1 unit = 1 m, gameplay happens at y = 0. Domain (x, y) maps to Godot (x, 0, z) through
    `PlaneVectors` (`game/adapters/`); never convert by hand.
  - Jolt for 3D physics, 60 Hz physics, 3D physics interpolation on, vsync left at its default (on).
  - Move bodies in `_PhysicsProcess`. Call `ResetPhysicsInterpolation()` after a teleport. Visual
    followers (camera, effects) set physics interpolation mode Off, move in `_Process` and read the
    target's `GetGlobalTransformInterpolated()`.
  - The camera is perspective with a narrow field of view (decision 0012). Its numbers live in
    `game/content/camera/camera_settings.tres`, not in code: presets (projection, pitch, distance, FOV, size;
    the first is the default, F7 cycles them in the sandbox), follow and aim-lean
    half-lives, and shake size, decay and frequency. `CameraRig.AddShake(trauma)` shakes the camera (its
    offset, never the follow target); a target that implements `ICameraTarget` gets the aim lean.
- Style lives in `.editorconfig`: file-scoped namespaces, braces always, `_camelCase` private
  fields, PascalCase types/members/constants, `I`/`T` prefixes.

## Analyzers
- .NET analyzers at `AnalysisLevel` latest with code style enforced in the build. `AnalysisMode`:
  `All` for `Game.Domain`, `Recommended` for the tests and the Godot project. Every rule that is
  turned off has its reason next to it in `.editorconfig` (the only one in the repo).
- Culture rules CA1304/CA1305/CA1307/CA1309/CA1310/CA1311 are errors everywhere, including editor
  builds: the game must behave the same on any locale (e.g. Swedish: comma decimals, U+2212 minus).
  Pass `CultureInfo.InvariantCulture` or a `StringComparison`/`StringComparer.Ordinal` explicitly.
- **Interpolated strings aren't checked by CA1305** (on sv-SE, `$"{-3}:{1.5}"` gives `−3:1,5`).
  Non-display strings (logs, IDs, keys, save data) use
  `string.Create(CultureInfo.InvariantCulture, $"...")` or `FormattableString.Invariant($"...")`.
  `Game.Domain.Tests` runs under sv-SE (module initializer), so a leak fails tests.
- Banned APIs (`BannedSymbols.txt` per project, error RS0030 everywhere; each entry's message names
  the replacement). A project whose list is missing fails to build (DOMAIN002/GAME002).
  - Domain: `System.Random`, crypto `RandomNumberGenerator`, `Enumerable.Shuffle`; `DateTime`/
    `DateTimeOffset` `Now`/`UtcNow`/`Today`, `TimeProvider.System`, `Environment.TickCount*`,
    `Stopwatch`, timers, `Task.Delay`; `Guid.NewGuid`/`CreateVersion7`; `string.GetHashCode`;
    `Task.Run`, `Task.Factory`, `Parallel`, `Thread`, `ThreadPool`; `Console`, `File`, `Directory`,
    `FileStream`, `Process`. The domain must be deterministic and I/O-free: use seeded `Rng`
    streams, `IClock`, `ISeedSource`, a stable hash, ordinal comparers, `IGameLog`, ports.
  - Godot project: `GD.Rand*`, `GD.Randomize`, `GD.Seed`, `GD.RandFromSeed`,
    `RandomNumberGenerator` (Godot's and crypto), `System.Random`, `Array.PickRandom`/`Shuffle`
    (both Godot arrays), `Enumerable.Shuffle`. Gameplay randomness comes from the domain's seeded
    streams; the only planned exception is a `CosmeticRandom` wrapper for visual-only randomness.
- Hash codes: `System.HashCode` is allowed for `GetHashCode` overrides. **Never use a hash code as
  a seed, stream key or ordering.** `StringComparer.Ordinal.GetHashCode`,
  `EqualityComparer<string>.Default.GetHashCode` and `object.GetHashCode` can't be banned; the
  shuffled-registry golden-seed tests cover them.
- Suppress only at the narrowest scope and always with a reason: `[SuppressMessage(..., Justification
  = "...")]` on the one member, or `#pragma warning disable <id> // reason` ... `restore`.
  RS0030 may only be suppressed in allowlisted files (`tests/Game.Domain.Tests/RepoRules`; empty
  now, `CosmeticRandom.cs` later). Don't add project-wide `NoWarn` (the only one is CS1591,
  missing XML docs: the doc file is generated only so IDE0005 can run).
- Repo-rule tests (`tests/Game.Domain.Tests/RepoRules`) fail if another `.editorconfig` or a
  `.globalconfig` appears, if a ban or culture rule is set below error, or if a build file
  mentions those rule IDs (`NoWarn`/`WarningsNotAsErrors`).
  They scan the files git would commit (tracked plus untracked-not-ignored, via `git ls-files`), so
  ignored folders (a local NuGet cache, an SDK install) don't count. Without git they walk the tree
  instead; on CI a git failure is an error, not a fallback.

## CI
`.github/workflows/ci.yml` runs on every PR push, on every push to `main`, and by hand. Two jobs:
- **dotnet:** `dotnet restore --locked-mode`, `dotnet build`, `dotnet format --verify-no-changes`,
  `dotnet test`.
- **godot:** downloads Godot 4.8 .NET (the zip's SHA512 is checked on every run, cache hit or not),
  builds `game/Game.csproj`, imports the project, runs the main scene headless for 60 frames,
  then runs `-- --validate-content` and the scripted fight `-- --scenario sandbox_smoke` (same error-line checks;
  the scenario must print `passed`).
  Godot exits 0 even on script errors and unhandled exceptions, so the job fails on error lines in
  the log (`ERROR`, `SCRIPT ERROR`, `USER ERROR`, `Unhandled exception`, crash output), on a non-zero
  exit (crashes; the workflow's shell has `pipefail`), and if `main scene ready` (printed by
  the first scene the router opens, `SandboxScene`) is missing. Change that check if that message changes. Warnings
  don't fail the job.
- A PR's result is for its merge with `main` at the time it ran; it doesn't re-run when `main` moves
  or when the PR is retargeted. After a stacked PR's parent merges, merge `main` into it once and
  push, so it is tested against `main`.
- Actions are pinned to commit SHAs (tag in a comment). Both workflows get Godot from the shared
  `.github/actions/setup-godot` action. Upgrading Godot: update `GODOT_VERSION`, `GODOT_ZIP` and
  `GODOT_SHA512` (from the release's `SHA512-SUMS.txt`) in that action, together with
  `Godot.NET.Sdk` and `GodotSharp` in `tests/Game.Tests`, and the template constants
  (`GODOT_VERSION`, `TEMPLATES_DIR_NAME`, `TPZ`, `TPZ_SHA512`) in `tools/install_export_templates.py`.
  Check the binary name pattern (`Godot_v*_mono_linux.x86_64`) still matches.
  The runner is pinned to `ubuntu-24.04`.

## Builds
- One-time setup: install the Godot 4.8 **.NET export templates**: `python3 tools/install_export_templates.py`
  (about 1 GB, checksum verified, cached in `~/.cache/knight-platformer/godot`; on Windows use `py`),
  or the editor's Editor > Manage Export Templates. They go to `~/.local/share/godot/export_templates/4.8.stable.mono/`
  (Windows: `%APPDATA%\Godot\export_templates\4.8.stable.mono\`).
- Build: `python3 tools/build.py` (Windows: `py tools\build.py`). It runs `dotnet build`, imports the project and
  exports both presets from `game/export_presets.cfg` into `build/windows/` and `build/linux/` (gitignored),
  logs in `build/logs/`. Flags: `--preset windows|linux|all`, `--debug`, `--skip-build`, `--archive`
  (`build/knight-platformer-windows.zip`, `build/knight-platformer-linux.tar.gz`), `--smoke` (runs the Linux
  export headless for 60 frames and requires `main scene ready`), `--check` (prerequisites only; exit 2 when
  Godot or templates are missing), `--godot PATH` (else `$GODOT`, else `godot` on PATH).
- A Linux build copied through a Windows zip loses its executable bit: `chmod +x knight-platformer.x86_64`.
- The Windows exe has no custom icon or version info (`application/modify_resources=false`: that needs `rcedit`,
  which Linux lacks).
- Export configurations (anything but `Debug`) use `game/packages.export.lock.json`, because Godot.NET.Sdk adds
  `GodotSharpEditor` only in `Debug`. After changing packages, run `dotnet restore game/Game.csproj -p:Configuration=ExportRelease`, then `dotnet restore`, and commit
  both lock files. `RuntimeIdentifiers` in `game/Game.csproj` and `Game.Domain.csproj` list the export platforms.
- CI: `.github/workflows/build.yml` ("Builds") runs only by hand (Actions > Builds > Run workflow, or
  `gh workflow run build.yml --ref <branch>`), for example for a POC build. It runs `tools/build.py --archive --smoke` and uploads `knight-platformer-windows-<sha>` and
  `knight-platformer-linux-<sha>` (kept 14 days). The Windows build is exported but not run in CI.

## Done means
`dotnet build` has 0 warnings, `dotnet format --verify-no-changes` passes, `dotnet test` passes,
and the headless Godot run starts the main scene without errors.
