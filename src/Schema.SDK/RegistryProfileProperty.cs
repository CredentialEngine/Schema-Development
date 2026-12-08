namespace Schema.SDK;

/// <summary>
/// How a registry profile describes one property for publishing.
/// </summary>
public sealed class RegistryProfileProperty
{
    internal RegistryProfileProperty(string uri)
    {
        Uri = uri;
    }

    /// <summary>
    /// Gets the property, as a prefixed term (for example <c>ceterms:creditUnitType</c>).
    /// </summary>
    public string Uri { get; }

    /// <summary>
    /// Gets the property's label, or an empty string when the file has none.
    /// </summary>
    public string Label { get; internal set; } = string.Empty;

    /// <summary>
    /// Gets the property's description, or an empty string when the file has none.
    /// </summary>
    public string Description { get; internal set; } = string.Empty;

    /// <summary>
    /// Gets the property's comment, or null when the file has none.
    /// </summary>
    public string? Comment { get; internal set; }

    /// <summary>
    /// Gets the property's usage note, or null when the file has none.
    /// </summary>
    public string? UsageNote { get; internal set; }

    /// <summary>
    /// Gets whether the property may hold more than one value (the file's <c>multivalue</c>; false when absent).
    /// </summary>
    public bool IsMultiValue { get; internal set; }

    /// <summary>
    /// Gets the classes or datatypes a value may have (the file's <c>valuetype</c>), for example <c>skos:Concept</c>.
    /// </summary>
    public IReadOnlyList<string> ValueTypes { get; internal set; } = Array.Empty<string>();

    /// <summary>
    /// Gets the concept schemes a value is drawn from (the file's <c>targetscheme</c>), as written in the file,
    /// for example <c>ceterms:CreditUnit</c>. Empty when the property does not take concepts.
    /// </summary>
    public IReadOnlyList<string> TargetSchemes { get; internal set; } = Array.Empty<string>();

    /// <summary>
    /// Gets the concepts the profile lists for the property (the file's <c>targetschemevalues</c>).
    /// </summary>
    public IReadOnlyList<string> TargetSchemeValues { get; internal set; } = Array.Empty<string>();
}
