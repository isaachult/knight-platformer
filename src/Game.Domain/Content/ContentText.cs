namespace Game.Domain.Content;

/// <summary>Text rules shared by content definitions.</summary>
internal static class ContentText
{
    /// <summary>Lowercase snake_case: a letter first, then letters, digits and underscores, not ending in one.</summary>
    public static bool IsSnakeCase(string? text)
    {
        if (string.IsNullOrEmpty(text) || text[0] is < 'a' or > 'z' || text[^1] == '_')
        {
            return false;
        }

        foreach (var c in text)
        {
            if (c is not ((>= 'a' and <= 'z') or (>= '0' and <= '9') or '_'))
            {
                return false;
            }
        }

        return true;
    }
}
