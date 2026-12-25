namespace Game.App;

/// <summary>
/// The root node of a scene the <see cref="SceneRouter"/> opens. The router calls <see cref="Bind"/>
/// before the scene enters the tree, so <c>_EnterTree</c> and <c>_Ready</c> can use the services.
/// During those two calls <c>SceneTree.CurrentScene</c> still points at the previous scene (decision 0007),
/// so a scene must not read it there.
/// </summary>
public interface ISceneRoot
{
    /// <summary>Hands the scene the game's services.</summary>
    void Bind(Services services);
}
