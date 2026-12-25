namespace Game.App;

/// <summary>
/// The root node of a scene the <see cref="SceneRouter"/> opens. The router calls <see cref="Bind"/>
/// before the scene enters the tree, so <c>_EnterTree</c> and <c>_Ready</c> can use the services.
/// The previous scene has already left the tree, and <c>SceneTree.CurrentScene</c> is null during those two
/// calls (it is set right after <c>AddChild</c>; decision 0007), so a scene must not read it there.
/// </summary>
public interface ISceneRoot
{
    /// <summary>Hands the scene the game's services.</summary>
    void Bind(Services services);
}
