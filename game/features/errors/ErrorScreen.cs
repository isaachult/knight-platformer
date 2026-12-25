using System.Collections.Generic;
using Godot;

namespace Game.Features.Errors;

/// <summary>
/// Shown instead of the game when it cannot start (invalid content). Not an <c>ISceneRoot</c>: it never
/// sees the services, because there may be none. Player text comes from translation keys in the scene;
/// the developer lines (content errors) are shown only in debug builds.
/// </summary>
public partial class ErrorScreen : Control
{
    // Godot's built-in UI action (Esc, controller B); not one of the game's own input actions.
    private static readonly StringName CancelAction = "ui_cancel";

    private IReadOnlyList<string> _lines = [];
    private bool _showDetails;

    private Label _details = null!;
    private Button _quit = null!;

    /// <summary>Stores what to show; call before the screen is added to the tree.</summary>
    /// <param name="developerLines">One line per problem, for developers.</param>
    /// <param name="showDetails">Whether to show the developer lines.</param>
    public void Present(IReadOnlyList<string> developerLines, bool showDetails)
    {
        _lines = developerLines;
        _showDetails = showDetails;
    }

    public override void _EnterTree()
    {
        _quit = GetNode<Button>("%Quit");
        _quit.Pressed += OnQuitPressed;
    }

    public override void _Ready()
    {
        _details = GetNode<Label>("%Details");

        // Developer text is not a translation key.
        _details.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
        _details.Text = string.Join('\n', _lines);
        _details.Visible = _showDetails;

        // Without focus a keyboard or controller player could not press Quit.
        _quit.GrabFocus();
    }

    public override void _ExitTree()
    {
        _quit.Pressed -= OnQuitPressed;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed(CancelAction))
        {
            GetViewport().SetInputAsHandled();
            GetTree().Quit(1);
        }
    }

    private void OnQuitPressed() => GetTree().Quit(1);
}
