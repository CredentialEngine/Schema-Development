namespace Schema.SDK;

/// <summary>
/// Reads the Credential Registry's publishing profiles: for each class, which properties a resource must,
/// should and may carry, and for each property whether it takes several values, its value types and the
/// concept scheme its values come from. The profiles live in the <c>src/Profiles</c> folder, beside
/// <c>src/Schema</c>, one JSON file per class, and ship in the release as <c>Profiles.&lt;version&gt;.zip</c>.
/// A property's concept scheme and its concepts are read with <see cref="SchemaApi"/>
/// (<see cref="SchemaApi.GetSchemaItem"/> and <see cref="SchemaApi.GetConceptsInScheme"/>).
/// </summary>
public sealed class ProfileApi
{
    private const string FileSearchPattern = "*.json";

    private readonly Dictionary<string, Profile> _profiles;
    private readonly Dictionary<string, string> _profileJson;

    private ProfileApi(
        Dictionary<string, Profile> profiles,
        Dictionary<string, string> profileJson)
    {
        _profiles = profiles;
        _profileJson = profileJson;
    }

    /// <summary>
    /// Loads every registry profile file (<c>*.json</c>) of a folder; other files and subfolders are ignored.
    /// </summary>
    /// <param name="folder">The profile folder.</param>
    /// <returns>The loaded profiles.</returns>
    /// <exception cref="DirectoryNotFoundException">The folder does not exist.</exception>
    /// <exception cref="InvalidOperationException">The folder holds no profile files.</exception>
    /// <exception cref="InvalidDataException">A file is not a valid profile, or two files describe one class.</exception>
    public static ProfileApi LoadFromFolder(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            throw new ArgumentException("Registry profile folder is required.", nameof(folder));

        if (!Directory.Exists(folder))
            throw new DirectoryNotFoundException($"Registry profile folder not found: {folder}");

        var files = Directory
            .GetFiles(folder, FileSearchPattern, SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToList();

        if (files.Count == 0)
            throw new InvalidOperationException($"No registry profile files were found in: {folder}");

        var profiles = new Dictionary<string, Profile>(StringComparer.OrdinalIgnoreCase);
        var profileJson = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in files)
        {
            var json = File.ReadAllText(file);
            var fileName = Path.GetFileName(file);
            var profile = ProfileParser.Parse(json, fileName);

            if (profiles.ContainsKey(profile.ClassUri))
                throw new InvalidDataException(
                    $"Registry profile '{fileName}' describes '{profile.ClassUri}', which another file already describes.");

            profiles.Add(profile.ClassUri, profile);
            profileJson.Add(profile.ClassUri, json);
        }

        return new ProfileApi(profiles, profileJson);
    }

    /// <summary>
    /// Gets the classes that have a registry profile, sorted.
    /// </summary>
    public IReadOnlyList<string> GetProfileClassUris()
    {
        return _profiles.Keys
            .OrderBy(classUri => classUri, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Gets every loaded registry profile, sorted by class.
    /// </summary>
    public IReadOnlyList<Profile> GetAllProfiles()
    {
        return _profiles.Values
            .OrderBy(profile => profile.ClassUri, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Gets whether a class has a registry profile.
    /// </summary>
    /// <param name="classUri">The class, for example <c>ceterms:Course</c>; case is ignored.</param>
    public bool ProfileExists(string classUri)
    {
        return _profiles.ContainsKey(NormalizeClassUri(classUri));
    }

    /// <summary>
    /// Gets the registry profile of a class.
    /// </summary>
    /// <param name="classUri">The class, for example <c>ceterms:Course</c>; case is ignored.</param>
    /// <returns>The profile, or null when the class has none.</returns>
    public Profile? GetProfile(string classUri)
    {
        return _profiles.TryGetValue(NormalizeClassUri(classUri), out var profile)
            ? profile
            : null;
    }

    /// <summary>
    /// Gets the text of a class's registry profile file exactly as shipped, for callers that read the JSON
    /// themselves (for example Python through pythonnet).
    /// </summary>
    /// <param name="classUri">The class, for example <c>ceterms:Course</c>; case is ignored.</param>
    /// <returns>The file's text, or null when the class has no profile.</returns>
    public string? GetProfileJson(string classUri)
    {
        return _profileJson.TryGetValue(NormalizeClassUri(classUri), out var json)
            ? json
            : null;
    }

    /// <summary>
    /// Gets how a class's registry profile describes one property.
    /// </summary>
    /// <param name="classUri">The class, for example <c>ceterms:Course</c>; case is ignored.</param>
    /// <param name="propertyUri">The property, for example <c>ceterms:creditUnitType</c>; case is ignored.</param>
    /// <returns>The property, or null when the class has no profile or the profile does not describe it.</returns>
    public ProfileProperty? GetProperty(string classUri, string propertyUri)
    {
        return GetProfile(classUri)?.GetProperty(propertyUri);
    }

    private static string NormalizeClassUri(string classUri)
    {
        if (string.IsNullOrWhiteSpace(classUri))
            throw new ArgumentException("Class URI is required.", nameof(classUri));

        return classUri.Trim();
    }
}
