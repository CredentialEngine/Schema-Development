using Schema.SDK;

namespace Schema.SDK.UnitTests;

[TestClass]
public class ProfileApiTests
{
    private static readonly string SchemaRoot = Path.Combine(AppContext.BaseDirectory, "Schema");
    private static readonly string ProfileFolder = Path.Combine(AppContext.BaseDirectory, "Profiles");

    // The registry publishes profiles for these classes, but the schema here does not define them:
    // ceterms:RegulatoryInformation is not in ctdl yet, and elm:Note belongs to the ELM vocabulary,
    // which is not one of this repository's schemas.
    private static readonly HashSet<string> ProfileClassesNotInSchema = new(StringComparer.Ordinal)
    {
        "ceterms:RegulatoryInformation",
        "elm:Note"
    };

    private static readonly Lazy<ProfileApi> ShippedProfiles =
        new(() => ProfileApi.LoadFromFolder(ProfileFolder));

    private readonly List<string> _temporaryFolders = new();

    private static ProfileApi Api => ShippedProfiles.Value;

    [TestCleanup]
    public void DeleteTemporaryFolders()
    {
        foreach (var folder in _temporaryFolders.Where(Directory.Exists))
            Directory.Delete(folder, recursive: true);
    }

    [TestMethod]
    public void LoadFromFolder_ShippedProfiles_LoadsOneProfilePerFile()
    {
        var fileCount = Directory.GetFiles(ProfileFolder, "*.json").Length;

        Assert.IsTrue(fileCount > 0);
        Assert.AreEqual(fileCount, Api.GetAllProfiles().Count);
        CollectionAssert.Contains(Api.GetProfileClassUris().ToList(), "ceterms:Course");
        CollectionAssert.Contains(Api.GetProfileClassUris().ToList(), "qdata:Metric");
        CollectionAssert.Contains(Api.GetProfileClassUris().ToList(), "ceasn:Rubric");
    }

    [TestMethod]
    public void ShippedProfiles_AreIndentedLikeTheSchemaFiles()
    {
        foreach (var file in Directory.GetFiles(ProfileFolder, "*.json"))
        {
            var text = File.ReadAllText(file);

            var isIndented = text.StartsWith("{\n  \"", StringComparison.Ordinal)
                && !text.Contains('\r')
                && !text.Contains('\t');

            Assert.IsTrue(
                isIndented,
                $"{Path.GetFileName(file)} must be indented with two spaces and LF line endings.");
        }
    }

    [TestMethod]
    public void GetProfileClassUris_IsSortedOrdinally()
    {
        var classUris = Api.GetProfileClassUris().ToList();

        CollectionAssert.AreEqual(
            classUris.OrderBy(classUri => classUri, StringComparer.Ordinal).ToList(),
            classUris);
    }

    [TestMethod]
    public void GetProfile_Course_ReturnsTheImportanceLists()
    {
        var profile = Api.GetProfile("ceterms:Course");

        Assert.IsNotNull(profile);
        Assert.AreEqual("ceterms:Course", profile.ClassUri);
        Assert.AreEqual("Course", profile.Label);
        Assert.IsFalse(string.IsNullOrWhiteSpace(profile.Description));
        CollectionAssert.Contains(profile.RequiredProperties.ToList(), "ceterms:ctid");
        CollectionAssert.Contains(profile.RequiredProperties.ToList(), "ceterms:name");
        CollectionAssert.Contains(profile.RecommendedProperties.ToList(), "ceterms:creditUnitType");
        Assert.IsTrue(profile.OptionalProperties.Count > 0);
    }

    [TestMethod]
    public void GetProfile_Course_ReturnsThePropertySets()
    {
        var profile = Api.GetProfile("ceterms:Course");

        Assert.IsNotNull(profile);
        var ownerRule = profile.PropertySets.Single(propertySet =>
            propertySet.PropertyUris.Contains("ceterms:ownedBy"));
        Assert.AreEqual("constraintType:RequiresProperty", ownerRule.Importance);
        CollectionAssert.AreEqual(
            new[] { "ceterms:ownedBy", "ceterms:offeredBy" },
            ownerRule.PropertyUris.ToList());
        Assert.AreEqual(0, ownerRule.AppliesInContext.Count);
        Assert.IsFalse(string.IsNullOrWhiteSpace(ownerRule.Label));
    }

    [TestMethod]
    public void GetProperty_CreditUnitType_ReturnsTheConceptScheme()
    {
        var property = Api.GetProperty("ceterms:Course", "ceterms:creditUnitType");

        Assert.IsNotNull(property);
        Assert.AreEqual("ceterms:creditUnitType", property.Uri);
        Assert.IsFalse(string.IsNullOrWhiteSpace(property.Label));
        CollectionAssert.AreEqual(new[] { "ceterms:CreditUnit" }, property.TargetSchemes.ToList());
        CollectionAssert.AreEqual(new[] { "skos:Concept" }, property.ValueTypes.ToList());
    }

    [TestMethod]
    public void GetProperty_TargetScheme_IsAConceptSchemeOfTheSchema()
    {
        var property = Api.GetProperty("ceterms:Course", "ceterms:creditUnitType");
        var schemaApi = new SchemaApi();
        schemaApi.LoadFromFolder(Path.Combine(SchemaRoot, "ctdl"));

        Assert.IsNotNull(property);
        var scheme = property.TargetSchemes.Single();
        Assert.IsTrue(schemaApi.ConceptSchemeExists(scheme));
        Assert.IsTrue(schemaApi.GetConceptsInScheme(scheme).Any());
    }

    [TestMethod]
    public void GetProperty_MultiValue_ReadsTheFlag()
    {
        var keyword = Api.GetProperty("ceterms:Course", "ceterms:keyword");
        var name = Api.GetProperty("ceterms:Course", "ceterms:name");

        Assert.IsNotNull(keyword);
        Assert.IsNotNull(name);
        Assert.IsTrue(keyword.IsMultiValue);
        Assert.IsFalse(name.IsMultiValue);
    }

    [TestMethod]
    public void GetProfile_IgnoresCaseAndSurroundingSpace()
    {
        var profile = Api.GetProfile("  CETERMS:course ");

        Assert.IsNotNull(profile);
        Assert.AreEqual("ceterms:Course", profile.ClassUri);
        Assert.IsTrue(Api.ProfileExists("ceterms:course"));
        Assert.IsNotNull(Api.GetProperty("ceterms:course", "CETERMS:CREDITUNITTYPE"));
    }

    [TestMethod]
    public void GetProfile_UnknownClass_ReturnsNull()
    {
        Assert.IsNull(Api.GetProfile("ceterms:NoSuchClass"));
        Assert.IsNull(Api.GetProfileJson("ceterms:NoSuchClass"));
        Assert.IsNull(Api.GetProperty("ceterms:NoSuchClass", "ceterms:name"));
        Assert.IsFalse(Api.ProfileExists("ceterms:NoSuchClass"));
    }

    [TestMethod]
    public void GetProperty_PropertyTheProfileDoesNotDescribe_ReturnsNull()
    {
        Assert.IsNull(Api.GetProperty("ceterms:Course", "ceterms:noSuchProperty"));
    }

    [TestMethod]
    public void GetProfile_BlankClass_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() => Api.GetProfile(" "));
        Assert.ThrowsExactly<ArgumentException>(() => Api.GetProfileJson(""));
    }

    [TestMethod]
    public void GetProperty_BlankProperty_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() => Api.GetProperty("ceterms:Course", " "));
    }

    [TestMethod]
    public void GetProfileJson_ReturnsTheFileAsShipped()
    {
        var expected = File.ReadAllText(Path.Combine(ProfileFolder, "ceterms_Course.json"));

        Assert.AreEqual(expected, Api.GetProfileJson("ceterms:Course"));
    }

    [TestMethod]
    public void ShippedProfiles_AreNamedAfterTheirClass()
    {
        var fileNames = Directory.GetFiles(ProfileFolder, "*.json")
            .Select(Path.GetFileName)
            .OrderBy(fileName => fileName, StringComparer.Ordinal)
            .ToList();
        var expected = Api.GetProfileClassUris()
            .Select(classUri => classUri.Replace(':', '_') + ".json")
            .OrderBy(fileName => fileName, StringComparer.Ordinal)
            .ToList();

        CollectionAssert.AreEqual(expected, fileNames, "Save a registry profile as <prefix>_<Class>.json");
    }

    [TestMethod]
    public void ShippedProfiles_DescribeEveryPropertyTheyList()
    {
        foreach (var profile in Api.GetAllProfiles())
        {
            var listed = profile.RequiredProperties
                .Concat(profile.RecommendedProperties)
                .Concat(profile.OptionalProperties)
                .Concat(profile.PropertySets.SelectMany(propertySet => propertySet.PropertyUris));

            foreach (var propertyUri in listed)
            {
                Assert.IsNotNull(
                    profile.GetProperty(propertyUri),
                    $"{profile.ClassUri} lists {propertyUri} but does not describe it.");
            }
        }
    }

    [TestMethod]
    public void ShippedProfiles_AreForClassesOfTheSchema()
    {
        var schemaApis = new[] { "ctdl", "ctdlasn", "qdata" }
            .Select(schemaName =>
            {
                var schemaApi = new SchemaApi();
                schemaApi.LoadFromFolder(Path.Combine(SchemaRoot, schemaName));
                return schemaApi;
            })
            .ToList();

        var notInSchema = Api.GetProfileClassUris()
            .Where(classUri => !schemaApis.Any(schemaApi => schemaApi.ClassExists(classUri)))
            .Where(classUri => !ProfileClassesNotInSchema.Contains(classUri))
            .ToList();

        Assert.AreEqual(
            0,
            notInSchema.Count,
            "These classes have a registry profile but are not classes of the schema: " +
            string.Join(", ", notInSchema));
    }

    [TestMethod]
    public void LoadFromFolder_MissingFolder_Throws()
    {
        var folder = Path.Combine(Path.GetTempPath(), "profiles-missing-" + Guid.NewGuid().ToString("N"));

        Assert.ThrowsExactly<DirectoryNotFoundException>(() => ProfileApi.LoadFromFolder(folder));
        Assert.ThrowsExactly<ArgumentException>(() => ProfileApi.LoadFromFolder(" "));
    }

    [TestMethod]
    public void LoadFromFolder_NoProfileFiles_Throws()
    {
        var folder = CreateTemporaryFolder();

        Assert.ThrowsExactly<InvalidOperationException>(() => ProfileApi.LoadFromFolder(folder));
    }

    [TestMethod]
    public void LoadFromFolder_TwoFilesForOneClass_Throws()
    {
        var folder = CreateTemporaryFolder();
        File.WriteAllText(Path.Combine(folder, "a.json"), MinimalProfile("ceterms:Course"));
        File.WriteAllText(Path.Combine(folder, "b.json"), MinimalProfile("ceterms:course"));

        var exception = Assert.ThrowsExactly<InvalidDataException>(() => ProfileApi.LoadFromFolder(folder));
        StringAssert.Contains(exception.Message, "b.json");
    }

    [TestMethod]
    [DataRow("not json", "is not valid JSON")]
    [DataRow("[]", "must be a JSON object")]
    [DataRow("{\"properties\": []}", "has no 'classes' array")]
    [DataRow("{\"classes\": []}", "exactly one class")]
    [DataRow("{\"classes\": [{\"uri\": \"ceterms:A\"}, {\"uri\": \"ceterms:B\"}]}", "exactly one class")]
    [DataRow("{\"classes\": [{\"label\": {\"en-US\": \"A\"}}]}", "without a value for 'uri'")]
    [DataRow(
        "{\"classes\": [{\"uri\": \"ceterms:A\"}], \"properties\": [{\"uri\": \"ceterms:p\"}, {\"uri\": \"ceterms:P\"}]}",
        "more than once")]
    [DataRow(
        "{\"classes\": [{\"uri\": \"ceterms:A\", \"propertySets\": [{\"propertyURIs\": []}]}]}",
        "without a value for 'importance'")]
    public void LoadFromFolder_InvalidProfile_ThrowsWithTheFileName(string json, string expectedMessage)
    {
        var folder = CreateTemporaryFolder();
        File.WriteAllText(Path.Combine(folder, "broken.json"), json);

        var exception = Assert.ThrowsExactly<InvalidDataException>(() => ProfileApi.LoadFromFolder(folder));
        StringAssert.Contains(exception.Message, "broken.json");
        StringAssert.Contains(exception.Message, expectedMessage);
    }

    [TestMethod]
    public void LoadFromFolder_LanguageMaps_PreferEnglishThenFirstEntry()
    {
        var folder = CreateTemporaryFolder();
        File.WriteAllText(
            Path.Combine(folder, "ceterms_A.json"),
            "{\"classes\": [{\"uri\": \"ceterms:A\", \"label\": {\"fr\": \"Un\", \"en\": \"One\"}, "
            + "\"description\": {\"fr\": \"Une\"}, \"comment\": \"Plain\"}], "
            + "\"properties\": [{\"uri\": \"ceterms:p\", \"label\": {\"en-US\": \"P\", \"en\": \"Q\"}, "
            + "\"multivalue\": \"yes\", \"valuetype\": [\"xsd:string\", 3, \" \"]}]}");

        var profile = ProfileApi.LoadFromFolder(folder).GetProfile("ceterms:A");

        Assert.IsNotNull(profile);
        Assert.AreEqual("One", profile.Label);
        Assert.AreEqual("Une", profile.Description);
        Assert.AreEqual("Plain", profile.Comment);
        Assert.IsNull(profile.UsageNote);
        Assert.AreEqual(0, profile.RequiredProperties.Count);
        var property = profile.GetProperty("ceterms:p");
        Assert.IsNotNull(property);
        Assert.AreEqual("P", property.Label);
        Assert.AreEqual(string.Empty, property.Description);
        Assert.IsFalse(property.IsMultiValue);
        CollectionAssert.AreEqual(new[] { "xsd:string" }, property.ValueTypes.ToList());
        Assert.AreEqual(0, property.TargetSchemes.Count);
    }

    [TestMethod]
    public void LoadFromFolder_IgnoresFilesThatAreNotJson()
    {
        var folder = CreateTemporaryFolder();
        File.WriteAllText(Path.Combine(folder, "ceterms_A.json"), MinimalProfile("ceterms:A"));
        File.WriteAllText(Path.Combine(folder, "README.md"), "# Not a profile");

        CollectionAssert.AreEqual(
            new[] { "ceterms:A" },
            ProfileApi.LoadFromFolder(folder).GetProfileClassUris().ToList());
    }

    private static string MinimalProfile(string classUri)
    {
        return "{\"classes\": [{\"uri\": \"" + classUri + "\"}], \"properties\": []}";
    }

    private string CreateTemporaryFolder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "profiles-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        _temporaryFolders.Add(folder);
        return folder;
    }
}
