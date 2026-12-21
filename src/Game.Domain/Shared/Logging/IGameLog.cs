namespace Game.Domain.Shared.Logging;

/// <summary>
/// Logging port for the domain. The Godot side implements it (for example with <c>GD.Print</c>);
/// tests use a recording fake. The domain never writes to the console itself.
/// Implementations should not throw: callers such as the event bus swallow logging failures,
/// because there is nowhere else to report them.
/// </summary>
public interface IGameLog
{
    /// <summary>Logs an informational message.</summary>
    void Info(string message);

    /// <summary>Logs something unexpected that the game recovered from.</summary>
    void Warning(string message);

    /// <summary>Logs an error, optionally with the exception that caused it.</summary>
    void Error(string message, Exception? exception = null);
}
