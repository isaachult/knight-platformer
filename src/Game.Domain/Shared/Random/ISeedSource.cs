namespace Game.Domain.Shared.Random;

/// <summary>
/// Port that supplies seeds for new runs. The domain never makes up a seed itself; the Godot layer
/// provides an implementation (e.g. from the OS's random source), tests provide a fixed one.
/// </summary>
public interface ISeedSource
{
    RunSeed NextSeed();
}
