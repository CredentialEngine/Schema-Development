using CTDL.SchemaAPI;
using VDS.RDF;

namespace Schema.SDK.UnitTests;

[TestClass]
public class SchemaValidationTests
{
    [TestMethod]
    public void CTDL_Schema_Should_Pass_Shacl()
    {
        var api = new SchemaApi();
        var folder = Path.Combine(AppContext.BaseDirectory, "Schema", "ctdl");
        api.LoadFromFolder(folder);

        var (conforms, report) = api.ValidateWithShacl("schema_shape.ttl");

        if (!conforms) Assert.Fail("SHACL failed:\n" + report);

        Assert.IsTrue(conforms);
    }

    [TestMethod]
    [DataRow("ctdl")]
    [DataRow("ctdlasn")]
    [DataRow("qdata")]
    public void Schema_SubPropertyOf_Values_Are_Iris(string schemaName)
    {
        var api = new SchemaApi();
        var folder = Path.Combine(AppContext.BaseDirectory, "Schema", schemaName);
        api.LoadFromFolder(folder);

        var triples = api.GetGraph().Triples
            .Where(t => t.Predicate is IUriNode p &&
                        p.Uri.AbsoluteUri == "http://www.w3.org/2000/01/rdf-schema#subPropertyOf")
            .ToList();

        Assert.IsTrue(triples.Count > 0, $"Expected rdfs:subPropertyOf assertions in the {schemaName} schema.");

        foreach (var triple in triples)
        {
            Assert.IsInstanceOfType<IUriNode>(triple.Object,
                $"{triple.Subject} rdfs:subPropertyOf {triple.Object} must be an IRI, not a literal.");

            // A CURIE whose prefix is not expanded parses as an IRI with the prefix as its scheme.
            var scheme = ((IUriNode)triple.Object).Uri.Scheme;
            Assert.IsTrue(scheme == "http" || scheme == "https",
                $"{triple.Subject} rdfs:subPropertyOf {triple.Object} must expand to a full IRI.");
        }
    }

    [TestMethod]
    public void Ctdl_SubPropertyOf_Expands_Compact_Iri()
    {
        var api = new SchemaApi();
        var folder = Path.Combine(AppContext.BaseDirectory, "Schema", "ctdl");
        api.LoadFromFolder(folder);

        Assert.IsTrue(api.GetGraph().Triples.Any(t =>
            t.Subject is IUriNode s && s.Uri.AbsoluteUri == "https://purl.org/ctdlasn/terms/hasChild" &&
            t.Predicate is IUriNode p && p.Uri.AbsoluteUri == "http://www.w3.org/2000/01/rdf-schema#subPropertyOf" &&
            t.Object is IUriNode o && o.Uri.AbsoluteUri == "http://purl.org/dc/elements/1.1/relation"),
            "ceasn:hasChild rdfs:subPropertyOf dc:relation must be an IRI triple.");
    }
}