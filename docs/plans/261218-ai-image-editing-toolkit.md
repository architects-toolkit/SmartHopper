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
variants or result provenance.

**Goal:** make Grasshopper a node-based, non-destructive AI image-editing
environment. The Grasshopper graph itself becomes the edit stack: Rhino captures,
references, masks, AI operations, critique, refinement, upscaling and export are
explicit nodes connected by `VersatileImage` wires.

**Product invariant:** the design must preserve SmartHopper's composable
*format-to-AI plus AI-to-format* schema. `Img2AI` packages image inputs, output
adapters such as `AI2Img` consume AI input payloads, and direct `AI Image *`
components provide convenient prompt/base-image inputs. All three surfaces use
one shared image-generation execution core rather than separate provider logic.

---

## 1. Approved component schema

The central idea is an **Image Settings input that carries the image-operation
contract**. Prompt and base image stay primary inputs because they are the common
case; advanced behavior travels in one typed settings object.

```text
                ┌──────────────────────┐
Prompt ────────►│                      │
Base Image ────►│  AI Image Generate   ├──► Images (VersatileImage tree)
Image Settings ►│                      ├──► Metadata (JSON tree)
                └──────────────────────┘
                           ▲
                           │
                ┌──────────┴───────────┐
                │  AI Image Settings   │
                └──────────────────────┘
                           ▲
              operation, references, mask,
              output controls, seeds, fidelity
```

The same execution core is used by:

1. **`AI Image Generate`** — canonical direct component with `Prompt`,
   `Base Image` and optional `Image Settings` inputs.
2. **`AI to Image` / `AI2Img`** — output adapter preserving the standard
   `Input >` payload contract. It extracts prompt and image interactions from
   the merged payload, then forwards them to the same execution core. It also
   accepts the same optional `Image Settings` object.
3. **Thin operation wrappers** — components such as `AI Image Inpaint`,
   `AI Image Expand`, `AI Image Variations` and `AI Image Background Replace`.
   These are preset interfaces over the same base execution path. They set or
   constrain the operation in `AIImageSettings`; they must not duplicate
   provider-specific encoding, polling, result extraction, metrics or error
   handling.

### Relationship to format-to-AI / AI-to-format

The composable schema remains intact:

```text
Text2AI ──╮
          ├──► Input > ──► AI2Img ──► VersatileImage tree
Img2AI ───╯
```

`AI2Img` is still the format-output adapter: arbitrary format adapters package
content for AI, and `AI2Img` converts the AI response back into the image
format. `AI Image Generate` is the direct convenience surface for the common
case where the user already has a prompt and a base image on the canvas. Both
are presentations of the same runner, so neither can drift into a separate
provider implementation.

`Image Settings` is intentionally not merged into `Input >`: it configures the
operation rather than representing user content. It travels as a separate typed
settings wire, just as execution configuration travels separately through the
existing AI Settings wire.

### Naming rule

User-facing components that work with AI imaging use the **`AI Image` prefix**.
Examples:

- `AI Image Settings`
- `AI Image Reference`
- `AI Image Mask`
- `AI Image Generate`
- `AI Image Edit`
- `AI Image Inpaint`
- `AI Image Expand`
- `AI Image Variations`
- `AI Image Background Replace`
- `AI Image Upscale`
- `AI Image Relight`
- `AI Image Material Transfer`

Existing released names such as `AI Text To Image`, `AI Image To Text` and
`AI2Img` remain for compatibility. New implementation work should not add more
inconsistent abbreviations. Internal AI tool names may stay lowercase snake_case
(`image_generate`, `image_inpaint`) because tool names are model-facing API
identifiers rather than component display names.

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
├── NegativePrompt
├── References[]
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

`AIImageSettings` should be serializable and canonically fingerprintable so
result reuse, batching and persistent component state treat two identical image
requests as identical.

### 2.2 Typed image resources, references and masks

`AIInteractionImage` currently mixes at least three meanings: generated result,
vision input and image-generation request. Do not keep overloading it for edit
semantics.

Add a small provider-neutral media resource layer:

```text
AIImageResource
├── Url or inline bytes/base64
├── MimeType
├── Width / Height when known
├── ContentHash when materialized
└── SourceDescription
```

References are typed:

```text
AIImageReference
├── Image: AIImageResource
├── Role: Geometry | Composition | Style | Material | ColorPalette |
│         Object | Depth | Normal | Edge | Other
├── Weight?
└── Label?
```

Masks are first-class:

```text
AIImageMask
├── Image: AIImageResource
├── Invert
├── Feather
└── ExpandOrContract
```

This structure matters because prompt text cannot reliably communicate which of
several input images is the geometry source, which is a style reference and
which is a mask. Providers without native support for a role or mask must either
map it explicitly or return an actionable unsupported-feature diagnostic. They
must not silently pretend it was honored.

`VersatileImage` remains the Grasshopper-facing transport type. Conversion
between `VersatileImage` and `AIImageResource` belongs in Core/Infrastructure,
not in ProviderSdk, because ProviderSdk should not depend on Grasshopper or
`System.Drawing` concepts.

### 2.3 One execution core, multiple surfaces

Introduce one shared execution path, conceptually `AIImageOperationRunner`,
owned by Infrastructure. It receives:

- prompt text
- optional base image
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

- the model-facing `image_generate` AI tool;
- compatibility behavior behind `text2img` where appropriate;
- `AI Image Generate`;
- `AI2Img`;
- every thin `AI Image *` operation wrapper;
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
- layer/segmentation output support;
- asynchronous-job requirement;
- regional endpoint or zero-retention availability.

Unknown feature support is not confirmed support. If a user explicitly requests
an unsupported mask/reference/operation, the runner fails with a clear message
before incurring provider cost.

### 2.5 Image results and provenance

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
serializing large base64 payloads into `.gh` files. This is a migration target,
not a prerequisite for the first usable edit workflow.

---

## 3. Grasshopper component family

### 3.1 Contract construction components

#### `AI Image Reference`

Bundles one `VersatileImage` with role, optional weight and label. Outputs a
typed reference object or tree branch for `AI Image Settings`.

#### `AI Image Mask`

Bundles one mask image with invert, feather and expand/contract controls.
Outputs a typed mask object.

#### `AI Image Settings`

Bundles the complete operation contract:

- operation;
- references tree;
- mask;
- negative prompt;
- output size/aspect/format/background/variant count;
- seed/control values;
- typed operation controls such as strength, fidelity, guidance and steps.

It outputs one `GH_AIImageSettings` object. This component is the image-domain
counterpart of the existing AI Settings component, not a replacement for it.

### 3.2 Canonical generation/edit component

#### `AI Image Generate`

Main inputs:

- `Prompt` — primary user instruction;
- `Base Image` — optional for generation, required for edit-like operations;
- `Image Settings` — optional contract object;
- existing provider/model/settings/run controls inherited from the AI component
  base classes.

Main outputs:

- `Images` — `VersatileImage` tree;
- `Metadata` — JSON tree aligned with image branches;
- `Revised Prompt` where available;
- diagnostics through the standard runtime-message/metrics system.

Operation semantics come from `Image Settings`. If no operation is specified:

- no base image → `Generate`;
- base image present → `Edit`.

Thin wrappers may override those defaults.

### 3.3 Output adapter integration

`AI2Img` must stop discarding image interactions. It should extract ordered
prompt/image content from the merged `Input >` payload and pass it into the same
runner. Its existing wire contract stays compatible:

- `Input >` remains the canonical AI-input connection;
- `Image Settings` is appended as optional and must not shift existing wire
  order;
- existing `Size` and `Aspect Ratio` inputs continue to work as compatibility
  conveniences, mapped into `AIImageSettings.Output` when no explicit settings
  object overrides them.

If preserving legacy behavior and correct editing behavior conflict, correct
editing wins, but the migration must be documented in the changelog.

### 3.4 Thin operation wrappers

Initial wrapper set:

| Component | Fixed/default operation | Required structured input |
|---|---|---|
| `AI Image Edit` | Edit | base image |
| `AI Image Inpaint` | Inpaint | base image + mask |
| `AI Image Expand` | Expand | base image + target canvas/aspect |
| `AI Image Variations` | Variation | base image |
| `AI Image Background Replace` | BackgroundReplace | base image; optional background reference |
| `AI Image Remove Background` | RemoveBackground | base image |
| `AI Image Upscale` | Upscale | base image |
| `AI Image Relight` | Relight | base image |
| `AI Image Material Transfer` | MaterialTransfer | base image + material reference |

These are thin presets over the same component base/worker. They exist because
they are discoverable and self-explanatory for end users, not because each one
has a distinct provider implementation.

---

## 4. Deterministic local imaging utilities

AI calls should not perform operations that are exact locally. Add a small local
imaging toolkit before or alongside the AI wrappers:

- resize/crop/pad/rotate/flip;
- format conversion and compression;
- alpha extraction/compositing;
- mask creation from alpha, color, rectangle or curve boundary;
- mask invert/blur/expand/combine;
- image blend and overlay;
- contact sheet and side-by-side comparison.

These tools improve both cost and precision. For example, Grasshopper can crop
the edit region locally, send a compact base/mask pair, and composite the edited
region back without asking the model to regenerate the whole image.

---

## 5. Rhino render-source workflow

The case-study workflow is the acceptance scenario:

```text
Rhino 3D model
  → controlled Rhino view/render capture
  → AI image generation/editing
  → review/select/refine
  → VersatileImage renders
```

### MVP graph

1. `Viewport To Image` captures the active or named Rhino view.
2. `AI Image Settings` selects `Edit` or a thin wrapper such as
   `AI Image Inpaint`.
3. `AI Image Generate` receives the viewport image as `Base Image`, a prompt,
   optional style/material references and optional mask.
4. `Image Viewer` or export components consume the returned `VersatileImage`
   tree.

### Target graph

1. A render-source settings component defines camera/view, resolution, display
   mode, included layers/objects and background behavior.
2. A Rhino render-source component captures coordinated passes:
   - beauty/base capture;
   - clay or flat composition reference;
   - line/edge-like display reference where possible;
   - object/layer isolation masks where possible;
   - camera/view metadata.
3. Deterministic image utilities prepare masks and crops.
4. `AI Image Generate` or a thin wrapper creates several variants.
5. Vision-capable models critique/compare the outputs against the prompt and
   source image.
6. `AI Image Upscale` refines selected outputs.
7. Export writes images plus provenance metadata.

Rhino API capabilities need verification before promising true depth, normal or
material-ID channels. Object isolation, named views, display modes and repeated
camera setups are already useful even if low-level render buffers are not
available.

---

## 6. Provider strategy

The strategic rule is **three strong backends before broad provider coverage**:
extend Gemini/OpenAI because they already exist, then implement BFL as the
flagship image-editing provider. Aggregators and local inference come after the
contract proves itself.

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

## 7. Delivery batches

Each batch is a meaningful PR. Later batches depend on earlier contracts but can
still be reviewed independently.

### PR 1 — Image-operation contract and wire types

Deliver:

- immutable `AIImageSettings`, reference, mask, output/control records;
- validation and canonical serialization/fingerprinting;
- image feature metadata model in the catalogue layer;
- `GH_AIImageSettings` and Grasshopper parameter/goo support;
- persistence codec and tests.

No provider behavior changes yet.

### PR 2 — Settings construction components and local image primitives

Deliver:

- `AI Image Reference`;
- `AI Image Mask`;
- `AI Image Settings`;
- initial deterministic resize/crop/mask/contact-sheet utilities;
- component layout, persistence and data-tree tests.

### PR 3 — Unified execution core and first editing surface

Deliver:

- Infrastructure `AIImageOperationRunner` or equivalent;
- model-facing unified `image_generate` tool contract;
- canonical `AI Image Generate` component;
- corrected `AI2Img` integration that preserves image interactions;
- Gemini and OpenAI editing adapters;
- compatibility behavior for existing size/aspect inputs;
- explicit unsupported-feature diagnostics.

This is the first user-visible end-to-end editing PR.

### PR 4 — Thin `AI Image *` wrappers

Deliver:

- `AI Image Edit`, `AI Image Inpaint`, `AI Image Expand`,
  `AI Image Variations`, `AI Image Background Replace` and other agreed presets;
- shared preset base class;
- component tests proving they all use the same execution core and differ only
  in defaults/required inputs.

### PR 5 — Black Forest Labs provider

Deliver:

- BFL provider project, settings, authentication and manifest;
- asynchronous submit/poll handling with cancellation;
- model catalogue entries and pricing metadata;
- generation/edit encoding including multi-reference inputs;
- regional endpoint configuration;
- golden encoding/decoding tests without live keys.

### PR 6 — Rhino render-source workflow

Deliver:

- controlled capture settings/components;
- multi-view or repeated-view capture;
- object/layer isolation where supported by RhinoCommon;
- camera/view metadata output;
- case-study example definition and documentation.

### PR 7 — Review, refine and production polish

Deliver:

- `AI Image Critique` / compare/select helpers;
- image gallery or contact-sheet review UX;
- upscale/refine stage;
- export with provenance metadata;
- cost/privacy warnings and user-facing documentation.

---

## 8. Data-tree and compatibility requirements

- Prompt/base-image branches follow the existing `DataTreeProcessor` topology
  conventions rather than custom path loops.
- `Image Settings` may be item, branch-aligned or repeated according to the
  existing processing topology rules; the exact behavior must be documented and
  tested.
- References are naturally tree-shaped. One branch may contain multiple
  references for one generation unit.
- Mask cardinality is explicit: one mask per processing unit unless a provider
  contract later supports multiple masks.
- Existing component GUIDs never change.
- New optional inputs are append-only; no existing wire index may shift.
- Legacy `text2img` remains available. It may internally route through the new
  runner when behavior is compatible, but users must not lose existing saved
  definitions.
- Provider-specific behavior stays inside provider projects. Components never
  branch on provider names.

---

## 9. Security, privacy and cost requirements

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
- Unsupported structured controls fail before provider submission; they never
  produce silent prompt-only approximations presented as exact masks or roles.

---

## 10. Verification strategy

### Unit and golden tests

- `AIImageSettings` serialization round-trip, canonical hash stability and
  validation failures.
- Reference/mask role encoding for every supported provider.
- OpenAI/Gemini/BFL golden request payloads and response decoding without live
  provider keys.
- Feature-matrix tests proving unsupported masks/references fail before calls.
- Metrics tests covering variants and image/MP quantities.

### Grasshopper component tests

- Component layout stability and append-only input migration.
- Persistence round-trips for `GH_AIImageSettings` and `GH_VersatileImage`.
- Data-tree branch alignment for prompt/base/settings/references.
- Thin wrappers produce the same core request shape with different operation
  defaults.

### Rhino-dependent validation

Use test components rather than Rhino-dependent unit tests. Validate manually
on Windows Rhino:

1. open a simple architectural massing model;
2. capture Perspective at 1K;
3. run `AI Image Edit` with a style reference;
4. run `AI Image Inpaint` with a locally generated mask;
5. generate four variants, compare/select one and upscale it;
6. verify outputs are valid `VersatileImage` objects with aligned metadata.

---

## 11. Open decisions

1. Whether `AI Image Generate` is strictly needed as a new canonical component
   or `AI2Img` alone can remain the only generation surface. Recommended: add
   the direct component because prompt/base image are regular end-user inputs,
   while `AI2Img` preserves the composable payload schema.
2. Whether operation-specific model-facing tools (`image_inpaint`,
   `image_expand`, …) should be separately exposed or only presets over one
   `image_generate` tool. Recommended: expose a small set of focused aliases
   only if agent usability measurably improves; all aliases still execute one
   runner.
3. Whether BFL polling remains provider-private or becomes a shared async-job
   primitive. Recommended: use shared polling utilities but keep endpoint
   semantics provider-owned until a second asynchronous provider proves the
   abstraction.
4. Which Rhino render channels are technically feasible without a third-party
   render engine. Verify with RhinoCommon before committing to depth/normal/ID
   outputs.
5. How much provenance belongs inside `VersatileImage` versus sidecar metadata.
   Recommended first step: aligned metadata output; asset-native provenance can
   follow once cache-backed image storage exists.

---

## 12. External references

- [BFL FLUX.2 image editing](https://docs.bfl.ml/flux_2/flux2_image_editing)
- [BFL endpoint reference](https://github.com/black-forest-labs/skills/blob/HEAD/skills/bfl-api/references/endpoints.md)
- [OpenAI image generation guide](https://developers.openai.com/api/docs/guides/image-generation)
- [Gemini image generation documentation](https://aistudio.google.com/docs/image-generation)
- [Runware masked-edit concepts](https://runware.ai/docs/models/bfl-flux-3-1-image/guides/masked-edits)
- [Adobe Firefly APIs](https://developer.adobe.com/firefly-services/docs/firefly-api/)
