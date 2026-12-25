namespace Game.App;

/// <summary>
/// What scenes may ask of the <see cref="SceneRouter"/>: open another scene or start the current one over.
/// Handed to them in <see cref="Services"/>; the router itself stays with <see cref="GameRoot"/>.
/// </summary>
public interface ISceneNavigator
{
    /// <summary>Opens the scene at <paramref name="path"/> (a <see cref="Scenes"/> constant) once the frame is done.</summary>
    void GoTo(string path);

    /// <summary>Opens the current scene again from its file.</summary>
    void Reload();
}
