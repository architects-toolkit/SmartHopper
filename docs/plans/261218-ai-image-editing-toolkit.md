<!-- docs-validation: ignore -->

# Plan: AI Image editing toolkit

**Status:** proposal — not yet implemented
**Date:** 2026-12-18
**Target:** `architects-toolkit/SmartHopper` → `main`

**Problem:** SmartHopper can capture Rhino viewports, analyze images and generate
images from text, but it cannot yet perform controlled image editing. The current
`text2img` contract only carries prompt/size/aspect ratio, `AI2Img` rebuilds a
pure text-to-image body from the last text interaction, and OpenAI routes every
image-output request to `/images/generations`. There is no provider-neutral way
to express a base image, typed references, masks, edit operations, seeds,
negative prompts, variants or result provenance. Manual masks currently imply an
external image-editor round trip, and agent chat lacks operation-specific image
tools plus capability-aware execution fallback.

**Goal:** make Grasshopper a node-based, non-destructive AI image-editing
environment. The Grasshopper graph itself becomes the edit stack: Rhino captures,
references, masks, AI operations, critique, refinement, upscaling and saving are
explicit nodes connected by `VersatileImage` wires. Users can author masks
directly on the canvas, and agent chat can invoke image operations even when the
conversation model itself is not image-capable.

**Product invariant:** the design must preserve SmartHopper's composable
*format-to-AI plus AI-to-format* schema. `Img2AI` packages base/analysis image
inputs, `ReferenceImage` packages semantic image references, `Text2AI` packages
prompt content, output adapters such as `AI2Img` consume those AI input payloads
and build the AI request, while direct conversion components such as
`AI TextImage To Image` provide convenient prompt/base-image/reference inputs.
All surfaces use one shared image-generation execution core rather than separate
provider logic.

---

## 1. Approved component schema

The central idea is separation between **content** and **operation contract**.
`*2AI` input adapters carry user content. The **Image Settings input carries the
image-operation configuration** rather than prompt content. Prompt and base image
stay primary inputs on direct convenience components because they are the common
case; in `AI2Img` they arrive through the canonical `Input >` payload instead.
Reference images are also content. A single-input/single-output `ReferenceImage`
adapter packages a `VersatileImage` as a semantically marked reference-image
payload. Direct image components additionally accept raw `VersatileImage` objects
in their `Reference Images` inputs as a convenience and normalize both forms.

```text
Prompt + Base Image + Reference Images + Negative Prompt + Image Settings
                         │
                         ▼
                AI TextImage To Image
                 ├─► Images (VersatileImage tree)
                 └─► Metadata (JSON tree)

Image Settings = operation, mask, output controls, seeds and fidelity
```

The same execution core is used by:

1. **`AI TextImage To Image`** — the canonical direct generation/editing surface,
   implemented by upgrading the existing `AI Text To Image` component in place
   rather than adding a parallel component. It keeps `Prompt` as a primary input,
   gains optional `Base Image`, polymorphic `Reference Images`, `Negative Prompt`
   and `Image Settings` inputs. It preserves the released component GUID, but the
   target UX removes the legacy `Size` and `Aspect Ratio` inputs through an
   explicit major-version migration because those controls belong in
   `Image Settings`.
2. **`AI to Image` / `AI2Img`** — output adapter preserving the standard
   `Input >` payload contract. It receives outputs from other `*2AI` input
   adapters, builds the image request from the merged payload, and forwards it to
   the same execution core. It has no `Prompt` input: positive prompt text, base
   images, reference images and negative-prompt instructions are payload content.
   It catches semantically marked `ReferenceImage` payloads inside `Input >` and
   accepts the optional `Image Settings` object to select the image operation
   contract.
3. **Thin operation wrappers** — components such as `AI TextImage To Image Inpaint`,
   `AI TextImage To Image Expand`, `AI TextImage To Image Variations` and `AI TextImage To Image Background Replace`.
   These are preset interfaces over the same base execution path. They set or
   constrain the operation in `AIImageSettings`; they must not duplicate
   provider-specific encoding, polling, result extraction, metrics or error
   handling.

### Relationship to format-to-AI / AI-to-format

The composable schema remains intact:

```text
Text2AI ───────────┐
NegativePrompt2AI ─┤
Img2AI ────────────┼─► Input > ──► AI2Img ──► VersatileImage tree
ReferenceImage ────┘         ▲
                             └── optional Image Settings
```

`AI2Img` is still the format-output adapter: arbitrary format adapters package
content for AI, `AI2Img` builds the image-operation request from that payload,
and the AI response is converted back into the image format. It must not bypass
this schema with a direct prompt input. Reference images are part of that same
payload when using the composable path. `AI TextImage To Image` is the direct
convenience surface for the common case where the user wants prompt, base image
and references as regular component inputs; its `Reference Images` input accepts
both raw `VersatileImage` objects and `ReferenceImage` payload outputs. Both are
presentations of the same runner, so neither can drift into a separate provider
implementation.

`Image Settings` is intentionally not merged into `Input >`: it configures the
operation rather than representing user content. It travels as a separate typed
settings wire, just as execution configuration travels separately through the
existing AI Settings wire. Negative prompt is different: it is user content, so
it belongs in the payload through `NegativePrompt2AI` or the equivalent direct
`Negative Prompt` input projection, not in `AIImageSettings`.

### Naming rule

The **`AI ` prefix is reserved for components that invoke AI**. Components that
only configure, author, convert locally, capture or display data do not use the
prefix, even when they are intended for an AI pipeline.

AI conversion components name the **data conversion first** and the specific
conversion operation second:

```text
AI <input format(s)> To <output format> [Operation]
```

Input-format tokens are concatenated in canonical order. `TextImage` means the
component accepts prompt/instruction text plus image content; `Text` or `Image`
alone is used only when the component does not accept the other modality. The
operation suffix is omitted from the generic conversion surface because its
operation is selected through `Image Settings`.

The canonical direct surface is therefore **`AI TextImage To Image`**, implemented
by upgrading the existing `AI Text To Image` component in place. The old
`AI Text To Image` name remains a legacy search alias. `AI to Image` / `AI2Img`
remains correctly named for the composable path because its input is the
canonical AI payload rather than separately exposed text/image wires.

Thin operation wrappers use the same conversion prefix and append the operation:

- `AI TextImage To Image Edit`
- `AI TextImage To Image Inpaint`
- `AI TextImage To Image Expand`
- `AI TextImage To Image Variations`
- `AI TextImage To Image Background Replace`
- `AI Image To Image Remove Background`
- `AI Image To Image Upscale`
- `AI TextImage To Image Relight`
- `AI TextImage To Image Material Transfer`

Most edit-like wrappers expose the shared optional `Prompt` input, so they use
`TextImage` even when a particular operation can sometimes run with an empty
prompt. Image-only operations intentionally omit text input and therefore start
with `AI Image To Image`; the initial examples are background removal and
upscaling. Review helpers follow the same conversion-first rule, for example
`AI TextImage To Text Critique` and `AI TextImage To Text Compare`.

Non-conversion helpers keep concise product names without the `AI ` prefix:
`Image Settings`, `Image Mask Editor`, `Image Viewer`, capture utilities and
deterministic `Image *` utilities. The existing `AI Settings` component is a
legacy exception and must not be used as justification for new non-AI `AI `
prefixes. Existing released conversion names such as `AI Text To Image`,
`AI Image To Text` and `AI2Img` remain for compatibility. `NegativePrompt2AI`
follows the existing `*2AI` input-adapter naming family because it packages
content rather than performing an AI conversion. `ReferenceImage` is the
deliberate product-named, single-purpose payload adapter for reference images.
Internal AI tool names may stay lowercase snake_case (`image_generate`,
`image_inpaint`) because tool names are model-facing API identifiers rather than
component display names.

---

## 2. Root architecture

### 2.1 Separate image-domain settings from AI request settings

`AIRequestParameters` remains the execution-settings wire: model, temperature,
batch, timeout and provider extras. It must not become a bag of image-operation
state.

Add a separate immutable provider-neutral contract:

```text
AIImageSettings
├── Operation
├── Mask
├── Output
│   ├── Width / Height / AspectRatio / SizeTier
│   ├── VariantCount
│   ├── Format / Quality / Background
│   └── Transparency requested
├── Control
│   ├── Seed / SeedSet
│   ├── Strength
│   ├── PreserveComposition
│   ├── Guidance / Steps
│   └── ConsistencyMode
```

Suggested ownership:

- `SmartHopper.ProviderSdk/AICall/Core/Imaging/` — provider-neutral immutable
  contract records and validation.
- `SmartHopper.Core/Types/` — `GH_AIImageSettings`, goo conversion,
  fingerprinting support and persistence-facing behavior.
- `SmartHopper.Core/Parameters/` — `AIImageSettingsParameter` and related
  Grasshopper parameter types.
- `SmartHopper.Infrastructure` — capability validation, fallback decisions,
  metrics, source-access enforcement and execution orchestration.
- `SmartHopper.Providers.*` — provider-native encoding/decoding only.

Provider-specific request knobs continue through `AIRequestParameters.Extras`.
`AIImageSettings` should not grow a second untyped extras bag: when an image
control is broadly useful, promote it to a typed contract field; when it is
provider-specific, keep it in the existing request-settings path. This avoids
two competing settings conventions.

`AIImageSettings` should be serializable and canonically fingerprintable.
Request reuse must fingerprint this settings object together with the prompt,
base image, reference images, mask and provider/model selection; settings alone
do not uniquely identify an image request.

Negative prompt is deliberately excluded from `AIImageSettings`. It is prompt
content, not operation configuration. It must travel through the composable
payload as a semantically marked negative-prompt interaction produced by
`NegativePrompt2AI`; putting it in both places would create competing content
paths and unclear precedence.

### 2.2 Typed image resources, references and masks

`AIInteractionImage` currently mixes at least three meanings: generated result,
vision input and image-generation request. Do not keep overloading it for edit
semantics. In particular, `Img2AI` should remain a content adapter for base or
analysis images; it must not know the operation or own prompt assembly. `AI2Img`
projects payload content into the operation request at the output boundary.

Add a small provider-neutral media resource layer:

```text
AIImageResource
├── Url or inline bytes/base64
├── MimeType
├── Width / Height when known
├── ContentHash when materialized
└── SourceDescription
```

References are typed semantically. `ReferenceImage` is a
single-input/single-output adapter that converts one `VersatileImage` into a
semantically marked reference-image input payload. In the composable path,
`AI2Img` catches those payloads inside `Input >`. On direct convenience
components, the dedicated `Reference Images` input accepts both raw
`VersatileImage` objects and `ReferenceImage` payload outputs; the request
assembler normalizes either form into this internal record:

```text
AIImageReference
├── Image: AIImageResource
├── Role: Generic | Geometry | Composition | Style | Material | ColorPalette |
│         Object | Depth | Normal | Edge | Other
├── Weight?
└── Label?
```

References default to `Generic`. Operation presets can assign stronger roles
when the operation implies them—for example, a reference wired into
`AI TextImage To Image Material Transfer` can be projected as a material
reference. Because `ReferenceImage` intentionally has only one input, it does
not expose role, weight or label controls. If explicit user control becomes
necessary, prefer an optional parallel `Reference Roles` text/tree input
aligned with direct `Reference Images` inputs or a later role-aware payload
adapter; do not broaden the minimal `ReferenceImage` contract before real use
cases require it.

Masks are first-class:

```text
AIImageMask
├── Image: AIImageResource
├── Invert
├── Feather
└── ExpandOrContract
```

This structure matters because base images, references and masks have different
provider-side semantics even when they all originate as `VersatileImage` data.
Providers without native support for a role or mask must either map it
explicitly or return an actionable unsupported-feature diagnostic. They must not
silently pretend it was honored.

`VersatileImage` remains the Grasshopper-facing transport type. Conversion
between `VersatileImage` and `AIImageResource` belongs in Core/Infrastructure,
not in ProviderSdk, because ProviderSdk should not depend on Grasshopper or
`System.Drawing` concepts.

### 2.3 One execution core, multiple surfaces

Introduce one shared execution path, conceptually `AIImageOperationRunner`,
owned by Infrastructure. It receives:

- ordered instruction and image interactions projected from `AIInputPayload`
  or normalized equivalent direct-component inputs (positive prompt, optional
  negative prompt and optional base image)
- reference images normalized from semantically marked payload interactions or
  polymorphic direct `Reference Images` inputs
- immutable `AIImageSettings`
- existing `AIRequestParameters`
- selected provider/model
- cancellation and batching context

It is responsible for:

1. normalizing and validating the operation contract;
2. resolving feature support through model capability metadata;
3. materializing local/remote image sources through existing consent and SSRF
   boundaries;
4. building the provider-neutral request representation;
5. invoking the selected provider adapter;
6. normalizing all image outputs and metadata;
7. recording metrics, cost quantities and diagnostics.

All callers use this runner:

- the model-facing `image_generate` AI tool and focused `image_*` operation
  aliases;
- compatibility behavior behind `text2img` where appropriate;
- `AI TextImage To Image`;
- `AI2Img`;
- every thin conversion-named operation wrapper;
- future batch and MCP surfaces.

### 2.4 Capability flags plus image feature metadata

`AICapability.Image2Image` is useful for broad routing but cannot express real
editing support. Keep the broad flags and add a catalogue-level feature object,
for example `ImageEditFeatures`:

- maximum reference images;
- mask support;
- expand/outpaint support;
- transparency support;
- seed support;
- variant count support;
- maximum output megapixels;
- output formats;
- reference roles understood natively;
- native negative-prompt support;
- system/instruction-channel support for textual negative-prompt fallback;
- layer/segmentation output support;
- asynchronous-job requirement;
- regional endpoint or zero-retention availability.

Unknown feature support is not confirmed support. If a user explicitly requests
an unsupported mask/reference/operation, the runner fails with a clear message
before incurring provider cost.

### 2.5 Negative-prompt projection

Negative prompt is part of the request content projected by the calling
surface—by `AI2Img` in the composable schema—not part of `AIImageSettings`.
Providers with a native negative-prompt field encode it typed. Providers without
one can use the shared provider-base projection for conversational/multimodal
calls:

```text
NEGATIVE PROMPT: <negative prompt text>
```

The projection goes into the system/instruction channel when the provider API
has one. For image-only endpoints without such a channel, the provider adapter
may use the same explicit marker in the prompt only when that matches the
provider's documented prompting model. Fallback use is recorded in metadata and
warnings. Negative prompt must never be silently dropped, but exact mask or
reference semantics must not be downgraded in the same way.

### 2.6 Image-operation execution fallback

Image editing is execution delegation, not modality conversion: pixels must
remain pixels. Generalize the existing fallback resolution infrastructure instead
of adding provider fallback branches inside individual tools or components.

When an image operation is invoked from agent chat, a component, MCP or batch:

1. the selected provider/model is used when it supports the operation's
   required capability (`Text2Image` for generation, `Image2Image` for editing)
   plus the operation-specific feature contract;
2. otherwise the central resolver applies the configured fallback mode and any
   image-operation provider/model pin;
3. automatic selection considers only configured providers and non-deprecated
   models with the required output/input capabilities and feature metadata;
4. if fallback is disabled or no candidate exists, the operation fails before
   provider cost with an actionable configuration error;
5. the actual execution provider/model is returned in metadata, metrics and a
   surfaceable fallback diagnostic.

This is especially important for chat. A text-only conversation model may still
orchestrate edits because tool arguments use compact image asset/reference
handles rather than requiring the model to transport base64 pixels.
Infrastructure resolves those handles to the stored image data, sends the actual
pixels to the image-capable helper, stores the edited result as a new asset and
returns the handle/metadata to the conversation. When the conversation model can
consume images, the typed result image may also be surfaced natively; when it
cannot, the existing image-to-text evidence fallback can describe it without
losing the handle needed by later edit calls.

Fallback must never become an unconsented cross-provider escape hatch. Existing
fallback settings, provider configuration state, source-access consent and
pricing/metadata accounting remain authoritative.

### 2.7 Image results and provenance

A result is not only pixels. Normalize output as a tree-aligned result object:

- `VersatileImage` output branches;
- operation, provider, model and seed;
- revised/enhanced prompt when returned;
- parent input hash and reference hashes;
- output size, format and alpha information;
- cost-relevant quantities (`image_output`, pixels/MP, variants);
- warnings for degraded or unsupported features.

Long term, `VersatileImage` should become asset-like: stable hash, lazy
materialization, cache-backed storage and provenance. That avoids repeatedly
serializing large base64 payloads into `.gh` files. The agent-tool path needs a
lightweight session/document-scoped image handle registry earlier than the full
asset migration; the complete cache-backed `VersatileImage` redesign can still
follow later.

---

## 3. Grasshopper component family

### 3.1 Payload input adapters and contract construction components

#### `NegativePrompt2AI`

Synchronous input adapter that packages text as a semantically marked
negative-prompt interaction in `AIInputPayload`. It does not call AI and does not
configure the image operation by itself. The payload representation must make
the negative-prompt role explicit; a magic string prefix alone is not sufficient
because `AI2Img` must distinguish it from the positive prompt before building
the request.

Multiple negative-prompt interactions are combined in payload order when a
provider accepts only one negative-prompt value.

#### `ReferenceImage`

Single-input/single-output input adapter. Its input is one `VersatileImage` and
its output is one `AIInputPayload` containing a semantically marked
reference-image interaction. It performs no AI call and has no operation,
role, weight or label inputs. The semantic marker lets `AI2Img` distinguish
references from base images in the merged payload. Direct image components can
also accept this payload in their `Reference Images` input, but raw
`VersatileImage` objects remain valid there as a convenience.

#### `Image Mask Editor`

Interactive mask-authoring component with custom canvas attributes inspired by
`Image Viewer`. It accepts an optional source `VersatileImage` through its
`Image` (`I`) input, displays it inside the component and lets the user paint
the mask directly over it:

- freehand mouse drawing for brush strokes;
- Shift-drag for rectangular regions;
- Control-drag for circular/elliptical regions;
- erase/clear affordances and brush-size control;
- persistent vector-like stroke state so the mask can be rasterized again when
  the image or resolution changes.

The output is only the mask as a standalone grayscale `VersatileImage`;
the source-image pixels are not embedded in the output. When an image is present,
the mask dimensions match that image exactly. When no image is supplied,
explicit width/height inputs define the raster size. White means the
editable/selected region and black means protected/unselected content unless the
user explicitly inverts it. Provider adapters may convert this canonical grayscale
mask into alpha, inverted or provider-specific mask encodings. This component
performs no AI call.

Imported or procedurally generated masks can still flow through the same wire
because they are valid image data, but the interactive editor is the primary
manual authoring workflow. `Image Settings` accepts the editor output
directly. Provider adapters handle required mask encoding internally. When
procedural mask utilities are introduced in the production-polish slice, they
can create, invert, feather, expand or combine masks without changing this wire.

#### `Image Settings`

Bundles the operation configuration contract:

- operation;
- mask;
- output size/aspect/format/background/variant count;
- seed/control values;
- typed operation controls such as strength, fidelity, guidance and steps.

It outputs one `GH_AIImageSettings` object. This component is the image-domain
counterpart of the existing AI Settings component, not a replacement for it.
The user-facing component intentionally omits the `AI ` prefix because it only
constructs settings and performs no AI call; the internal type name remains
specific to AI image operations.

### 3.2 Canonical generation/edit component

#### `AI TextImage To Image` (upgraded `AI Text To Image`)

This is the existing `AI Text To Image` component upgraded in place, not a new
parallel component. Its released GUID remains stable and the old name stays in
search keywords even if the display name is modernized. The target UX removes
the legacy `Size` and `Aspect Ratio` inputs because output dimensions belong in
`Image Settings`; since those inputs are already released, removal is an
explicit major-version migration with changelog documentation rather than a
silent minor change. During the transition they remain temporarily as deprecated
compatibility inputs and are mapped into `AIImageSettings.Output`.

Main component-specific inputs in the target UX:

- `Prompt` — primary user instruction;
- `Base Image` (`B`) — optional input, required for edit-like operations;
- `Reference Images` (`RI`) — optional polymorphic tree input accepting both
  raw `VersatileImage` objects and `ReferenceImage` payload outputs for style,
  material, object, composition or other visual references;
- `Negative Prompt` — optional convenience input internally projected
  into the same semantic negative-prompt channel as `NegativePrompt2AI`;
- `Image Settings` — optional contract object;
- existing provider/model/settings/run controls inherited from the AI component
  base classes.

Main outputs:

- `Image` — existing `VersatileImage` tree output contract;
- `Revised Prompt` where available;
- `Metadata` — appended JSON tree aligned with image branches;
- diagnostics through the standard runtime-message/metrics system.

Operation semantics come from `Image Settings`. If no operation is specified:

- no base image → `Generate`;
- base image present → `Edit`.

Thin wrappers may override those defaults.

### 3.3 Output adapter integration

`AI2Img` must stop discarding image interactions and stop treating the last text
interaction as the whole image request. It is the place where the composable
payload becomes an image-generation/edit request:

1. positive prompt content comes from ordinary text interactions such as
   `Text2AI`;
2. negative instructions come from semantically marked `NegativePrompt2AI`
   interactions;
3. base image content comes from image interactions such as `Img2AI`;
4. reference images come from semantically marked `ReferenceImage` payload
   interactions;
5. operation, mask, dimensions and output/control behavior come from the optional
   `Image Settings` input;
6. the projected content plus contract is forwarded to the shared runner.

`AI2Img` therefore owns request assembly and operation selection, not prompt
authoring. It must not add a direct `Prompt` input. Each processing unit has at
most one base-image interaction. Additional untyped images in the same unit are
an actionable validation error rather than being silently reinterpreted as
references: reference images must be packaged through `ReferenceImage`, while
multiple independent base images belong in separate data-tree branches. If
no explicit operation is configured, the default follows the payload shape:

- no base-image interaction → `Generate`;
- base-image interaction present → `Edit`.

Its target wire contract is:

- `Input >` remains the canonical AI-input connection;
- `Image Settings` is optional and carries dimensions, aspect ratio and the
  operation contract;
- legacy `Size` and `Aspect Ratio` inputs are deprecated during the transition
  and removed in the same major-version migration as the canonical direct
  component. While present, they map into `AIImageSettings.Output` only when no
  explicit settings object overrides them;
- no dedicated `Reference Images` input is needed on this adapter because
  `ReferenceImage` payloads already travel through `Input >`.

If preserving legacy behavior and correct editing behavior conflict, correct
editing wins, but the migration must be documented in the changelog.

### 3.4 Thin operation wrappers

Initial wrapper set:

| Component | Fixed/default operation | Required structured input |
|---|---|---|
| `AI TextImage To Image Edit` | Edit | `Image` |
| `AI TextImage To Image Inpaint` | Inpaint | `Image` + mask |
| `AI TextImage To Image Expand` | Expand | `Image` + target canvas/aspect in settings |
| `AI TextImage To Image Variations` | Variation | `Image` |
| `AI TextImage To Image Background Replace` | BackgroundReplace | `Image`; optional background reference |
| `AI Image To Image Remove Background` | RemoveBackground | `Image` |
| `AI Image To Image Upscale` | Upscale | `Image` |
| `AI TextImage To Image Relight` | Relight | `Image` |
| `AI TextImage To Image Material Transfer` | MaterialTransfer | `Image` + material reference |

These are thin presets over the same component base/worker. Their primary edited
image input is named `Image` (`I`), not `Base Image` (`B`). They keep the shared
polymorphic `Reference Images` input and place dimensions/aspect ratio in
`Image Settings`. They exist because they are discoverable and
self-explanatory for end users, not because each one has a distinct provider
implementation.

---

## 4. UX map

This section is the user-facing inventory for the toolkit. Schemas use Grasshopper
access terms: `item`, `list` or `tree`. Optional means the input may be empty;
required means the operation must fail before provider cost when it is missing.
Inherited AI inputs are listed once rather than repeated in every table.
Sections 4.3–4.5 and 4.8 are the normative UX contract for the core image
toolkit. The basic `Rhino View Capture` schema in 4.7 is also normative because
it is the early Rhino integration. Review and later utility schemas in 4.6–4.7
are target UX for their release slices; they may be refined before
implementation starts, but become append-only compatibility contracts once
shipped.

### 4.1 UX delta summary

| UX element | Status | Slice | User-visible change |
|---|---|---|---|
| `AI Text To Image` → `AI TextImage To Image` | Changed | PR 1–2 | Existing component upgraded in place; GUID retained, editing inputs added, and legacy `Size`/`Aspect Ratio` inputs removed in the explicit major migration. |
| `AI to Image` / `AI2Img` | Changed | PR 1–2 | Uses payload images correctly, catches `ReferenceImage` payload interactions, gains settings input/richer outputs, and removes legacy dimension inputs in the major migration; no direct prompt input. |
| `Negative Prompt to AI` / `NegativePrompt2AI` | New | PR 2 | Packages negative instructions as semantic payload content. |
| `ReferenceImage` | New | PR 2 | Single-input/single-output adapter converting one `VersatileImage` into semantically marked reference-image payload content. |
| `Image Settings` | New | PR 2 | Builds the typed image-operation configuration object. |
| `Image Mask Editor` | New | PR 4 | Interactive canvas mask painting over an optional source `Image` input. |
| `AI TextImage To Image Edit` and other thin wrappers | New | PR 5 | Discoverable operation-specific components over the shared runner. |
| Deterministic `Image *` utilities | New | PR 2 and PR 7 | Local resize/crop/pad/blend/contact-sheet and procedural-mask operations without AI cost; format conversion is omitted because `Image Viewer` already writes supported formats. |
| `Rhino View Capture` | New | PR 3 | Captures native Grasshopper `ModelView`/`ModelViewport` inputs as `VersatileImage` plus camera metadata. |
| Review helpers | New | PR 7 | AI critique/compare helpers only; selection uses native Grasshopper list operations and export uses `Image Viewer`. |
| `text2img` AI tool | Changed, retained | PR 5 | Compatibility alias with unchanged public schema; internally routes through the unified runner. |
| `image_*` AI tools | New | PR 5 | Agent-facing generation/edit operation family using opaque image asset handles. |
| `Viewport To Image`, `Canvas Capture`, `Image Viewer`, `Img2AI` | Retained | — | Existing UX remains valid; no required migration. |
| `Size` / `Aspect Ratio` inputs on `AI Text To Image` and `AI2Img` | Removed inputs | PR 2 major migration | Output dimensions move exclusively into `Image Settings`; transitional definitions may retain them as deprecated compatibility inputs. |
| `Image Export` | Removed from proposal | — | Redundant with `Image Viewer`, which already saves a `VersatileImage` to a supported format selected by file extension. |
| `Image Select` | Removed from proposal | — | Redundant with native Grasshopper list/item selection. |
| `Image Format Convert` | Removed from proposal | — | Redundant with `Image Viewer` export by file extension. |
| `Rhino Render Source Settings` / `Rhino Render Source` | Removed from proposal | — | Advanced coordinated render-pass capture is out of SmartHopper scope; only basic native-view capture remains. |
| Existing components or AI tools | Removed | — | No shipped component or tool is deleted. |

### 4.2 Shared component conventions

AI execution components keep the existing inherited tail inputs:

| Input | Type/access | Required | Notes |
|---|---|---|---|
| `Settings` (`S`) | AI request settings or model name, `item` | optional | Existing model/temperature/batch/timeout/provider-extras wire. |
| `Run` (`R`) | boolean, `item` | yes, default `false` | Existing false→true execution trigger. |

Provider selection remains the component badge/menu UX, not a new wire input.
AI execution components keep the inherited trailing output:

| Output | Type/access | Notes |
|---|---|---|
| `Metrics` (`M`) | JSON text, `tree` | Provider, model, cost, duration, finish reason and fallback/execution diagnostics aligned with result branches. |

Image-operation outputs use this common shape unless a component explicitly says
otherwise:

| Output | Type/access | Notes |
|---|---|---|
| `Image` (`I`) | `VersatileImage`, `tree` | Generated/edited image branches. |
| `Revised Prompt` (`RP`) | text, `tree` | Provider-revised prompt when available; empty otherwise. |
| `Metadata` (`MD`) | JSON text, `tree` | Operation, seed(s), dimensions, parent image hash, reference/mask use, actual execution provider/model and fallback information. |
| `Metrics` (`M`) | JSON text, `tree` | Inherited metrics output. |

Precedence rule: operation-specific wrapper inputs win over `Image Settings`;
`Image Settings` wins over provider defaults. During the transitional major
migration, deprecated compatibility `Size`/`Aspect Ratio` inputs participate
only when no explicit settings object supplies output dimensions.

### 4.3 Changed Grasshopper components

#### `AI TextImage To Image` — changed from `AI Text To Image`

The existing component is upgraded in place. Its GUID remains
`B4E69EAD-2EEB-413C-8E47-19D5079882BE`. The display name becomes
`AI TextImage To Image`, while `AI Text To Image` remains a search keyword/legacy
alias. Removing the already released `Size` and `Aspect Ratio` inputs is a
breaking wire migration: old definitions still load, but wires connected to
those legacy inputs cannot survive physical removal. This is why the migration
is tied to a major release and must be prominent in the changelog.

Component-specific inputs in the target UX:

| # | Input | Type/access | Required | Notes |
|---|---|---|---|---|
| 1 | `Prompt` (`P`) | text, `tree` | yes for generation/edit operations that use instructions | Existing primary instruction input. |
| 2 | `Base Image` (`B`) | `VersatileImage`, `tree` | required for edit-like operations | Empty means generation. |
| 3 | `Reference Images` (`RI`) | `VersatileImage` or `ReferenceImage` payload, `tree` | optional | Polymorphic references; raw images default to generic references, while `ReferenceImage` payloads preserve explicit semantic reference intent. |
| 4 | `Negative Prompt` (`NP`) | text, `tree` | optional | Convenience input internally projected like `NegativePrompt2AI`. |
| 5 | `Image Settings` (`IS`) | `AIImageSettings`, `item` | optional | Owns operation, dimensions, aspect ratio, mask and output controls. |
| 6–7 | inherited `Settings`, `Run` | — | — | Existing inherited tail inputs. |

Legacy inputs `Size` (`S`) and `Aspect Ratio` (`AR`) are not part of the target
schema. During the transition they may remain temporarily as deprecated
compatibility inputs and map into `AIImageSettings.Output`; they are removed in
the major migration.

Outputs, in final compatibility order:

1. `Image` (`I`) — existing;
2. `Revised Prompt` (`RP`) — existing;
3. `Metadata` (`MD`) — new appended JSON tree;
4. `Metrics` (`M`) — inherited.

Default operation inference: no base image → `Generate`; base image present →
`Edit`. Reference images alone do not force `Edit`; reference-guided generation
remains `Generate`.

#### `AI to Image` / `AI2Img`

The output adapter remains the composable endpoint for `*2AI` payloads. It does
not gain a `Prompt` input. Positive prompt text, base image content and negative
instructions come from the merged payload.

Inputs in the target UX:

| Input | Type/access | Required | Notes |
|---|---|---|---|
| `Input >` (`>`) | `AIInputPayload`, `tree` | yes | Canonical payload input from upstream `Text2AI`, `Img2AI`, `NegativePrompt2AI` and `ReferenceImage` adapters. |
| `Image Settings` (`IS`) | `AIImageSettings`, `item` | optional | Owns operation, dimensions, aspect ratio, mask and output controls. |
| inherited execution inputs | — | — | Same base-class behavior as other output adapters. |

Legacy inputs `Size` (`Sz`) and `Aspect Ratio` (`AR`) are not part of the target
schema. During the transition they may remain temporarily as deprecated
compatibility inputs and map into `AIImageSettings.Output`; they are removed in
the same major migration as the direct component inputs.

Outputs:

1. `Image` (`I`) — existing `VersatileImage` tree;
2. `Revised Prompt` (`RP`) — new appended text tree where available;
3. `Metadata` (`MD`) — new appended JSON tree;
4. inherited metrics/diagnostic output according to the adapter base.

Payload validation: semantically marked `ReferenceImage` interactions do not
count as base images. At most one unmarked payload image per processing unit is
interpreted as the base image. Additional unmarked payload images in the same
unit are an actionable validation error; users must package them through
`ReferenceImage` or separate base images into distinct branches.

### 4.4 New construction and authoring components

#### `Negative Prompt to AI` / `NegativePrompt2AI`

Inputs:

| Input | Type/access | Required | Notes |
|---|---|---|---|
| `Negative Prompt` (`NP`) | text, `item` | yes | Content the image model should avoid. Empty input is a validation error. |

Outputs:

| Output | Type/access | Notes |
|---|---|---|
| `Input >` (`>`) | `AIInputPayload`, `item` | Semantically marked negative-prompt payload ready for `AI2Img`. |

No AI call, provider selection, settings, run input or metrics output.

#### `ReferenceImage`

Inputs:

| Input | Type/access | Required | Notes |
|---|---|---|---|
| `Image` (`I`) | `VersatileImage`, `item` | yes | Image to use as a visual reference. Empty input is a validation error. |

Outputs:

| Output | Type/access | Notes |
|---|---|---|
| `Input >` (`>`) | `AIInputPayload`, `item` | Semantically marked reference-image payload ready for `AI2Img` or a direct component's `Reference Images` input. |

No AI call, provider selection, settings, run input or metrics output. The
single-input contract intentionally has no role, weight or label controls.

#### `Image Settings`

Inputs are all optional unless noted. The initial user-facing schema favors the
common typed controls; advanced controls may be appended later without changing
existing wire indices.

| Input | Type/access | Notes |
|---|---|---|
| `Operation` (`O`) | text enum-like, `item` | `Generate`, `Edit`, `Inpaint`, `Expand`, `Variation`, `BackgroundReplace`, `RemoveBackground`, `Upscale`, `Relight`, `MaterialTransfer`; empty means infer. |
| `Mask` (`M`) | `VersatileImage`, `item` | Canonical grayscale mask; required only for mask operations. |
| `Size` (`S`) | text, `item` | Explicit dimensions or tier such as `1024x1024`, `1K`, `2K`, `4K`. |
| `Aspect Ratio` (`AR`) | text, `item` | Ratio such as `1:1`, `16:9`, `4:3`, `9:16`. |
| `Variants` (`V`) | integer, `item` | Requested output variant count. |
| `Format` (`F`) | text, `item` | Output format such as `png`, `jpeg` or `webp`. |
| `Transparent` (`T`) | boolean, `item` | Request transparent background where supported. |
| `Seed` (`Sd`) | integer, `item` | Reproducibility seed. Later list/seed-set support may be appended without moving this input. |
| `Strength` (`St`) | number, `item` | Edit strength/fidelity control where supported. |

Outputs:

| Output | Type/access | Notes |
|---|---|---|
| `Settings` (`S`) | `AIImageSettings`, `item` | Operation configuration object for AI image-conversion components. |

Advanced typed controls such as guidance, steps, quality, background mode and
consistency mode are internal contract fields initially; expose them as appended
inputs only when a provider/user workflow needs them.

#### `Image Mask Editor`

Inputs:

| Input | Type/access | Required | Notes |
|---|---|---|---|
| `Image` (`I`) | `VersatileImage`, `item` | optional | Displayed behind the drawing canvas but never embedded in the output. |
| `Width` (`W`) | integer, `item` | required when no image | Raster width for image-free masks. |
| `Height` (`H`) | integer, `item` | required when no image | Raster height for image-free masks. |
| `Invert` (`Inv`) | boolean, `item` | optional | Inverts selected/protected meaning before output. |

Outputs:

| Output | Type/access | Notes |
|---|---|---|
| `Mask` (`M`) | `VersatileImage`, `item` | Standalone grayscale raster exactly matching the input image dimensions, or explicit width/height when no image exists. |

Canvas interaction: freehand mouse painting, Shift-drag rectangle,
Control-drag circle/ellipse, erase/clear and brush-size controls. Stroke state
persists in the document so it can be rasterized again after image or size
changes. No AI call or metrics output.

### 4.5 New thin operation wrapper components

Text-guided wrappers share this base schema:

| Input | Type/access | Required | Notes |
|---|---|---|---|
| `Prompt` (`P`) | text, `tree` | operation-dependent | User instruction. |
| `Image` (`I`) | `VersatileImage`, `tree` | yes for all edit-like wrappers | Primary image being edited. |
| `Reference Images` (`RI`) | `VersatileImage` or `ReferenceImage` payload, `tree` | optional | Polymorphic visual references. |
| `Negative Prompt` (`NP`) | text, `tree` | optional | Convenience negative instruction. |
| `Image Settings` (`IS`) | `AIImageSettings`, `item` | optional | Dimensions, aspect ratio, mask and additional/overriding operation configuration. |
| inherited `Settings`, `Run` | — | — | Standard AI execution controls. |

Image-only wrappers intentionally omit `Prompt` and `Negative Prompt`; that is
why their names start with `AI Image To Image` rather than the text-guided
`AI TextImage To Image` prefix. They otherwise share the
image/settings/execution schema.

Outputs use the common image-operation shape: `Image`, `Revised Prompt`,
`Metadata`, `Metrics`. `Revised Prompt` is empty for image-only operations.

| Component | Fixed/default operation | Wrapper-specific input delta | Required user input |
|---|---|---|---|
| `AI TextImage To Image Edit` | `Edit` | none beyond common schema | image + prompt |
| `AI TextImage To Image Inpaint` | `Inpaint` | `Mask` (`M`), `VersatileImage tree` | image + mask + prompt |
| `AI TextImage To Image Expand` | `Expand` | target shape comes from `Image Settings` | image + target canvas/aspect + prompt |
| `AI TextImage To Image Variations` | `Variation` | `Variants` may be a first-class appended convenience input | image; prompt optional |
| `AI TextImage To Image Background Replace` | `BackgroundReplace` | background reference supplied through `Reference Images` | image + prompt or background reference |
| `AI Image To Image Remove Background` | `RemoveBackground` | none | image |
| `AI Image To Image Upscale` | `Upscale` | target size or scale control in `Image Settings` | image + target size/scale |
| `AI TextImage To Image Relight` | `Relight` | lighting direction described through prompt/control values | image + prompt/control |
| `AI TextImage To Image Material Transfer` | `MaterialTransfer` | material reference supplied through `Reference Images` | image + material reference |

Wrapper-specific inputs are folded into the same immutable operation request;
they are conveniences, not separate execution implementations.

### 4.6 New deterministic image utility components

These components perform no AI calls and therefore have no provider selector,
AI `Settings`, `Run` or `Metrics` wire unless execution safety later requires a
run gate. They use `VersatileImage` inputs/outputs and Grasshopper data-tree
behavior.

| Component | Inputs | Outputs | Notes |
|---|---|---|---|
| `Image Resize` | `Image` tree; `Size` text tree; optional `Mode` item (`Fit`, `Fill`, `Stretch`) | `Image` tree | Exact local resize. |
| `Image Crop` | `Image` tree; `X`, `Y`, `Width`, `Height` integer trees | `Image` tree | Pixel-space crop after scale normalization. |
| `Image Pad` | `Image` tree; `Width`, `Height`; optional `Anchor` text and `Color` colour | `Image` tree | Exact canvas extension without AI. |
| `Image Transform` | `Image` tree; optional `Rotate` number/choice, `Flip Horizontal` bool, `Flip Vertical` bool | `Image` tree | Deterministic orientation changes. |
| `Image Alpha` | `Image` tree; `Mode` text (`Extract`, `Remove`, `Composite`); optional `Background` colour/image | `Image` tree or mask tree | Alpha extraction/compositing. |
| `Image Mask Create` | optional `Image`; `Mode` text; mode-specific color/threshold/rectangle/curve inputs | `Mask` tree | Deferred to PR 7: procedural masks from alpha, color, rectangle or curve boundary. |
| `Image Mask Adjust` | `Mask` tree; `Mode` text (`Invert`, `Blur`, `Expand`, `Contract`); `Amount` number | `Mask` tree | Deferred to PR 7: local mask refinement. |
| `Image Mask Combine` | `Mask A`, `Mask B`; `Mode` text (`Union`, `Intersect`, `Subtract`) | `Mask` tree | Deferred to PR 7: combines procedural/manual masks. |
| `Image Blend` | `Base Image`, `Overlay Image`; optional `Mode`, `Opacity`, `X`, `Y` | `Image` tree | Composites edited regions back onto sources. |
| `Image Contact Sheet` | `Images` tree; optional `Columns` integer, `Cell Size` text, `Labels` text tree | `Image` tree | Local review/contact-sheet generation. |

The initial PR 2 subset is resize/crop/pad only. Procedural mask creation,
adjustment and combination plus blending/contact-sheet UX complete in PR 7.
There is no `Image Format Convert` component: `Image Viewer` already saves a
`VersatileImage` through its `File Path`/`Save?` inputs, with the image format
selected by file extension (currently `.png`, `.jpg`, `.bmp`, `.gif` and
`.tiff`). If broader codec support becomes necessary, extend the existing
viewer/export path rather than adding a conversion component.

### 4.7 Rhino capture and review UX

#### Native Grasshopper view/camera inventory

Rhino 8+ already provides the view and camera construction/query UX needed for
the first integration. SmartHopper should consume these native objects instead
of duplicating camera controls:

| Native element | Relevant schema/capability | SmartHopper use |
|---|---|---|
| `Query Viewports` | `Name` text-pattern input → `Viewports` list of `Model Viewport` objects | Select existing Rhino viewports without SmartHopper query UI. |
| `Model Viewport` component/parameter | Viewport plus `Name` and `View` orientation; the underlying `ModelViewport` type wraps the main viewport of a `RhinoView` and carries display-mode identity | Capture an existing viewport with its live display state. |
| `Model View` component/parameter | View plus `Title`, `Perspective`, camera `Location` plane, `Target` distance and `X/Y Extents`; the underlying `ModelView` type wraps `ViewportInfo` and can reference a `RhinoView`/`NamedView` or represent an unreferenced custom frustum | Author or decompose cameras/views entirely in native Grasshopper. |
| `Zoom Extents` | `View` + geometry `Extents` + `Border` → adjusted `View` | Frame geometry before capture without SmartHopper camera logic. |
| `Model Display Mode` parameter/data type | Wraps a Rhino `DisplayModeDescription` | Optional capture display-mode override. |

There is no separate native camera object to integrate: camera/frustum data is
embedded in `ModelView`. SmartHopper therefore does not need a camera settings
component for the basic workflow.

One implementation constraint remains internal: Rhino's bitmap capture APIs draw
real `RhinoView`/`RhinoViewport` instances, while a detached newly constructed
`RhinoViewport` is not reliably renderable. The capture service must resolve
referenced views directly and materialize unreferenced `ModelView` frusta by
temporarily applying them to a real viewport—or creating and closing a temporary
view—then restoring user state. This must be validated in Rhino-dependent tests,
but it is not user-facing complexity.

#### `Rhino View Capture` — new in PR 3

Inputs:

| Input | Type/access | Required | Notes |
|---|---|---|---|
| `View` (`V`) | native `View` (`ModelView`) or `Model Viewport` object, `tree` | yes | Native Grasshopper view/camera input; one capture per branch/item according to standard tree topology. |
| `Display Mode` (`DM`) | `ModelDisplayMode` or text, `item` | optional | Override applied to all captures in the run; empty uses the source viewport display mode or a documented default for custom views. |
| `Width` (`W`) | integer, `item` | optional, default `1024` | Exact output width in pixels. |
| `Height` (`H`) | integer, `item` | optional, default `1024` | Exact output height in pixels. |
| `Run` (`R`) | boolean, `item` | yes | Capture is explicit, not continuously recomputed. |

Outputs:

| Output | Type/access | Notes |
|---|---|---|
| `Image` (`I`) | `VersatileImage`, `tree` | Captured view aligned with input branches. |
| `Metadata` (`MD`) | JSON text, `tree` | Source kind, title/name, projection, camera location/target, extents, display mode, dimensions and reference identity when available. |

`Viewport To Image` remains unchanged as the simple active/named-viewport
compatibility path; users are not forced to migrate, although both components
should share the lower-level capture helpers where practical.

#### Review helpers — target UX in PR 7

| Component | Inputs | Outputs | Notes |
|---|---|---|---|
| `AI TextImage To Text Critique` | `Image` tree; optional `Brief`/`Prompt` tree; optional `Reference Images`; optional `Criteria`; inherited AI controls | `Critique` text tree; optional `Score` number tree; `Metadata`; `Metrics` | Vision-model review of quality, prompt compliance and geometry drift. |
| `AI TextImage To Text Compare` | `Images` tree; optional `Reference Image`; optional `Criteria`; inherited AI controls | `Ranking` integer/text tree; `Scores` number tree; `Comparison` text tree; `Metrics` | Compares variants against source/brief. |

No `Image Select` component is planned: native Grasshopper list/item selection
already selects indices or score-sorted images. No `Image Export` component is
planned: `Image Viewer` already accepts a `VersatileImage`, `File Path` and
`Save?` and writes the format implied by the file extension. Batch or provenance
export improvements, if later needed, should extend that existing viewer/export
path rather than introduce parallel UX.

### 4.8 Agent-facing AI tool UX

Agents see tools, not Grasshopper wires. Image inputs are opaque
session/document-scoped asset handles whenever possible, with URL/data-URI/local
file forms still constrained by the existing consent/source-access gates. The
orchestrating chat model does not need image capability; execution fallback can
delegate pixel work to an image-capable provider/model.

Common arguments:

| Argument | Type | Required | Notes |
|---|---|---|---|
| `prompt` | string | operation-dependent | Positive instruction. |
| `negative_prompt` | string | optional | Negative instruction projected natively or through fallback. |
| `base_image` | asset handle/image reference | required for edit-like tools | Primary image. |
| `reference_images` | array of asset handles/image references | optional | Generic or operation-implied references. |
| `mask_image` | asset handle/image reference | required for inpainting | Canonical grayscale mask. |
| `size` | string | optional | Explicit dimensions or tier. |
| `aspect_ratio` | string | optional | W:H ratio. |
| `variant_count` | integer | optional | Number of variants. |
| `seed` | integer | optional | Reproducibility control where supported. |
| `strength` | number | optional | Edit strength/fidelity where supported. |
| `output_format` | string | optional | `png`, `jpeg`, `webp` where supported. |

Common result envelope:

- `images`: typed image assets with opaque handles, dimensions, MIME type and
  content hash;
- `operation`, `provider`, `model` and actual execution identity;
- `revised_prompt` when available;
- `seed`/`seeds`, parent asset hash, variant index and provenance metadata;
- `fallback`: whether fallback occurred, reason, original selection and execution
  selection;
- `cost`/usage quantities and warnings.

Tool matrix:

| Tool | Status | Required inputs | Optional/operation-specific inputs | Notes |
|---|---|---|---|---|
| `image_generate` | New | `prompt` | `negative_prompt`, `reference_images`, output controls | Unified generation operation; may also perform reference-guided generation. |
| `image_edit` | New | `prompt`, `base_image` | `negative_prompt`, `reference_images`, `strength`, output controls | General image-to-image editing. |
| `image_inpaint` | New | `prompt`, `base_image`, `mask_image` | `negative_prompt`, output controls | Masked local edit. |
| `image_expand` | New | `base_image`, target `size`/`aspect_ratio` | `prompt`, `negative_prompt` | Outpainting/canvas expansion. |
| `image_variations` | New | `base_image` | `prompt`, `variant_count`, `seed` | Variants of a source image. |
| `image_background_replace` | New | `base_image` plus `prompt` or background reference | `negative_prompt`, output controls | Background replacement using text and/or reference. |
| `image_remove_background` | New, later alias | `base_image` | output/transparency controls | Expose when its narrower schema proves useful. |
| `image_upscale` | New, later alias | `base_image` | target `size`/scale, `prompt` | Expose when upscale support is implemented. |
| `image_relight` | New, later alias | `base_image`, `prompt` | lighting/control values | Expose when relight support is implemented. |
| `image_material_transfer` | New, later alias | `base_image`, material `reference_images` | `prompt`, `strength` | Expose when material-transfer support is implemented. |
| `text2img` | Changed, retained | `prompt` | `size`, `aspect_ratio` | Public compatibility schema unchanged; internally becomes a generation-only alias over the unified runner. |

No existing agent-facing tool is removed.

### 4.9 Settings and provider UX outside components

- BFL appears in provider selection only after the user configures its API key.
- BFL provider settings expose endpoint region (`global`, `EU` or `US` where
  supported) and account/key configuration; polling is internal and has no
  user-facing batch toggle.
- SmartHopper fallback settings gain an image-operation execution provider/model
  pin. Its initial scope is one image-operation family pin, unless the open
  fallback-granularity decision changes.
- Existing local-file/remote-source consent UX is reused. Image tooling does not
  introduce a separate permission system.
- Batch mode remains a text/multi-request provider feature. Ordinary BFL image
  jobs do not show as batch-tier jobs merely because BFL is asynchronous.

---

## 5. Agent-facing image tools

Agent chat must be able to generate and edit images through the same execution
core, not through a parallel chat-only implementation. Expose a small focused
tool family:

- `image_generate` — complete generation/editing contract and compatibility
  replacement for the internal behavior of `text2img`;
- `image_edit` — general image-to-image editing;
- `image_inpaint` — base image + mask + prompt;
- `image_expand` — base image + target canvas/aspect + prompt;
- `image_variations` — base image + variant count/control values;
- `image_background_replace` — base image plus optional background reference.

Additional aliases such as remove-background or upscale can follow only when they
have distinct useful schemas. Every alias builds the same provider-neutral
operation and executes the same runner; none owns provider-specific behavior.
Legacy `text2img` remains as a compatibility alias so existing chat behavior and
saved component definitions do not break.

Image arguments should prefer opaque session/document-scoped asset handles
produced by previous capture, upload or generation steps. Handles avoid forcing a
text-only orchestrating model to copy base64 pixels through its context window.
Direct URL/data-URI/local-file inputs may remain supported only through the
existing consent and source-access boundaries. Tool results return typed image
assets, stable handles, revised prompt/metadata and the actual provider/model in
the standard result envelope.

Tool capability metadata must distinguish:

- **orchestration requirements** — the conversation model needs text/tool-calling
  capability to invoke the tool;
- **execution requirements** — the helper model needs `Image2Image` or
  `Text2Image` plus operation-specific feature support.

Therefore a text-only chat model must not be denied these tools merely because it
cannot process pixels itself. Execution capability drives the centralized
image-operation fallback described above. This split is required for the intended
fallback behavior and should be represented in the tool/capability model rather
than hacked around in each tool.

---

## 6. Rhino capture and render workflow

The case-study workflow is the acceptance scenario:

```text
Rhino 3D model
  → controlled Rhino view/render capture
  → AI image generation/editing
  → review/select/refine
  → VersatileImage renders
```

### MVP graph

1. Native `Query Viewports`, `Model View`, `Model Viewport` or `Zoom Extents`
   components supply the desired view/camera object.
2. `Rhino View Capture` converts that native view input into a
   `VersatileImage` plus camera metadata.
3. `Image Settings` selects `Edit` or a thin wrapper such as
   `AI TextImage To Image Inpaint`.
4. `AI TextImage To Image` receives the captured image as `Base Image`, a prompt,
   optional style/material references and an optional mask drawn in
   `Image Mask Editor`.
5. `Image Viewer` displays or saves the returned `VersatileImage` tree.

### Target graph

1. Native Grasshopper view components construct, query and frame the desired
   cameras/views.
2. `Rhino View Capture` converts those native views into base captures plus
   camera metadata. Users can wire additional native view/display-mode variants
   as references when they need composition or edge guidance; SmartHopper does
   not own coordinated render-pass capture.
3. The interactive `Image Mask Editor` authors manual masks; deterministic
   image utilities handle procedural masks and crops.
4. `AI TextImage To Image` or a thin wrapper creates several variants.
5. Vision-capable models critique/compare the outputs against the prompt and
   source image.
6. Native Grasshopper list/item and sorting operations select promising outputs.
7. `AI Image To Image Upscale` refines selected outputs.
8. `Image Viewer` displays and saves final images; operation provenance remains
   available through the image components' `Metadata` outputs.

True depth, normal, material-ID and object-isolation render channels are outside
SmartHopper's scope. Users can still capture multiple ordinary Rhino views or
display-mode variants manually through `Rhino View Capture`.

---

## 7. Provider strategy

The strategic rule is **three strong backends before broad provider coverage**:
extend Gemini/OpenAI because they already exist, then implement BFL as the
flagship image-editing provider. Aggregators and local inference come after the
contract proves itself.

### BFL asynchronous-job ownership

BFL generation/editing is asynchronous even for one image: submit returns a job
ID, the client polls a result endpoint until the image is ready, and then
downloads the result. This submit/poll/cancel loop is **BFL-scoped provider
implementation**, not shared infrastructure and not the existing
`BatchTier`/`IAIBatchProvider` path. `BatchTier` is for aggregating many
independent requests into one provider batch with custom IDs, batch pricing and
batch result artifacts; ordinary BFL single-image edits must not be
misclassified as batch-tier jobs. Implement `IAIBatchProvider` for BFL only if
BFL later exposes a real multi-request batch API.

### Provider priorities

| Priority | Provider | Role | Notes |
|---|---|---|---|
| 1 | Gemini | Existing first-class editing backend | Extend current image-output implementation rather than adding a new provider. Current Google image models are strong at conversational editing, masks, transparency, segmentation/layers and high-resolution output. |
| 2 | OpenAI | Existing first-class editing backend | Add real edit routing instead of treating every image-output request as generation. Multi-image editing and conversational iteration make it valuable for existing OpenAI users. |
| 3 | Black Forest Labs | New flagship provider | FLUX is the desired product experience. Implement direct API authentication, submit/poll lifecycle, exact dimensions, seed, output format and multi-reference editing. |
| 4 | Runware or fal.ai | Specialized media inference layer | Choose one initially. Runware is attractive for explicit masks/bounding boxes, cost/latency and retention controls; fal.ai is attractive for broad creative-model access. |
| 5 | ComfyUI/local inference | Private/custom-control backend | Important for confidential projects and advanced ControlNet/IPAdapter-style control. Higher setup burden; design after the neutral contract is stable. |
| 6 | Adobe Firefly | Enterprise editing | Fill, expand and upscale are useful for commercially cautious customers, but authentication/procurement complexity makes it a later addition. |
| Avoid initially | Stability direct | Low priority | API churn/retirement makes a direct integration a poor near-term investment; revisit through an aggregator or Bedrock if demand appears. |

### Existing providers that remain useful

- **Anthropic:** visual critic, prompt compiler, render reviewer and planner;
  not an image generator.
- **Mistral:** vision/OCR/document-informed critique where supported; not a core
  editor.
- **DeepSeek:** low-cost structured reasoning and prompt transformation; not a
  visual editor.
- **OpenRouter:** routing/fallback/cost broker after image-output normalization
  is verified; not a replacement for direct BFL integration.
- **Ollama/LocalAI:** privacy-oriented local text/vision analysis; image
  generation quality depends on user hardware/backend and is not the flagship
  path.

---

## 8. Delivery batches

The batches are vertical, independently releasable feature slices rather than
infrastructure-only prerequisites. Foundational contracts, codecs, validation
and catalogue metadata are implemented inside the first slice that exposes them
to users. Each merged PR must leave the plugin buildable and releasable as a
minor or major upgrade. PR 2 is intentionally a major migration because it
removes the legacy dimension inputs after `Image Settings` becomes their
replacement. Later slices depend on earlier ones, but every slice has its own
user-visible feature or fix and changelog entry.

### PR 1 — AI image editing MVP with existing providers

**User-visible outcome:** existing SmartHopper users can edit a base image with
AI instead of only generating prompt-only images. This also fixes the current
`AI2Img` behavior that silently discards image interactions.

Deliver:

- immutable internal image-operation contract, validation and catalogue feature
  metadata needed by this slice;
- Infrastructure `AIImageOperationRunner` or equivalent shared execution core;
- existing `AI Text To Image` upgraded in place as `AI TextImage To Image` with
  an appended `Base Image` input while preserving its GUID, existing wire order
  and legacy search keywords;
- corrected `AI2Img` request assembly for positive prompt and base-image payload
  interactions;
- Gemini and OpenAI image-edit adapters;
- compatibility behavior and deprecation warnings for existing prompt/size/aspect
  inputs;
- explicit unsupported-feature diagnostics and metrics.

**Release impact:** minor feature/fix release. The plugin is useful after this
PR even if later slices are delayed.

### PR 2 — Typed image settings, reference inputs and negative prompts

**User-visible outcome:** users can configure image operations through a
composable settings object, use typed reference-image payloads or direct
reference inputs, and supply negative prompts through either composable payloads
or direct convenience inputs.

Deliver:

- `GH_AIImageSettings` goo/parameter persistence support;
- `Image Settings` construction component;
- appended polymorphic `Reference Images` inputs accepting raw `VersatileImage`
  objects and `ReferenceImage` payload outputs on the direct generation/edit
  surface and shared wrapper base;
- `ReferenceImage` single-input/single-output adapter and the explicit semantic
  reference-image representation in payload codec/canonical fingerprinting;
- appended `Image Settings` inputs on the direct generation/edit surface and
  `AI2Img`;
- `NegativePrompt2AI` and the explicit semantic negative-prompt representation
  in payload codec/canonical fingerprinting;
- native negative-prompt encoding where providers support it and explicit
  provider-base fallback projection otherwise;
- optional direct `Negative Prompt` inputs on the direct generation/edit surface
  and thin wrappers, internally projected into the same semantic payload channel;
- removal of legacy `Size`/`Aspect Ratio` inputs from `AI TextImage To Image` and
  `AI2Img`, with temporary pre-major deprecation behavior, migration release
  notes and clear broken-wire guidance;
- initial deterministic resize/crop/pad utility components;
- component layout, persistence, codec and provider golden tests.

**Release impact:** major feature/breaking migration release. The break is
limited to removing released `Size`/`Aspect Ratio` wire inputs after their
replacement exists in `Image Settings`; component GUIDs and saved definitions
remain, but users must reconnect dimensions through settings.

### PR 3 — Native Rhino view capture

**User-visible outcome:** users can wire native Grasshopper `Model View`,
`Model Viewport` or `Query Viewports` outputs directly into SmartHopper and
capture exact `VersatileImage` renders plus camera metadata without duplicating
camera/view construction UX in SmartHopper.

Deliver:

- native `ModelView`/`ModelViewport` input conversion and validation;
- `Rhino View Capture` component with exact-size image output and camera
  metadata;
- capture implementation that resolves referenced Rhino views directly and
  materializes unreferenced custom view frusta through a temporary/restored real
  Rhino viewport rather than a detached viewport, without leaving floating
  windows, named views or camera mutations after success/failure;
- optional native `ModelDisplayMode` override;
- Rhino-dependent test components/manual validation for named views, existing
  viewports, custom `Model View` cameras and `Zoom Extents` output;
- a minimal Rhino-view-to-AI-edit example definition.

**Release impact:** minor feature release.

### PR 4 — Interactive mask editor

**User-visible outcome:** users can paint masks directly in Grasshopper over a
reference capture instead of preparing masks in an external editor.

Deliver:

- `Image Mask Editor` custom attributes and drawing interaction;
- freehand, Shift-drag rectangle and Control-drag circle/ellipse authoring;
- erase/clear/brush controls and persistent stroke state;
- exact reference-size grayscale mask rasterization without embedding reference
  pixels;
- Grasshopper persistence, undo/redraw and component-level interaction tests;
- integration examples connecting the editor output to `Image Settings`.

**Release impact:** minor feature release.

### PR 5 — Image operations, agent tools and execution fallback

**User-visible outcome:** users and agent chat can explicitly run inpaint,
expand, variations and background replacement; a text-only orchestrating chat
model can delegate execution to an image-capable configured provider/model.

Deliver:

- focused model-facing tools such as `image_generate`, `image_edit`,
  `image_inpaint`, `image_expand`, `image_variations` and
  `image_background_replace`;
- legacy `text2img` compatibility through the unified generation path;
- split orchestration/execution capability metadata so text-only chat models can
  invoke image tools;
- lightweight session/document-scoped image asset handles for tool arguments and
  results;
- centralized image-operation execution fallback honoring fallback settings,
  provider pins, consent, metrics and diagnostics;
- `AI TextImage To Image Edit`, `AI TextImage To Image Inpaint`,
  `AI TextImage To Image Expand`, `AI TextImage To Image Variations`,
  `AI TextImage To Image Background Replace`, `AI Image To Image Remove Background`,
  `AI Image To Image Upscale` and other agreed presets;
- shared preset base class;
- component/tool tests proving all surfaces use the same execution core and
  differ only in defaults/required inputs.

**Release impact:** minor feature release; treat any unintended legacy tool
behavior change as a bug to fix before release, not as an accepted breaking
change.

### PR 6 — Black Forest Labs provider

**User-visible outcome:** users can select FLUX/BFL models as a first-class
SmartHopper provider for generation and multi-reference editing.

Deliver:

- BFL provider project, settings, authentication and manifest;
- provider-private asynchronous submit/poll handling with cancellation inside
  the BFL provider, without misclassifying ordinary edits as batch-tier jobs;
- model catalogue entries and pricing metadata;
- generation/edit encoding including multi-reference inputs;
- regional endpoint configuration;
- golden encoding/decoding tests without live keys.

**Release impact:** minor feature release.

### PR 7 — Review, refine and production polish

**User-visible outcome:** users can compare variants, select strong candidates
with native Grasshopper list operations, upscale/refine them and save final
images through the existing `Image Viewer` path.

Deliver:

- `AI TextImage To Text Critique` and `AI TextImage To Text Compare` review
  helpers;
- procedural mask creation, adjustment and combination utilities for production
  refinement;
- image gallery or contact-sheet review UX;
- upscale/refine stage;
- blending/alpha/contact-sheet utility completion;
- documentation showing selection through native Grasshopper list/item/sort
  components and image saving through `Image Viewer`;
- cost/privacy warnings and user-facing documentation.

**Release impact:** minor feature release. Another major release is appropriate
only if implementation discovers an unavoidable compatibility break; that break
must be explicitly approved before implementation rather than hidden in this
final polish batch.

---

## 9. Data-tree and compatibility requirements

- Prompt/base-image branches follow the existing `DataTreeProcessor` topology
  conventions rather than custom path loops.
- `Image Settings` may be item, branch-aligned or repeated according to the
  existing processing topology rules; the exact behavior must be documented and
  tested.
- References are naturally tree-shaped. One branch may contain multiple
  references for one generation unit. In `AI2Img` they are semantic payload
  interactions; in direct components the polymorphic input normalizes raw
  `VersatileImage` objects and `ReferenceImage` payloads branch-by-branch.
- Mask cardinality is explicit: one mask per processing unit unless a provider
  contract later supports multiple masks.
- Existing component GUIDs never change. In particular, `AI Text To Image` is
  upgraded in place rather than replaced by a lookalike component.
- New optional inputs are append-only within a major-version line. The explicit
  exception is the approved major migration that removes `Size` and
  `Aspect Ratio` from `AI Text To Image`/`AI TextImage To Image` and `AI2Img` once
  `Image Settings` replaces them. That migration must be documented as a
  breaking wire change rather than disguised as compatibility-preserving.
- Legacy `text2img` remains available. It may internally route through the new
  runner when behavior is compatible, but users must not lose existing saved
  definitions.
- The interactive mask editor is a focused single-image authoring surface.
  Procedural or batch mask creation belongs in deterministic mask utilities or
  duplicated editor instances, not hidden tree fan-out inside the editor.
- Provider-specific behavior stays inside provider projects. Components never
  branch on provider names.

---

## 10. Security, privacy and cost requirements

- Local image reads continue through the local-file consent gate.
- Remote image materialization continues through approved-source/SSRF-safe
  infrastructure.
- Generated and reference images may contain confidential architectural models;
  provider selection must expose data-retention and regional-endpoint tradeoffs
  clearly.
- High-resolution, multi-reference and multi-variant edits can multiply cost.
  Metrics must count images/MP/variants, not only text tokens.
- Preview-then-refine should be the documented workflow: low-resolution variants
  first, then upscale/final render only for selected branches.
- Image asset handles exposed to models are opaque and scoped to the owning
  session/document. They must not become a portable path or token that lets a
  model enumerate arbitrary local files or another session's images.
- Cross-provider image-operation fallback follows the configured fallback mode
  and pins, reports the actual execution provider/model, and never silently
  sends confidential images to an unconfigured or disallowed provider.
- Unsupported structured controls fail before provider submission; they never
  produce silent prompt-only approximations presented as exact masks or roles.

---

## 11. Verification strategy

### Unit and golden tests

- `AIImageSettings` serialization round-trip, canonical hash stability and
  validation failures.
- Negative-prompt and reference-image payload codec round-trips, merge ordering
  and distinction from positive prompt/base-image content.
- Reference/mask role encoding for every supported provider.
- Native and fallback negative-prompt golden payloads, including the explicit
  system/instruction-channel marker where applicable.
- OpenAI/Gemini/BFL golden request payloads and response decoding without live
  provider keys.
- Feature-matrix tests proving unsupported masks/references fail before calls.
- Mask rasterization tests covering stroke persistence, rectangle/circle
  geometry, exact source-image dimensions, inversion and confirmation that source
  pixels are absent from the output mask.
- Image-operation fallback tests covering capable primary execution, text-only
  orchestration with helper execution, disabled fallback, configured pins,
  unknown handles and cross-session handle rejection.
- Metrics tests covering variants and image/MP quantities.

### Grasshopper component tests

- Component layout stability within a major-version line and explicit migration
  behavior for the approved dimension-input removal.
- Persistence round-trips for `GH_AIImageSettings` and `GH_VersatileImage`.
- Data-tree branch alignment for prompt/base/settings/references.
- Thin wrappers produce the same core request shape with different operation
  defaults.
- Upgraded `AI Text To Image` keeps its GUID. Transitional minor releases retain
  legacy dimension input positions; the major migration verifies old definitions
  still load, emits clear migration warnings and intentionally does not preserve
  wires connected to physically removed dimension inputs.

### Rhino-dependent validation

Use test components rather than Rhino-dependent unit tests. Validate manually
on Windows Rhino:

1. open a simple architectural massing model;
2. query an existing viewport with native `Query Viewports`, frame another view
   with native `Model View`/`Zoom Extents`, and wire both into
   `Rhino View Capture`;
3. verify exact capture dimensions, metadata, correct display modes and complete
   restoration/cleanup of temporary or projection-modified Rhino view state;
4. run `AI TextImage To Image Edit` with a style reference;
5. draw a mask in `Image Mask Editor` over the captured viewport image and
   run `AI TextImage To Image Inpaint` with it;
6. generate four variants, compare them, select one through native Grasshopper
   list operations and upscale it;
7. verify outputs are valid `VersatileImage` objects with aligned metadata.

---

## 12. Open decisions

1. How much provenance belongs inside `VersatileImage` versus component
   `Metadata` outputs or external serialization. Recommended first step:
   aligned metadata output plus lightweight tool asset handles; asset-native
   provenance can follow once cache-backed image storage exists.
2. Exact codec representation for semantic negative-prompt and reference-image
   payload content. Requirement: both must be distinguishable from positive
   prompt text/base images and survive persistence/fingerprinting. Choose the
   smallest backward-compatible representation during PR 2 after reviewing
   interaction codec behavior.
3. Whether explicit `Reference Roles` inputs are needed in addition to generic
   references and preset-inferred roles. Recommended: omit them initially and
   add the parallel optional input only if real provider capability or user
   workflows prove the need.
4. Whether fallback provider pins are per operation (`image_inpaint`,
   `image_expand`, …) or one image-operation family pin. Recommended: start with
   one family pin to avoid settings complexity, while retaining per-operation
   feature validation.

---

## 13. External references

- [BFL FLUX.2 image editing](https://docs.bfl.ml/flux_2/flux2_image_editing)
- [BFL endpoint reference](https://github.com/black-forest-labs/skills/blob/HEAD/skills/bfl-api/references/endpoints.md)
- [Grasshopper `ModelView` API](https://developer.rhino3d.com/api/grasshopper/html/T_Grasshopper_Rhinoceros_Display_ModelView.htm)
- [Grasshopper `ModelViewport` API](https://developer.rhino3d.com/api/grasshopper/html/T_Grasshopper_Rhinoceros_Display_ModelViewport.htm)
- [Grasshopper `ModelDisplayMode` API](https://developer.rhino3d.com/api/grasshopper/html/T_Grasshopper_Rhinoceros_Display_ModelDisplayMode.htm)
- [Native Grasshopper view component schemas](https://grasshopperdocs.com/components/grasshopperrhino/modelView.html)
- [RhinoCommon `DisplayPipeline.DrawToBitmap`](https://developer.rhino3d.com/api/rhinocommon/type/rhino.display.displaypipeline/drawtobitmap.md)
- [RhinoCommon `ViewCaptureSettings`](https://developer.rhino3d.com/api/rhinocommon/type/rhino.display.viewcapturesettings/)
- [McNeel discussion: custom `RhinoViewport` bitmap capture limitations](https://discourse.mcneel.com/t/drawtobitmap-with-my-own-created-rhinoviewport-c-rhinocommon/38831)
- [OpenAI image generation guide](https://developers.openai.com/api/docs/guides/image-generation)
- [Gemini image generation documentation](https://aistudio.google.com/docs/image-generation)
- [Runware masked-edit concepts](https://runware.ai/docs/models/bfl-flux-3-1-image/guides/masked-edits)
- [Adobe Firefly APIs](https://developer.adobe.com/firefly-services/docs/firefly-api/)
