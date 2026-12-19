namespace Game.Domain.Tests;

public class DomainAssemblyTests
{
    [Fact]
    public void Domain_does_not_reference_Godot()
    {
        var references = typeof(DomainInfo).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(references, r => r.Name is not null && r.Name.StartsWith("Godot", StringComparison.Ordinal));
    }
}
