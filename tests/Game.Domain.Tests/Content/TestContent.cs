using Game.Domain.Shared;

namespace Game.Domain.Tests.Content;

/// <summary>A test content type with the prefix <c>item</c> that can point at other items and at parts.</summary>
internal sealed record TestItem(string Id, params string[] References) : IContentDefinition<TestItem>
{
    public static string TypePrefix => "item";

    public ContentKey Key => ContentKey.Parse(Id);

    public void CollectReferences(ICollection<ContentKey> references)
    {
        foreach (var reference in References)
        {
            references.Add(ContentKey.TryParse(reference, out var key) ? key : default);
        }
    }
}

/// <summary>A second test content type with the prefix <c>part</c>.</summary>
internal sealed record TestPart(string Id, params string[] References) : IContentDefinition<TestPart>
{
    public static string TypePrefix => "part";

    public ContentKey Key => ContentKey.Parse(Id);

    public void CollectReferences(ICollection<ContentKey> references)
    {
        foreach (var reference in References)
        {
            references.Add(ContentKey.TryParse(reference, out var key) ? key : default);
        }
    }
}
