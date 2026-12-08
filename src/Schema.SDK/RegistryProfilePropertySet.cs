namespace Schema.SDK;

/// <summary>
/// A rule a registry profile applies to a group of properties, for example that a resource needs
/// at least one of <c>ceterms:ownedBy</c> and <c>ceterms:offeredBy</c>.
/// </summary>
public sealed class RegistryProfilePropertySet
{
    internal RegistryProfilePropertySet(string importance)
    {
        Importance = importance;
    }

    /// <summary>
    /// Gets the kind of rule, as written in the file (for example <c>constraintType:RequiresProperty</c>).
    /// </summary>
    public string Importance { get; }

    /// <summary>
    /// Gets the properties the rule covers.
    /// </summary>
    public IReadOnlyList<string> PropertyUris { get; internal set; } = Array.Empty<string>();

    /// <summary>
    /// Gets the contexts the rule is limited to; empty when it always applies.
    /// </summary>
    public IReadOnlyList<string> AppliesInContext { get; internal set; } = Array.Empty<string>();

    /// <summary>
    /// Gets the rule's label, or an empty string when the file has none.
    /// </summary>
    public string Label { get; internal set; } = string.Empty;

    /// <summary>
    /// Gets the rule's description, or null when the file has none.
    /// </summary>
    public string? Description { get; internal set; }
}
