using System.Reflection;

namespace Game.Domain.Tests;

public class DomainAssemblyTests
{
    [Fact]
    public void Domain_does_not_reference_Godot_directly_or_transitively()
    {
        var godotReferences = ReferencedAssemblyNames(typeof(DomainInfo).Assembly)
            .Where(name => name.StartsWith("Godot", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.Empty(godotReferences);
    }

    private static HashSet<string> ReferencedAssemblyNames(Assembly root)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<AssemblyName>(root.GetReferencedAssemblies());

        while (pending.Count > 0)
        {
            var name = pending.Pop();
            if (name.Name is null || !seen.Add(name.Name))
            {
                continue;
            }

            Assembly loaded;
            try
            {
                loaded = Assembly.Load(name);
            }
            catch (FileNotFoundException)
            {
                // Still recorded by name above; nothing further to walk.
                continue;
            }

            foreach (var reference in loaded.GetReferencedAssemblies())
            {
                pending.Push(reference);
            }
        }

        return seen;
    }
}
