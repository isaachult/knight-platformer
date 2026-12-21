namespace Game.Domain.Tests.RepoRules;

/// <summary>
/// Guards the 3D setup in <c>game/project.godot</c> (decision 0012, #131). Godot drops settings that
/// equal their default when it saves the file, so "absent" often means "default"; the comments say
/// which defaults these tests rely on (Godot 4.8).
/// </summary>
public class ProjectSettingsTests
{
    [Fact]
    public void Pixel_art_settings_are_gone()
    {
        var display = ProjectGodotFile.Section("display");
        var rendering = ProjectGodotFile.Section("rendering");

        Assert.DoesNotContain("window/stretch/scale_mode", display.Keys);
        Assert.DoesNotContain("window/size/window_width_override", display.Keys);
        Assert.DoesNotContain("window/size/window_height_override", display.Keys);
        Assert.DoesNotContain("textures/canvas_textures/default_texture_filter", rendering.Keys);
        Assert.DoesNotContain("2d/snap/snap_2d_transforms_to_pixel", rendering.Keys);
        Assert.DoesNotContain("2d/snap/snap_2d_vertices_to_pixel", rendering.Keys);
    }

    [Fact]
    public void Stretch_mode_is_canvas_items()
    {
        var display = ProjectGodotFile.Section("display");

        Assert.Equal("canvas_items", ProjectGodotFile.Unquoted(display, "window/stretch/mode"));
    }

    [Fact]
    public void Physics_engine_is_jolt()
    {
        var physics = ProjectGodotFile.Section("physics");

        // The default is "DEFAULT" (GodotPhysics3D), so Jolt has to be written out.
        Assert.Equal("Jolt Physics", ProjectGodotFile.Unquoted(physics, "3d/physics_engine"));
    }

    [Fact]
    public void Physics_interpolation_is_on()
    {
        var physics = ProjectGodotFile.Section("physics");

        // The default is off, so it has to be written out.
        Assert.Equal("true", physics.GetValueOrDefault("common/physics_interpolation"));
    }

    [Fact]
    public void Physics_tick_rate_is_60_when_set()
    {
        var physics = ProjectGodotFile.Section("physics");

        // The default is 60, so the line is normally absent.
        Assert.Equal(60d, ProjectGodotFile.Number(physics, "common/physics_ticks_per_second") ?? 60d);
    }

    [Fact]
    public void Vsync_is_not_disabled()
    {
        var display = ProjectGodotFile.Section("display");

        // The default (1, enabled) is normally absent; 0 would be disabled.
        Assert.NotEqual(0d, ProjectGodotFile.Number(display, "window/vsync/vsync_mode") ?? 1d);
    }

    [Fact]
    public void Renderer_is_forward_plus_when_set()
    {
        var renderer = ProjectGodotFile.Section("rendering");

        // Forward+ is the default, so the line is normally absent.
        var method = ProjectGodotFile.Unquoted(renderer, "renderer/rendering_method");
        Assert.True(method is null or "forward_plus", $"rendering_method is {method}");
    }
}
