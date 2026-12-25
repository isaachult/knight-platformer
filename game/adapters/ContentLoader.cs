using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Definitions;
using Game.Definitions.Config;
using Game.Domain.Content;
using Game.Domain.Shared;
using Godot;

namespace Game.Adapters;

/// <summary>
/// Loads the global config and every content folder from <c>res://content/</c> and hands the result to
/// <see cref="ContentRegistryBuilder"/>, which validates it. Load time only: it allocates freely.
/// </summary>
public static class ContentLoader
{
    private const string ContentRoot = "res://content";
    private const string ConfigFolder = "config";
    private const string ConfigFile = "game_config.tres";

    /// <summary>Loads and validates all content for <paramref name="types"/> and demands the <paramref name="required"/> items. Never throws for bad content.</summary>
    public static ContentLoadResult Load(IReadOnlyList<ContentType> types, IReadOnlyList<ContentKey> required)
    {
        var builder = new ContentRegistryBuilder();
        LoadConfig(builder);
        foreach (var key in required)
        {
            builder.Require(key);
        }

        foreach (var type in types)
        {
            LoadFolder(builder, type);
        }

        return builder.Build();
    }

    private static void LoadConfig(ContentRegistryBuilder builder)
    {
        var source = new ContentSource(ConfigFolder, ConfigFile);
        var resource = ResourceLoader.Load($"{ContentRoot}/{ConfigFolder}/{ConfigFile}");
        if (resource is not GameConfigResource config)
        {
            builder.AddFailure(source, ContentIssueKind.LoadFailed, resource is null ? "The config file is missing or can't be loaded." : "The config file is not a GameConfigResource.");
            return;
        }

        try
        {
            config.TryToDefinition(out var definition, out var errors);
            builder.SetConfig(source, definition, errors);
        }
#pragma warning disable CA1031 // A throwing config mapper must not crash the load: report it as an issue (decision 0004).
        catch (Exception exception)
#pragma warning restore CA1031
        {
            builder.AddFailure(source, ContentIssueKind.MappingFailed, string.Create(CultureInfo.InvariantCulture, $"Mapping threw {exception.GetType().Name}: {exception.Message}"));
        }
    }

    private static void LoadFolder(ContentRegistryBuilder builder, ContentType type)
    {
        var folder = type.Folder;
        builder.AddFolder(folder);

        var directory = $"{ContentRoot}/{folder.Name}";
        // A missing folder lists as empty (Godot logs nothing).
        var names = new List<string>();
        foreach (var name in ResourceLoader.ListDirectory(directory))
        {
            // Subfolders end in "/"; editor metadata isn't content.
            if (!name.EndsWith('/') && !name.EndsWith(".uid", StringComparison.Ordinal) && !name.EndsWith(".import", StringComparison.Ordinal))
            {
                names.Add(name);
            }
        }

        names.Sort(StringComparer.Ordinal);
        foreach (var name in names)
        {
            LoadFile(builder, type, new ContentSource(folder.Name, name), $"{directory}/{name}");
        }
    }

    // Names the files it points at that don't exist (a deleted or renamed stat, say), the usual reason a
    // content file won't load. Dependencies are "uid://...::Type::res://path" or a bare path; the path is last.
    private static string LoadFailureMessage(string path)
    {
        var missing = new List<string>();
        foreach (var dependency in ResourceLoader.GetDependencies(path))
        {
            var parts = dependency.Split("::");
            var target = parts[^1];
            if (!ResourceLoader.Exists(target))
            {
                missing.Add(target);
            }
        }

        return missing.Count == 0
            ? "The file can't be loaded."
            : string.Create(CultureInfo.InvariantCulture, $"The file can't be loaded: it references {string.Join(", ", missing)}, which doesn't exist.");
    }

    private static void LoadFile(ContentRegistryBuilder builder, ContentType type, ContentSource source, string path)
    {
        var resource = ResourceLoader.Load(path);
        if (resource is null)
        {
            builder.AddFailure(source, ContentIssueKind.LoadFailed, LoadFailureMessage(path));
            return;
        }

        if (!type.ResourceType.IsInstanceOfType(resource) || resource is not IContentResource content)
        {
            builder.AddFailure(source, ContentIssueKind.LoadFailed, string.Create(CultureInfo.InvariantCulture, $"Expected a {type.ResourceType.Name}, found {resource.GetType().Name}."));
            return;
        }

        try
        {
            if (content.TryToDefinition(out var definition, out var problems))
            {
                if (!type.DefinitionType.IsInstanceOfType(definition))
                {
                    builder.AddFailure(source, ContentIssueKind.MappingFailed, string.Create(CultureInfo.InvariantCulture, $"Expected a {type.DefinitionType.Name} definition, got {definition.GetType().Name}."));
                    return;
                }

                builder.Add(type.Folder, source.FileName, definition);
            }
            else
            {
                builder.AddFailure(source, ContentIssueKind.MappingFailed, string.Join("; ", problems));
            }
        }
#pragma warning disable CA1031 // One bad content file must not crash the load: report it as an issue (decision 0004).
        catch (Exception exception)
#pragma warning restore CA1031
        {
            builder.AddFailure(source, ContentIssueKind.MappingFailed, string.Create(CultureInfo.InvariantCulture, $"Mapping threw {exception.GetType().Name}: {exception.Message}"));
        }
    }
}
