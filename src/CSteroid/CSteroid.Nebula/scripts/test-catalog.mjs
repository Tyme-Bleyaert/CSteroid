import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { emitCatalog, parseCatalog } from "./build-catalog.mjs";

const source = JSON.parse(readFileSync(
    new URL("../catalog/nebula.catalog.json", import.meta.url),
    "utf8"));
const catalog = parseCatalog(source);

assert.equal(catalog.rows.length, 271);
assert.equal(catalog.rows.filter(row => row.component === "Button").length, 84);
assert.equal(catalog.rows.filter(row => row.component === "NavigationLink").length, 21);
assert.equal(catalog.rows.filter(row => row.component === "Badge").length, 21);
assert.equal(catalog.rows.filter(row => row.component === "Alert").length, 7);
assert.equal(catalog.rows.filter(row => row.component === "Card").length, 4);
assert.equal(catalog.rows.filter(row => row.component === "Spinner").length, 21);
assert.equal(catalog.rows.filter(row => row.component === "Progress").length, 20);
assert.equal(catalog.rows.filter(row => row.component === "Disclosure").length, 6);
assert.equal(catalog.rows.filter(row => row.component === "TextInput").length, 12);
assert.equal(catalog.rows.filter(row => row.component === "Modal").length, 6);
assert.equal(catalog.rows.filter(row => row.component === "Checkbox").length, 12);
assert.equal(catalog.rows.filter(row => row.component === "Radio").length, 12);
assert.equal(catalog.rows.filter(row => row.component === "Switch").length, 12);
assert.equal(catalog.rows.filter(row => row.component === "Select").length, 12);
assert.equal(catalog.rows.filter(row => row.component === "TextArea").length, 12);
assert.equal(catalog.rows.filter(row => row.component === "Tabs").length, 6);
assert.equal(catalog.rows.filter(row => row.component === "Tooltip").length, 3);
assert.equal(catalog.declarations.length, 2);
assert.equal(catalog.adapters.find(adapter => adapter.id === "plain").detectionMarkers.length, 0);
assert.ok(catalog.adapters.find(adapter => adapter.id === "bootstrap5").detectionMarkers.length >= 5);
assert.ok(catalog.adapters.find(adapter => adapter.id === "tailwind4").detectionMarkers.length >= 5);
assert.ok(catalog.adapters.find(adapter => adapter.id === "bulma1").detectionMarkers.length >= 5);

for (const row of catalog.rows) {
    for (const adapter of catalog.adapters) {
        const classes = row.classes[adapter.id];
        assert.equal(classes, classes.trim());
        assert.doesNotMatch(classes, / {2,}/);
    }
}

const first = emitCatalog(catalog);
const second = emitCatalog(parseCatalog(source));
assert.deepEqual([...first.entries()], [...second.entries()]);
const manifest = JSON.parse(first.get("build/nebula.rows.json"));
assert.equal(manifest.rows.length, 271);
const generatorCatalog = first.get("../CSteroid.Nebula.Generator/Generated/NebulaCatalog.g.cs");
assert.match(generatorCatalog, /NebulaAdapter\("bootstrap5"/);
assert.match(generatorCatalog, /NebulaAdapter\("bulma1"/);
assert.equal((generatorCatalog.match(/NebulaCatalogEntry\(/g) ?? []).length, 1084);
assert.equal((generatorCatalog.match(/NebulaComponentDeclaration\(/g) ?? []).length, 2);
assert.match(generatorCatalog, /NebulaAttributeSource\.Style/);
assert.match(generatorCatalog, /NebulaDetectionMarker\("bootstrap-cdn-jsdelivr"/);
assert.match(generatorCatalog, /NebulaDetectionMarker\("bulma-cdn-jsdelivr"/);
assert.match(generatorCatalog, /NebulaDetectionMarkerKind\.CssDirective/);

const unknownMarkerKind = structuredClone(source);
unknownMarkerKind.adapters.find(adapter => adapter.id === "bootstrap5")
    .detectionMarkers[0].kind = "Unknown";
assert.throws(() => parseCatalog(unknownMarkerKind), /unknown kind/);

const invalidMarkerPattern = structuredClone(source);
invalidMarkerPattern.adapters.find(adapter => adapter.id === "bootstrap5")
    .detectionMarkers[0].pattern = "(";
assert.throws(() => parseCatalog(invalidMarkerPattern), /Invalid regular expression/);

const plainMarker = structuredClone(source);
plainMarker.adapters.find(adapter => adapter.id === "plain").detectionMarkers =
    structuredClone(plainMarker.adapters.find(adapter => adapter.id === "bootstrap5").detectionMarkers);
assert.throws(() => parseCatalog(plainMarker), /Plain cannot declare/);

const missingFragment = structuredClone(source);
delete missingFragment.components[0].parts[0].classes.plain.variants.Primary;
assert.throws(() => parseCatalog(missingFragment), /must contain exactly/);

const duplicateState = structuredClone(source);
duplicateState.components.find(component => component.name === "Disclosure").parts[0].states.push(["Expanded"]);
assert.throws(() => parseCatalog(duplicateState), /Duplicate state rule/);

const duplicateEnumValue = structuredClone(source);
duplicateEnumValue.components.find(component => component.name === "Badge").value =
    duplicateEnumValue.components.find(component => component.name === "Button").value;
assert.throws(() => parseCatalog(duplicateEnumValue), /Duplicate components value/);

const unknownAttributeSource = structuredClone(source);
unknownAttributeSource.components.find(component => component.name === "Badge")
    .declaration.attributes[0].source = "Missing";
assert.throws(() => parseCatalog(unknownAttributeSource), /unknown or non-string parameter/);

const missingRenderer = structuredClone(source);
missingRenderer.components.find(component => component.name === "Badge")
    .declaration.renderers.pop();
assert.throws(() => parseCatalog(missingRenderer), /must contain Component, Inline, and Static/);

const nonNullableText = structuredClone(source);
nonNullableText.components.find(component => component.name === "Badge")
    .declaration.parameters.find(parameter => parameter.name === "Text").nullable = false;
assert.throws(() => parseCatalog(nonNullableText), /must be nullable/);

const changedRule = structuredClone(source);
changedRule.components[0].parts[0].classes.plain.states.Busy = "is-loading";
const changedOutputs = emitCatalog(parseCatalog(changedRule));
assert.notEqual(
    changedOutputs.get("../CSteroid.Nebula.Tests/Generated/PlainNebulaProfile.g.cs"),
    first.get("../CSteroid.Nebula.Tests/Generated/PlainNebulaProfile.g.cs"));
assert.notEqual(
    changedOutputs.get("../CSteroid.Nebula.Generator/Generated/NebulaCatalog.g.cs"),
    generatorCatalog);

console.log("Catalog validation, completeness, and deterministic emission checks passed.");
