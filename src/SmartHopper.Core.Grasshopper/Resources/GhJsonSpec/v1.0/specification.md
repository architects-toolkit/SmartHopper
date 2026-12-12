# GhJSON Format Specification

**Version**: 1.0  
**Status**: Draft  
**Last Updated**: 2026-01-12

---

## Table of Contents

1. [Introduction](#1-introduction)
2. [Document Structure](#2-document-structure)
3. [Components](#3-components)
4. [Connections](#4-connections)
5. [Groups](#5-groups)
6. [Data Types](#6-data-types)
7. [Component-Specific Formats](#7-component-specific-formats)
8. [Validation](#8-validation)
9. [Examples](#9-examples)
10. [Diff and Patch](#10-diff-and-patch)

---

## 1. Introduction

### 1.1 Purpose

GhJSON is a JSON-based format for representing Grasshopper definitions. It provides a human-readable, portable way to serialize and deserialize Grasshopper documents, enabling:

- **Version control**: Track changes to Grasshopper definitions in Git
- **AI integration**: Enable AI tools to read and generate Grasshopper definitions
- **Cross-platform sharing**: Share definitions without binary format dependencies
- **Automation**: Programmatically create and modify definitions

### 1.2 Design Principles

1. **Human-readable**: JSON format with meaningful property names
2. **Compact**: Optimized representations (e.g., compact pivot format)
3. **Complete**: Captures all necessary information to reconstruct a definition
4. **Extensible**: Supports custom properties and future enhancements
5. **Backward-compatible**: Legacy formats are supported during deserialization

### 1.3 File Extension

GhJSON files use the `.ghjson` extension.

### 1.4 Encoding

GhJSON files MUST be encoded in UTF-8 without BOM.

---

## 2. Document Structure

A GhJSON document is a JSON object with the following top-level structure:

```json
{
  "schema": "1.0",
  "metadata": { ... },
  "components": [ ... ],
  "connections": [ ... ],
  "groups": [ ... ]
}
```

### 2.1 Properties

| Property | Type | Required | Description |
| ---------- | ------ | ---------- | ------------- |
| `schema` | string | No | GhJSON schema version (default: "1.0") |
| `metadata` | object | No | Document metadata |
| `components` | array | **Yes** | List of components |
| `connections` | array | No | List of connections |
| `groups` | array | No | List of groups |

### 2.2 Metadata

The `metadata` object contains information about the document:

```json
{
  "metadata": {
    "description": "A parametric tower generator",
    "author": "Jane Smith",
    "version": "2",
    "created": "2026-01-10T14:30:00Z",
    "modified": "2026-01-11T09:15:00Z",
    "rhinoVersion": "8.24",
    "grasshopperVersion": "1.0.0007",
    "dependencies": ["Kangaroo2", "LunchBox"],
    "unresolvedDependencies": [
      {
        "componentGuid": "2b1a0f52-4c1f-4c93-9f42-9d5a1e5f4e2a",
        "name": "Ladybug Sunpath",
        "source": "userobject",
        "family": "Ladybug"
      }
    ],
    "componentCount": 45,
    "connectionCount": 12,
    "groupCount": 3
  }
}
```

| Property | Type | Description |
| ---------- | ------ | ------------- |
| `description` | string | Description of the definition |
| `author` | string | Author name |
| `version` | string | Definition version |
| `created` | string | ISO 8601 creation timestamp |
| `modified` | string | ISO 8601 modification timestamp |
| `rhinoVersion` | string | Target Rhino version |
| `grasshopperVersion` | string | Target Grasshopper version |
| `dependencies` | string[] | Required plugin dependencies — Grasshopper library names serving the document's components; core libraries are excluded |
| `unresolvedDependencies` | object[] | Component types no installed library serves (see [Dependency resolution](#dependency-resolution) below) |
| `componentCount` | integer | Total component count. For paginated documents this is the total across all pages. |
| `connectionCount` | integer | Total connection count |
| `groupCount` | integer | Total group count |
| `pagination` | object | Pagination information when the document contains only a subset of components and spans more than one page (see [Pagination](#84-pagination)) |

#### Dependency resolution

`dependencies` follows the Grasshopper **component/library registration**, not the CLR assembly of the placed object: each component is attributed to the library that serves its `componentGuid` in the Grasshopper component server. This matters for hosted types — a component hosted inside another framework (for example a Python component configured by a user-object package such as Ladybug Tools) keeps the *host* type's `componentGuid`, so attributing by CLR assembly would name the wrong plugin or no plugin at all.

When a component's `componentGuid` is served by no registered library, the producer records a marker object in `unresolvedDependencies` instead of a name:

| Property | Type | Required | Description |
| ---------- | ------ | ---------- | ------------- |
| `componentGuid` | uuid | **Yes** | The component type GUID that could not be attributed to a library |
| `name` | string | No | Display name of one instance carrying the GUID, for human context only — consumers MUST NOT treat it as a resolvable identity |
| `source` | string | No | Why attribution failed: `"unresolved"` when no registered proxy serves the GUID, `"userobject"` when a user-object proxy does |
| `family` | string | No | Best-effort product-family hint for the missing dependency — derived from the unserved proxy's declared category (or, failing that, its containing product folder), e.g. `"Ladybug"` for Ladybug Tools user objects. Lets consumers tell the user which package to install. It is a hint, not a resolved identity: consumers MUST NOT treat it as a resolvable name either |

The marker preserves the dependency signal (the document still needs a plugin or user-object package to provide the type) without inventing a library name that would mislead tooling into installing the wrong plugin.

---

## 3. Components

Components are the core elements of a GhJSON document. Each component represents a Grasshopper component or parameter on the canvas.

### 3.1 Component Structure

```json
{
  "name": "Addition",
  "library": "Maths",
  "nickName": "Add",
  "id": 1,
  "pivot": "100,200",
  "inputSettings": [ ... ],
  "outputSettings": [ ... ],
  "componentState": { ... }
}
```

### 3.2 Component Properties

| Property | Type | Required | Description |
| ---------- | ------ | ---------- | ------------- |
| `name` | string | Conditional | Display name of the component |
| `library` | string | No | Component library/category |
| `nickName` | string | No | Custom nickname |
| `componentGuid` | uuid | No | Component type GUID |
| `instanceGuid` | uuid | No | Instance GUID |
| `id` | integer | Conditional | Integer ID for references (required when referenced by connections/groups) |
| `pivot` | string, object, or array | No | Canvas position (string: `"X,Y"`, object: `{ "x": 100, "y": 200 }`, or array: `[100, 200]`) |
| `inputSettings` | array | No | Input parameter settings |
| `outputSettings` | array | No | Output parameter settings |
| `componentState` | object | No | UI-specific state |
| `warnings` | string[] | No | Warning messages |
| `errors` | string[] | No | Error messages |
| `remarks` | string[] | No | Remark messages |

### 3.3 Pivot Format

The `pivot` property uses a compact string format:
```json
"pivot": "100.5,200.25"
```
Or an explicit object format:
```json
"pivot": { "x": 100.5, "y": 200.25 }
```
Or a two-element array format:
```json
"pivot": [100.5, 200.25]
```

All three forms are equivalent; consumers MAY normalize them to a single internal representation. The array form exists for producer convenience — JSON emitters (notably language models) naturally produce `[x, y]` tuples — but documents SHOULD prefer the compact string or object form for readability.

### 3.4 Component Identification

Components MUST have at least one identifier (`id` or `instanceGuid`). Library implementations MAY auto-assign sequential `id` values to components lacking identifiers during document construction.

Components can be identified with any of these combinations:

1. **By Name + ID**: `name` with compact integer `id`
2. **By Name + Instance GUID**: `name` plus `instanceGuid`
3. **By Component GUID + ID**: `componentGuid` plus `id`
4. **By Component GUID + Instance GUID**: `componentGuid` plus `instanceGuid`

When generating a document for placement, omit `componentGuid` and `instanceGuid` for new components: supply `name` and an `id` (when referenced by connections or groups) and let the deserializer resolve the component type and assign instance GUIDs. Never invent GUID values. Include `componentGuid` only when it is the component type's real GUID copied from a serialized document — a wrong but plausible value silently instantiates a different component than `name` suggests.

A present `componentGuid` is an assertion of type identity: when the deserializer cannot resolve it to a registered component type, it MUST NOT fall back to matching by `name` (names collide across plugins and evolve across versions — substituting a name-matched type silently places a different component than the producer captured). The component is left unplaced and the unresolved identity is surfaced as a diagnostic. Name, alias, or fuzzy matching applies only when `componentGuid` is absent.

Registered `componentState.extensions` keys are also **explicit identity claims**: an extension such as `gh.ghpython` or `gh.valuelist` asserts the base object type the producer captured, so a deserializer MAY resolve the extension's canonical component-type GUID when the declared `componentGuid` is unserved. This is not a name substitution — the claim names a concrete type. When a component is placed through such a fallback the deserializer SHOULD surface a `component.identity-fallback` diagnostic: the placed object carries the base-type identity (for example a rebuilt `ZuiPythonComponent` standing in for a Ladybug user object), and a later re-capture emits the base type's `componentGuid`. This is the mechanism that lets user-object-packaged components (Ladybug Tools, Honeybee, Wallacei-style cluster user objects) be faithfully reconstructed without the package when their captured extension already carries the full inner state (script source plus parameter signature, or list items) — and it only engages when the extension's base type is itself installed; otherwise the unresolved-identity rule above applies unchanged.

When deserializing (placing) a document onto a Grasshopper canvas, `instanceGuid` carries identity semantics: a component whose `instanceGuid` matches an object already on the canvas SHOULD update that object in place — preserving its identity, its position (unless `pivot` is provided), and its existing wires — rather than producing a duplicate. To place additional copies of an object, omit `instanceGuid` (or assign a new one) so the component is treated as new.

### 3.5 Integer IDs

The `id` property provides a compact integer reference for use in connections and groups. IDs:

- MUST be positive integers (≥ 1)
- MUST be unique within the document
- SHOULD be sequential (1, 2, 3, ...)

### 3.6 Parameter Settings (`inputSettings` / `outputSettings`)

The optional `inputSettings` and `outputSettings` arrays configure a component's parameters.

Each item is a **Parameter Settings** object:

| Property | Type | Required | Description |
| ---------- | ------ | ---------- | ------------- |
| `parameterName` | string | **Yes** | The parameter name |
| `nickName` | string | No | Custom nickname |
| `variableName` | string | No | Script parameter variable name |
| `description` | string | No | Parameter description |
| `dataMapping` | string | No | Mapping mode: `none`, `flatten`, `graft` |
| `expression` | string | No | Expression (presence implies an expression exists) |
| `access` | string | No | Script access: `item`, `list`, `tree` |
| `typeHint` | string | No | Script type hint (e.g., `double`, `Point3d`) |
| `isPrincipal` | boolean | No | Principal/master input |
| `isRequired` | boolean | No | Required parameter for variable parameter components |
| `isReparameterized` | boolean | No | Domain reparameterization |
| `isReversed` | boolean | No | Reverse modifier |
| `isSimplified` | boolean | No | Simplify modifier |
| `isInverted` | boolean | No | Invert modifier (boolean params) |
| `isUnitized` | boolean | No | Unitize modifier (vector params) |
| `wireDisplay` | string | No | Wire display mode: `default`, `faint`, `hidden` |
| `internalizedData` | object | No | Internalized data tree |
| `runtimeData` | object | No | Runtime (volatile) data tree |

Objects without a persistent parameter store may interpret these trees
differently. For a `Panel`, `internalizedData`/`runtimeData` items map to
newline-separated panel text — one line per item — emitted as individual items
(the `gh.panel` extension remains the canonical representation; see
[extensions.md](extensions.md#51-ghpanel)).

### 3.6.1 Variable-Parameter Components

Some components support a variable number of inputs and/or outputs (Merge,
Entwine, Concatenate, Stream Filter, Stream Gate, Explode, Pick'n'Choose, and
script components, among others — the Grasshopper `IGH_VariableParameterComponent`
contract). For these components the `inputSettings`/`outputSettings` arrays
**declare the desired parameter list**, not only per-parameter configuration:

- When a declared side lists **more** parameters than a freshly instantiated
  component provides, the deserializer SHOULD create parameters (via the
  component's own variable-parameter contract) until the declared count is
  reached, before applying parameter settings and connections. This keeps
  connection endpoints that target the extra indexes resolvable instead of
  being dropped.
- Reconciliation is **grow-only**: a document never removes default parameters.
  Serialized documents list every existing parameter, so a full round-trip
  preserves the count; minimal documents (which may omit the arrays) keep the
  component's defaults. When a declared side lists **fewer** entries than the
  live parameter list, implementations MUST keep the surplus parameters and
  report the mismatch as a warning — a serialized side never claims an exact
  count it cannot prove.
- On ordinary variable-parameter components, settings entries bind to
  parameters **by slot**: after the maintenance pass, entry *i* applies to
  parameter index *i*, regardless of names. Deserializers apply settings after
  the component's own maintenance pass has assigned the new parameters' names.
- Fixed-shape components have no slot contract: their sparse
  `inputSettings`/`outputSettings` bind only through a unique exact
  `parameterName` match.
- When a component cannot create a declared parameter, the deserializer MUST
  surface a warning identifying the missing index range; connections targeting
  it are dropped with their own warnings as usual.
- Script components (C#, Python, VB, legacy GhPython) follow their own
  extension contract, which fully recreates the parameter list; this section
  applies to ordinary variable-parameter components.

**Example** — a Merge captured while it had four inputs (its factory default
is two). The declared `inputSettings` grow the fresh component to four
parameters on deserialize, so the connection targeting input index 3 resolves:

```json
{
  "components": [
    {
      "name": "Number Slider",
      "id": 1,
      "outputSettings": [
        { "parameterName": "Number" }
      ]
    },
    {
      "name": "Merge",
      "id": 3,
      "inputSettings": [
        { "parameterName": "Input 1" },
        { "parameterName": "Input 2" },
        { "parameterName": "Input 3" },
        { "parameterName": "Input 4" }
      ],
      "outputSettings": [
        { "parameterName": "Merged" }
      ]
    }
  ],
  "connections": [
    { "from": { "id": 1, "paramIndex": 0 }, "to": { "id": 3, "paramIndex": 3 } }
  ]
}
```

### 3.7 Unrecognized Properties and Component State

Producers MUST NOT invent top-level component properties for component state.
All component-specific state lives under `componentState.extensions` (for
example, a Panel's text is `componentState.extensions["gh.panel"].text` — not a
hypothetical top-level `userText`/`text`/`content` field). Emitting state as
new top-level properties is the most common generator mistake.

The schema is strict at every level of the document (`additionalProperties:
false` on components, connections, endpoints, groups, and similar closed
objects): unrecognized members make the document **fail validation**, and a
validator MUST surface the offending member path in the error. A loudly
rejected field is intentional — a silently dropped field looks identical to a
successfully applied one from the producer's side, so producers learn the
correct field names from explicit rejection.

Implementations that deserialize a document **without** validating it SHOULD
still preserve unrecognized members for round-trip fidelity rather than
silently discarding them, and SHOULD report them as warnings to the caller.

---

## 4. Connections

Connections represent the wires between component parameters.

### 4.1 Connection Structure

```json
{
  "connections": [
    {
      "from": { "id": 1, "paramIndex": 0 },
      "to": { "id": 2, "paramIndex": 0 }
    }
  ]
}
```

### 4.2 Connection Properties

| Property | Type | Required | Description |
| ---------- | ------ | ---------- | ------------- |
| `from` | endpoint | **Yes** | Source endpoint (output) |
| `to` | endpoint | **Yes** | Target endpoint (input) |
| `boundary` | boolean | No | When `true`, one or both endpoints reference components not present in this document (e.g. because of pagination) |

### 4.3 Endpoint Properties

| Property | Type | Required | Description |
| ---------- | ------ | ---------- | ------------- |
| `id` | integer or string | **Yes** | Component reference — the integer `id` is the preferred shape (compact and unambiguous). A component's `instanceGuid` string is also accepted for canvas-bound references (see §4.5); an integer encoded as a string is coerced during parsing. |
| `paramName` | string | Conditional | Parameter name (required if `paramIndex` is not provided) |
| `paramIndex` | integer | Conditional | Zero-based parameter index (required if `paramName` is not provided) |

The `paramIndex` provides reliable parameter matching when parameter names may vary due to localization or custom nicknames.

### 4.4 Endpoint Resolution

An endpoint is resolved against the component's parameter list as follows:

1. **Explicit `paramIndex` is authoritative.** When `paramIndex` is present it
   selects the parameter at that position after parameter maintenance. If
   `paramName` is also supplied it MUST agree with that parameter's name or
   nickname; a disagreement is a **conflict** — the endpoint stays unresolved
   and the conflict is reported, never silently resolved by name.
2. **Name-only endpoints must resolve uniquely.** A `paramName` without
   `paramIndex` matches parameters by exact name or nickname
   (case-insensitive). Exactly one match resolves; zero or multiple matches
   leave the endpoint unresolved with a diagnostic. There is no positional,
   alias, or fuzzy fallback for wire endpoints.
3. Standalone parameters resolve to themselves; objects that are neither
   components nor parameters cannot be wired.

Resolution failures are reported at the operation boundary (warnings or typed
diagnostics), not dropped silently. Emitters SHOULD prefer `paramIndex` or
exact parameter names.

### 4.5 Document Scope

Connection endpoints are document-scoped: endpoint `id` values only reference components declared in the same document's `components` array. A connection cannot wire an endpoint to an object that exists only on the canvas unless that object is also described in the document (typically as an unchanged component carrying its `instanceGuid`). Implementations that need to wire pre-existing canvas objects MUST use a separate mechanism (for example, a dedicated connect operation keyed by `instanceGuid`).

When an endpoint needs a stable reference across documents — for instance to a component that carries an `instanceGuid` — the `instanceGuid` string MAY be used in place of the integer `id`. The integer `id` remains the preferred shape: it is shorter and unambiguous within the document. Producers SHOULD emit integer `id` whenever the target is declared in the same document.

### 4.6 Wire Order

The order of the `connections` array is semantic for parameters wired to **multiple sources**. Grasshopper merges a parameter's sources in the order they were wired — for a list-access input or a component that reads `Sources` directly, wiring `A` then `B` produces a different data stream than `B` then `A`.

Producers MUST emit `connections` ordered by destination endpoint (`to.id`, then `to.paramIndex`) and, within each destination parameter, by the source's position in that parameter's wire order. Consumers MUST apply the wires in document order (each replay appends the source at the end of the destination's source list); doing so rebuilds the exact captured order.

Because the ordering is derived from document state, consumers MAY also reorder the array before applying without losing information, provided the per-destination relative order is preserved. Reordering wires *across* different destination parameters has no effect; reordering wires *within* one destination parameter changes the definition's behavior.

---

## 5. Groups

Groups organize components visually on the canvas.

### 5.1 Group Structure

```json
{
  "groups": [
    {
      "instanceGuid": "abcd1234-5678-90ab-cdef-1234567890ab",
      "id": 1,
      "name": "Input Parameters",
      "color": "argb:255,200,220,255",
      "members": [1, 2, 3]
    }
  ]
}
```

### 5.2 Group Properties

| Property | Type | Required | Description |
| ---------- | ------ | ---------- | ------------- |
| `instanceGuid` | uuid | Conditional | Group instance GUID (required if `id` is not provided; both may be present) |
| `id` | integer | Conditional | Group integer ID (required if `instanceGuid` is not provided; both may be present) |
| `name` | string | No | Group name/nickname |
| `color` | string | No | ARGB color with prefix (`argb:A,R,G,B`), each channel 0–255 |
| `members` | integer[] | **Yes** | Component IDs in this group |

---

## 6. Data Types

GhJSON uses prefixed string formats for geometric and special data types.

### 6.1 Basic Types

| Type | Format | Example |
| ------ | -------- | --------- |
| Text | `text:value` | `"text:Hello World"` |
| Number | `number:value` | `"number:3.14159"` |
| Integer | `integer:value` | `"integer:42"` |
| Boolean | `boolean:value` | `"boolean:true"` |

### 6.2 Geometric Types

| Type | Format | Example |
| ------ | -------- | --------- |
| Point | `pointXYZ:x,y,z` | `"pointXYZ:1,2,3"` |
| Vector | `vectorXYZ:x,y,z` | `"vectorXYZ:0,0,1"` |
| Line | `line2p:x1,y1,z1;x2,y2,z2` | `"line2p:0,0,0;1,0,0"` |
| Plane | `planeOXY:ox,oy,oz;xx,xy,xz;yx,yy,yz` | `"planeOXY:0,0,0;1,0,0;0,1,0"` |
| Circle | `circleCNRS:cx,cy,cz;nx,ny,nz;r;sx,sy,sz` | `"circleCNRS:0,0,0;0,0,1;5;1,0,0"` |
| Arc | `arc3P:x1,y1,z1;x2,y2,z2;x3,y3,z3` | `"arc3P:0,0,0;1,1,0;2,0,0"` |
| Box | `boxOXY:ox,oy,oz;xx,xy,xz;yx,yy,yz;x0,x1;y0,y1;z0,z1` | See spec |
| Rectangle | `rectangleCXY:cx,cy,cz;xx,xy,xz;yx,yy,yz;w,h` | See spec |
| Interval | `interval:min<max` | `"interval:0<10"` |
| Interval² | `interval2d:uMin<uMax;vMin<vMax` | `"interval2d:0<10;-5<5"` |
| Transform | `transform:m00,m01,…,m33` | `"transform:1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1"` |
| Matrix | `matrix:RxC;v00,v01,…` | `"matrix:2x3;1,2,3,4,5,6"` |
| Bounds | `bounds:WxH` | `"bounds:150x100"` |
| Color | `argb:a,r,g,b` | `"argb:255,128,64,32"` |

`transform:` carries the 16 elements of the 4×4 matrix in row-major order
(`m00,m01,m02,m03,m10,…,m33`) with invariant-culture numbers.

`matrix:` carries an arbitrary N×M `Rhino.Geometry.Matrix`: the `RxC` header
declares the row and column counts (both positive integers, `x`-separated like
`bounds:`), followed by `;` and exactly R×C elements in row-major order with
invariant-culture numbers — `matrix:2x3;1,2,3,4,5,6` is a 2-row × 3-column
matrix.

### 6.3 Scalar and Reference Types

| Type | Format | Example |
| ------ | -------- | --------- |
| DateTime | `datetime:<ISO-8601 roundtrip>` | `"datetime:2025-01-15T10:30:45.0000000Z"` |
| Guid | `guid:<uuid>` | `"guid:550e8400-e29b-41d4-a716-446655440000"` |
| Complex | `complex:<re>,<im>` | `"complex:1.5,-2.25"` |
| Path | `path:{<i0>;<i1>;…}` | `"path:{0;1;2}"` |
| Culture | `culture:<name>` | `"culture:en-US"` |
| Char | `char:<c>` | `"char:x"` |

- `complex:` carries the real and imaginary parts of a
  `Grasshopper.Kernel.Types.Complex` value as two invariant-culture numbers.
- `path:` carries a `Grasshopper.Kernel.Data.GH_Path` in its canonical
  brace-delimited form (`{0;1;2}`) with `;`-separated integer indices; the
  path is emitted by `GH_Path.ToString()`. Readers SHOULD also accept the
  equivalent unbraced form (`path:0;1;2`) and the empty payload (`path:`),
  which denotes the empty path — matching `GH_Path.FromString` semantics.
- `culture:` carries a BCP-47 culture name (`CultureInfo.Name`); the empty
  payload (`culture:`) denotes the invariant culture.
- `char:` carries a single UTF-16 character.

`guid:` encodes a UUID **value** — it never identifies a Rhino document
object or referenced geometry. Session-local object references are never
emitted: a data-tree slot fed by referenced Rhino geometry is declared loss
via `unhandled:<clr-type>:Referenced Rhino geometry` **with no object ID**
(see §6.4), so the reader knows the slot needs manual re-referencing.

### 6.4 Marker Values

Two pseudo-types mark items that carry no portable value. They exist so a
serialized tree can preserve **item indexes** honestly: Grasshopper branches
are position-indexed, so dropping a middle item silently shifts every later
index. Marker items let the deserializer insert an invalid (null) placeholder
at the right position instead of a wrongly typed value.

| Marker | Format | Meaning |
| ------ | -------- | --------- |
| Null | `null:` | The item exists but holds no data (a Grasshopper "null" item) |
| Unhandled | `unhandled:<clr-type>[:<summary>]` | Declared loss: the value's type has no serializer |

- `unhandled:` records the value's CLR type name and MAY append a short,
  single-line, separator-free summary (`:`/`;` and control characters are
  stripped) for readability — for example
  `unhandled:Rhino.Geometry.PolyCurve:Polycurve (8 segments)`. A referenced
  geometry goo therefore emits `unhandled:<goo-clr-type>:Referenced Rhino
  geometry` with **no object ID**, communicating "this parameter held this
  type; re-reference it manually" instead of degrading to a `text:` string
  that would restore as the wrong type.
- `null:` and `unhandled:` items restore as **actual empty slots** — never a
  default valid goo. Deserializers MUST NOT restore `unhandled:` items as text
  or any other typed value, and SHOULD emit a per-parameter warning; `null:`
  items restore silently. When a tree's indexes cannot be preserved, the
  deserializer MUST NOT apply the tree at all — no shifted or partial
  application.
- `guid:` is an ordinary typed value, not a marker: it decodes to a UUID and
  restores wherever the target accepts one.
- Emitted inside `internalizedData`/`runtimeData` trees (see §3.6), these
  markers appear wherever a data-tree item would, keyed by the usual
  `"{path}(index)"` item key.

**Example** — a Curve parameter whose persistent data holds, in order: a
referenced-geometry goo, an unserialized internalized polycurve, a null item,
and a third-party plugin value. Index 2 stays empty so the plugin value remains
at index 3:

```json
"internalizedData": {
  "{0}": {
    "{0}(0)": "unhandled:Grasshopper.Kernel.Types.GH_Curve:Referenced Rhino geometry",
    "{0}(1)": "unhandled:Rhino.Geometry.PolyCurve:Polycurve (8 segments)",
    "{0}(2)": "null:",
    "{0}(3)": "unhandled:MyPlugin.Types.FooGoo"
  }
}
```

## 7. Component-Specific Formats

Component-specific state lives under `componentState.extensions` keyed by an
extension name in `plugin.topic` format — a plugin short name plus a
capability topic. The `gh.` prefix is **reserved** for objects that ship with
Grasshopper/Rhino itself; third-party plugin extensions use
`<plugin>.<topic>` keys (for example `octopus.solver`). See
[extensions.md](extensions.md) for the mechanism and conventions.

### 7.1 Number Slider

Number sliders use a compact value format:

```json
{
  "name": "Number Slider",
  "componentState": {
    "extensions": {
      "gh.numberslider": {
        "value": "5.5<0~10>"
      }
    }
  }
}
```

Format: `value<min~max>` where:
- `value` is the current value
- `min` is the minimum value
- `max` is the maximum value
- Decimal precision is determined by the value with the most decimal places

Additional properties:
- `rounding`: Rounding mode ("Round", "None", "Even", "Odd")

### 7.2 Panel

```json
{
  "name": "Panel",
  "componentState": {
    "extensions": {
      "gh.panel": {
        "text": "Hello World",
        "multiline": true,
        "wrap": true,
        "drawIndices": false,
        "drawPaths": true,
        "alignment": "Left",
        "bounds": ["150x100"]
      }
    }
  }
}
```

### 7.3 Value List

```json
{
  "name": "Value List",
  "componentState": {
    "extensions": {
      "gh.valuelist": {
        "listMode": "DropDown",
        "items": [
          { "name": "Option A", "expression": "0", "selected": true },
          { "name": "Option B", "expression": "1" },
          { "name": "Option C", "expression": "2" }
        ]
      }
    }
  }
}
```

`listMode` is an implementation-defined string (the schema does not enforce a fixed set of values).

### 7.4 Script Components (C#, Python, IronPython)

Script components (C#, Python 3, IronPython 2) store their code and configuration in the `componentState.extensions` object:

```json
{
  "name": "C# Script",
  "inputSettings": [
    {
      "parameterName": "x",
      "variableName": "x",
      "typeHint": "double",
      "access": "item"
    }
  ],
  "outputSettings": [
    {
      "parameterName": "A",
      "variableName": "A",
      "typeHint": "object"
    }
  ],
  "componentState": {
    "extensions": {
      "gh.csharp": {
        "code": "A = x * 2;",
        "showStandardOutput": true,
        "avoidMarshalGuids": true,
        "avoidGraftOutputs": true,
        "avoidMarshalInputs": true,
        "outModifiers": {
          "isSimplified": true,
          "isReversed": false,
          "dataMapping": "Graft",
          "expression": "x * 2"
        }
      }
    }
  }
}
```

**Extension keys:**
- `gh.csharp` — C# Script component
- `gh.python` — Python 3 Script component  
- `gh.ironpython` — IronPython 2 Script component

**Extension properties:**

| Property | Type | Required | Description |
| ---------- | ------ | ---------- | ------------- |
| `code` | string | **Yes** | Script source code |
| `showStandardOutput` | boolean | No | Whether to show the "out" parameter (default: true) |
| `avoidMarshalGuids` | boolean | No | "Avoid Marshalling Output Guids" — `true` when enabled (default: `false`) |
| `avoidGraftOutputs` | boolean | No | "Avoid Grafting Output Lines" — `true` when enabled (default: `false`) |
| `avoidMarshalInputs` | boolean | No | "Avoid Marshalling Inputs" — `true` when enabled (default: `false`) |
| `outModifiers` | object | No | Modifiers for the "out" parameter (see below) |

**Out Parameter Modifiers:**

The `outModifiers` object captures modifiers for the "out" standard output parameter:

| Property | Type | Description |
| ---------- | ------ | ------------- |
| `isSimplified` | boolean | Simplify output data tree |
| `isReversed` | boolean | Reverse output data tree |
| `dataMapping` | string | Data mapping mode: `"None"`, `"Flatten"`, or `"Graft"` |
| `expression` | string | Expression applied to the output |

**Notes:**
- Marshalling options (`avoidMarshalGuids`, `avoidGraftOutputs`, `avoidMarshalInputs`) are only available on C#, Python 3, and IronPython 2 components (those implementing `IScriptComponent`)
- Default value for all marshalling options is `false` (marshalling active). Only store `true` values (when "Avoid" is enabled).
- The "out" parameter is only present when `showStandardOutput` is `true`

### 7.5 VB Script

VB Script components have three code sections:

```json
{
  "name": "VB Script",
  "componentState": {
    "extensions": {
      "gh.vbscript": {
        "vbCode": {
          "imports": "Imports System.Math",
          "script": "A = Sin(x)",
          "additional": "' Helper functions here"
        }
      }
    }
  }
}
```

### 7.6 GhPython (Old GhPython / Ladybug Tools)

Old GhPython script components (`ZuiPythonComponent` from `GhPython.dll`) store their code in the `componentState.extensions` object under the `gh.ghpython` key. This covers:

- The generic **GhPython Script** component from the Grasshopper toolbar.
- **Ladybug Tools** components (LB Hourly Plot, LB Sunpath, etc.).
- **Honeybee**, **Dragonfly**, and any other plugin that ships pre-configured `ZuiPythonComponent` instances.

Unlike Rhino 8 script components (C#, Python 3, IronPython 2) which implement `IScriptComponent`, old GhPython components do not expose that interface. The `IScriptComponent` marshalling options (`avoidMarshalGuids`, `avoidGraftOutputs`, `avoidMarshalInputs`) are therefore **not applicable**; `marshalOutGuids` is the ZuiPython-specific output-GUID marshalling flag instead.

```json
{
  "name": "LB Hourly Plot",
  "library": "Ladybug",
  "id": 1,
  "pivot": "100,200",
  "inputSettings": [
    {
      "parameterName": "_data",
      "access": "list"
    },
    {
      "parameterName": "_base_pt_"
    }
  ],
  "outputSettings": [
    {
      "parameterName": "mesh"
    },
    {
      "parameterName": "legend"
    }
  ],
  "componentState": {
    "extensions": {
      "gh.ghpython": {
        "code": "# Ladybug: A Plugin for Environmental Analysis (GPL)\n# ...\ntry:\n    from ladybug_rhino.grasshopper import ...\nexcept ImportError as e:\n    raise ImportError(...)",
        "showStandardOutput": true
      }
    }
  }
}
```

**Extension key:** `gh.ghpython`

**Extension properties:**

| Property | Type | Required | Description |
| ---------- | ------ | ---------- | ------------- |
| `code` | string | **Yes** | Python (IronPython) script code |
| `showStandardOutput` | boolean | No | Whether the `out` standard output parameter is visible (default: true). Not applicable to `ZuiPythonComponent` — use `hideOutput` instead |
| `hideCodeInput` | boolean | No | Whether the built-in `code` input parameter is hidden — Ladybug-style user objects ship with it hidden |
| `hideOutput` | boolean | No | Whether the built-in `out` standard output parameter is hidden |
| `isAdvancedMode` | boolean | No | Advanced editor mode (shows the code input parameter and related UI) |
| `inputIsPath` | boolean | No | In advanced mode, whether the code input parameter takes a file path instead of literal code |
| `marshalOutGuids` | boolean | No | ZuiPython output-GUID marshalling flag (native archive item `MarshalOutGuids`) — not the same as the `IScriptComponent` `avoidMarshalGuids` option |
| `outModifiers` | object | No | Modifiers for the `out` parameter (same shape as section 7.4) |

**Notes:**

- For Ladybug/Honeybee components the `code` property captures the embedded script for documentation and AI understanding. During deserialization on a machine where the plugin is installed, `AddedToDocument` may reinitialize the component from the plugin's own script files.
- The `inputSettings` and `outputSettings` arrays capture script parameter details (access mode, variable names, type hints) the same way as section 7.4.
- `IScriptComponent` marshalling options are **not available** on old GhPython components; do not include `avoidMarshalGuids`, `avoidGraftOutputs`, or `avoidMarshalInputs`. `marshalOutGuids` is the ZuiPython-specific flag persisted privately by the component.
- The `gh.ghpython` extension key asserts the `ZuiPythonComponent` base type (`410755b1-224a-4c1e-a407-bf32fb45ea7e`): a Ladybug-style user object is a pre-configured `ZuiPythonComponent`, so when the user-object package is absent but GhPython is installed, a deserializer MAY rebuild the underlying component from the captured code, flags and parameter signature and report a `component.identity-fallback` diagnostic (see §3.4).

**Classic and legacy .NET script variants:**

Definitions saved with pre-Rhino-8 editors may still instantiate superseded script components, all covered under the same `gh.*` extension family:

| Component | Component GUID | Extension key | Payload |
|-----------|----------------|---------------|---------|
| VB Script (obsolete variant) | `1e9e08fc-c31e-49eb-a36c-90de5e62e5f5` | `gh.vbscript` | Same `vbCode` shape as section 7.5 |
| Classic C# Script (`Component_CSNET_Script` and `*_OBSOLETE`) | `a9a8ebd2-fff5-4c44-a8f5-739736d129ba`, `f5e3456b-dcfc-4faa-ac4e-7804cb75ee6d` | `gh.csharpscript` | `csCode` with `imports`/`script`/`additional` — same section shape as `vbCode` |
| Legacy C# / VB Script (`ComponentLegacy*`) | `88c3f2b5-27f7-48a2-9528-1397fad62b93`, `fb6aba99-fead-4e42-b5d8-c6de5ff90ea6` | `gh.legacyscript` | `language` (`csharp`/`vb`) + `source`/`extra`/`references` |

Notes:

- The classic C# Script component has no `UsingStandardOutputParam` — its fixed `out`/`A` outputs are described by `outputSettings` and there is no `showStandardOutput` option.
- Legacy script components implement `IGH_VarParamComponent` rather than `IGH_VariableParameterComponent`, so their parameter settings are matched by name only; there is no variable-parameter grow path.
- Marshalling options are **not available** on any of these components.

### 7.7 Scribble

Scribble geometry is defined by three corner offsets relative to the component pivot: A (top-left origin), B (top-right), and D (bottom-left). Corner C is derived as `B + D - A` (parallelogram rule). This minimal representation preserves rotation.

```json
{
  "name": "Scribble",
  "componentState": {
    "extensions": {
      "gh.scribble": {
        "text": "Design Notes",
        "fontFamily": "Arial",
        "fontSize": 14,
        "fontStyle": "Bold",
        "corners": ["0,0", "200,0", "0,100"]
      }
    }
  }
}
```

| Property | Type | Required | Description |
| ---------- | ------ | ---------- | ------------- |
| `text` | string | **Yes** | Scribble text content |
| `corners` | array of 3 strings | **Yes** | Corner offsets relative to pivot as `"x,y"` pairs: `[A, B, D]`. Corner C = B + D − A. |
| `fontFamily` | string | No | Font family name (default: system default) |
| `fontSize` | number | No | Font size in points (default: 12) |
| `fontStyle` | string | No | Font style: `Regular`, `Bold`, `Italic`, `BoldItalic` (default: `Regular`) |

### 7.8 Cluster

A `Cluster` component owns an **embedded document**: a self-contained
Grasshopper definition whose `Cluster Input` and `Cluster Output` hook
objects produce the cluster's outer parameters. The `gh.cluster` extension
carries the nested document plus the ordered signature:

```json
{
  "name": "Cluster",
  "componentGuid": "f31d8d7a-7536-4ac8-9c96-fde6ecda4d0a",
  "componentState": {
    "extensions": {
      "gh.cluster": {
        "inputs": [{ "id": 2, "name": "x", "access": "item" }],
        "outputs": [{ "id": 4, "name": "r", "access": "item" }],
        "document": {
          "components": [
            { "name": "Cluster Input", "componentGuid": "448de216-3a12-43cf-a135-e3bfafc87744", "id": 2 },
            { "name": "Addition", "id": 3 },
            { "name": "Cluster Output", "componentGuid": "a4b285fe-2e13-4204-b65c-189aa6704da5", "id": 4 }
          ],
          "connections": [
            { "from": { "id": 2, "paramIndex": 0 }, "to": { "id": 3, "paramIndex": 0 } },
            { "from": { "id": 3, "paramIndex": 0 }, "to": { "id": 4, "paramIndex": 0 } }
          ]
        }
      }
    }
  }
}
```

| Property | Type | Required | Description |
| ---------- | ------ | ---------- | ------------- |
| `document` | object (GhJSON document) | No | The embedded document as a complete GhJSON document (recursive — nested clusters allowed). Absent for protected clusters, unloaded file references, or signature-only payloads. |
| `inputs` | array of objects | **Yes** | Ordered outer-input declarations, one per input parameter. |
| `outputs` | array of objects | **Yes** | Ordered outer-output declarations, one per output parameter. |
| `protected` | boolean | No | `true` marks a password-protected cluster whose content is not captured. |
| `filePath` | string | No | Referenced `.gh`/`.ghx`/`.ghcluster` path for file-referenced clusters (informational). |

Each `inputs`/`outputs` entry:

| Property | Type | Required | Description |
| ---------- | ------ | ---------- | ------------- |
| `name` | string | **Yes** | Outer parameter display name. |
| `id` | integer | No | `id` of the producing hook component inside `document`. |
| `nickName` | string | No | Outer parameter nickname. |
| `description` | string | No | Outer parameter description. |
| `access` | string | No | Data access mode: `item`, `list`, `tree` (default `item`). |

Semantics:

- The outer parameter order follows the hooks sorted by pivot **Y** (top to
  bottom), then **X**, then document order — `inputs`/`outputs` MUST be
  emitted in that order so they align with `inputSettings`/`outputSettings`.
- Hook objects serialize as ordinary components
  (`name` `Cluster Input`/`Cluster Output`); the `id` field links a
  declaration to its hook. A hook's display contract (`name`/`nickName`/
  `description`) maps to its *custom* values; `access` applies to both the
  hook and the outer parameter it produces.
- Password-protected cluster content, cluster `DocumentId`, synchronisation
  modes and the `PreviewContent` viewport flag are intentionally not
  captured (see [extensions §5.14](extensions.md#514-ghcluster)).

### 7.9 Optimizer Components (Gene Pool, Galapagos, Octopus)

The evolutionary-solver objects carry three bespoke extension keys. All of
them use **document-object links**: references to other components serialize
as component ids (the same id mechanism as `connections`), never instance
GUIDs, and resolve in a post-placement pass once every object exists.

```json
{
  "name": "Gene Pool",
  "componentGuid": "21553c44-ea62-475e-a8bb-62b2a3ee5ca5",
  "componentState": {
    "extensions": {
      "gh.genepool": {
        "count": 4, "decimals": 2,
        "minimum": -10.0, "maximum": 10.0,
        "values": [1.5, 0.0, 0.0, 10.0]
      }
    }
  }
}
```

```json
{
  "name": "Galapagos",
  "componentGuid": "e6dd2904-14bc-455b-8376-948bf2e3a7bc",
  "componentState": {
    "extensions": {
      "gh.galapagos": {
        "genomes": [5, 6],
        "fitness": 9,
        "settings": {
          "solver": "GA", "target": "Infinity", "threshold": "NaN",
          "gaInitialSize": 50, "saEnergyDecay": 0.95
        }
      }
    }
  }
}
```

```json
{
  "name": "Octopus",
  "componentGuid": "f0913905-0d71-4c22-b63d-60d6e6cf4cf6",
  "componentState": {
    "extensions": {
      "octopus.solver": {
        "genomes": [3],
        "objectives": [7],
        "settings": { "populationSize": 42, "mutationRate": 0.15 },
        "genomeSettings": [{ "id": 3, "paramType": 1, "poolIndex": 2, "value": 1.5 }],
        "objectiveSettings": [{ "id": 7, "objType": "GH", "listIndex": 0 }]
      }
    }
  }
}
```

| Extension | Component | Payload |
| --------- | --------- | ------- |
| `gh.genepool` | Gene Pool (`21553c44-…`, ships with Grasshopper) | `count`, `decimals`, `minimum`, `maximum`, ordered `values` (decimals may carry invariant-culture string form). |
| `gh.galapagos` | Galapagos solver (`e6dd2904-…`, ships with Grasshopper) | `genomes` id list, single `fitness` id (or null), and the `settings` projection of `GP_SolverSettings` (enum names verbatim; `Infinity`/`-Infinity`/`NaN` strings for non-finite doubles). |
| `octopus.solver` | Octopus solver (`f0913905-…`, third-party plugin) | `genomes`/`objectives` id lists, `settings` scalar whitelist of the `GA` object, and the `genomeSettings`/`objectiveSettings` wrapper lists (objective `id: null` marks built-in pseudo-objectives). |

Semantics:

- Restore order matters: the Gene Pool applies `decimals` → bounds → `count`
  → values so the pool's own clamping/remapping runs first; solver settings
  apply all-or-nothing onto a rebuilt settings/GA object assigned back once
  validated — malformed payloads leave native state untouched.
- Octopus additionally stores a GZip-compressed `BinaryFormatter` GA
  snapshot natively; it is intentionally not reproduced (opaque runtime
  state, §principles-3) — only the scalar whitelist and wrapper lists
  round-trip.
- The Galapagos **Fitness Landscape** companion component has no bespoke
  extension — its three persisted members ride the late-bound
  `gh.generic.state` contract (`ColourMode`/`ContourMode`/`Remap`).
- Full field-by-field semantics live in
  [extensions §5.15–5.17](extensions.md#515-ghgenepool).

### 7.10 Third-Party Plugin Components (Metahopper, Urbano, Human)

Three third-party plugins carry bespoke `<plugin>.<topic>` extension keys.
`metahopper.selection` uses **document-object links** like the solver
extensions; `urbano.state` replays the component's own archive items;
`human.valuelist` mirrors the Human plugin's own value-list parameter shape.

```json
{
  "name": "Get Selected Objects",
  "componentGuid": "210eeeee-c755-3b82-bf79-7e34623f3c9c",
  "componentState": {
    "extensions": {
      "metahopper.selection": { "selection": [5, 6, 12] }
    }
  }
}
```

```json
{
  "name": "Load ADP",
  "componentState": {
    "extensions": {
      "urbano.state": {
        "items": { "Persona": "Work,0.5\nHome,0.7" },
        "parameters": { "Load ADP Data": "Manhattan, NYC - Weekday (24hr)", "Normalize": true }
      }
    }
  }
}
```

```json
{
  "name": "Value List",
  "componentGuid": "8fb691ed-7c6a-43ce-b0eb-d68bcca03c14",
  "componentState": {
    "extensions": {
      "human.valuelist": {
        "listMode": "CheckList",
        "items": [
          { "name": "First", "expression": "1", "selected": true },
          { "name": "Second", "expression": "2" }
        ]
      }
    }
  }
}
```

| Extension | Component family | Payload |
| --------- | ---------------- | ------- |
| `metahopper.selection` | `MetaHopper.MH_SelectButtonComponent` descendants (Bake/Get Selected/Enable-Disable/Hide-Show/Move/Rename/Set Group/Set Panel/Set Scribble/Set Sketch/Expire/Label Groups/Best Practicizer/Control Wire Display) | `selection` — ordered component ids of the held canvas objects (active first, then inactive), resolved post-placement into the component's pending-guid list. |
| `urbano.state` | Urbano components + Urbano input params (obfuscated assembly) | `items` — verbatim archive string items (`Persona`, `AmenityCapacityData`) replayed via `Read()` overlaid on the live archive; `parameters` — per-input `Value` items keyed by param name (CSV option keys for multi-selects, boolean for toggles). |
| `human.valuelist` | `Human.GH_ValueList` + deprecated `Human.Deprecated.GH_ValueList_old` (human.gha) | `listMode` (`GH_ValueListMode` name, same enum as `gh.valuelist`), ordered `items` (`name`/`expression`, plus per-item `selected` on the current variant), and `selectedIndex` for the deprecated variant's single `ListIndex` selection. |

Semantics:

- MetaHopper matching is by **base-type name** (`MetaHopper.MH_SelectButtonComponent`),
  not component GUID — the family grows automatically. MetaHopper's
  GroupToggler and the WrapDataN/WrapList (`InputNameComponent`)
  `HasNameParameter` flag ride late-bound `gh.generic.state` contracts;
  `MagicSwatch.Color` is session-only and intentionally not captured.
- Urbano is obfuscated: `items` keys and `parameters` names are the stable
  contract surface, while member names are not — consumers detect parameter
  families by field shape (a `Dictionary<string,bool>` option field for
  multi-selects, a `Boolean` field beside an `Action` callback for toggles).
- Human's remaining persisted state rides late-bound `gh.generic.state`
  contracts (pipeline/filter flags, screen-space options, bake booleans);
  its `PreviouslyBakedGuids` Rhino-object references are session-local and
  never captured. HumanUI, LunchBox and LunchBoxML persist only simple
  member state and ride `gh.generic.state` contracts exclusively — no
  bespoke extension.
- Full field-by-field semantics live in
  [extensions §5.18–5.20](extensions.md#518-metahopperselection).

---

## 8. Validation

### 8.1 Schema Validation

GhJSON documents SHOULD validate against the JSON Schema at:
```text
https://architects-toolkit.github.io/ghjson-spec/schema/v1.0/ghjson.schema.json
```

### 8.2 Structural Validation

Beyond schema validation, implementations SHOULD verify:

1. **Unique IDs**: All component `id` values are unique
2. **Valid references**: All connection endpoint `id` values reference existing components
3. **Valid parameter names**: Connection `paramName` values exist on referenced components
4. **Group membership**: All group `members` reference existing component IDs

When placement or deserialization partially fails, implementations SHOULD
report per-item failures — identifying which connection or component failed and
which endpoint, parameter, or reference could not be resolved — rather than
returning only aggregate accepted/rejected counts. A connection whose `from`
resolves but whose `to` does not is diagnosable only if the failing endpoint is
named in the error.

### 8.3 Grasshopper Validation

When deserializing, implementations MAY additionally verify:

1. **Component existence**: The `componentGuid` or `name` matches an installed component
2. **Type compatibility**: Connected parameter types are compatible
3. **Plugin dependencies**: Required plugins are installed

### 8.4 Pagination

GhJSON documents MAY represent a single page of a larger definition. When paginated, the document contains only a subset of components, but it SHOULD keep all connections that touch those components and mark cross-page connections with `boundary: true`.

Paginated documents that span more than one page MUST include `metadata.pagination`:

```json
{
  "metadata": {
    "componentCount": 118,
    "pagination": {
      "page": 1,
      "pageSize": 25,
      "totalPages": 5
    }
  }
}
```

| Property | Type | Description |
| ---------- | ------ | ------------- |
| `page` | integer | One-based page index |
| `pageSize` | integer | Number of components per page |
| `totalPages` | integer | Total number of pages available |

The `metadata.componentCount` field contains the total number of components across all pages. The number of components actually present in the document is the length of the `components` array. Pagination metadata is omitted when the document fits in a single page.

When placing a paginated document on a canvas, implementations SHOULD preserve internal connections and inform the user when a boundary connection cannot be created because its other endpoint is not present in the document.

### 8.5 Serialization Coverage Audit

Serializers SHOULD audit each component's coverage while producing a document and record the outcome in the component's `warnings` array:

- A component carrying **only** `componentState.extensions["gh.generic.state"]` is *partially covered*: the generic codec restores only its registered members and unregistered custom state is not captured. The producer SHOULD warn, e.g. `"Component 'Entwine' was serialized with generic state capture only. Registered members restore exactly; unregistered custom state is not captured."`
- A component with **no** captured extension at all and no dedicated handler is *uncovered*: the producer SHOULD warn, e.g. `"Component 'Foo' from 'Bar.gha' was serialized without a specialized handler. Custom state may be missing."`

Consumers MAY aggregate thin components into a coverage report: the list of components whose GhJSON entries capture topology and basic configuration but cannot promise full state fidelity. The report tells a reader — human or AI — which parts of the document to treat as incomplete, verify visually, or manually reconfigure after placement. It is a quality signal, not a validation error: thin components still deserialize. The report is an **out-of-document projection** — it is never stored inside the serialized component model.

Because warning text is human-readable detail, not a machine contract, in-process producers SHOULD also expose the classification as typed data at the operation boundary — for example a per-component record carrying `componentId`, `name`, `library`, and a coverage level such as `notAssessed`/`dedicated`/`partial`/`uncovered` — rather than requiring consumers to match warning strings. `dedicated` means handler evidence exists, not a fidelity guarantee; `uncovered` for non-Grasshopper-assembly objects without extensions is an advisory heuristic, not proven loss.

---

## 9. Examples

### 9.1 Minimal Document

```json
{
  "components": [
    {
      "name": "Number Slider",
      "id": 1,
      "pivot": "100,100",
      "componentState": {
        "extensions": {
          "gh.numberslider": {
            "value": "5<0~10>"
          }
        }
      }
    }
  ]
}
```

### 9.2 Simple Addition

```json
{
  "schema": "1.0",
  "components": [
    {
      "name": "Number Slider",
      "id": 1,
      "pivot": "100,100",
      "componentState": {
        "extensions": {
          "gh.numberslider": {
            "value": "5<0~10>"
          }
        }
      }
    },
    {
      "name": "Number Slider",
      "id": 2,
      "pivot": "100,150",
      "componentState": {
        "extensions": {
          "gh.numberslider": {
            "value": "3<0~10>"
          }
        }
      }
    },
    {
      "name": "Addition",
      "id": 3,
      "pivot": "300,125"
    },
    {
      "name": "Panel",
      "id": 4,
      "pivot": "500,125"
    }
  ],
  "connections": [
    { "from": { "id": 1, "paramName": "Number" }, "to": { "id": 3, "paramName": "A" } },
    { "from": { "id": 2, "paramName": "Number" }, "to": { "id": 3, "paramName": "B" } },
    { "from": { "id": 3, "paramName": "Result" }, "to": { "id": 4, "paramName": "Input" } }
  ]
}
```

### 9.3 With Groups and Metadata

```json
{
  "schema": "1.0",
  "metadata": {
    "description": "Simple addition example",
    "author": "GhJSON Team",
    "created": "2026-01-11T10:00:00Z"
  },
  "components": [
    {
      "name": "Number Slider",
      "id": 1,
      "pivot": "100,100",
      "componentState": {
        "extensions": {
          "gh.numberslider": {
            "value": "5<0~10>"
          }
        }
      }
    },
    {
      "name": "Number Slider",
      "id": 2,
      "pivot": "100,150",
      "componentState": {
        "extensions": {
          "gh.numberslider": {
            "value": "3<0~10>"
          }
        }
      }
    },
    {
      "name": "Addition",
      "id": 3,
      "pivot": "300,125"
    }
  ],
  "connections": [
    { "from": { "id": 1, "paramName": "Number" }, "to": { "id": 3, "paramName": "A" } },
    { "from": { "id": 2, "paramName": "Number" }, "to": { "id": 3, "paramName": "B" } }
  ],
  "groups": [
    {
      "id": 1,
      "name": "Inputs",
      "color": "argb:255,200,220,255",
      "members": [1, 2]
    }
  ]
}
```

### 9.4 Variable Parameters, Markers, and Generic State

A fragment showing the features added for parameter-count reconciliation,
declared-loss data, and generic-state capture:

```json
{
  "schema": "1.0",
  "components": [
    {
      "name": "Merge",
      "id": 1,
      "inputSettings": [
        { "parameterName": "Input 1" },
        { "parameterName": "Input 2" },
        { "parameterName": "Input 3" }
      ],
      "outputSettings": [
        { "parameterName": "Merged", "wireDisplay": "faint" }
      ]
    },
    {
      "name": "Curve Parameter",
      "id": 2,
      "outputSettings": [
        {
          "parameterName": "Curve",
          "internalizedData": {
            "{0}": {
              "{0}(0)": "unhandled:Grasshopper.Kernel.Types.GH_Curve:Referenced Rhino geometry",
              "{0}(1)": "unhandled:Rhino.Geometry.PolyCurve:Polycurve (8 segments)",
              "{0}(2)": "null:"
            }
          }
        }
      ]
    },
    {
      "name": "MD Slider",
      "id": 3,
      "componentState": {
        "extensions": {
          "gh.generic.state": {
            "properties": {
              "Value": "pointXYZ:0.25,0.75,0.5",
              "SliderMode": "_3d",
              "XInterval": "interval:0<1",
              "YInterval": "interval:0<1",
              "ZInterval": "interval:0<1"
            }
          }
        }
      },
      "outputSettings": [{ "parameterName": "Value" }],
      "warnings": [
        "Component 'MD Slider' was serialized with generic state capture only. Registered members restore exactly; unregistered custom state is not captured."
      ]
    }
  ],
  "connections": [
    { "from": { "id": 2, "paramName": "Curve" }, "to": { "id": 1, "paramIndex": 2 } }
  ]
}
```

Reading it top to bottom: the Merge declares three inputs, so index 2 is a
valid connection target after grow-only slot binding; the Curve parameter
keeps its item indexes honest with `unhandled:`/`null:` markers — index 2 is
an actual empty slot, not a default goo, and the tree is never applied if
indexes cannot be preserved; the MD Slider captures restorable state through
`gh.generic.state` (typed values through the prefix codec) and self-reports
as partially covered via its warning.

---

## 10. Diff and Patch

GhJSON has a sibling **patch format** for representing differences between two `.ghjson` documents and for applying partial edits on top of an existing document. The patch format is defined separately to keep the base GhJSON schema small and stable.

- File extension: `.ghpatch`
- JSON Schema: [`schema/v1.0/ghpatch.schema.json`](../schema/v1.0/ghpatch.schema.json)
- Full specification: [`docs/ghpatch.md`](ghpatch.md)

Highlights:

- A patch is a JSON document with `kind: "ghpatch"` and a `patch` body containing `metadata`, `components`, `connections`, and `groups` operations.
- Operations are keyed by **GhJSON identity** (`instanceGuid`, `id`) — not by JSON Pointer or array index. Reordering arrays in the base document does not invalidate a patch.
- There is no `move` operation. Component and group order in the GhJSON arrays has no semantic meaning; `connections` order does carry wire-order semantics (see [§4.6](#46-wire-order)), but since patch operations address connections by endpoint identity rather than array index, reordering still does not invalidate a patch.
- Patches MAY include a base-document checksum so implementations can refuse to apply on a different base.
- Conflicts are surfaced at apply time as a structured list, not encoded in the patch.

See [`docs/ghpatch.md`](ghpatch.md) for the full operation grammar, identity rules, apply semantics, and conflict taxonomy.

---

## Appendix A: MIME Type

The recommended MIME type for GhJSON files is:

```text
application/vnd.grasshopper.ghjson+json
```

## Appendix B: Schema Registry

The GhJSON schema is registered at:

- **GitHub**: https://github.com/architects-toolkit/ghjson-spec
- **Schema URLs**:
  - https://architects-toolkit.github.io/ghjson-spec/schema/v1.0/ghjson.schema.json
  - https://architects-toolkit.github.io/ghjson-spec/schema/v1.0/ghpatch.schema.json
