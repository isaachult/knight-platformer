using System;
using Game.Domain.Shared.Logging;
using Godot;

namespace Game.Adapters;

/// <summary>The domain's log port on top of Godot's output: info prints, warnings and errors also reach the debugger.</summary>
public sealed class GodotGameLog : IGameLog
{
    /// <inheritdoc />
    public void Info(string message) => GD.Print(message);

    /// <inheritdoc />
    public void Warning(string message) => GD.PushWarning(message);

    /// <inheritdoc />
    public void Error(string message, Exception? exception = null) =>
        GD.PushError(exception is null ? message : $"{message}\n{exception}");
}
