using System.Text.Json;
using System.Text.Json.Nodes;

namespace Schema.SDK;

/// <summary>
/// Parses one registry profile file: a <c>classes</c> array holding the one class the profile describes
/// and a <c>properties</c> array describing its properties.
/// </summary>
internal static class RegistryProfileParser
{
    private const string PreferredLanguage = "en-US";

    /// <summary>
    /// Parses the text of a registry profile file.
    /// </summary>
    /// <param name="json">The file's text.</param>
    /// <param name="sourceName">The file name, used in error messages.</param>
    /// <returns>The parsed profile.</returns>
    /// <exception cref="InvalidDataException">The text is not a valid registry profile.</exception>
    public static RegistryProfile Parse(string json, string sourceName)
    {
        var root = ParseRoot(json, sourceName);
        var classObject = GetSingleClass(root, sourceName);

        var profile = new RegistryProfile(GetRequiredString(classObject, "uri", sourceName))
        {
            Label = GetLanguageValue(classObject["label"]) ?? string.Empty,
            Description = GetLanguageValue(classObject["description"]) ?? string.Empty,
            Comment = GetLanguageValue(classObject["comment"]),
            UsageNote = GetLanguageValue(classObject["usageNote"]),
            RequiredProperties = GetStringArray(classObject["required"]),
            RecommendedProperties = GetStringArray(classObject["recommendedbenchmark"]),
            OptionalProperties = GetStringArray(classObject["optional"]),
            PropertySets = ParsePropertySets(classObject["propertySets"], sourceName)
        };

        SetProperties(profile, root["properties"], sourceName);
        return profile;
    }

    private static JsonObject ParseRoot(string json, string sourceName)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(json);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                $"Registry profile '{sourceName}' is not valid JSON: {exception.Message}",
                exception);
        }

        return root as JsonObject
            ?? throw new InvalidDataException($"Registry profile '{sourceName}' must be a JSON object.");
    }

    private static JsonObject GetSingleClass(JsonObject root, string sourceName)
    {
        if (root["classes"] is not JsonArray classes)
            throw new InvalidDataException($"Registry profile '{sourceName}' has no 'classes' array.");

        var classObjects = classes.OfType<JsonObject>().ToList();
        if (classObjects.Count != 1)
            throw new InvalidDataException(
                $"Registry profile '{sourceName}' must describe exactly one class; it has {classObjects.Count}.");

        return classObjects[0];
    }

    private static void SetProperties(RegistryProfile profile, JsonNode? propertiesNode, string sourceName)
    {
        var properties = new List<RegistryProfileProperty>();
        var propertiesByUri = new Dictionary<string, RegistryProfileProperty>(StringComparer.OrdinalIgnoreCase);

        if (propertiesNode is JsonArray propertyArray)
        {
            foreach (var propertyObject in propertyArray.OfType<JsonObject>())
            {
                var property = ParseProperty(propertyObject, sourceName);
                if (propertiesByUri.ContainsKey(property.Uri))
                    throw new InvalidDataException(
                        $"Registry profile '{sourceName}' describes property '{property.Uri}' more than once.");

                propertiesByUri.Add(property.Uri, property);
                properties.Add(property);
            }
        }

        profile.SetProperties(properties, propertiesByUri);
    }

    private static RegistryProfileProperty ParseProperty(JsonObject propertyObject, string sourceName)
    {
        return new RegistryProfileProperty(GetRequiredString(propertyObject, "uri", sourceName))
        {
            Label = GetLanguageValue(propertyObject["label"]) ?? string.Empty,
            Description = GetLanguageValue(propertyObject["description"]) ?? string.Empty,
            Comment = GetLanguageValue(propertyObject["comment"]),
            UsageNote = GetLanguageValue(propertyObject["usageNote"]),
            IsMultiValue = GetBoolean(propertyObject["multivalue"]),
            ValueTypes = GetStringArray(propertyObject["valuetype"]),
            TargetSchemes = GetStringArray(propertyObject["targetscheme"]),
            TargetSchemeValues = GetStringArray(propertyObject["targetschemevalues"])
        };
    }

    private static IReadOnlyList<RegistryProfilePropertySet> ParsePropertySets(
        JsonNode? propertySetsNode,
        string sourceName)
    {
        if (propertySetsNode is not JsonArray propertySetArray)
            return Array.Empty<RegistryProfilePropertySet>();

        return propertySetArray
            .OfType<JsonObject>()
            .Select(propertySet => new RegistryProfilePropertySet(
                GetRequiredString(propertySet, "importance", sourceName))
            {
                PropertyUris = GetStringArray(propertySet["propertyURIs"]),
                AppliesInContext = GetStringArray(propertySet["appliesInContext"]),
                Label = GetLanguageValue(propertySet["label"]) ?? string.Empty,
                Description = GetLanguageValue(propertySet["description"])
            })
            .ToList();
    }

    private static string GetRequiredString(JsonObject jsonObject, string propertyName, string sourceName)
    {
        var value = GetString(jsonObject[propertyName]);
        if (value == null || string.IsNullOrWhiteSpace(value))
            throw new InvalidDataException(
                $"Registry profile '{sourceName}' has an entry without a value for '{propertyName}'.");

        return value.Trim();
    }

    private static string? GetString(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue<string>(out var text)
            ? text
            : null;
    }

    private static bool GetBoolean(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue<bool>(out var flag) && flag;
    }

    private static IReadOnlyList<string> GetStringArray(JsonNode? node)
    {
        if (node is not JsonArray array)
            return Array.Empty<string>();

        return array
            .Select(GetString)
            .OfType<string>()
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .ToList();
    }

    /// <summary>
    /// Reads a language map, preferring <c>en-US</c>, then <c>en</c>, then the first non-empty entry.
    /// A plain string is returned as it is.
    /// </summary>
    private static string? GetLanguageValue(JsonNode? node)
    {
        if (node is not JsonObject languageMap)
            return NullIfBlank(GetString(node));

        return NullIfBlank(GetString(languageMap[PreferredLanguage]))
            ?? NullIfBlank(GetString(languageMap["en"]))
            ?? languageMap
                .Select(entry => NullIfBlank(GetString(entry.Value)))
                .FirstOrDefault(value => value != null);
    }

    private static string? NullIfBlank(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
