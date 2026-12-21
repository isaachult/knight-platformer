using Game.Domain.Shared.Logging;

namespace Game.Domain.Tests.Fakes;

/// <summary>Test log that keeps every entry.</summary>
public sealed class RecordingGameLog : IGameLog
{
    public List<string> Infos { get; } = [];

    public List<string> Warnings { get; } = [];

    public List<(string Message, Exception? Exception)> Errors { get; } = [];

    public void Info(string message) => Infos.Add(message);

    public void Warning(string message) => Warnings.Add(message);

    public void Error(string message, Exception? exception = null) => Errors.Add((message, exception));
}
