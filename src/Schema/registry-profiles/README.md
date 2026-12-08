# Registry profiles

The Credential Registry's publishing profiles, one JSON file per class. A profile says which properties a
resource of the class must carry (`required`), should carry (`recommendedbenchmark`) and may carry (`optional`),
which groups of properties have a rule (`propertySets`, for example "Owned By or Offered By"), and, for each
property, whether it takes several values (`multivalue`), its value types (`valuetype`) and the concept scheme
its values come from (`targetscheme`).

They ship in every schema release (`Schema.<version>.zip`, folder `registry-profiles`) and are read with
`Schema.SDK.RegistryProfileApi`:

```csharp
var profiles = RegistryProfileApi.LoadFromFolder(schemaRoot); // the schema root or this folder
var course = profiles.GetProfile("ceterms:Course");
var creditUnitType = course?.GetProperty("ceterms:creditUnitType"); // TargetSchemes: ceterms:CreditUnit
```

The concept scheme and its concepts come from `SchemaApi` (`GetSchemaItem`, `GetConceptsInScheme`).

## Files

- One file per class, named `<prefix>_<Class>.json` after the class in it (`ceterms_Course.json`,
  `qdata_Metric.json`). A unit test checks the names.
- The files are the registry's downloads, unchanged (some pretty printed, some on one line). Do not reformat
  them, so a refresh shows only what the registry changed.
- Each file holds exactly one class. Every property a profile lists must be described in its `properties`.

## Refreshing a profile

1. Download the class's profile JSON from the Registry's profile pages on credreg.net.
2. Save it over `<prefix>_<Class>.json` here, unchanged.
3. Run the `Schema.SDK.UnitTests` tests.

There is no script yet, because the download pages could not be fetched from a script.
