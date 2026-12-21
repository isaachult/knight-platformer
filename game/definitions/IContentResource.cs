using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Game.Domain.Shared;

namespace Game.Definitions;

/// <summary>
/// Implemented by every content <c>Resource</c> class. Maps the editor-side resource to its domain
/// definition and validates what it can; the registry checks IDs, folders and references afterwards.
/// </summary>
public interface IContentResource
{
    /// <summary>
    /// Maps this resource. <paramref name="definition"/> is null when <paramref name="problems"/> is not
    /// empty. Never throws by design; the loader still guards against it.
    /// </summary>
    bool TryToDefinition([NotNullWhen(true)] out IContentDefinition? definition, out IReadOnlyList<string> problems);
}
