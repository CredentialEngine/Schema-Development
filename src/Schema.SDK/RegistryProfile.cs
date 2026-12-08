namespace Schema.SDK;

/// <summary>
/// The Credential Registry's publishing profile for one class: which properties a resource of the class
/// must, should and may carry, and how each property is described for publishing.
/// Loaded by <see cref="RegistryProfileApi"/> from one JSON file of the <c>registry-profiles</c> folder.
/// Text values are the <c>en-US</c> entry of the file's language maps; <see cref="RegistryProfileApi.GetProfileJson"/>
/// returns the file as shipped when other languages or fields are needed.
/// </summary>
public sealed class RegistryProfile
{
    private Dictionary<string, RegistryProfileProperty> _propertiesByUri =
        new(StringComparer.OrdinalIgnoreCase);

    internal RegistryProfile(string classUri)
    {
        ClassUri = classUri;
    }

    /// <summary>
    /// Gets the class the profile describes, as a prefixed term (for example <c>ceterms:Course</c>).
    /// </summary>
    public string ClassUri { get; }

    /// <summary>
    /// Gets the profile's label, or an empty string when the file has none.
    /// </summary>
    public string Label { get; internal set; } = string.Empty;

    /// <summary>
    /// Gets the profile's description, or an empty string when the file has none.
    /// </summary>
    public string Description { get; internal set; } = string.Empty;

    /// <summary>
    /// Gets the profile's comment, or null when the file has none.
    /// </summary>
    public string? Comment { get; internal set; }

    /// <summary>
    /// Gets the profile's usage note, or null when the file has none.
    /// </summary>
    public string? UsageNote { get; internal set; }

    /// <summary>
    /// Gets the properties a resource of the class must carry (the file's <c>required</c> list).
    /// </summary>
    public IReadOnlyList<string> RequiredProperties { get; internal set; } = Array.Empty<string>();

    /// <summary>
    /// Gets the properties the registry recommends (the file's <c>recommendedbenchmark</c> list).
    /// </summary>
    public IReadOnlyList<string> RecommendedProperties { get; internal set; } = Array.Empty<string>();

    /// <summary>
    /// Gets the properties a resource of the class may carry (the file's <c>optional</c> list).
    /// </summary>
    public IReadOnlyList<string> OptionalProperties { get; internal set; } = Array.Empty<string>();

    /// <summary>
    /// Gets the rules that apply to a group of properties, such as "one of Owned By or Offered By".
    /// </summary>
    public IReadOnlyList<RegistryProfilePropertySet> PropertySets { get; internal set; } =
        Array.Empty<RegistryProfilePropertySet>();

    /// <summary>
    /// Gets every property the profile describes, in file order.
    /// </summary>
    public IReadOnlyList<RegistryProfileProperty> Properties { get; private set; } =
        Array.Empty<RegistryProfileProperty>();

    /// <summary>
    /// Gets a property of the profile by its prefixed term, ignoring case.
    /// </summary>
    /// <param name="propertyUri">The property, for example <c>ceterms:creditUnitType</c>.</param>
    /// <returns>The property, or null when the profile does not describe it.</returns>
    public RegistryProfileProperty? GetProperty(string propertyUri)
    {
        if (string.IsNullOrWhiteSpace(propertyUri))
            throw new ArgumentException("Property URI is required.", nameof(propertyUri));

        return _propertiesByUri.TryGetValue(propertyUri.Trim(), out var property)
            ? property
            : null;
    }

    internal void SetProperties(
        IReadOnlyList<RegistryProfileProperty> properties,
        Dictionary<string, RegistryProfileProperty> propertiesByUri)
    {
        Properties = properties;
        _propertiesByUri = propertiesByUri;
    }
}
