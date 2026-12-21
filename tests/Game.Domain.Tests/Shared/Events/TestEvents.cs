using Game.Domain.Shared.Events;

namespace Game.Domain.Tests.Shared.Events;

public sealed record Pinged(string Name) : IDomainEvent;

public sealed record Ponged(string Name) : IDomainEvent;

public record BaseHappened : IDomainEvent;

public sealed record DerivedHappened : BaseHappened;

public abstract record AbstractHappened : IDomainEvent;
