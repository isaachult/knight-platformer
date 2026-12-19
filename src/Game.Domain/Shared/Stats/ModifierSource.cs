namespace Game.Domain.Shared.Stats;

/// <summary>
/// One unique grant: kind, content ID and an instance number assigned by the <see cref="StatSheet"/>.
/// Two copies of the same run effect are two instances, removed independently. Also serves as the
/// handle returned by <see cref="StatSheet.AddGrant"/>.
/// </summary>
public readonly record struct ModifierSource(SourceKind Kind, ContentKey Id, int Instance)
{
    /// <summary>The fixed order used for summation: kind, then ID (ordinal), then instance.</summary>
    public static int Compare(ModifierSource left, ModifierSource right)
    {
        var byKind = ((int)left.Kind).CompareTo((int)right.Kind);
        if (byKind != 0)
        {
            return byKind;
        }

        var byId = ContentKey.Compare(left.Id, right.Id);
        return byId != 0 ? byId : left.Instance.CompareTo(right.Instance);
    }
}
