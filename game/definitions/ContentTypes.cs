using System;
using System.Collections.Generic;
using System.Linq;
using Game.Definitions.Enemies;
using Game.Definitions.Players;
using Game.Definitions.Stats;
using Game.Definitions.Weapons;
using Game.Domain.Content;
using Game.Domain.Shared;
using Game.Domain.Shared.Stats;
using Godot;

namespace Game.Definitions;

/// <summary>One kind of content: its folder (and ID prefix) and the Resource class its files use.</summary>
/// <param name="Folder">The folder below <c>res://content/</c> and the ID type prefix.</param>
/// <param name="ResourceType">The <c>[GlobalClass]</c> Resource class of the files in that folder.</param>
/// <param name="DefinitionType">The domain definition those files must map to.</param>
public sealed record ContentType(ContentFolder Folder, Type ResourceType, Type DefinitionType)
{
    /// <summary>Describes a content type; the ID prefix comes from the definition's <c>TypePrefix</c>.</summary>
    public static ContentType Of<TResource, TDefinition>(string folder)
        where TResource : Resource, IContentResource
        where TDefinition : class, IContentDefinition<TDefinition> =>
        new(new ContentFolder(folder, TDefinition.TypePrefix), typeof(TResource), typeof(TDefinition));
}

/// <summary>
/// Every content type the game loads from <c>res://content/&lt;folder&gt;/</c>. Single-item resources
/// (<c>content/config</c>, <c>content/camera</c>) are not listed here.
/// </summary>
public static class ContentTypes
{
    /// <summary>
    /// The list. To add a content type, follow its recipe in <c>docs/recipes/</c> and add
    /// <c>ContentType.Of&lt;WeaponResource, WeaponDefinition&gt;("weapons")</c> here.
    /// </summary>
    public static IReadOnlyList<ContentType> All { get; } =
    [
        ContentType.Of<StatResource, StatDefinition>("stats"),
        ContentType.Of<PlayerResource, PlayerDefinition>("players"),
        ContentType.Of<WeaponResource, WeaponDefinition>("weapons"),
        ContentType.Of<EnemyResource, EnemyDefinition>("enemies"),
    ];

    /// <summary>
    /// Content the code reads by ID: loading fails when one is missing or invalid. List new
    /// required items here (the core stats, the default player), not in the loader.
    /// </summary>
    public static IReadOnlyList<ContentKey> Required { get; } =
        [.. CoreStats.All.Select(stat => stat.Key), PlayerDefinition.DefaultId.Key];
}
