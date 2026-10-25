# Changelog

All notable changes to SmartHopper will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

# Changelog

All notable changes to SmartHopper will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

<<<<<<< HEAD
Many thanks to the following contributors to this release:

- [marc-romu](https://github.com/marc-romu)

----

### Added


- **Batch model coverage** — `SupportsBatch`/`BatchPricing` now seeded from official provider batch rate tables across all batch-capable models: Anthropic (all 14 active models at the documented 50%-off token rates), OpenAI (25 models at Batch API rates), Gemini (12 models) and MistralAI (10 models — including `mistral-large-4-0` and its `mistral-large`/`mistral-large-latest`/`mistral-large-4`/`mistral-large-4.0` aliases plus the codestral/mistral embed endpoints). Every batch-capable seed declares its `<model>:batch` alias. Tool-invocation entries (e.g. `tool:web_search`) stay at full price where the discount covers token usage only.
- `AIMetrics.IsBatch` — new nullable flag serialized as `batch` in the metrics JSON, stamped on every batch-decoded metric through the shared `StampBatchMetrics` path; `WithCombined` keeps it only when both sides share it, so a mixed batch/sync aggregate keeps no tier claim. Absent/`false` means non-batch (including metrics serialized before the flag existed).
- Design plan for a unified local-file access consent gate mirroring external-source retrieval approval (`docs/plans/261121-local-file-access-consent.md`).
- Unified local-file access consent (`SmartHopper.Infrastructure.FileSystem`): model-supplied paths now pass a `LocalFileAccess` gate before tools read, write or open them, mirroring the external-source retrieval approval. The prompt offers Allow once / Always allow this file / Always allow this folder / Deny; grants persist per capability in `%APPDATA%/Grasshopper/SmartHopper/local-file-permissions.json` and are managed in Settings > Security > "Local file permissions". Protected locations (credential stores, browser profiles, SmartHopper's own configuration, system folders) are refused outright.

### Security

- security(ci): `model-verification.yml` no longer interpolates the issue-supplied provider/model into a `run:` block — the promote step now receives them via environment variables, the tally step only accepts `[A-Za-z0-9._:/~-]` characters for both values, and the workflow is split into a read-mostly `evaluate` job and a least-privilege `promote` job. This closes a script-injection path where a crafted model name could execute PowerShell with the write-scoped `GITHUB_TOKEN`.
- `file2md`, `img2text` (local `imageUrl`), `gh_put` (`.ghjson` path arguments), `gh_batch_import_results`, `gh_document_save` (explicit target), `gh_document_open` (files not already open, gated as Execute since scripts may run) and `rhino_read_3dm` now require user approval before touching local files.

- Added "Continue with ChatGPT" sign-in to the OpenAI provider through OpenAI's open-source token-sharing flow. Provider settings expose a Connect button that runs a browser PKCE flow through a local loopback listener, validates OpenAI ID tokens (RS256 against the OpenAI JWKS, issuer/audience/expiry/nonce), and stores the resulting grant (access/refresh/ID tokens, client ID, scopes, plan identity) encrypted in the provider settings store. When a ChatGPT grant exists, eligible calls to `/responses` and `/models` use its access token first and automatically fall back once to the configured API key on HTTP 401/403; the provider also works with either credential alone. ChatGPT-authenticated Responses requests enforce the required request shape (`stream: true`, `store: false`, no `max_output_tokens`/`temperature`/`top_p`, `developer` role in place of `system`) and tokens refresh proactively before expiry.
- Added request-scoped credential selection to the Provider SDK: `AIRequestCall.ResolvedCredential`/`ResolvedCredentialTag` carry the chosen credential through preparation, encoding, and execution; `AIProvider.CallApi` applies it as bearer authentication and retries once via the new `GetAuthFallbackCredential` seam when a bearer credential is rejected with HTTP 401/403; `AIProvider.Call` now honors `AIRequestCall.WantsStreaming` by routing through the streaming adapter.
- Added `StatusSettingDescriptorControl` and `LinkSettingDescriptorControl` to `SmartHopper.ProviderSdk` with status refresh rendering in the provider settings page, so providers can surface live connection state and external links in settings.
- Added a remote model catalogue layer (`smarthopper-models/1`): `ModelCatalogueService` in `SmartHopper.ProviderSdk.Catalogue` lazily refreshes model capabilities at startup from `models.smarthopper.xyz/api`, verifies detached ES256 signatures against an embedded public key before parsing, strictly re-validates the wire schema (closed property sets, bounded identifiers, decimal-string pricing, no URL/HTML-capable fields), applies entries over the embedded seed lists without deletions, and persists the verified artefact under `%APPDATA%/Grasshopper/SmartHopper/models-catalogue.*` for offline/long-outage reuse. All failures degrade silently to the embedded seed lists.
- Added `AIModelPricing.Currency` (`USD`/`EUR`) so catalogue-provided EUR pricing is not mislabeled as USD.
- Added chat document tracking to WebChat. The chat now records an "Active document" card when it opens, a "Switched to <document>" card when the active document changes, and a deterministic "Canvas changed since the last AI response" summary (components added/removed/modified, input modifiers changed, connections added/removed) with the GhPatch inlined when small or a `gh_get` hint when large. Pivots, runtime messages, selection and metadata are ignored. The cards are persisted in history, replayed in the UI, and sent to the model as user-side text. Baselines are stored under `%APPDATA%/Grasshopper/SmartHopper/ChatCanvasBaselines`.
- Added `AIInteractionDocumentEvent`, `IAIModelProjectedInteraction`, and `InteractionModelProjection` to the Provider SDK so special interactions can keep their own type in history while providers encode them as user text.
- Added Grasshopper document tools: `gh_document_list` (open documents with `documentId`, name, path, active/modified flags and object count), `gh_document_switch` (ViewControl), `gh_document_new` (blank document) and `gh_document_open` (open a `.gh`/`.ghx` from an absolute path, or activate it if already open). `gh_get` and `gh_document_save` accept an optional `documentId` to read or save a document that is not active, without switching the canvas.
- Added a "Visit Website" item to the SmartHopper Grasshopper menu that opens https://smarthopper.xyz, placed just above "About".
- Added an agentic WebChat planning flow through the Chat-only `plan_propose` tool. Proposed multi-step plans pause in an interactive chat card until approved or rejected; plan approval never pre-approves later canvas edits.
- Added a Chat-only `plan_tasks` tool that renders a live task plan card in WebChat. The model sends the complete task list on every call, tasks show as pending, in progress, or completed, and a progress indicator updates in place per plan ID through the new `ITaskPlanPresenter` invocation seam.
- Added invocation-scoped `ConsentGate`, explicit `AIToolSurface` exposure controls, and `AIMutatingTool` metadata so WebChat, MCP, direct AITool calls, and Grasshopper components share one-call mutation consent without requiring a `ConversationSession`.
- Added automatic Grasshopper undo coordination around every `AIMutatingTool`: operation-specific undo actions are verified and multiple records from one tool call are merged into one Ctrl+Z step.
- Added document-staged visual review for structural AI canvas changes. `gh_put`, `gh_remove`, `gh_clear`, `gh_connect`, `gh_disconnect`, `gh_move`, `gh_group`, and `gh_group_selected` now paint proposed additions, modifications, removals, wires, target positions, and groups over the actual Grasshopper canvas and apply only user-accepted changes.
- Added reusable `CanvasChangeReviewSession`, `CanvasChangeReviewService`, `CanvasChangePreviewOverlay`, and Eto review dialog infrastructure in `SmartHopper.Core.Grasshopper`.
- Pull request descriptions and titles are now drafted automatically, with a deterministic fallback when AI is unavailable and no overwriting of descriptions written by a person.
- Added `AIBody.WithReplaced` extension for replacing a specific interaction by reference in an immutable body.
- Added `AITool.GetRequiredParameters()` helper to parse required parameter names from a tool's JSON schema.
- Added `ProviderTestComponentBase` to `SmartHopper.Components.Test/Providers` and converted all ~43 `Test{Provider}{Feature}Component` classes to inherit from it. The base centralizes common setup/teardown (provider selection, `RunOnlyOnInputChanges`, category/exposure) while each component remains an independent per-provider test runner.
- Added nested mutable `Builder` classes to `AIInteractionText` and `AIBody` for streaming aggregation and body construction. Builders accumulate local state and emit immutable snapshots via `Build()`.
- Added `ProviderTrustPolicy` in `SmartHopper.ProviderSdk.AICall.Validation` to centralize provider integrity/trust decisions. `AIRequestCall.IsValid()` and `AIRequestCall.Exec()` now use this policy to block, warn, or allow provider calls based on the configured `ProviderIntegrityCheckMode` (Soft/Hard/Strict) instead of only emitting validation messages.
- Added automatic `version:` labeling for pull requests and issues. `pr-milestone.yml` now delegates to the `milestone/assign-pr` action; `milestone/assign-pr`, `github-issue-label-version-from-template.yml`, and `create-version-label` all use the shared `versioning/normalize-version` action to produce a milestone-aligned `version:` label (e.g. `version: 2.0.0-alpha` for `2.0.0-dev.260901`), creating the label if it does not exist.
- Added `TestProviderHttpClientFactory`, `FakeAIProvider`, `FakeProviderModels`, and `FakeProviderRegistryHost` to `SmartHopper.ProviderSdk.Tests/TestHelpers` to support deterministic, network-free provider contract/round-trip tests.
- Added `AIProviderCallTests` in `SmartHopper.ProviderSdk.Tests/AIProviders` covering text and tool-call round-trips, authorization header propagation, request encoding, and provider error handling using an in-memory HTTP fake.
- Added `SelectionContextProvider` and `ViewportContextProvider` in `SmartHopper.Core/AIContext`, registered by default through `AIContextBootstrapper`. WebChat now includes `selection` and `viewport` in its default context filter.
- Added MCP `resources/list`, `resources/read`, `prompts/list`, and `prompts/get` support in `SmartHopper.Infrastructure/Mcp/JsonRpcDispatcher`. Added `McpResource`, `McpPrompt`, `IMcpResourceProvider`, `IMcpPromptProvider`, `EmbeddedMcpResourceLoader`, `StaticMcpResourceProvider`, and `StaticMcpPromptProvider`. Resource and prompt content is now compiled into the assembly from embedded `.md` files under `src/SmartHopper.Infrastructure/Resources/Mcp/` and linked from the existing GhJSON spec snapshot; `docs:///tool-help/{toolName}` still delegates to the `smarthopper_tool_help` AITool.
- Added a shared `AgentKnowledgeCatalog` with embedded Grasshopper foundations, data-tree, definition-design, geometry, debugging, performance, scripting, tool-strategy, provider, research, and source-policy references. Added MCP `definition-builder` and `performance-reviewer` prompts.
- Added read-only `canvas_screenshot` and `viewport_screenshot` AITools with bounded base64 PNG output, UI-thread capture, MCP exposure, and `Canvas To Image` / `Viewport To Image` stateful Grasshopper components that preserve `VersatileImage` outputs between trigger runs.
- Added `OutputAdapterTreeGatheringTestComponent` to `SmartHopper.Components.Test/OutputAdapters`, a canvas test that validates `AIOutputAdapterBase` typed-tree gathering, per-branch option alignment, and verbatim non-tree input injection without issuing a provider request.
- Added `OpenAICompatibleAudioCodec` in `SmartHopper.ProviderSdk.AICall.Core.Interactions`, a shared codec for OpenAI-compatible chat audio: `input_audio` content parts from `AIInteractionAudio` (in-memory bytes or file paths, with MIME/extension-to-format mapping), `modalities`/`audio` output parameters with `voice` and `format` extras, and `message.audio` response decoding with transcript fallback. OpenAI now routes `AudioInput`/`AudioOutput` requests to Chat Completions (the only endpoint that carries audio payloads) and serializes audio interactions; OpenRouter does the same on its `/chat/completions` path, so `Audio2Text`/`Text2Audio` requests actually transport audio instead of silently dropping it.
- Added an opt-in `Bypass Edition Validation` (`BV`) input to the `SmartHopper MCP Server` component. When enabled on the component that owns the running server, canvas mutations requested through that MCP server are approved without showing the review dialog; undo recording and canvas protection are unaffected. Defaults to `false`.
- Added an opt-in `Allow View Control` (`AV`) input to the `SmartHopper MCP Server` component, backed by `McpServerOptions.AllowViewControl`. When false (default), tools in the `ViewControl` category (`canvas_view`) are omitted from `tools/list` and rejected by `tools/call`; an explicit `EnabledTools` allow-list still overrides the filter.
- Added the `gh_set_value` AI tool to set values on existing canvas objects in place without recreating them: panel and scribble text, boolean toggles, number sliders (range-clamped), value list selections (by index, name, or item value), standalone persistent parameters, and component input parameters via the `param` argument. Mutations run on the Grasshopper UI thread, are refused while a solution is in progress, record undo, and re-schedule the downstream solution. Added `TestGhSetValueComponent` to `SmartHopper.Components.Test`.
- Added the `gh_run` AI tool to re-run components through the normal lock transition: each target is disabled then re-enabled on the Grasshopper UI thread so the solution is scheduled by Grasshopper itself, avoiding direct expiration during an active solve. Calls are refused while a solution is in progress and locked objects are skipped. Added `TestGhRunComponent` to `SmartHopper.Components.Test`.
- Added `McpToolCallCache`, a ~10-minute in-memory idempotency cache. Mutating `tools/call` invocations accept an optional `requestId` argument; a retry of the same tool name + requestId returns the cached result without re-executing the tool.
- Added read-only `canvas_view` AITool that repositions the Grasshopper canvas viewport without mutating the document. Supports `zoomExtents`, `frameGuids`, `setZoom`, and `setCenter` actions and returns the resulting zoom, center, and visible region.
- Added read-only `canvas_hi-res_screenshot` AITool (`Vision`) that renders a canvas region to a high-resolution PNG independently of the visible viewport, using Grasshopper's hi-res tile renderer. Supports `scope` (`document`/`selection`/`guids`/`bounds`), `padding`, `scale` (default 2.0), `background` (`transparent`/`white`/`canvas`/hex), and `savePath`. Output size is bounded by a 2 GiB hard cap on the composited bitmap that tightens automatically under memory pressure. Intended for publishing/printing rather than agent vision.
- Added mutating `gh_select` AITool that updates the Grasshopper canvas selection (`set`, `add`, `remove`, `clear`) through the standard consent review. Protected components are never added to the selection.
- `canvas_screenshot` and `viewport_screenshot` now accept an optional `savePath` argument that also writes the PNG to disk, and their MCP responses are emitted as a native `image` content block plus a `text` metadata block.
- `gh_get` and its wrapper variants now accept an optional `detail` argument (`summary` | `full`, default `full`). `summary` omits `ghjson` and `serializationQuality` and returns a compact per-component projection with `instanceGuid`, `name`, `nickName`, `pivot`, and live `bounds`.
- MCP `tools/call` argument-validation errors now include the called tool's `expectedSchema` in the error payload instead of leaving clients to refetch `tools/list`.
- Added image support to tool results. `AIInteractionToolResult` now carries a `Images` list (`ToolResultImage` records) populated by `ToolResultMediaExtractor` at session-persist time: the `imageBase64` payload is removed from the result JSON (replaced by an `imageAttached` marker plus size metadata) so providers never receive base64 as text, and WebChat renders the image inside the tool-result bubble. Tools declare intent with `"imageAudience": "model" | "display"`; provider codecs emit model-bound images natively where possible (Anthropic `tool_result` image blocks, OpenAI Responses `input_image` items, Gemini `inline_data` parts) or as a trailing user-role image message on OpenAI-compatible chat APIs (OpenAI, MistralAI, OpenRouter). `canvas_screenshot` and `viewport_screenshot` declare `model` so vision models actually see the screenshot; `canvas_hi-res_screenshot` declares `display`.
- Added `OpenAICompatibleImageCodec` in `SmartHopper.ProviderSdk.AICall.Core.Interactions`, a shared codec that encodes `ToolResultImage` payloads as OpenAI-compatible `image_url` content parts and user messages.
- Added image attachments to WebChat. A new attach button opens a native file picker; selected images (PNG/JPEG/GIF/WebP/BMP, magic-byte validated, ≤15 MB, ≤4 per message) show as removable thumbnail chips and are sent as user-role `AIInteractionImage` interactions alongside the text. The button is disabled when the selected model is known to lack `ImageInput` capability.
- Added `AIReturn.AttachUsageMetrics` in `SmartHopper.ProviderSdk`, a shared helper that attaches a call's `AIMetrics` to the last interaction of a return body. It is a no-op when the body already reports usage, so streaming adapters can call it unconditionally at finalization without double counting.
- Added `AutonomyUsage.TokensEstimated`, which flags when the reported token total includes heuristic estimates for calls where the provider did not report usage; WebChat renders the counter with a `~` prefix in that case.
- `AIBodyExtensions.EstimateTokensFromInteractions` is now public so session-level accounting can reuse the heuristic token estimate.
- Added a read-only `canvas_point` AITool (`ViewControl`) that pans and zooms the Grasshopper viewport to component instance GUIDs and/or a world-space region and draws a transient border highlight for 8 seconds via the new `CanvasPointerService` post-paint overlay. WebChat renders a card with the tool's message and a "Show on canvas" button that replays the pan/zoom/highlight through the `CanvasPointerBridge` Core→Core.Grasshopper handler; requests are kept in a bounded registry keyed by pointer id.
- Added a Chat-only `ask_user` AITool (`Planning`) that lets the model ask a blocking question mid-run with 2–4 predefined answer options; the WebChat card always adds a free-text field and only resolves on an answer or run cancellation, through the new `IUserQuestionPresenter` invocation seam.
- Added suggested follow-up prompt chips to WebChat. After each completed turn a `SuggestedPromptsSpecialTurn` runs on the session's current model against a bounded digest of the last ~8 meaningful interactions, gated on `AICapability.Text2Json` and a `{"suggestions": [...], "maxItems": 3}` JSON output schema (new `SpecialTurnConfig.OverrideJsonOutputSchema`). The turn is non-streaming, tool-less, and `Ephemeral` so suggestions never enter history; a tolerant parser yields 0–3 chips that fill the input field without sending. Controlled by the new `EnableSuggestedPrompts` Canvas Assistant setting (default on).
- Added a persistent task-plan panel to WebChat docked under the autonomy overlay in a shared `#hud` column. The active `plan_tasks` plan renders there with goal, completed/total count, progress bar, and per-task pending/in-progress/completed status, keeping its final state until replaced or the chat is reset.
- Added a live "Extend limits" row to the WebChat autonomy overlay. Clicking it navigates `sh://event?type=extend_autonomy`, which calls the new `ConversationSession.ExtendAutonomyLimits()`: each call adds half of the configured `MaxAutonomousTime` and `MaxAutonomousTokens` on top of the effective budgets (accumulated via `Interlocked`-backed counters so the turn loop sees them at the next budget check). The row is hidden for unbounded runs and the button is disabled once the run ends or a budget is already exhausted.
- Added local file path support to the `img2text` AI tool. When `imageUrl` resolves to an existing file on disk (absolute path or `file://` URI), the image is loaded and sent as base64 instead of passing an unfetchable `file://` URI to remote providers; MIME type is inferred from the file extension.
- `gh_get` and its wrapper variants now accept a `nameFilter` parameter (case-insensitive substring match against `Name` or `NickName`), an `includeRuntimeMessages` flag, and a `fields` projection list for `detail: 'summary'`. Supported projection fields: `instanceGuid` (always emitted), `name`, `nickName`, `pivot`, `bounds`, `selected`, `locked`, `previewOn`, `category`, `subcategory`, `messages`, `runtimeData`, and `internalizedData`. The data projections reuse the GhJSON serializer's compact per-parameter form (only parameters that actually carry data, keyed by nickname) instead of dumping raw data trees.
- Added a "Refresh Model Catalogue" item to the SmartHopper Grasshopper menu (between "Refresh Providers" and "Verify Providers Hash") that opens a dedicated dialog: it streams the catalogue service's progress log (`RefreshLog` event), then reports the applied source — remote, verified local cache, or built-in seed tables — plus descriptive errors.
- Catalogue refresh now verifies the discovery manifest too: when the server provides `manifest.sig`, the detached ES256 signature is checked against trusted keys before `latest_version`/`key_id`/artefact paths are trusted — an invalid signature fails closed; a missing one is tolerated during rollout (the manifest then acts as an unauthenticated hint and the catalogue signature still gates what is applied).
- Added a persisted anti-downgrade floor (`models-catalogue.floor`): the highest accepted `catalogue_version` is ratcheted on disk, so a replayed older-but-genuine release is rejected even after the cached artefact is deleted or corrupted. The floor never moves down and is restored from the verified cache when its file is lost.
- Added opt-in LAN access to the MCP server via a new `Allow External Connections` (`AX`) component input (`McpServerOptions.AllowExternalConnections`, default off). When enabled the server binds all IPv4 interfaces (`0.0.0.0`) and the component's `Url` output reports the LAN-reachable `http://<machine-ip>:<port>/mcp` — the OS may prompt for firewall permission on first use. The server refuses to start without a bearer token, so unauthenticated remote access is impossible, and the `Host`-header guard then requires the request to name this machine (loopback, `localhost`, hostname, or one of its own interface IPs).
- Added `SettingOption` so settings dropdowns can separate readable labels from stored values.
- Added `SettingDescriptor.IsHidden` for settings that remain stored and encrypted according to `IsSecret` but are never shown in provider settings UI and are preserved when visible settings are saved.
- Added `IAIProvider.AuthenticationErrorMessage` and the default `AIProvider.AuthenticationErrorMessage` property, plus `ClassifyHttpError(..., IAIProvider)`. A trimmed plain-text message of 1-300 characters with no control or Unicode format characters, URL markers, email addresses, or domain names replaces the server body on HTTP 401; providers implementing `IAIProvider` directly must add the property.

||||||| parent of 30903587 (feat(openai): Continue with ChatGPT sign-in alongside API key)
=======
### Added

- **Continue with ChatGPT** sign-in for the OpenAI provider through OpenAI's open-source token-sharing flow: provider settings expose a Connect button that runs a browser PKCE flow through a local loopback listener, validates OpenAI ID tokens, and stores the grant encrypted in the provider settings store. Either credential alone configures the provider; when both exist the ChatGPT token is used first on eligible `/responses` and `/models` calls with a single API-key fallback on HTTP 401/403. Backed by request-scoped credential selection in the Provider SDK and new status/link settings controls.

>>>>>>> 30903587 (feat(openai): Continue with ChatGPT sign-in alongside API key)
### Changed

- Provider-model generation now prioritizes machine-readable provider-catalog metadata for capabilities, context limits, creation dates and Gemini streaming support, while OpenRouter remains the fallback/enrichment source for missing facts such as pricing. Sorting hints no longer overwrite seeded release dates, unknown streaming support is no longer guessed as `true`, and generator validation treats missing context/release/token-pricing metadata as blocking for newly seeded chat models while reporting pre-existing gaps as validation warnings. The PR model check now diffs each provider file against the base branch (`-BaseFile`) so models added by a PR are held to the same strict bar as freshly generated seeds.
- Screenshot tools' `savePath` now writes relative names inside the `Screenshots` export folder without overwriting; absolute paths require Write approval and must end in `.png`.
- Live log echo to Rhino's command line now defaults to the **Error** level (was Info).
- Provider integrity check now defaults to **Hard** mode (was Soft) — blocks altered and unknown providers while remaining permissive when hash servers are offline.
- Mistral provider `reasoning_effort` is now normalized per model instead of globally to `none`/`high`: Mistral Large 4 accepts `low`, `medium` and `high` (a legacy `none` is mapped to `low`, which Mistral documents as the migration path since `none` is rejected with HTTP 400); Z.ai GLM 5.3 accepts `low`, `high` and `max`; other reasoning-capable Mistral models keep `none`/`high`. The parameter is also omitted on registered models that do not support reasoning.
- The provider **Max Tokens** setting now accepts `0` to mean *unlimited* — the numeric field's minimum is 0 and its description explains the value. When unlimited, providers omit the token cap from the request body (`max_tokens`/`max_completion_tokens`/`max_output_tokens`/`maxOutputTokens`) so the API can generate up to the model limit. Anthropic remains ≥1 because its Messages API requires `max_tokens`; a request-level `0` there degrades to the configured setting instead of emitting a literal `0`. The same convention applies per-request: wiring `0` into the **AI Settings** component's `Max Tokens` input now requests unlimited (previously treated as "use provider default"; leaving the input disconnected still does). Gemini's provider setting is also wired into request encoding for the first time — it previously read only the per-request parameter, so a configured value was ignored.
- Cost estimation now strictly separates pricing tiers: `AICostCalculator` prices batch-flagged metrics (`AIMetrics.IsBatch`) exclusively off `AIModelCapabilities.BatchPricing` and every other call exclusively off `Pricing` — the two tiers never mix, and a batch call on a model without published batch rates yields an empty estimate instead of silently billing regular prices. Previously `BatchPricing` was parsed but never consumed, so every batch call was estimated at standard rates (~2× the real discounted rate on Anthropic/OpenAI/Gemini/Mistral batch APIs).

### Fixed

- Chat outgoing-message queue controls now work while a turn is processing: the queue row's "Send now" button promotes the message to the head and sends it immediately (interrupting the live turn, which resumes with it on settle), Enter on an empty composer sends the queue head, and Ctrl/Cmd+Enter with text jumps the queue and sends now via a `now=1` send event.
- Chat processing UI state no longer collapses mid-turn: queue sends, autonomy-limit extension and turn-settled notifications previously raced a stale `setProcessing(false)` that flipped the composer back to Send and hid Stop while a turn was still live. Turn-end pushes are now drain-time-evaluated (`PushTurnSettledUiState`), emitting the current engaged/idle truth instead of the state captured when the event fired.
- **File To Markdown** and **File To AI Input** no longer collapse every `file2md` tool failure into a generic "returned no result" warning — the tool's diagnostic messages (e.g. a file locked by another process) are surfaced on the component with their own severity, matching the AI File To Markdown behavior.
- Batch progress label on AI components now reads `Batch N/M...` (parentheses removed).
- Batch item errors whose `response.body` arrives as a JSON-encoded string (Mistral's error output, e.g. `{"object":"error","message":…}`) now surface the provider's actual error message instead of a bare `HTTP NNN`; non-JSON string bodies are surfaced as their raw text. Fixed in the shared `AIBatchResultParser` and in the MistralAI and OpenAI batch parsers.
- The MistralAI seed table now resolves `mistral-large` and `mistral-large-latest` to `mistral-large-4-0` instead of `mistral-large-2512`, matching the rolling aliases' current upstream target (Mistral Large 4); the 2512 snapshot keeps `mistral-large-veteran-2512` and `mistral-large-2512:batch`.
- `SmartHopper.Providers.Test` no longer leaks into generated docs: the DEV.md provider-table and model-verification-template generators now skip the test-harness project explicitly, and both CI trigger path filters exclude `src/SmartHopper.Providers.Test/**` so test-only pushes no longer run the doc-regeneration workflows.
- Seed pricing corrected against official rate tables: `mistral-large-4-0` moved to the current Mistral rates ($0.70 input / $0.07 cached / $2.10 output per M tokens, batch at the documented 50% — the seed carried a stale intermediate list price), `gpt-5-codex` standard pricing corrected to $1.25/$10/$0.125 (it carried the batch rate as its regular price), `gemma-4-31b-it` pricing removed entirely (free of charge on the Gemini API — the values were OpenRouter-imported), `mistral-medium-2604` gained its `cache_read` rate, and `codestral-embed`/`mistral-embed-2312`/`zai-glm-5-3`/`zai-glm-5-3-flash` gained their missing regular pricing.
- Fabricated batch metadata removed where no official batch API exists: the deprecated DeepSeek entries (`deepseek-v4-flash-vision-exp`, `deepseek-v4.1-flash` — DeepSeek offers off-peak discounts, not a batch API) and `gpt-3.5-turbo-16k` (no Batch API variant; the distinct legacy SKU is not covered by `gpt-3.5-turbo`'s batch eligibility).
- DEV.md AI-tools table resynchronized with the registered tools: removed 11 stale rows for the retired `gh_get_*` specialized variants (subsumed by `gh_get` filters) and added the 11 missing entries (`gh_set_value`, `gh_edit_datatree`, `gh_select`, `gh_run`, `gh_apply_changes`, `gh_batch_import_results`, `search_tools` and the four subagent tools).
- Provider integrity findings no longer lock users out of Settings: `SettingsDialog` used to run a synchronous provider refresh inside its constructor, so a modal integrity report could appear before the dialog ever opened and — once dismissed — leave Settings unreachable, the very place needed to switch the mode back to Soft. Settings now reads the already-discovered provider state instead (mid-session rescans stay on the explicit `SmartHopper → Refresh Providers` menu item), the integrity report gains an **Open Settings** button that deep-links to the Security tab through a new Infrastructure-owned `SettingsLauncher` callback registered by the Menu layer, and the report is shown at most once per unchanged findings set via `ProviderIntegrityReportGate` signature deduplication — a changed set reports again, a clean scan re-arms it.
- The canvas assistant no longer fails silently when no provider can be resolved: `StyledMessageDialog` now marshals modal display to Rhino's UI thread (`RhinoApp.InvokeRequired`/`InvokeAndWait`), so error dialogs shown from background tasks actually appear. When providers were blocked by the integrity check, the assistant error now explains the block and offers to open Settings on the Security tab.
- Settings no longer fails to open when every provider is blocked (e.g. Hard integrity mode with all providers rejected): the provider tile grid on the General tab computed a negative height for zero tiles, throwing inside the dialog constructor where the menu message loop swallowed the exception silently. The grid now clamps to a non-negative height, the General tab explains the empty state and points to the Security tab, the integrity report's **Open Settings** button is always rendered (previously it could be suppressed when the report was built before the settings opener registered — the request now pends and dispatches on registration), and a failure while opening Settings surfaces an error dialog instead of vanishing into message-loop dispatch.
- The integrity check mode now takes effect immediately instead of only at the next provider rescan: previously the mode was enforced exclusively during provider discovery, so a provider loaded under **Soft** stayed callable for the rest of the session after switching to **Hard** or **Strict**. `ProviderManager` now evaluates each registered provider's recorded verification outcome against the current mode at every resolution (`GetProvider` and `GetProviders()`), mirroring the existing per-call consent check — mismatched and manifest-unknown providers are denied by Hard and Strict, hash-unavailable by Strict alone, and `GetProviders(includeUntrusted: true)` bypasses only the consent filter while still honoring the mode. The default-provider fallbacks (`GetProvider` with no configured default, `GetDefaultAIProvider`) also return only providers usable under the current mode. The assistant's no-provider dialog now also counts providers denied by a post-load mode change.
- Version Bump automation now uses the repository's standard pull-request action to push the deterministic bump branch and open or update its PR, keeping protected base branches PR-only while reusing the hardened branch handling already used by other maintenance workflows.

## [2.0.0-alpha.1] - 2026-11-17

Many thanks to the following contributors to this release:

- [marc-romu](https://github.com/marc-romu)

----

### Security

- Hardened chat security with trusted document isolation and improved HTML sanitization.
- Enhanced provider security with stricter signature verification and renewed consent for changed third-party providers.
- Added per-origin approval and 16 MiB size limit for external downloads.
- Secured model catalogue updates with signature verification and verified offline cache; hardened PDF/image rendering.
- Upgraded provider secrets to AES-256-GCM encryption and enhanced diagnostic privacy redaction.
- Restricted MCP to loopback with DNS-rebinding protections; external tools remain opt-in.

### Added

- **Richer assistant conversations:** multiple independent chats, image/PDF attachments, message queuing, and background subagents.
- **Interactive planning:** approve plans, live task cards, multiple-choice questions, and suggested follow-ups (plan approval doesn't pre-approve canvas edits).
- **Autonomy controls:** configurable time/token budgets, live usage indicators, and approval prompts when limits are reached.
- **Document awareness:** chat tracks active document, switches, canvas changes, and selection/viewport context.
- **Reviewed canvas editing:** visual previews for changes, single undo per action, and `gh_apply_changes` for coordinated change sets.
- New canvas tools for setting component values, editing data trees, rerunning components, and changing selection.
- New document management tools to list, create, open, switch, and save Grasshopper files.
- Canvas/viewport screenshots, high-res exports, and tools to frame or highlight components.
- **GhJSON artifact cards:** validate, inspect, and place generated definitions on canvas without pasting JSON into chat.
- **Incremental result reuse:** cache unchanged component results across runs and sessions, with new `Cache outputs` and `Share` controls.
- **Metrics provenance:** cached results retain original usage, cost, and timestamps; reused results are identified.
- **Multimodal document evidence:** ordered PDF text, images, and page crops with page/region selection in File components.
- Enhanced MCP with shared Grasshopper guidance, native image results, cancellation, and granular approval controls.
- Signed model catalogue updates with manual refresh dialog and offline fallback to verified cache.
- Local diagnostic logging with configurable retention and scrubbed ZIP exports.
- Shared image size/aspect controls and provider-specific options (reasoning, routing, caching) in Extra Settings.

### Changed

- Refreshed chat UI with Canopy theme, improved tool cards, and redesigned component icons/ribbon.
- Simplified Settings with provider tiles, in-place configuration, and dedicated Security/Developer sections.
- **Breaking:** unified `Run?` contract for all stateful components—false-to-true triggers processing; use Cancel to abort active work.
- Improved automatic model selection prioritizing manual choices then endorsed defaults; deprecated models excluded.
- Updated model catalogue with new models (GPT-6 Luna, Claude 5.5, Gemini 3.8 Flash, Mistral Large 4) and refreshed capabilities/pricing.
- **Breaking:** metrics now use `quantities` and separated `costs.estimated`/`costs.reported`; update consumers of old flat JSON shape.
- Hierarchical tool categories with progressive loading; renamed provider tools to `providers_list`, `providers_models`, `gh_component_set_provider`.
- Improved GhJSON placement and Tidy Up layout with port alignment and collision handling.
- File/web adapters preserve original multimodal evidence; optional visual enrichment available.
- File context now uses `file` key and merges File Metadata.
- Consolidated provider request handling; simplified release automation workflows.

### Fixed

- **Batch reliability:** fixed duplicate submissions, cancelled run revival, and incomplete results reported as successful.
- Batch save/reopen and imports preserve timing and provider identity; added `gh_batch_import_results` to avoid resubmitting paid work.
- Fixed batch execution and result reuse for Boolean, list-filter, and output-adapter components.
- **Accurate metrics:** fixed duplicate usage, token double-counting, ordering, timestamps, and attribution.
- **Reliable change detection:** fixed cache invalidation for settings/geometry/selection changes; preserved tree alignment for empty inputs.
- Fixed image routing, sizing, and persistence across OpenAI, Gemini, OpenRouter, and LocalAI.
- Restored speech generation/transcription with provider voices and non-blocking audio playback.
- Fixed provider compatibility for Gemini, Anthropic, OpenAI, and OpenRouter (tool schemas, reasoning, batch payloads).
- Improved modality fallbacks with capability validation and per-step provider preservation.
- Fixed chat startup, streaming grouping, tool-call history, and attachment handling.
- **Safer canvas mutations:** fixed undo, duplicate-wire reporting, and cancelled operations; mutations now schedule single solve.
- Improved canvas responsiveness, keyword search, viewport capture, and hit testing across zoom levels.
- Improved MCP session isolation and retry behavior, preventing repeated mutations after connection loss.
- Fixed hidden dialogs, missing errors, stale warnings, and clipboard contention.
- Fixed provider trust refresh and signing; removed sensitive logging and local path exposure.
- Fixed Discourse summarization, Canvas to AI completion, and provider overrides.

### Removed

- **Breaking:** removed MCP LAN access and `AX` input; `Allow External Tools` moved to index 6—review existing MCP wiring.
- **Breaking:** removed shared Quality/Style inputs from image components; use `quality` provider extra instead—review existing wiring.
- **Breaking:** removed Image Mode from file/web components; use evidence extraction instead—review existing wiring.
- Removed `RunOnlyOnInputChanges` (use `Run?` contract) and duplicate File Context component (use File Metadata).
- Removed specialized `gh_get_*` variants; use `gh_get` with filters instead.
- Removed unsupported provider options (Gemini image extras, Ollama `num_ctx`/`top_k`, LocalAI `cfg_scale` etc.); renamed LocalAI `steps` to `step`.
- Retired `dev` branch; development now uses version-bump workflow.

## [2.0.0-dev.260821] - 2026-08-21

### Added

- **LocalAI provider** (`SmartHopper.Providers.LocalAI`): new built-in provider for self-hosted [LocalAI](https://localai.io/) instances. Talks to the standard OpenAI-compatible `/v1/chat/completions` endpoint, with full support for tools/function calling, streaming, JSON Schema structured outputs, and an `Authorization: Bearer` API key when one is configured. Settings include a required **Base URL** (default `http://localhost:8080/v1`) plus optional API Key, Model, Streaming, Max Tokens, and Temperature. The provider does not auto-discover models — users list whatever models they have installed locally.
- **Ollama provider** (`SmartHopper.Providers.Ollama`): new built-in provider for [Ollama](https://ollama.com/) running locally via its [OpenAI-compatible endpoint](https://ollama.com/blog/openai-compatibility). Mirrors the LocalAI capabilities (tools, streaming, JSON Schema, optional bearer token for reverse-proxy setups) plus an extra `seed` extra-descriptor for reproducible sampling. Settings include a required **Base URL** (default `http://localhost:11434/v1`) plus optional API Key, Model (e.g. `llama3.1`, `qwen2.5:14b`, `mistral:7b-instruct` — install with `ollama pull <model>`), Streaming, Max Tokens, and Temperature.
- Added reusable model-level batch metadata: `AIModelCapabilities.SupportsBatch` and `AIModelCapabilities.BatchPricing` for provider-agnostic batch compatibility and discounted batch pricing.
- Implemented full `IAIBatchProvider` contract on `OpenRouterProvider`, including batch submission, status polling, cancellation, result downloading, and JSONL result parsing.
- Added `OpenRouterBatchProviderTests` to `SmartHopper.ProviderSdk.Tests` covering `:batch` alias canonicalization, generated model metadata, registry alias resolution, and batch result parsing.
- Added batch support gating in `AIStatefulAsyncComponentBase` so a request is only routed to batch mode when the selected model declares `SupportsBatch`.
- Added centralized `AIMetrics.EstimatedCost` (USD) and `AICostCalculator` that derive estimated call cost from provider/model pricing and token buckets (input prompt, cached, cache-write, output generation, reasoning). Falls back to `EstimatedInputTokens`/`EstimatedOutputTokens` when actual token counts are zero; free, negative, or missing prices contribute `0`.
- Added `Estimated Cost` output to `Deconstruct SmartHopper Metrics` and `estimated_cost` field to metrics JSON.
- Added `SmartHopper.ProviderSdk.Tests` xUnit project with coverage for `AICostCalculator`, `AIMetrics`, `AIModelCapabilityRegistry`, `AIBody`/`AIBodyBuilder`, `AIRequestBase`/`AIRequestCall`, `AIReturn`, all `AIInteraction*` types, `AICallStatus`/`AIAgent`/`AIRequestKind`, `AICapability`/`AIModelCapabilities`, and `SHRuntimeMessage`.
- Added `.github/workflows/pr-linear-history.yml` to enforce that pull requests targeting `main` (and release/hotfix branches) are rebased and contain no merge commits.
- Added `.github/workflows/sync-dev-from-main.yml` to automatically rebase `dev` onto `main` and force-push; if the rebase fails, the workflow run fails so it surfaces in GitHub Actions.
- Added `.github/actions/utils/rebase-onto-base` composite action to centralize rebase/base-management operations for GitHub Actions workflows.
- Added `AIBody.WithReplaced` extension for replacing a specific interaction by reference in an immutable body.
- Added `AITool.GetRequiredParameters()` helper to parse required parameter names from a tool's JSON schema.
- Added `ProviderTestComponentBase` to `SmartHopper.Components.Test/Providers` and converted all ~43 `Test{Provider}{Feature}Component` classes to inherit from it. The base centralizes common setup/teardown (provider selection, `RunOnlyOnInputChanges`, category/exposure) while each component remains an independent per-provider test runner.
- Added nested mutable `Builder` classes to `AIInteractionText` and `AIBody` for streaming aggregation and body construction. Builders accumulate local state and emit immutable snapshots via `Build()`.

### Changed

- `tools/Update-ProviderModels.ps1` now detects OpenRouter `:batch` model variants, canonicalizes them to the base slug, and merges `SupportsBatch`/`BatchPricing`/`Aliases` into the base model entry instead of generating separate `:batch` models.
- OpenRouter `:batch` model aliases are normalized to the base slug in `OpenRouterProvider.PreCall` so both chat and batch endpoints use the same model identifier.
- `AIStatefulAsyncComponentBase` now verifies `AIModelCapabilities.SupportsBatch` before enabling batch execution; unsupported model requests surface a runtime diagnostic.
- `release-2-pr-to-dev-closed.yml` now checks `git merge-base --is-ancestor origin/main HEAD` before creating the `dev → main` release PR and rebases/force-pushes `dev` onto `main` when it is behind.
- `chore-update-model-verification-template.yml` now targets the triggering branch (typically `dev`) instead of `main`, so updates flow through the regular release PR.
- `chore-update-contributors.yml` and `pr-anonymize-public-key.yml` no longer delete/recreate branches and PRs; they use `peter-evans/create-pull-request` updates.
- `safe-commit` and `code-style` now rebase (`git pull --rebase --autostash`) before pushing, falling back to a PR if the branch is protected.
- Automated workflows that open PRs to `main`/`main-*`/`release/**`/`hotfix/**` now fetch full history and rebase onto the target base before calling `create-pull-request`.
- `pr-block-dev-to-main.yml` is now `Warn Dev Release to Main`: it emits a warning and a PR comment instead of exiting with an error when a `-dev` version is merged into a protected branch.
- Updated `SmartHopper.Providers.Ollama` and `SmartHopper.Providers.LocalAI` resource icons to their official brand marks (Ollama from `@lobehub/icons`, LocalAI from the official `mudler/LocalAI` logo).
- Consolidated OpenAI-compatible JSON schema wrapping into `SmartHopper.ProviderSdk.AICall.JsonSchemas.OpenAICompatibleJsonSchemaAdapter`. `OpenAI`, `MistralAI`, `Ollama`, and `LocalAI` now register the shared adapter directly; `DeepSeek` inherits it and only overrides `Unwrap`.
- Added `AIProvider.GetApiKey()` and `AIProvider.LoadIconFromResources(...)` helpers in `SmartHopper.ProviderSdk.AIProviders`. All built-in providers now use these shared helpers, removing the duplicated per-provider `GetApiKey()` methods and icon-loading code.
- Added `AIProviderSettings.ValidateMaxTokens(...)` and `AIProviderSettings.ValidateTemperature(...)` helpers. All built-in provider settings classes now delegate `MaxTokens` and `Temperature` validation to the shared helpers, using stricter parsing that fails on unparseable values.

### Removed

- Removed the redundant `SmartHopper.Infrastructure.AIModels.ModelManager` singleton. All model capabilities, defaults, selection, and streaming validation now flow through `SmartHopper.ProviderSdk.AIModels.AIModelCapabilityRegistry.Instance`, making it the single source of truth for model selection.
- Removed the duplicated per-provider JSON schema adapters: `OpenAIJsonSchemaAdapter`, `MistralAIJsonSchemaAdapter`, `OllamaJsonSchemaAdapter`, `LocalAIJsonSchemaAdapter`, and the fallback `DefaultJsonSchemaAdapter`.

## [2.0.0-dev.260802] - 2026-08-02

### Added

- Backported DeepSeek provider settings from hotfix 1.4.4: `ReasoningEffort` and `TopP` settings, plus `reasoning_effort` per-request extra support.
- Backported OpenRouter provider model default capability assignments from hotfix 1.4.4.
- Added `smarthopper_ghjson_reference` AI tool that returns GhJSON/GhPatch format reference docs from an embedded snapshot of `ghjson-spec`, with a `tools/Sync-GhJsonSpecDocs.ps1` sync script to keep the snapshot current.
- Added `.github/workflows/chore-update-ghjson-spec-docs.yml` to automate syncing the embedded GhJSON/GhPatch spec snapshot from `ghjson-spec` and to validate the snapshot on related pull requests.
- Enabled `gh_generate` AI tool for production: renamed from `_gh_generate`, switched to instructions-driven GhJSON generation via an AI subagent, embedded the GhJSON specification into the system prompt, added GhJSON validation and retry logic, and introduced `gh_generate_and_place_on_canvas` wrapper that calls `gh_put`.
- Added `gh_report` AI tool: read-only markdown canvas status report with object counts by type/topology, unique component names, group titles, scribble texts, viewport contents, file metadata, and all errors/warnings. Optionally includes an AI-generated summary of the file purpose.
- Added `gh_clear` AI tool: clears all components from the canvas with optional `keepLocked` support. Protected components (and their direct neighbors) are always preserved via `CanvasProtection`. Destructive — supports undo.
- Added `gh_smart_connect` AI tool: AI-suggested wiring. Retrieves component structure directly via the ghjson-dotnet facade, asks an AI model to propose connections based on a purpose description, and executes them via `GhJsonGrasshopper.Connect`. Returns connection results and AI reasoning.
- Added `set_ai_provider_and_model` AI tool: configures an `IProviderComponent` by setting its selected AI provider and wiring a new Panel with the model name into its Settings input. Supports undo and respects `CanvasProtection`.
- Added `get_available_providers` AI tool: returns the list of enabled AI providers registered in SmartHopper, including a `configured` flag for each provider.
- Added `get_available_models` AI tool: returns the list of available models for a provider, preferring live provider APIs and falling back to the static model list.
- Refactored `AIModelsComponent` to execute `get_available_models` through `AIToolManager`, reusing the same AI tool infrastructure as other AI-powered components.
- Added `IAIProvider.IsConfigured` and `AIProvider.IsConfigured` to expose a provider's configuration state, computed from persisted settings at access time (not stored in settings).
- Implemented `IsConfigured` in all providers (OpenAI, Anthropic, MistralAI, DeepSeek, Gemini, OpenRouter) using non-empty API key as the configured check.
- Added pre-validation in `AIProvider.Call` that returns a structured error when the provider is not configured before attempting an API call.
- Added `providers` topic to `smarthopper_readme` explaining how default provider/model settings are managed in the environment and how to configure or override them.
- Added `AIGhReportComponent` Grasshopper component: wraps `gh_report` with an `Include Summary` toggle and `Report`/`Summary` outputs.
- Added `AIGhConnectComponent` Grasshopper component: wraps `gh_smart_connect` for canvas-selected components with a `Purpose` input and `Success`/`Reasoning`/`Connections` outputs.
- OpenDocument Format (ODF) support for `.odt`, `.ods`, and `.odp` files.
- Legacy Excel (`.xls`) file-to-Markdown conversion via `XlsConverter`.
- Single-item input adapters: `Number to AI`, `Boolean to AI`, and `Integer to AI`.
- Raw text fallback and improved encoding detection for file converters.
- `GhJsonSpecLoader` to load embedded GhJSON/GhPatch spec snapshots.
- MCP lock support for SmartHopper components: right-clicking an `AsyncComponentBase`, `SelectingComponentBase`, `ProviderComponentBase`, or derived component adds a "Lock from MCP updates" menu item, and locked components are highlighted with an orange border and lock icon overlay.

### Changed

- Stabilization backport (`stabilization-2-complete.yml`) now cherry-picks only the commits unique to `main-X.Y.Z` onto a fresh `backport/X.Y.Z` branch cut from `main`, instead of merging the whole stabilization branch. It skips creation when there is nothing to backport and lists the cherry-picked (and any conflicting) commits in the PR body.
- Standardized the git commit author across GitHub Actions workflows and the code-style action to use the `SMARTHOPPER_BOT_NAME`/`SMARTHOPPER_BOT_EMAIL` repository variables instead of hardcoded `github-actions[bot]` identities.
- `get_available_providers` now returns only enabled providers and omits the redundant `enabled` field from the output; use `get_available_providers` to discover configured providers and `get_available_models` to inspect their models.
- Scheduled provider-model updates (`.github/workflows/chore-update-provider-models.yml`) now open PRs against `dev` and `dev-*` branches only; `main` is excluded from automatic model-update PRs.
- DEV.md sync workflows (`chore-update-dev-aitools.yml` and `chore-update-dev-provider-models.yml`) no longer trigger on pull requests; the automated sync PR is created only after the source changes are pushed, so the workflows do not block incoming PRs.

### Fixed

- Backported DeepSeek provider tool-call fixes from hotfix 1.4.4: consecutive assistant messages are now merged, `reasoning_content` is preserved on assistant messages with tool calls and stripped from text-only assistant messages, and tool result `name` is no longer sent.
- Backported OpenRouter provider tool result fix from hotfix 1.4.4: removed the invalid `name` field from `role=tool` messages.
- `tools/Update-DevAiTools.ps1` no longer appends extra blank lines to the end of `DEV.md`; it now leaves exactly one trailing blank line.
- CI merge-queue support: required PR checks now run on `merge_group` events so queued PRs don't stall waiting for status reports.
- [#647](https://github.com/architects-toolkit/SmartHopper/issues/647): MistralAI reasoning_effort validation now gates the field and restricts values to "none" or "high".
- Issue-labeler configuration syntax: regex patterns now use JavaScript-compatible `/pattern/i` syntax instead of `(?i)`.
- PDF text extraction order: switched `PdfConverter` from `DefaultReadingOrderDetector` to `UnsupervisedReadingOrderDetector` configured as `RowWise` without rendering order, so PDF pages are emitted in correct top-to-bottom, left-to-right reading order instead of following the PDF content stream order.
- Metrics tree topology for batch image descriptions in File2Md, Web2Md, and Web2AI: per-image slot metrics now land at the same output branch path as the Markdown output instead of collapsing to `{0}`.
- Knowledge components to ensure the `Run` parameter triggers execution by disabling `RunOnlyOnInputChanges`.
- DEV.md provider-model sync workflow (`chore-update-dev-provider-models.yml`) now uses a per-base branch name (`chore/update-dev-provider-models-<base>`) instead of a single shared branch, preventing its auto PRs from listing unrelated commits carried over from another base branch.
- `gh_diff` now strips `instanceGuid` from added components and groups, producing valid `.ghpatch` documents that pass `gh_patch_validate` and `gh_patch_apply`.
- Fixed MCP lock overlay position: the canvas graphics transform is now reset before drawing so the orange border and lock icon align with the protected component instead of being double-projected.
- Fixed the placeholder component GUID in `AI Web To Markdown` so it no longer uses the non-unique `ABCDEFAB-CDEF-ABCD-EFAB-CDEFABCDEFAB` value.
- `VersatileImage` now rejects unsupported or missing image file paths instead of defaulting to `LocalFile` and producing malformed payloads.
- `Discourse Post Get` post JSON now includes `topic_title` and `url`, matching the fields emitted by `Discourse Search`.
- Added the missing `JSON Set Value` component (`JsonSetValueComponent`) for non-AI JSON editing.
- Replaced placeholder/low-entropy component GUIDs in `AI Text To Text List` and `Apply GhPatch` with random GUIDs to avoid future collisions.
- Provider model update PR summaries now count only newly deprecated models in the `Deprecated` metric; previously-deprecated models are reported as unchanged and no longer show a `Deprecated` decision in the details table.

### Security

- Replaced the non-Windows file-based XOR obfuscation for the encryption master key with macOS Keychain storage (DPAPI unchanged on Windows). This removes the predictable `System.Random` seed derived from the user and machine names. (VULN-002)
- Fixed `SmartHopperSettings.Decrypt` so it returns `null` instead of the original (possibly sensitive) ciphertext when the encryption key is missing or decryption fails. (VULN-003)
- Sanitised HTML rendered in the WebView chat before it is inserted into the DOM by embedding DOMPurify and applying a Content-Security-Policy, closing stored/reflected XSS vectors through `innerHTML`. (VULN-009)
- Pinned transitive package versions to patched releases: `AngleSharp` 1.5.0, `System.Formats.Asn1` 8.0.1, and `System.Text.RegularExpressions` 4.3.1, removing the NuGet vulnerabilities flagged in VULN-012.
- Removed the hardcoded `LegacyKey`/`LegacyIv` and all legacy migration code from `SmartHopperSettings`. The secure-store encryption prefix is now `SH03:` on both Windows and macOS. (VULN-001, VULN-003)
- Added a Windows-only automatic migration that renames existing `SH02:` prefixed secrets to `SH03:` using the same DPAPI key, so Windows users do not need to re-enter API keys. (VULN-001, VULN-003)
- Added a one-time macOS warning that informs users their saved provider API keys cannot be recovered and must be re-entered, then clears the stale `SH02:` values. The message is not shown again once the settings are updated. (VULN-001, VULN-003)

## [2.0.0-dev.260705] - 2026-07-05

Many thanks to the following contributors to this release:

- [marc-romu](https://github.com/marc-romu)

----

### Added

- **PDF-to-Markdown improvements**: PDF conversion now preserves hyperlinks, detects lists, interleaves inline images in reading order, and renumbers/cleans Markdown output.
- **Web-to-Markdown image handling**: `web2md` supports `link`, `embed`, `describe`, and `caption` image modes; `File2AI` and `Web2AI` expose an `Image Mode` input.
- **New web component**: Added `AIWeb2MdComponent` for AI-powered URL-to-Markdown conversion; the standard `Web2MdComponent` is now non-AI.
- **Image generation**: `AIText2ImgComponent` now supports an `Aspect Ratio` input for Gemini image generation.
- **MCP server**: Added a local HTTP/JSON-RPC MCP server and an opt-in `SmartHopperMcpServerComponent` to expose SmartHopper tools to external MCP clients.
- **Canvas protection**: Components implementing `ICanvasProtectedComponent` (starting with the MCP server component) are protected from mutating AI tools.
- **New canvas tools**: Added `gh_remove`, `gh_disconnect`, `gh_document_save`, `button_click`, and `gh_connect` tools.
- **Canvas queries**: `gh_get` and `GhGetComponents` support pagination and `Count`/`pageSize` limits; responses can include live runtime data.
- **Runtime data**: Live Grasshopper parameter values can be serialized as runtime data via the shared GhJSON library.
- **Self-documenting tools**: Added `smarthopper_workflows` and `smarthopper_tool_help` to help MCP clients discover workflows and tool usage.
- **Tool discoverability**: Every AI tool now exposes MCP metadata, JSON schemas, and read-only/mutating hints; experimental tools can be disabled with the `Enabled` flag.
- **About dialog**: Added open-source package attribution.

### Changed

- **Provider settings**: Anthropic adds `ServiceTier` and `ReasoningEffort`; MistralAI and Gemini add `ReasoningEffort`; Gemini restricts `SafetyLevel` to allowed values.
- **Provider models**: Refreshed model registries across Anthropic, DeepSeek, Gemini, MistralAI, OpenAI, and OpenRouter to match current API lineups.
- **Tool descriptions**: Clarified `gh_get`, `gh_put`, `button_click`, and `web2md` descriptions.
- **Readme tool**: `smarthopper_readme` now points to `smarthopper_workflows` instead of embedding numbered scripts.
- **Tool help**: `smarthopper_tool_help` output field `all_tools` renamed to `similar_tools`.
- **MCP server**: The component restarts automatically when port, bearer token, or mutating-tools inputs change.
- **File conversion**: Simplified `file2md` AI tool parameters (`preserveFormatting` replaces several options; some are always enabled).
- **List/query tool**: `gh_list_components` parameter `nameFilter` renamed to `query` (backward compatible).
- **Patch workflow**: `gh_patch_apply` and `gh_patch_validate` reject `instanceGuid` in add operations and validate before applying.
- **Canvas wiring**: Canvas connection and replacement logic is centralized, preserving external wires during component replacement.
- **Canvas reads**: Canvas read helpers are centralized for consistent tool behavior.
- **Output schema**: `gh_put` output schema updated to match the actual response shape.

### Fixed

- **Canvas operations**: `gh_put` reliably restores external connections, `button_click` forces downstream recalculation, and `gh_group` returns a correct response.
- **Web-to-Markdown**: Fixed Wikipedia, Discourse, and generic HTML conversion edge cases.
- **File conversion**: Fixed XLSX/PPTX formatting issues and Markdown list blank-line edge cases.
- **Patch results**: `GhPatchApplyToCanvasComponents` outputs persist after the trigger button is released.
- **Empty results**: `gh_get` and `gh_put` now surface clear warnings for empty results.
- **Input handling**: `gh_put` accepts JSON strings and structured objects.
- **CI**: Fixed provider-model alias classification, documentation labeler rule, and `AIToolManager` test parallelism.

### Removed

- Removed the obsolete `pr-dependency-validation` workflow.

## [2.0.0-dev.260619] - 2026-06-19

Many thanks to the following contributors to this release:

- [marc-romu](https://github.com/marc-romu)

----

> This release reimagines SmartHopper with a unified `*2*` naming convention, typed AI I/O components, GhJSON diff/patch, speech/music support, and breaking changes to tools, components, and settings.

### ⚠️ BREAKING CHANGES

- **Renamed AI Tools** (old → new): `text_generate` → `text2text`, `text_evaluate` → `text2boolean`, `list_generate` → `text2textlist`, `list_evaluate` → `textlist2boolean`, `img_generate` → `text2img`, `img_to_text` → `img2text`, `file_to_md` → `file2md`, `web_to_md` → `web2md`; `web_generic_page_read` removed.
- **Renamed Components**: `AITextGenerate` → `AIText2TextComponent`, `AITextEvaluate` → `AIText2BooleanComponent`, `AITextListGenerate` → `AIText2TextListComponent`, `AIListEvaluate` → `AIList2BooleanComponent`, `AIImgGenerateComponent` → `AIText2ImgComponent`, `AIImgToTextComponent` → `AIImg2TextComponent`, `AIFileToMdComponent` → `AIFile2MdComponent`, `WebPageReadComponent` → removed, `AIInstructionsComponent` → `AIPromptComponent`.
- **Batch API**: Custom `IAIBatchProvider` implementations must update to multi-item submission, `Results` dictionary, and `OnBatchCompleted` signature changes.
- **Settings input**: `AIStatefulAsyncComponentBase` now uses `Settings (S)` instead of `Model (M)`; accepts `AIRequestParameters` or a plain model name.
- **Removed `service_tier` descriptor** from OpenAI, Anthropic, and MistralAI providers; use the `Batch` input on `AISettingsComponent` instead.
- **Removed legacy interaction classes**: `AIInteractionError`, `AIInteractionInfo`, `AIInteractionWarning`, `AIInteractionDebug`, `AIInteractionDiagnosticBase`. Use `AIInteractionRuntimeMessage` with `Severity`.
- **`ComponentBase` refactor**: `IProviderComponent.HasProviderChanged()` removed; use `ProviderSelectionCore` events and idempotent methods. `SetAIReturnSnapshot` and `_persistedMetrics` visibility changed; use `SetPersistedMetrics` or `CombineIntoPersistedMetrics`. Legacy pre-V2 alpha file persistence removed; V2 files restore unchanged.

### Added

- **GhJSON diff and patch**: New `gh_diff`, `gh_patch_apply`, and `gh_patch_validate` AI tools plus `GhDiffComponents` and `GhPatchApplyComponents` Grasshopper components for versioning Grasshopper workflows.
- **Provider model sync automation**: Added tooling and workflow to validate and sync provider model documentation.
- **Trademark policy**: README now clarifies SmartHopper name/logo usage under LGPL.
- **MCP server**: Opt-in local HTTP/JSON-RPC server exposing SmartHopper tools to external MCP clients, with `SmartHopperMcpServerComponent` and security controls.
- **List I/O components**: 8 new typed list adapters (`TextList2AI`, `NumberList2AI`, `IntegerList2AI`, `BooleanList2AI`, `AI2TextList`, `AI2NumberList`, `AI2IntegerList`, `AI2BooleanList`) with fallback handling.
- **Output mapping**: Unified scalar and list output extraction for consistent batch and non-batch behavior.
- **AI model refresh**: Updated registries across Anthropic, OpenAI, DeepSeek, MistralAI, and OpenRouter.
- **JSON utilities**: `JsonFormatHelper` and `JsonSanitizerComponent` for robust JSON formatting and recovery from malformed AI output.
- **Google Gemini provider**: Full integration with text, image, structured output, tool calling, reasoning, batch, and service tier support.
- **Audio support**: Speech-to-text and text-to-speech across OpenAI, MistralAI, and Gemini, plus music generation with Gemini.
- **Model verification**: Community issue template and workflow to certify new models.
- **Main-to-dev sync**: Workflow to keep dev and stabilization branches in sync with main.
- **Automated provider model discovery**: Weekly CI sync against OpenRouter to add new models and deprecate vanished ones.
- **OpenAI Responses API**: Default API with streaming support.
- **Additional GhJSON components**: `SaveGhPatch`, `OpenGhPatch`, `GhValidateComponents`, and `GhPatchApplyToCanvasComponents`.
- **AI input payload codec**: Stable serialization for `GH_AIInputPayload`.
- **OpenRouter vision**: Image input support via OpenAI-compatible format.
- **New tools and components**: `text2json` + `AIText2JsonComponent`, `img2text` + `AIImg2TextComponent`, `GH_ExtractedImage` type, improved Python script validation.
- **File and web processing**: `file2md` and `web2md` tools with PDF layout intelligence, image extraction, and site-specific handlers.
- **Settings components**: `AISettingsComponent`, `AIExtraSettingsComponent`, and immutable `AIRequestParameters`.
- **JSON components**: Schema builders, object/array builders, parsers, and merge component.
- **Batch processing**: Multi-item batch support with progress, persistence, and per-item custom IDs in OpenAI, Anthropic, and MistralAI.
- **Infrastructure**: Centralized JSON recovery, structured HTTP errors, mixed-type data tree support, and unified diagnostic messages.
- **Reasoning effort**: OpenAI now consistently sends `reasoning_effort` for o-series and gpt-5 models, even with tool calling.
- **HTTP error classification**: 5xx, 408, and 429 are now surfaced as network errors; 4xx remain provider errors across streaming and non-streaming paths.
- **Fallback outputs**: `AI2Boolean`, `AI2Integer`, `AI2Number`, and `AI2Json` components now expose `Fallback` and `Used Fallback` outputs.

### Changed

- **Prompt caching**: Improved Anthropic and OpenRouter cache behavior and routing.
- **Context keys**: Renamed `current-*` to `local-*` for clarity.
- **AI file context**: Renamed `AIFileContext` to `AIFileMetadata` and integrated with GhJSON.
- **Codec registry**: Refactored into `IGooCodec` pattern with documentation.
- **GhGetComponents**: Migrated to worker pattern.
- **Provider parameters**: Removed `n` completions count from OpenAI and MistralAI.
- **AI rules**: Migrated from `.windsurf` to `.devin`.
- **Rhino compatibility**: Downgraded minimum requirement from Rhino 8.24 to Rhino 8.0.
- **AI model rebalancing**: Adjusted default and rank assignments across OpenAI, Anthropic, DeepSeek, and OpenRouter.
- **Timeout configuration**: Consolidated into a single `Timeout` setting with component input override; default 300s. **Breaking for saved files**: `AISettingsComponent` `Extras` input index shifted due to new `Timeout` parameter; reconnect `Extras` after upgrade.
- **Mixed-type trees**: Components can now mix `IGH_Goo` types (e.g., `GH_String` and `GH_Boolean`).
- **`AIFile2MdComponent`**: Reworked batch wiring so only image descriptions are batched; file conversion runs locally.
- **`img2text` tool**: Unified request building and decoding for execute and batch paths.
- **`file2md` tool**: Simplified image description handling.
- **`DataTreeProcessor`**: Added heterogeneous output support for different `IGH_Goo` types in one processing call.
- **`File2MdComponent` / `AIFile2MdComponent`**: Migrated to `RunProcessingAsync` for consistent tree handling.
- **Batch UX**: Cancellation feedback, progress counters, and queuing vs. execution messaging.
- **All providers**: Parameters now read from `request.Parameters` first, falling back to global settings.
- **`AIStatefulAsyncComponentBase`**: `Model` input replaced by `Settings` input; `GetModel()` reads from `AIRequestParameters`.
- **`AIRequestBase`**: Added `AIRequestParameters Parameters` property.

### Fixed

- **DeepSeek provider**: Fixed tool-call message ordering errors with parallel tool calls.
- **Batch processing**: Sentinel trees now survive file close/reopen; item errors surface as runtime messages; order-based fallback for result loading.
- **Progress messages**: Live batch progress counter and proper terminal-state message handling.
- **`AIImgToTextComponent`**: Fixed placeholder string being sent instead of base64 for extracted images.
- **`text2json` tool**: Robust JSON extraction from markdown fences and prefatory text.
- **Runtime messages**: Fixed messages disappearing after state transitions.
- **`gh_put`**: No longer fails when replacing components in Grasshopper edit mode.
- **General**: Added defensive null checks and error-handling improvements.

### Removed

- **`boolean_classify` AI tool**: Removed unused tool; boolean classification now handled locally by `AI2BooleanComponent`.
- **`integer_extract`, `number_extract`, `markdown_format` AI tools**: Removed orphaned tools; functionality covered by new output components.
- **`img_generate` AI tool**: Removed legacy tool superseded by `text2img`.

## [1.4.2-beta] - 2026-04-15

Many thanks to the following contributors to this release:

- [marc-romu](https://github.com/marc-romu)

----

### Added

- ci(main-sync-to-dev): new workflow `.github/workflows/main-sync-to-dev.yml` that, on pushes to `main` (or manual dispatch), auto-opens/reuses a PR from `main` into `dev` and into every `dev-*` stabilization branch. For `dev` the PR is a plain `main → dev`. For each `dev-*`, the workflow maintains a `sync/main-to-<dev-*>` branch onto which it **cherry-picks only allow-listed files** from `main` (any change under `.github/`, `.windsurf/`, `.githooks/`, `hashes/`, plus *modifications* — not add/rename/delete — to existing `src/SmartHopper.Providers.*/*ProviderModels.cs`). Non-allow-listed files (feature source, docs, `CHANGELOG.md`, etc.) stay on `main` only, so a mixed commit on `main` still propagates its infra/model parts to stabilization lines; use `patch-propagate.yml` for targeted backports of the rest. Reuses an existing open PR per target instead of creating duplicates, and skips entirely when there is no effective allow-listed diff.
- Community model verification flow:
  - New issue template `.github/ISSUE_TEMPLATE/model-verification.yml` with tests grouped by location ("Components on the Grasshopper canvas" — `AITextGenerate`, `AITextListGenerate`, `AIImgToText`, `AIImgGenerate`, audio — and "Chat interface" — streaming, ToolChat/FunctionCalling, Reasoning, multi-turn `ConversationSession`), each test specifying the **exact prompt** to use and the expected behavior. The template also embeds a copy-paste codeblock (with a `/verify-confirm` header and a hidden `<!-- model-verification-confirm -->` marker) for additional verifiers to use as their certification comment.
  - New workflow `.github/workflows/model-verification.yml` that triggers only when an issue comment starts with `/verify-confirm` (and contains the template marker) or `/verify-force`, tallies distinct GitHub users (issue author + valid `/verify-confirm` commenters), and opens a PR promoting the model to `Verified = true` once two distinct users have certified it. `/verify-force` is restricted to `OWNER`/`MEMBER`/`COLLABORATOR`.
  - New helper `tools/Update-ModelVerified.ps1` that locates the matching `new AIModelCapabilities { Model = "..." }` block in `src/SmartHopper.Providers.<Provider>/<Provider>ProviderModels.cs` and flips `Verified = false` to `Verified = true` (or inserts the flag when missing).

- Automated provider model discovery CI (OpenRouter as single source of truth):
  - New workflow `.github/workflows/chore-update-provider-models.yml` that runs weekly (Sundays 05:00 UTC) and on `workflow_dispatch`. It queries OpenRouter's unified `/models` endpoint for each supported provider, compares the returned metadata with the static declarations in `*ProviderModels.cs`, and opens a PR that both auto-inserts new models and marks disappeared/expiring models as `Deprecated = true`.
  - New composite action `.github/actions/ai/fetch-models/action.yml` that invokes `tools/Update-ProviderModels.ps1` with an OpenRouter API key, passing the provider name and `update-file` flag.
  - New PowerShell tool `tools/Update-ProviderModels.ps1` invoked by the workflow.  Accepts `-Provider`, `-OpenRouterApiKey` (OpenRouter key), and an optional `-TargetFile`.  It queries OpenRouter, filters by provider prefix, maps `architecture.input_modalities`/`output_modalities` and `supported_parameters` to `AICapability` flags, auto-generates full `AIModelCapabilities` blocks for new models (with `ContextLimit`, `Verified=false`), and marks models with `expiration_date` < 1 year or absent from OpenRouter as `Deprecated = true`.  `Rank` values are auto-computed from OpenRouter `created` timestamp (newer models rank higher) and output pricing (cheapest first, considering `pricing.completion`, `pricing.image`, and `pricing.audio_output`).  Existing model capabilities, context limits, and ranks are refreshed on every run.  Emits a structured JSON report containing `newModels`, `deprecatedModels`, and `unchangedModels`.

### Changed

- **Infrastructure**: Migrated critical fixes including provider stability improvements, timeout policy refinements, and streaming adapter fixes
- **Thread Safety**: `ProviderManager` now uses `ConcurrentDictionary` for all provider collections to improve concurrent access safety
- **Code Quality**: Applied consistent code style with `this.` qualifiers and `ConfigureAwait()` patterns across Infrastructure and Providers

### Fixed

- `ProviderManager` now exposes `IsInfrastructureReady` flag to signal when provider infrastructure initialization completes
- All AI providers (Anthropic, DeepSeek, MistralAI, OpenAI, OpenRouter) received stability improvements and extended known list of models

### Deprecated

- **Anthropic**: marked deprecated `claude-opus-4-5`, `claude-sonnet-4-5`, `claude-sonnet-4-5-20250929`, `claude-haiku-4-5`, `claude-haiku-4-5-20251001` (superseded by 4-6 / 4-7 series).
- **DeepSeek**: `deepseek-chat` and `deepseek-reasoner` flagged `Deprecated = true` (DeepSeek docs state both will be deprecated; they alias `deepseek-v4-flash` non-thinking/thinking modes).
- **OpenAI**: `gpt-4o-mini-tts` marked deprecated per OpenAI docs.

## [1.4.2-alpha] - 2026-03-14

Many thanks to the following contributors to this release:

- [marc-romu](https://github.com/marc-romu)

----

This release successfully passes macOS verification of provider hashes! This is the first macOS compatible release available through Yak/Rhino package manager. Thank you [nofcfy-fanqi](https://github.com/nofcfy-fanqi) for testing!

### Fixed

- Fixed `Id` missing GhJSON validation error in script tools.
- (automatically added) Fixes "Compatibility with Mac" ([#263](https://github.com/architects-toolkit/SmartHopper/issues/263)).

## [1.4.1-alpha] - 2026-03-09

Many thanks to the following contributors to this release:

- [marc-romu](https://github.com/marc-romu)
- [nofcfy-fanqi](https://github.com/nofcfy-fanqi)

----

### Added

- **Contributors Workflow**: Added automated GitHub workflow (`chore-update-contributors.yml`) to maintain the contributors section in CHANGELOG.md

### Changed

- **Provider Security & Verification**:
  - Replaced boolean "hard integrity check" with a three-tier mode (Soft/Hard/Strict) selectable in Providers settings; installs migrate automatically to the new modes.
  - SHA-256 hash verification now covers Windows and macOS with dual-runner CI hashes and DEBUG auto-switch to Soft Check for smoother local development.

- **UX & Components**:
  - Renamed `AIScriptGenerator` component to `AIScriptGenerate` for consistent AI script naming.
  - Tuned dialog sizing, text wrapping, and integrity-check descriptions for clearer messaging.

- **Tooling & Automation**:
  - Enhanced `Change-SolutionVersion.ps1` with explicit version parsing and help output for reliable version bumps.
  - Expanded `.gitignore` to exclude all local libraries (beyond Rhino).
  - Improved pre-commit hook with selective staging and safer password handling, added post-commit hook to auto-update `InternalsVisibleTo`, and added a GitHub workflow to anonymize the public key on protected branches.

### Fixed

- fix(ci): skip `Update-InternalsVisibleTo` step on macOS runners since `sn.exe` (Strong Name tool) is Windows-only; assemblies still strong-name signed with SNK file
- fix(infrastructure): reduce provider hash verification timeout from 10s to 5s for faster offline detection and improved Settings dialog responsiveness
- fix(infrastructure): add network availability check in `ProviderHashVerifier` to skip hash fetch attempts when offline, preventing unnecessary delays
- fix(infrastructure): implement 15-minute manifest caching in `ProviderHashVerifier` using `ConcurrentDictionary` for thread safety, and centralize cache operations in `ReadHashManifest` method
- fix(core): eliminate race condition in `ComponentStateManager.ProcessTransitionQueue()` where `isTransitioning` flag was cleared before event firing, potentially allowing concurrent queue processing on macOS. The flag now remains true until after all events are fired, preventing out-of-order event processing and concurrent event handler execution.
- fix(tools): set GhJSON component `Id = 1` when `InstanceGuid` is null in `script_generate` and `script_edit` to satisfy GhJSON.Core validation requiring at least one identifier
- fix(tools): add `ParseJsonObjectFromResponse` to handle AI responses wrapped in markdown code blocks or non-JSON formatting in `script_generate` and `script_edit`
- fix(infrastructure): improve `AIProvider.CallApi()` error messages for non-JSON API responses (e.g., HTML error pages from proxies)
- fix(infrastructure): GitHub Pages deployment now correctly places `latest.json` and `versions.json` in the `hashes/` subdirectory instead of site root, fixing 404 errors when ProviderHashVerifier and the web UI attempt to fetch manifest files
- fix(macOS): address mac compatibility issues (deadlock risk, GhJSON validation, and JSON parsing edge cases) tracked in [#389](https://github.com/architects-toolkit/SmartHopper/issues/389)
- fix: additional stability and compatibility fixes tracked in [#395](https://github.com/architects-toolkit/SmartHopper/issues/395) and [#393](https://github.com/architects-toolkit/SmartHopper/issues/393)

## [1.4.0-alpha] - 2026-02-15

Many thanks to the following contributors to this release:

- [nofcfy-fanqi](https://github.com/nofcfy-fanqi) **First contribution!**
- [nof2504](https://github.com/nof2504) **First contribution!**
- [marc-romu](https://github.com/marc-romu)

### Added

- **Provider Hash Verification**: Added SHA-256 hash verification system for AI provider DLLs to enhance security on all platforms
  - New "Verify Providers Hash" menu item in SmartHopper menu to manually verify provider integrity
  - Comprehensive verification dialog showing verification status, local vs expected hashes, and detailed results
  - Automatic hash generation during release workflow with public hash repository for verification
  - Multi-tier verification with graceful degradation when hashes are unavailable
- **Enhanced About Dialog**: Improved About dialog to automatically display current SmartHopper version and platform information using the new VersionHelper class

### Fixed

- **macOS Compatibility**: Improved cross-platform compatibility for macOS users
  - Provider loading now works on non-Windows platforms with appropriate security warnings (skip Authenticode signature verification where `X509Certificate.CreateFromSignedFile` is not supported)
  - URL handling fixed to prevent incorrect file:// URI generation by restricting `BuildFullUrl` absolute URI detection to HTTP/HTTPS schemes
  - Component state management updated to fire `ComponentStateManager` transition events outside `stateLock` to prevent deadlocks caused by re-entrant lock acquisition in event handlers
- **Settings**:
  - Fixed first initialization is created using EncryptationVersion 2 by default which stores a local hash for secrets encryptation

### Security

- Enhanced provider security with SHA-256 hash verification system to protect against tampered provider DLLs
- Platform-appropriate security measures: Authenticode + hash verification on Windows, only hash verification on macOS

### Known Issues

- bug(ui): `WebChatDialog` (CanvasButton chat window) crashes on macOS with `NSInvalidArgumentException` because Eto.Forms' `WKWebViewHandler.LoadHtml()` calls `WKWebView.LoadFileUrl()` with an `https://` base URI (`https://smarthopper.local/`), which only accepts `file://` URLs

## [1.3.0-alpha] - 2024-02-08

### Changed

- Added annual automation to update copyright years in `src/**/*.csproj` and normalize C# license headers (workflow: `chore-update-copyright-year.yml`, script: `tools/Update-CopyrightYear.ps1`).
- GhJSON API Simplification:
  - Refactored all AI tools to use organized ghjson-dotnet façade classes exclusively, removing deep namespace dependencies.
  - All SmartHopper code now imports only `GhJSON.Core` and `GhJSON.Grasshopper` (no `GhJSON.Core.Models.*`, `GhJSON.Grasshopper.Serialization.*`, etc.).
  - Removed legacy `ScriptParameterSettingsParser.cs` from SmartHopper (now in ghjson-dotnet façade).
  - **Serialization options** now use `GhJsonGrasshopper.Options.Standard()`, `.Optimized()`, and `.Lite()` factory methods.
  - **Script components** now use `GhJsonGrasshopper.Script.CreateGhJson()`, `.GetComponentInfo()`, `.DetectLanguageFromGuid()`, `.NormalizeLanguageKeyOrDefault()`.
  - **Document operations** now use `GhJson.CreateDocument()`, `GhJson.Merge()`, `GhJson.Parse()`, `GhJson.Fix()`, `GhJson.IsValid()`, `GhJson.Serialize()`.
  - **Runtime data** extraction now uses `GhJsonGrasshopper.ExtractRuntimeData()` instead of deep serializer access.
  - Tool-specific changes:
    - `gh_get`: Delegates connection depth expansion and connection trimming to `GhJsonGrasshopper.GetWithOptions()`; uses `GhJsonGrasshopper.Options.*()` factories and `GhJsonGrasshopper.ExtractRuntimeData()`.
    - `gh_put`: Delegates GhJSON placement to `GhJsonGrasshopper.Put()` and uses `PutOptions.PreserveExternalConnections` for edit-mode external wiring preservation; uses `GhJson.Parse()`, `GhJson.Fix()`, `GhJson.IsValid()`.
    - `gh_merge`: Uses `GhJson.Merge()` façade instead of direct `GhJsonMerger` access.
    - `gh_tidy_up`: Uses `GhJsonGrasshopper.Options.Standard()`.
    - `script_edit`, `script_generate`: Use `GhJsonGrasshopper.Script.*` façade methods.
    - `gh_connect`: Delegates canvas wiring to `GhJsonGrasshopper.ConnectComponents()`.
- Changed `ISelectingComponent` to use `IGH_DocumentObject` instead of `IGH_ActiveObject` to support scribble selection.

## [1.2.4] - 2024-02-08

### Changed

- Bump to stable version

## [1.2.4-alpha] - 2026-01-11

### Fixed

- AIStatefulAsyncComponentBase: Fixed issue where `context_usage_percent` was not being set correctly.

## [1.2.3-alpha] - 2026-01-11

### Added

- Context Management:
  - Added `ContextLimit` property to `AIModelCapabilities` for storing model context window sizes across all providers (Anthropic, DeepSeek, OpenAI, OpenRouter, MistralAI).
  - Added `SummarizeSpecialTurn` factory for creating conversation summarization special turns.
  - Added automatic context tracking in `ConversationSession` with percentage calculation.
  - Added pre-emptive summarization when context usage exceeds 80% of model limit.
  - Added context exceeded error detection and automatic summarization with retry.
  - Added graceful error handling when summarization fails to reduce context size.
  - Added context limits for all MistralAI models (128K for most, 40K for Magistral, 32K for Voxtral).
- Metrics:
  - Added `LastEffectiveTotalTokens` field to `AIMetrics` for accurate context usage percentage calculation.
- WebChat Debug:
  - Added debug Update button to refresh chat view from conversation history.
  - Added DOM synchronization functionality to compare cached HTML hashes and update only changed messages.
- GhJSON canvas tools:
  - Added `gh_get_start` / `gh_get_start_with_data` tools to retrieve start nodes (components with no incoming connections) with optional runtime data.
  - Added `gh_get_end` / `gh_get_end_with_data` tools to retrieve end nodes (components with no outgoing connections) with optional runtime data, providing a wide view of definition outputs.

### Changed

- Context Management:
  - Conversation summaries now use `AIAgent.Summary` instead of `AIAgent.Assistant`, preventing extra assistant messages in chat UI.
  - Providers automatically merge `Summary` interactions with the system prompt using format: `System prompt\n---\nThis is a summary of the previous conversation:\n\nSummary`.
  - WebChat UI renders `Summary` interactions as collapsible elements with distinct blue styling, similar to tool/system messages.
- GhJSON Serialization:
  - `PersistentData` and `VolatileData` properties are now excluded from serialization at the `GhJsonSerializer` level to prevent encrypted/binary strings from being included in GhJSON output, ensuring LLM-safe and token-efficient results by default.
  - Runtime data remains available via the separate `ExtractRuntimeData` method for `_with_data` tools (e.g., `gh_get_selected_with_data`).
- Debug Logging:
  - Updated `ConversationSession` debug history file to preserve previous conversations when summarization occurs.
  - Added `SUMMARIZED` marker in debug logs to clearly separate pre-summary and post-summary history.

### Fixed

- Context Management:
  - Fixed context usage percentage not appearing consistently in debug logs and WebChat UI metrics by caching it at the `ConversationSession` level and applying it to aggregated metrics.
- GhJSON canvas helpers and chat:
  - Standardized node classification terminology from `input/output/processing/isolated` to `startnodes/endnodes/middlenodes/isolatednodes` across `gh_get` filters and the `GhGetComponents` Grasshopper component UI.
  - Updated `instruction_get` canvas guidance to recommend `gh_get_start`/`gh_get_end` (and their `_with_data` variants) for obtaining a wide view of data sources and outputs.
  - Strengthened the `CanvasButton` default system prompt to always call `instruction_get` for canvas queries, improving tool selection for providers like `mistral-small`.
- GhJSON Serialization:
  - Fixed `gh_get` tool incorrectly using `Optimized` serialization context (which excludes `PersistentData`) instead of `Standard` context, breaking `gh_put` restoration of internalized parameter values. Now uses `Standard` format by default to preserve all data needed for restoration, only switching to `Optimized` when runtime data is explicitly included (where persistent values are redundant).

## [1.2.2-alpha] - 2025-12-27

### Added

- Chat:
  - Added `instruction_get` tool (category: `Instructions`) to provide detailed operational guidance to chat agents on demand.
  - Simplified the `CanvasButton` default assistant system prompt to reference instruction tools instead of embedding long tool usage guidelines.

### Changed

- Infrastructure:
  - Extracted duplicated streaming processing logic into shared `ProcessStreamingDeltasAsync` helper method in `ConversationSession`, reducing code duplication by ~80 lines.
  - Added `GetStreamingAdapter()` to `IAIProvider` interface with caching in `AIProvider` base class, replacing reflection-based adapter discovery.
  - Added `CreateStreamingAdapter()` virtual method for providers to override; updated OpenAI, DeepSeek, MistralAI, Anthropic, and OpenRouter providers.
  - Added `NormalizeDelta()` method to `IStreamingAdapter` interface for provider-agnostic delta normalization.
  - Simplified streaming validation flow in `WebChatDialog.ProcessAIInteraction()` - now always attempts streaming first, letting `ConversationSession` handle validation internally.
  - Added `TurnRenderState` and `SegmentState` classes to `WebChatObserver` for encapsulated per-turn state management.
  - Reduced idempotency cache size from 1000 to 100 entries to reduce memory footprint.
  - Promoted `StatefulComponentBaseV2` to the default stateful base by renaming it to `StatefulComponentBase`.
- Chat UI:
  - Optimized DOM updates with a keyed queue, conditional debug logging, and template-cached message rendering with LRU diffing to cut redundant work on large chats.
  - Refined streaming visuals by removing unused animations and switching to lighter wipe-in effects, improving responsiveness while messages stream.

### Fixed

- DeepSeek provider:
  - Fixed `deepseek-reasoner` model failing with HTTP 400 "Missing reasoning_content field" error during tool calling. The streaming adapter was not propagating `reasoning_content` to `AIInteractionToolCall` objects, causing the field to be missing when the conversation history was re-sent to the API.
  - Fixed duplicated reasoning display in UI when tool calls are present. Reasoning now only appears on tool call interactions (where it's needed for the API), not on empty assistant text interactions.

- Chat UI:
  - Fixed user messages not appearing in the chat UI. The `ConversationSession.AddInteraction(string)` method was not notifying the observer when user messages were added to the session history.

- Tool calling:
  - Improved `instruction_get` tool description to explicitly mention required `topic` argument. Some models (MistralAI, OpenAI) don't always respect JSON Schema `required` fields but do follow description text.

- Chat UI:
  - Reduced WebChat dialog UI freezes while dragging/resizing during streaming responses by throttling DOM upserts more aggressively and processing DOM updates in smaller batches.
  - Mitigated issue [#261](https://github.com/architects-toolkit/SmartHopper/issues/261) by batching WebView DOM operations (JS rAF/timer queue) and debouncing host-side script injection/drain scheduling.
  - Reduced redundant DOM work using idempotency caching and sampled diff checks; added lightweight JS render perf counters and slow-render logging.
  - Improved rendering performance using template cloning, capped message HTML length, and a transform/opacity wipe-in animation for streaming updates.
  - Further reduced freezes while dragging/resizing by shrinking update batches and eliminating heavy animation paths during active user interaction.

- Context providers:
  - Fixed `current-file_selected-count` sometimes returning `0` even when parameters were selected by reading selection on the Rhino UI thread and adding a robust `Attributes.Selected` fallback.
  - Added selection breakdown keys: `current-file_selected-component-count`, `current-file_selected-param-count`, and `current-file_selected-objects`.

## [1.2.1-alpha] - 2025-12-07

### Added

- Script tools:
  - Added `script_generate_and_place_on_canvas` wrapper tool that combines `script_generate` and `gh_put` in a single call, reducing token consumption by eliminating the need for the AI to call both tools separately.
  - Moved `script_generate` tool to `Hidden` category (only `script_generate_and_place_on_canvas` is now visible to chat agents).
- `gh_get` tools:
  - Added `gh_get_selected_with_data` tool that returns selected components with their runtime/volatile data (actual values flowing through outputs).
  - Added `gh_get_by_guid_with_data` tool that returns specific components by GUID with their runtime/volatile data.
  - Added `includeRuntimeData` parameter to the base `gh_get` tool for optional runtime data extraction.
  - Runtime data includes total item count, branch structure, and sample values for each parameter output.
  - Added `gh_get_errors_with_data` tool that returns only errored components with their runtime/volatile data, useful for debugging broken definitions.
- `gh_put` tool:
  - Added `instanceGuids` array to the tool result containing the actual GUIDs of placed components (useful for subsequent queries).

### Fixed

- Script tools:
  - Fixed `script_generate_and_place_on_canvas` returning incorrect `instanceGuid`. The tool was returning the in-memory GUID from `script_generate` instead of the actual GUID assigned by Grasshopper when the component was placed on canvas. Now returns the real `instanceGuid` from `gh_put` result.
- GhJSON validation:
  - Fixed `GHJsonAnalyzer.Validate` to treat missing `connections` property as an empty array instead of an error. Components without connections are now valid and won't trigger "'connections' property is missing or not an array" errors.
- Chat UI:
  - Fixed critical bug where two identical user messages were collapsed into a single message in the UI. The root cause was that user messages didn't have a unique `TurnId`, causing identical messages to generate the same dedup key and replace each other. Now each user message receives a unique `TurnId` via `InteractionUtility.GenerateTurnId()`.
- Conversation session:
  - Fixed TurnId inconsistency where `ToolResult` interactions were getting new TurnIds instead of inheriting from their originating `ToolCall`. The conditional check `if (string.IsNullOrWhiteSpace(toolInteraction.TurnId))` was never true because `AIBodyBuilder.EnsureTurnId()` had already assigned a new TurnId during tool execution. Changed to unconditional assignment to ensure correct turn-based metrics aggregation.

## [1.2.0-alpha] - 2025-12-06

### Added

- Dialog canvas link visualization:
  - Added `DialogCanvasLink` utility class that draws a visual connection line from a dialog to a linked Grasshopper component, similar to the script editor anchor.
  - `StyledMessageDialog` methods (`ShowInfo`, `ShowWarning`, `ShowError`, `ShowConfirmation`) now accept optional `linkedInstanceGuid` and `linkLineColor` parameters to enable canvas linking.
  - When a dialog is linked to a component, a bezier curve with an anchor dot is drawn from the component to the dialog window.
- Component replacement mode:
  - Added "Edit Mode" input parameter to `GhPutComponents` for component replacement functionality.
  - When Edit Mode is enabled and GhJSON contains valid instanceGuids that exist on canvas, users are prompted via `StyledMessageDialog` to choose between replacing existing components or creating new ones.
  - The `gh_put` AI tool now accepts an optional `editMode` parameter to support component replacement.
  - Replacement components preserve original `InstanceGuid` and exact canvas position.
  - Undo support included for component replacement operations.
- GhJSON helpers:
  - Added `GhJsonHelpers` utility class with methods for applying pivots and restoring InstanceGuids on deserialized components.
- GhJSON merge:
  - Added `GhJsonMerger` utility to merge two GhJSON `GrasshopperDocument` instances, with the target document taking priority on component GUID conflicts and automatic ID remapping for connections and groups.
  - Introduced `gh_merge` AI tool to merge two arbitrary GhJSON strings using `GhJsonMerger`, returning the merged GhJSON together with merge statistics (components/connections/groups added and deduplicated).
  - Added `GhMergeComponents` Grasshopper component ("Merge GhJSON") to merge two GhJSON documents directly on the canvas, exposing merged GhJSON and basic merge counters as outputs.
- Script tools:
  - Introduced GhJSON-based AI tools `script_generate` and `script_edit` for Grasshopper script components.
  - All script tools now validate GhJSON input/output via `GHJsonAnalyzer.Validate` and use `ScriptComponentFactory` for component construction.
  - Added `script_edit_and_replace_on_canvas` wrapper tool that combines `script_edit` and `gh_put` in a single call, reducing token consumption by eliminating the need for the AI to call both tools separately.
  - Enhanced `script_generate` and `script_edit` tools to support all parameter modifiers: `dataMapping` (Flatten/Graft), `reverse`, `simplify`, `invert`, `isPrincipal`, `required`, and `expression` for inputs; `dataMapping`, `reverse`, `simplify`, `invert` for outputs.
  - Added `ScriptCodeValidator` utility for detecting non-RhinoCommon geometry libraries in AI-generated scripts (e.g., System.Numerics, UnityEngine, numpy, shapely) with automatic self-correction prompts.
  - Enhanced `script_generate` and `script_edit` system prompts with explicit RhinoCommon geometry requirements and language-specific guidance (Python/IronPython/C#/VB.NET) including import templates and type mappings.
  - Added validation retry loop to `script_generate` and `script_edit` that detects invalid geometry patterns and re-prompts the AI with correction instructions (up to 2 retries).
  - Clarified that output parameters do NOT have 'access' settings and documented proper list output patterns per language (Python 3 requires .NET `List[T]`, IronPython can use Python lists, C# uses `List<T>`, VB.NET uses `List(Of T)`).
- `gh_get` tool:
  - Added `categoryFilter` parameter and extended category-based filtering from components to all document objects.
- Model compatibility badges:
  - Added "Not Recommended" badge (orange octagon with exclamation mark) displayed when the selected model is discouraged for the AI tools used by a component.
  - Added `DiscouragedForTools` property to `AIModelCapabilities` to specify tool names for which a model is not recommended.
  - Added `UsingAiTools` property to `AIStatefulAsyncComponentBase` allowing components to declare which AI tools they use.
  - Added `EffectiveRequiredCapability` property that merges component's required capability with capabilities required by its AI tools.
  - The "Not Recommended" badge suppresses the "Verified" badge when active (priority: Replaced > Invalid > NotRecommended > Verified).

### Changed

- Components UI:
  - AI-selecting stateful components now use combined attributes that show both the "Select" button and AI provider badges, with the button rendered above the provider strip.
  - Selecting components now use the dialog link line color for hover highlights and draw a connector line from the combined selection center to the "Select" button.
- Script components:
  - `AIScriptGenerateComponent` now orchestrates `script_generate` / `script_edit` together with `gh_get` / `gh_put` instead of the legacy `script_generator` tool, and exposes `GhJSON`, `Guid`, `Summary`, and `Message` outputs only.
  - `AIScriptGenerateComponent` and `AIScriptReviewComponent` no longer expose a `Guid` input; the target component is always provided via the selecting button.
  - Removed the monolithic `script_generator` AI tool in favor of smaller, focused tools that operate purely on GhJSON.
  - Updated `AIScriptGenerateComponent` and `AIScriptReviewComponent` to support processing multiple inputs in parallel.
  - Renamed `script_fix` tool to `script_review` to better reflect its review-focused behavior.
  - `script_generate` no longer includes a pre-placement `instanceGuid` in its tool result; instance GUIDs are only exposed via `script_generate_and_place_on_canvas` / `gh_put` using the real canvas instance GUIDs.
- `GhJsonDeserializer`:
  - Changed deserialization logic to default the UsingStandardOutputParam property to true when ShowStandardOutput is not present in the GhJSON ComponentState.
- Providers:
  - Added new Claude Opus 4.5 model to the Anthropic provider registry.
  - OpenRouter provider: added structured output support via `response_format: json_schema` / `structured_outputs` for JsonOutput requests and now populates `finish_reason` and `model` in metrics for chat completions.
- Script parameter modifier tools:
  - Moved all script parameter modifier AI tools to the `NotTested` category to clarify their experimental status.
- Component icons:
  - Updated McNeel forum and script component icons to outlined variants for better visual consistency.
  - Added `ghmerge` icon and refreshed `ghget` / `ghput` icons to align with the new GhJSON merge workflows.
- Canvas button:
  - Improved the default SmartHopper assistant prompt used by `CanvasButton` to guide users toward in-viewport scripting workflows and avoid unnecessary external code blocks or testing patterns, resulting in a smoother first-time UX.
- Script tools:
  - `script_review` now augments its system prompt with language-specific Grasshopper scripting guidance (Python/IronPython/C#/VB.NET) via `ScriptCodeValidator`, based on the detected script language.
  - Centralized script language normalization in `ScriptComponentFactory.NormalizeLanguageKeyOrDefault` and wired `script_generate` to use it when building prompts, ensuring consistent handling of language keys such as "python3" and "csharp".

### Fixed

- Chat UI metrics display:
  - Fixed metrics aggregation to show total token consumption per turn (from user message to next user message) instead of just the last message's metrics.
  - Added `GetTurnMetrics(turnId)` method to `ConversationSession` to aggregate metrics for all interactions in a turn.
  - Fixed tool results not inheriting TurnId from their corresponding tool calls, which caused incorrect turn grouping.
- Web chat dialog visibility:
  - `WebChatDialog` is now created as an owned tool window of the Rhino main Eto window and hidden from the taskbar, so it follows Rhino/Grasshopper focus and stays on top of Rhino while the application is active.
  - Confirmation dialogs shown via `StyledMessageDialog` (for example when replacing components with `gh_put` in edit mode) still appear above the chat dialog, but closing them no longer leaves the chat window hidden behind other Rhino/Grasshopper windows.
- `gh_put` tool:
  - Fixed infinite loop when using `GhPutComponents` with replacement mode. The `NewSolution` call inside the tool caused re-entrancy when the component blocked with `.GetAwaiter().GetResult()`, which pumps Windows messages and allows the new solution to start immediately.
  - Fixed "object expired during solution" error when replacing components. Removed the document disable/enable logic which was causing components to be in an invalid state. Uses `IsolateObject()` to properly clean up connections before component removal.
- Script tools:
  - Updated `script_generate` and `script_edit` tool schemas to require `nickname`, fixing crashes with OpenAI structured-output mode.

## [1.1.1-alpha] - 2025-11-24

### Changed

- Providers:
  - Added explicit Claude 3.x/4.x dated model identifiers to the Anthropic provider registry while keeping shorthand model names.
  - Switched the default Anthropic text/tool/json model to `claude-haiku-4-5`.
  - Added structured-output beta support for Anthropic Sonnet 4.5 / Opus 4.1 models and restricted Text2Json capability to those models.
  - Updated OpenAI provider models to include GPT-5.1 series models.

## [1.1.0-alpha] - 2025-11-23

### Added

- **VB Script support**: VB Script components now serialize and deserialize their three code sections, custom parameters, and settings correctly.
- **Parameter and script AI tools**: Added `gh_parameter_*` and `script_parameter_*` tools to flatten, graft, simplify, reverse, and manage script/component parameters via AI.
- **McNeel forum tools**: Enhanced `mcneel_forum_search`, `mcneel_forum_post_get`, and added `mcneel_forum_post_summarize` for AI-powered forum summaries.
- **Knowledge components**: New components for McNeel forum and web sources to search, retrieve, and summarize content directly in Grasshopper.
- **Web page reading**: `web_generic_page_read` now produces clean text for Wikipedia, Discourse, GitHub/GitLab files, and Stack Exchange.
- **Property management**: Introduced a new property-management system for more reliable GhJSON serialization of component parameters, values, and metadata.
- **GhJSON optimization**: Reduced irrelevant data in serialized Grasshopper documents, producing smaller, cleaner JSON.
- **GhJSON schema v2**: Improved component schema with consolidated `value` properties and extended parameter settings. This is now the default format for `gh_get` and `gh_put` and may affect saved GhJSON files.
- **Component generation and wiring**: New `gh_generate` and `gh_connect` AI tools to create component specifications and wire components automatically.
- **Script generator**: Added `script_generator` AI tool to create or edit Grasshopper script components from natural-language instructions.
- **Rhino 3DM analysis**: New `rhino_read_3dm` and `rhino_get_geometry` AI tools to analyze .3dm files and extract geometry from the active document.
- **Selection persistence**: Components based on `SelectingComponentBase` now remember their selected objects when saving and loading Grasshopper files.
- **CI/CD**: Added hotfix workflow system and release workflow documentation for emergency and regular releases.

### Changed

- **Renamed AI tools**: `gh_toggle_preview`, `gh_toggle_lock`, `gh_lock_selected`, `gh_unlock_selected`, `gh_hide_preview_selected`, and `gh_show_preview_selected` now use the `gh_component_*` prefix.
- **Script component output**: Script components no longer serialize the standard `out` parameter as a regular output; its visibility is controlled by a new `showStandardOutput` property to keep signatures stable.
- **JSON serialization**: Simple property values now serialize directly, empty strings are omitted, and document metadata includes schema version, Rhino version, and plugin dependencies.
- **Model validation**: Unregistered model names are now accepted, letting you use any provider model even if it is not yet in the built-in registry.
- **Error handling**: Errors from AI calls and tool execution are now surfaced more consistently in `AIReturn` and `ConversationSession`.
- **AI tool descriptions**: Improved descriptions and added specialized wrapper tools for common queries and actions.
- **CI/CD**: Extended PR validation and test workflows to cover `hotfix/**` and `release/**` branches; removed the obsolete `user-security-patch.yml` workflow.

### Removed

- **Legacy property manager**: Removed the old `PropertyManager` and migrated serialization/placement to the new `PropertyManagerV2`.
- **Legacy script tools**: Replaced `script_new` and `script_edit` with the unified `script_generator` tool; removed the corresponding `AIScriptNewComponent` and `AIScriptEditComponent` components.

### Fixed

- **Data tree processing**: Fixed `GetBranchFromTree` and `BranchFlatten` to handle single-path and flat trees correctly.
- **Model badges**: Invalid-model badge now appears correctly when a provider has no capable model instead of showing a replacement badge ([#332](https://github.com/architects-toolkit/SmartHopper/issues/332)).
- **Chat error display**: Provider errors such as HTTP 400 and token-limit exceeded now surface correctly in the WebChat UI ([#334](https://github.com/architects-toolkit/SmartHopper/issues/334)).
- **Rectangle serialization**: Rectangle3d round-trips correctly using a center-based format.
- **JSON round-trip fixes**: Improved serialization/deserialization for stand-alone parameters, persistent data, parameter modifiers, group InstanceGuids, and component connections (including index-based matching).
- **Script component stability**: Fixed null-reference errors in `gh_get` for script components and preserved parameter modifiers during round-trip serialization.
- **Smart placement**: `gh_put` now preserves relative pivots when present or auto-layouts components with `DependencyGraphUtils` when absent.
- **Type hints**: Default/generic "object" type hints are omitted, and generic type hints (`DataTree<Object>`, `List<Curve>`) are handled without exceptions.
- **Script editor freeze**: Fixed the script editor freezing issue when using the script edit tool ([#209](https://github.com/architects-toolkit/SmartHopper/issues/209)).

## [1.0.1-alpha] - 2025-10-13

### Changed

- Model capability validation now bypasses checks for unregistered models, allowing users to use any model name even if not explicitly listed in the provider's model registry.
- Centralized error handling in AIReturn and tool calls.
- Accurately aggregate metrics in Conversation Session. Cases with multiple tool calls, multiple interactions, etc. Calculate completion time per interaction.
- Improved AI Tool descriptions with better guided instructions. Also added specialized wrappers for targeted tool calls (gh_get_selected, gh_get_errors, gh_get_locked, gh_get_preview_off, gh_get_preview_on, gh_get_by_guid, gh_lock_selected, gh_unlock_selected, gh_hide_preview_selected, gh_show_preview_selected, gh_group_selected, gh_tidy_up_selected).
- Enhanced `list_filter` tool prompts to explicitly distinguish between indices (positions/keys) and values (item content), and expanded capabilities to support filtering, sorting, reordering, selecting, and other list manipulation operations based on natural language criteria.
- Added more predefined models in the provider's database.

### Fixed

- Fixed model badge display: show "invalid model" badge when provider has no capable model instead of "model replaced" ([#332](https://github.com/architects-toolkit/SmartHopper/issues/332)) ([#329](https://github.com/architects-toolkit/SmartHopper/issues/329)).
- Fixed provider errors (e.g., HTTP 400, token limit exceeded) not surfacing to WebChat UI: `ConversationSession` now surfaces `AIInteractionError` from error AIReturn bodies to observers before calling `OnError`, ensuring full error messages are displayed in the chat interface ([#334](https://github.com/architects-toolkit/SmartHopper/issues/334)).
- Fixed `list_filter` tool automatically sorting and deduplicating indices, which prevented reordering and expansion operations from working correctly. Now preserves both order and duplicates as returned by the AI ([#335](https://github.com/architects-toolkit/SmartHopper/issues/335)).

## [1.0.0-alpha] - 2025-10-11

### Added

- **Canvas assistant button**: Optional top-right canvas button to open the SmartHopper assistant, respecting the `EnableCanvasButton` setting.
- **Document context**: New `FileContextProvider` exposes document and selection metadata to AI conversations.
- **Conversation orchestration**: New `ConversationSession` service supports multi-turn flows, tool passes, special turns, and policy hooks.
- **Tool validation**: Tool calls are validated against registered tools, JSON schemas, and model capabilities before execution.
- **Streaming support**: Shared streaming adapter with idle-timeout SSE reading, live reasoning display, and provider-specific completion detection for OpenAI, Anthropic, MistralAI, and DeepSeek.
- **New providers**: Added Anthropic and OpenRouter providers, plus refreshed provider icons.
- **Model badges**: Components show badges for verified, deprecated, incompatible, or auto-replaced models before running.
- **Capability-based model selection**: `ModelManager` selects the best model per capability and checks streaming support.
- **WebChat UX**: Improved chat UI with auto-scroll, collapsible messages, better prompts, and default context (time, environment, selection).
- **Core models**: Introduced `AIRequest`, `AIReturn`, `AIBody`, and related models for clearer request/response handling.
- **Documentation**: Added summary documentation under `docs/`.
- **Tests**: Added tests for Context Manager, Model Manager, and data-tree processing.

### Changed

- **Settings UI**: Reorganized settings dialog into tabs, including SmartHopper Assistant and Trusted Providers sections.
- **Model selection**: Centralized capability-first model selection behind the provider interface.
- **Authentication**: Improved API key encryption and migrated to provider-internal key resolution so keys never appear in requests or logs.
- **About dialog**: Updated to list the currently supported AI providers.
- **Provider settings**: Disabled streaming controls for DeepSeek and OpenRouter until streaming support is available.
- **AIChat component**: Unified snapshot management so chat history and metrics stay consistent.
- **Toolbox**: Reorganized Grasshopper component categories and disabled experimental tools from the default build.
- **mcneel_forum_search**: Simplified to return raw results; use `mcneel_forum_post_summarize` for summaries.
- **Infrastructure**: Refactored `SmartHopper.Infrastructure` for clarity and standardized data-tree processing pipelines.

### Fixed

- **Chat rendering**: Fixed tool-call/result ordering, duplicate greetings, and reasoning-only message display in WebChat.
- **Reasoning metrics**: Fixed missing reasoning tokens for DeepSeek, OpenAI o-series, and GPT-5 models.
- **Image viewer**: Fixed image saving errors and image generation output not reaching the viewer.
- **Model selection**: Fixed "Invalid model" when the manager returned a wildcard and corrected `DataCount` in metrics.
- **Tools**: Fixed `list_generate` output and corrected script component GUIDs.
- **Streaming**: Fixed indefinite streaming hangs and ensured final metrics appear in the chat UI.
- **Persistence**: Prevented crashes when opening Grasshopper files with safe, versioned output persistence.
- **Providers**: Fixed DeepSeek array schema handling, MistralAI streaming status, and Anthropic system message placement.
- **AIChat component**: Prevented NullReferenceException when closing chat without responses and fixed intermittent missing metrics.

### Deprecated

- `CustomizeHttpClientHeaders` is deprecated for authentication; use request-scoped headers instead.

### Removed

- Removed legacy per-provider model retrieval methods (`RetrieveAvailable`, `RetrieveCapabilities`, `RetrieveDefault`); use `RetrieveModels()`.
- Removed the `TemplateProvider`.
- Replaced `ContextKeyFilter` and `ContextProviderFilter` with a single `ContextFilter`.
- Removed manual greeting placeholder logic from WebChat.

### Security

- Prevented API key leakage by centralizing API key handling inside providers and keeping reserved headers out of request logs.

## [0.5.3-alpha] - 2025-08-20

### Fixed

- Fix incorrect json schema required fields in `script_new` tool ([#304](https://github.com/architects-toolkit/SmartHopper/issues/304)).

## [0.5.2-alpha] - 2025-08-12

### Fixed

- StackOverflowException on first run due to recursive lazy defaults in provider settings (`SmartHopperSettings.GetSetting`, `AIProvider.GetSetting<T>`), guarded with thread-static recursion checks.
- Readiness guard in `SmartHopperSettings.RefreshProvidersLocalStorage` to avoid partial refresh before all providers register settings UI.
- OpenAI and MistralAI providers now fall back to static model lists/capabilities on API errors or empty API responses, preventing empty model selections.

## [0.5.1-alpha] - 2025-07-30

### Added

- Settings parameter to enable/disable AI generated greeting in chat.

### Fixed

- Greeting generation was using stored settings models instead of the provider's default model. To solve it, now if `AIUtils.GetResponse` doesn't get a model, it will use the provider's default model.
- Components triggered with a Boolean Toggle (permanent true value) weren't calculating when the toggle was turned to true.
- Lazy default values in `AI Provider Settings` to prevent race conditions at initialization.
- Fixed "List length in list_generate was not met for long requests" ([#277](https://github.com/architects-toolkit/SmartHopper/issues/277)).

## [0.5.0-alpha] - 2025-07-29

### Added

- **Model Capability Management System**
  - Introduced `AIModelCapabilities` and `AIModelCapabilityRegistry` for centralized, persistent model capability tracking.
  - Added capability checking and filtering methods for models (e.g., `GetCapabilities`, `SetCapabilities`, `FindModelsWithCapabilities`).
  - Tool-specific capability validation now prevents execution with incompatible models.
  - Default model is now managed by the `AIModelCapabilityRegistry`. Multiple models can be defined as Default for a set of capabilities.
  - `AIStatefulAsyncComponentBase` will now try to use the default model if the specified model is not compatible with the tool.
- **Provider-Specific Capability Management**
  - MistralAI:
    - Added `MistralModelManager` for dynamic API-based capability detection and registration.
    - Models now update their capabilities by querying the `/v1/models/{model_id}` endpoint.
    - Automatic mapping of Mistral model features (chat, function calling, vision) to internal capability flags.
  - OpenAI & DeepSeek:
    - Static mapping for capabilities, with support for function calling, structured output, and image generation.
- **Image Generation Support**: Comprehensive AI image generation capabilities using OpenAI DALL-E models.
  - New `DefaultImgModel` property in `IAIProvider` interface for provider capability detection.
  - New `img_generate` AI tool with support for prompt, size, quality, and style parameters.
  - Enhanced `AIUtils.GenerateImage()` method with provider-agnostic image generation.
  - New `AIImgGenerateComponent` UI component in SmartHopper > Img category.
- Improvements in `AITools`:
  - New `includeSubcategories` parameter to `gh_list_categories` tool.
  - New `nameFilter`, `includeDetails` and `maxResults` parameters to `gh_list_components` tool.
  - New `ImageViewer` component to visualize output images on canvas and save them to disk.
- Added component existence and connection type validation to `GHJsonLocal`.
- **Settings management in AI Providers**:
  - New `SetSetting` method in `AIProvider` that let's providers set custom settings within the provider key.
  - New `RefreshCachedSettings` method in `AIProvider` to refresh their cached settings.

### Changed

- Renamed `AIProvider.InitializeSettgins` to `AIProvider.ResetCachedSettings`. Set visibility to `private`.

### Fixed

- `gh_put` now automatically fixes GhJSON.
- OpenAI tool filter not being applied properly.
- Fixed "Parsing error when output contains { }" ([#276](https://github.com/architects-toolkit/SmartHopper/issues/276)).

## [0.4.1-alpha] - 2025-07-23

### Added

- New `ProgressInfo` class to `StatefulAsyncComponentBase` to provide progress information to the UI. It allows to display a dynamic progress reporting which branch is being processed.

### Fixed

- Multiple fixes to `StatefulAsyncComponentBase`:
  - Fixed issue: Components now transition to "Done" state when opening files with existing results instead of "Run me!" ([#113](https://github.com/architects-toolkit/SmartHopper/issues/113))
  - Calculate changed inputs based on actual values, not on object instances, to prevent false positives when connecting new sources with same values.
  - Fixed issue: Stuck components when using Boolean toggle ([#260](https://github.com/architects-toolkit/SmartHopper/issues/260)).
  - Fixed issue: Output metrics not being set when using Boolean toggle.
- Fixed issue ([#208](https://github.com/architects-toolkit/SmartHopper/issues/208)): enabled compatibility with params in `gh_toggle_preview` tool.
- Fixed WebChatDialog not automatically closing when Rhino is closed.

## [0.4.0-alpha] - 2025-07-22

### Added

- New `RemoveLastMessage` method to `WebChatDialog` to remove messages from the chat history.
- Added GitHub Actions workflow for automatic milestone management, moves open issues/PRs to next appropriate milestone when a milestone is closed
- JSON wrapper in `OpenAI provider` to prevent passing incorrect JSON schemas to the API.
- JSON cleaner in `DeepSeek provider` to extract data from malformed responses with `enum` property.

### Changed

- Enhanced chat greeting with loading animation and improved model handling ([#255](https://github.com/architects-toolkit/SmartHopper/issues/255)), including:
  - New loading message while generating the greeting in `InitializeNewConversation`, with spinning animation.
  - Update `chat-script.js` with new function to remove messages.
  - Modified `AddMessageToWebView` to automatically add the loading class when finish reason from responses is "loading".
  - Modified `AIUtils.GetResponse` to use the default model if none is specified.
  - Modified `InitializeNewConversation` to use the default model for greeting generation (a fast and cheap model).
- Modified `WebChatDialog` constructor to pass the provider name to the base class.
- Modified the construction of `WebChatDialog` in `WebChatUtils.ShowWebChatDialog` to pass the provider name.
- Modified `GetModel` in `AIStatefulAsyncComponentBase` to use the provider's global model defined in settings if none is specified.
- Updated release workflow to automatically assign PRs to milestones
- Enhanced new-branch workflow with versioning guidance
- Using the `StripThinkTags` in all `DataProcessing` tools to avoid including reasoning text in the processed data.

### Fixed

- Fix incorrect model handling in `AIStatefulAsyncComponentBase`.
- Fixed certificate creation tests to handle CI environment constraints
- Updated `GhRetrieveComponents` to use the correct ai tool `gh_list_components` instead of `gh_get_available_components`
- Fixes "Missing required parameter: ‘response_format.json_schema' in text-list-generate with OpenAI provider" ([#259](https://github.com/architects-toolkit/SmartHopper/issues/259)).
- Fixes "Check structured output compatibility with models" ([#273](https://github.com/architects-toolkit/SmartHopper/issues/273)).

## [0.3.6-alpha] - 2025-07-20

### Added

- Added icon to `AIModelsComponent`

## [0.3.5-alpha] - 2025-07-19

### Added

- New methods in AIProvider base class:
  - Add DefaultServerUrl property
  - Added CallApi method to AIProvider base class supporting GET/POST/DELETE/PATCH
  - Added RetrieveAvailableModels method to AIProvider base class with default to empty list
- Implemented RetrieveAvailableModels, CallApi and DefaultServerUrl to existing providers (MistralAIProvider, OpenAIProvider, and DeepSeekProvider).
- New AIModelsComponent component under SmartHopper > AI categories that uses provider's RetrieveAvailableModels() to fetch model list.

### Changed

- Update providersResources access modifiers from public to internal
- Clean up AboutDialog by removing MathJax attribution
- Moved provider selection logic from AIProviderComponentBase to AIProviderComponentBase
- Moved InputsChanged method with override for including HasProviderChanged from AIStatefulAsyncComponentBase to AIProviderComponentBase

### Removed

- Removed MathJax support from chat UI since it was not properly implemented and was generating security warnings on GitHub.

## [0.3.4-alpha] - 2025-07-11

### Added

- Added `Instructions` input to `AIChatComponent` ([#87](https://github.com/architects-toolkit/SmartHopper/issues/87))
- Added `systemPrompt` parameter to `WebChatUtils.ShowWebChatDialog`
- Context manager improvements:
  - Added support for "-*" to exclude all providers/context in one go
  - Added support for space as additional delimiters in filter strings
  - Explicitly handle "*" wildcard to include all providers/context by default
- Added `gh_group` AI tool for grouping components by GUID, with support to custom names and colors
- Added `list_generate` AI tool for generating a list of items from a prompt and count ([#6](https://github.com/architects-toolkit/SmartHopper/issues/6))
- New `AITextListGenerate` component implementing `list_generate` AI tool with type 'text' ([#6](https://github.com/architects-toolkit/SmartHopper/issues/6))
- Added `Category` property to `AITool` with default value "General"
- New `Filter` class for common include/exclude patterns processing

### Changed

- Several improvements to `AIChatComponent`:
  - Updated `WebChatDialog` to use provided system prompt or fall back to default
  - Improved default system prompt for AI Chat to focus on a Grasshopper assistant, including tool call examples
  - Added `gh_group` mention to default system prompt
- Modified manifest to reflect new instructions input feature in AI Chat Component
- Modified `AITextEvaluate`, `AITextGenerate`, `AIListEvaluate` and `AIListFilter` to exclude all context using the new "-*" filter
- Code reorganization:
  - Reorganized `AIProvider`, `AIContext` and `AITool` managers
  - Code cleanup in `AIChatComponent`, `WebChatDialog` and `WebChatUtils`
  - Renamed `SmartHopper.Config` to `SmartHopper.Infrastructure`
  - Renamed `SmartHopper.Config.Tests` to `SmartHopper.Infrastructure.Tests`
- Updated `StringConverter.StringToColor` to accept argb, rgb, html and known color names as input
- Change `GetResponse` parameter from `includeToolDefinitions` to `toolFilter`
- Updated AITool constructor to require category parameter
- Categorized existing tools with DataProcessing, Components, Knowledge and Scripting categories
- Updated unit tests to include category parameter
- Integrated the new `Filter` class in `GetFormattedTools` and `GetCurrentContext`

### Removed

- Removed unnecessary `GetModel` and `GetFormattedTools` methods in `OpenAIProvider`, `MistralAIProvider` and `TemplateProvider`
- Removed `GetResponse` method from `AIStatefulAsyncComponentBase` in favor of `CallAIToolAsync`

## [0.3.3-alpha] - 2025-06-23

### WIP

- Adding LaTeX support in chat UI with the MathJax library.

### Added

- Added DeepSeek provider ([#222](https://github.com/architects-toolkit/SmartHopper/issues/222)).
- Added temperature parameter support for MistralAI, OpenAI, and DeepSeek providers.
- Added slider UI control in settings dialog for numeric parameters.
- Added reasoning support:
  - Render reasoning panels for `<think>` tags in chat UI as collapsible `<details>` blocks.
  - Exclude reasoning from copy-paste (`mdContent`) and include in HTML display (`htmlContent`).
  - Added configurable `reasoning_effort` setting (low, medium, high) for OpenAI o-series models.
  - New `StripThinkTags` method in `Config.Utils.AI`.
  - Set up OpenAI and DeepSeek to return reasoning in the response.

### Changed

- Updated default OpenAI model to gpt-4.1-mini.
- Mention `DeepSeek` as available provider in the About dialog.
- Settings dialog improvements:
  - Added dropdown support for provider settings when a list of allowed values is provided.
  - Increased max tokens for OpenAI, MistralAI and DeepSeek providers to 100000.
  - Improved descriptions.
  - Setting values that are empty or whitespace will be removed from the settings file on `UpdateProviderSettings`.
- AI providers updates:
  - Updated deprecated OpenAI max_tokens parameter to max_completion_tokens.
  - Refactored OpenAI, MistralAI, DeepSeek and TemplateProvider settings validation to use centralized validation methods.
  - Renamed `OpenAI` to `OpenAIProvider`.
  - Renamed `OpenAISettings` to `OpenAIProviderSettings`.
  - Renamed `MistralAI` to `MistralAIProvider`.
  - Renamed `MistralAISettings` to `MistralAIProviderSettings`.
  - OpenAI, MisralAI and DeepSeek now remove `<think>` tags from messages before sending them to the API, using the `StripThinkTags` method from `Config.Utils.AI`.
  - Reorganized providers settings and moved them from `AIProvider` to `AIProviderSettings`.

### Removed

- Provider settings cleanup:
  - Removed `private LoadSettings` method from `OpenAISettings`.
  - Removed `private LoadSettings` method from `TemplateProviderSettings`.
  - Removed `CreateSettingsControl`, `GetSettings` and `LoadSettings` method from `IAIProviderSettings` and all implementations.
- Removed `ConcatenateItemsToJsonList` method from `ParsingTools` since it was not used.

### Fixed

- Fixed "AI List Filter might not be working as expected" ([#220](https://github.com/architects-toolkit/SmartHopper/issues/220)).
- Fixes "Accepted feature request: Add compatibility to Magistral thinking (by MistralAI)" ([#223](https://github.com/architects-toolkit/SmartHopper/issues/223)).
- Fixed limit to 4096 tokens for AI providers in settings dialog.
- Fixed errors in validation methods of providers.
- Fixed failing settings integrity check during initialization because providers were not loaded yet.
- Fixed settings dialog dropdown values not being saved and restored from storage.

## [0.3.2-alpha] - 2025-06-15

### Added

- Added undo support to `MoveInstance`, `SetComponentPreview`, and `SetComponentLock`.
- New `ScriptTools` class in `SmartHopper.Core.Grasshopper.Tools` for Grasshopper script components, including:
  - New `script_review` AI tool for reviewing Grasshopper scripts.
  - New `script_new` AI tool for generating Grasshopper scripts.
- Added support for script components in `GhPutTools`, enabling placement of script components with code from GhJSON.
- Enhanced `GetObjectsDetails` in `GHDocumentUtils` to serialize variable input and output parameters from script components to GhJSON.
- Extended `GhPutTools` to handle variable input and output parameters when placing script components from GhJSON.
- Added support for parameter modifiers (simplify, flatten, graft, reverse) in both input and output parameters for script components in `GhPutTools` and `GHDocumentUtils`.
- New `CallAiTool` method in `AIStatefulAsyncComponentBase` to handle provider and model selection, and metrics output.
- `AiTools` now define their own endpoint.
- New icons for all components.

### Changed

- Minimum Rhino version required increased to 8.19
- Updated SmartHopper logo
- Renamed `gh_retrieve_components` by `gh_get_available_components`
- Prevent `GHDocumentUtils.GetObjectsDetails` from generating humanReadable field if value is already human readable (numbers and strings)
- Renamed `evaluateList` and `filterList` AI tools to `list_evaluate` and `list_filter`
- Renamed `evaluateText` and `generateText` AI tools to `text_evaluate` and `text_generate`
- Migrated `GhPutTools` to `Utils` in `Core.Grasshopper`
- Split AI Tools into smaller files:
  - `TextTools` into `text_evaluate.cs` and `text_generate.cs`
  - `ListTools` into `list_evaluate.cs` and `list_filter.cs`
  - `GhObjTools` into `gh_tidy_up.cs`, `gh_toggle_preview.cs`, `gh_toggle_lock.cs`, `gh_move_obj.cs`
  - `GhPutTools` into `gh_put.cs`
  - `WebTools` into `web_generic_page_read.cs`, `web_rhino_forum_read_post.cs` and `web_rhino_forum_search.cs`
  - `GhGetTools` into `gh_get.cs`, `gh_list_components.cs` and `gh_list_categories.cs`
  - `ScriptTools` into `script_new.cs` and `script_review.cs`
- Now `Put` removes all default inputs and outputs from the component before adding a new script component.
- Improved OpenAI provider to support structured output.
- Improved `script_new` in several ways:
  - Now it creates component inputs and outputs.
  - It returns the instance GUID of the created component.
- Modified `AITextGenerate`, `AITextEvaluate`, `AIListEvaluate` and `AIListFilter` to use `AIToolManager` instead of calling the AI tool directly.
- Improved components descriptions.

### Deprecated

- `GetResponse` method in `AIStatefulAsyncComponentBase` is deprecated. Use `CallAiTool` instead.

### Removed

- Removed `Eto.Forms` reference from `SmartHopper.Config`.
- Removed the `GetEndpoint` method from `AIStatefulAsyncComponentBase`.

### Fixed

- Fixed MistralAI provider not working with structured output ([#112](https://github.com/architects-toolkit/SmartHopper/issues/112)).
- Fixed OpenAI error in API URI.
- Fixed CI Signature Tests in `SmartHopper.Config.Tests`.
- Fixed OpenAI logo quality.

## [0.3.1-alpha] - 2025-05-06

### Added

- Added the "Accepted feature request: Allow for copy-paste the chat in a good format when selecting the text" ([#86](https://github.com/architects-toolkit/SmartHopper/issues/86)).
- Added support for script components in `GhGet`.
- Allow `CreateComponentGrid` for fractional row positions for components, to create a more human-like layout.
- Added `gh_tidy_up` AI tool in `GhObjTools` for arranging selected components into a dependency-based grid layout.
- New `gh_tidy_up` component.
- New `SelectingComponentBase` for components that need the button to select other components.
- New `GHJsonAnalyzer` and `GHJsonFixer` classes for analyzing and fixing GHJSON formats.

### Changed

- Improved chat UI with timestamps for messages, collapsible tool messages, inline metrics per message, button to copy codeblocks to clipboard, and better formatting.
- Reorganization of JSON models for clearer structure.
- Migrated the `GhPut` tool from the `GhPutComponent` to the `GhPutTools` class, using the `AIToolManager`.
- `DeserializeJSON` now fixes invalid InstanceGuids in Grasshopper JSON documents when deserializing.
- Moved `DependencyGraphUtils` and `ConnectionGraphUtils` from `SmartHopper.Core.Graph` to `SmartHopper.Core.Grasshopper.Graph`.
- Improved `CreateComponentGrid` in `DependencyGraphUtils`:
  - Now returns original pivots relative to the most top-left component to ensure relative positioning
  - Uses a more human-like layout with column widths based on actual component widths
  - Uses horizontal margin of 50 and vertical spacing of 80
  - Centers Params from their actual center instead of the top-left position
  - Improved by detecting islands of components, ensure connected components stay together, and use barycenter heuristic algorithm for initial layer ordering
  - Minimizes connection length
  - Aligns parents with children
- Improved `MoveInstance`:
  - Added a nice animation so that components move smoothly to their new position.
  - Skip movement if initial and target positions are the same.
- Modified `GhGetComponents` to use the new `SelectingComponentBase`.
- Implemented the new `GHJsonAnalyzer` and `GHJsonFixer` in `GhPutTools` and `GhPutComponents`.

### Fixed

- Fixed issue with tool calls in chat messages. Now the code provides exactly the json structure expected by MistralAI and OpenAI.
- Fixed tooltip visibility at the bottom of the chat.
- Fixed component placement in `GhPut` tool was too separated.
- Fixed source components in `TopologicalSort` were not sorted in reverse order.
- Limited `ghget` connections to components within the result objects set.
- Fixed `gh_tidy_up` moving components on every execution.
- Fixed `CreateComponentGrid` joining last and last-1 column together.
- (automatically added) Fixes "Panels and params position is calculated from top-left, not from center" ([#184](https://github.com/architects-toolkit/SmartHopper/issues/184)).

## [0.3.0-alpha] - 2025-04-27

### Added

- Enabled the AIChat component to execute tools in Grasshopper.
- Added optional 'Filter' input to `GhGetComponents` component for filtering by errors, warnings, remarks, selected, unselected, enabled, disabled, previewon, previewoff, previewcapable, notpreviewcapable. Supports include/exclude syntax (+/-) provided as a list of tags, each tag in a separate line, comma-separated or space-separated.
- Added optional 'Type filter' input to `GhGetComponents` component to filter by component type (params, components, inputComponents, outputComponents and processingComponents).
- Added `ConnectionGraphUtils` class in `SmartHopper.Core.Graph` namespace with method `ExpandByDepth` to expand a set of component IDs by following connections up to the given depth.
- Added `GhRetrieveComponents` component and `ghretrievecomponents` AI tool for listing Grasshopper component types with descriptions, keywords, category filters, and list of inputs and outputs.
- Added `ghcategories` AI tool in `GhTools` to list Grasshopper component categories and subcategories with optional soft string filter.
- Added new `gh_toggle_preview` AI tool in `GhObjTools` for toggling Grasshopper component preview by GUID.
- Added new `gh_toggle_lock` AI tool in `GhObjTools` for toggling Grasshopper component lock state by GUID.
- Added new `gh_move_obj` AI tool in `GhObjTools` for moving Grasshopper component pivot by GUID with absolute or relative position.
- Added `MoveInstance` method in `GHCanvasUtils` to move existing instances by GUID with absolute or relative pivot positions.
- Improved security in Providers by accepting only signed assemblies.
- Added multiple CI Tests, for example, to ensure unsigned provider assemblies are rejected by `ProviderManager.VerifySignature`, to ensure only signed assemblies are loaded by `ProviderManager.LoadProviderAssembly`, and to ensure only enabled providers are registered by `ProviderManager.RegisterProviders`.
- Added `AIToolCall.cs`, a new model for AI tool call requests.
- Added `SmartHopperInitializer.cs`, a static class for safe startup and provider initialization.
- Added `StyledMessageDialog` class in `SmartHopper.Config.Dialogs` for consistent message dialog styling with the SmartHopper logo.
- Added `WebTools` to retrieve webpages from the Internet and provide them to the AI provider.
- Added `Search Rhino Forum` webtool to query posts in Rhino Forum.
- Added `Get Rhino Forum Post` webtool to retrieve full JSON of a Rhino Discourse forum post by ID.

### Changed

- Renamed the 'Branches Input' and 'Processed Branches' parameters to 'Data Count' and 'Iterations Count' in `DeconstructMetricsComponents`. Improved descriptions for both parameters.
- Modified `FilterListAsync` in `ListTools` to return indices instead of filtered list items, with `AIListFilter` component now handling the final list construction.
- Renamed `GhGetSelectedComponents` (GhGetSel) to `GhGetComponents`.
- Moved `GhGet` execution logic to external tools managed by `ToolManager`.
- Improved `ghget` tool's `typeFilter` input: supports include/exclude syntax (+/-) with multiple tokens (params, components, input, output, processing) and updated schema description with definitions and examples.
- Reorganized `SmartHopper.Core.Grasshopper` files in subfolders that match the namespace.
- Isolated settings so providers access them only via `ProviderManager`, not directly via `SmartHopperSettings`.
- SmartHopper icon is now used for all dialogs within SmartHopper (about, settings, messages and ai chat)

### Removed

- `GhGetComponent` was replaced by `GhGetSelectedComponents` (GhGetSel) and renamed back to `GhGetComponents`.
- Removed support for net48. From now on, Rhino 8 or later is required.
- Removed `ToolFunction` and `ToolArgument` in `AIResponse`, in favor of the more flexible `AIToolCall`.

### Fixed

- Fixed double‐encryption of sensitive settings in `SettingsDialog.SaveSettings()` causing unreadable API keys
- Fixed mismatch between in-memory and on-disk `TrustedProviders` when prompting in `ProviderManager.LoadProviderAssembly()`
- Fixed a bug in `DataProcessor` where results were being duplicated when multiple branches were grouped together to unsuccessfully prevent unnecessary API calls [#32](https://github.com/architects-toolkit/SmartHopper/issues/32)
- Fixed inconsistent list format handling between `AIListEvaluate` and `AIListFilter` components.
- Fixed `MistralAI` provider not loading `AI Tools`.
- Fixed `GhGetComponent` select functionality that was accidentally omitted in the new `GhTools`.

## [0.2.0-alpha] - 2025-04-06

### Added

- **Modular AI providers**: OpenAI and MistralAI providers are now separate, dynamically loaded plugins; a template provider is available for building custom providers.
- **AI Chat component**: New interactive chat component with a WebView-based chat dialog, message bubbles, and Markdown rendering.
- **Provider selection**: Added a "Default" provider option and a global default provider setting in the settings dialog.
- **SmartHopper tab**: Added a custom icon for the SmartHopper tab in Grasshopper.
- **Markdown support**: Chat messages are now rendered as Markdown with support for headings, code blocks, blockquotes, and inline formatting.
- **Context system**: Added context filtering by provider and key, plus automatic time and environment context in the AI Chat component.
- **Documentation**: Added a "Supported Data Types" section to README.md.

### Changed

- **AIChat execution**: The AI Chat component now always runs when the Run parameter is true, regardless of input changes.
- **Chat UI**: Improved chat dialog layout with responsive sizing, text wrapping, message selection and copying, and single-dialog-per-component behavior.
- **About dialog**: Restyled with smaller fonts, a minimum size, and an AI-generated content disclaimer.
- **Release packaging**: Release builds now produce separate Rhino8-Windows and Rhino8-Mac zip files.
- **Settings menu**: Rewrote the settings menu using Eto.Forms for cross-platform compatibility.
- **AI Context component**: Renamed to AI File Context.

### Fixed

- Fixed AI provider state not being saved or restored in Grasshopper files ([#41](https://github.com/architects-toolkit/SmartHopper/issues/41)).
- Fixed AI Chat using the default provider correctly when "Default" is selected.
- Fixed settings menu hiding on Windows ([#94](https://github.com/architects-toolkit/SmartHopper/issues/94)).
- Fixed AI Chat freezing Rhino ([#85](https://github.com/architects-toolkit/SmartHopper/issues/85)).
- Fixed settings menu incompatibility with Mac ([#12](https://github.com/architects-toolkit/SmartHopper/issues/12)).
- Added AI disclaimer to the chat and about dialogs ([#114](https://github.com/architects-toolkit/SmartHopper/issues/114)).
- Fixed chat dialog freezing and taskbar focus issues.

### Removed

- Removed OpenAI and MistralAI providers from the legacy SmartHopper.Config project.
- Removed the HtmlAgilityPack dependency.

## [0.1.2-alpha] - 2025-03-17

### Changed

- Updated pull-request-validation.yml workflow to use version-tools for version validation
- Improved PR title validation with more detailed error messages and support for additional conventional commit types
- Added "security" as a valid commit type in PR title validation
- Modified update-dev-version-date.yml workflow to create a PR instead of committing changes directly to the branch

### Removed

- Removed Test GitHub Actions workflow

### Fixed

- Fixed version badge update workflow to only modify the version badge and not affect other badges in README.md
- Fixed badge addition logic in version-tools action to properly handle cases when badges don't exist
- Fixed security-patch-release.yml workflow to create a PR instead of pushing directly to main, resolving repository rule violations
- Fixed version-calculator to always perform the requested increment type without conditional logic, ensuring consistent behavior
- Fixed security-patch-release.yml workflow to create a release draft only when no PR is created
- Added new security-release-after-merge.yml workflow to create a release draft when a security patch PR is merged
- Fixed GitHub release creation by removing invalid target_commitish parameter

### Security

- (automatically added) Security release to update all workflow actions to the latest version.
- Updated several github workflows to use the latest version of actions:
  - Updated tj-actions/changed-files from v45.0 to v46.0.1
  - Updated actions/checkout to v4 across all workflows
  - Updated actions/setup-dotnet to v4
  - Updated actions/upload-artifact to v4
  - Updated actions/github-script to v7
- Enhanced pull-request-validation.yml workflow with improved error logging for version and PR title checks
- Added new security-patch-release.yml workflow for creating security patch releases outside the milestone process
- Implemented GitHub Actions security best practices by pinning actions to full commit SHAs instead of version tags
- Updated security-patch-release.yml workflow to create a PR instead of pushing directly to main, resolving repository rule violations

## [0.1.1-alpha] - 2025-03-03

### Added

- Added the new GhGetSelectedComponents component.
- Added the new AiContext component ([#40](https://github.com/architects-toolkit/SmartHopper/issues/40)).
- Added the new ListTools class with methods:
  - `FilterListAsync` (migrated from `AIListFilter` component)
  - `EvaluateListAsync` (migrated from `AIListEvaluate` component)

### Changed

- Updated README.md to better emphasize the plugin's ability to enable AI to directly read and interact with Grasshopper files.
- New About menu item using Eto.Forms instead of WinForms.
- Refactored AI text evaluation tools to improve code organization and reusability:
  - Added generic `AIEvaluationResult<T>` for standardized tool-component communication
  - Created `ParsingTools` class for reusable AI response parsing
  - Created `TextTools` with method `EvaluateTextAsync` (replacement of `AiTextEvaluate` main function)
  - Added `GenerateTextAsync` methods to `TextTools` (migrated from `AITextGenerate` component)
  - Updated `AITextGenerate` component to use the new generic tools
  - Added regions in `TextTools` to improve code organization
- Refactored AI list processing tools to improve code organization and reusability:
  - Added `ParseIndicesFromResponse` method to `ParsingTools` for reusable response parsing
  - Added `ConcatenateItemsToJson` method to `ParsingTools` for formatting list data
  - Added `ConcatenateItemsToJsonList` method to `ParsingTools` for list-to-JSON conversion
  - Added regions in `ListTools` and `ParsingTools` to improve code organization
  - Updated `AIListFilter` component to use the new generic tools
  - Updated `AIListEvaluate` component to use the new generic tools
  - Fixed error handling in list processing components to use standardized error reporting
  - Improved list processing to ensure entire lists are processed as a unit

### Fixed

- Restored functionality to set Persistent Data with the GhPutComponents component.
- Restored functionality to generate pivot grid if missing in JSON input in GhPutComponents.
- AI messages will only include context if it is not null or empty.

## [0.1.0-alpha] - 2025-01-27

### Added

- Added the new AITextEvaluate component.

### Changed

- Renamed the AI List Check components to AI List Evaluate.
- Improved AI provider's icon visualization.

### Removed

- Removed components based on the old Component Base.
- Removed the code for the old Component Base.

### Fixed

- Fixed Feature request: Full rewrite of the Component Base ([#20](https://github.com/architects-toolkit/SmartHopper/issues/20))
- Fixed Feature request: AI Text Check Component ([#4](https://github.com/architects-toolkit/SmartHopper/issues/4))

## [0.0.0-dev.250126] - 2025-01-26

### Added

- Added a new Component Base for AI-Powered components, including these features:
  - Debouncing timer to prevent fast recalculations
  - Enhanced state management system with granular state tracking
  - Better stability in the state management, that prevents unwanted recalculations
  - Store outputs and prevent from recalculating on file open
  - Store outputs and prevent from recalculating on modifying Graft/Flatten/Simplify
  - Persistent error tracking through states
  - Compatibility with button and boolean toggle in the Run input
  - Compatibility with Data Tree processing (Input and Output)
  - Manual cancellation while processing
- Added a new library with testing components.

### Changed

- General clean up and refactoring, including the suppression of unnecessary comments, and the removal of deprecated features.
- Migrate AI Text Generate component to use the new Component Base.
- Refactor DataTree libraries in Core to unify and simplify functionality.

### Fixed

- Fixed lack of comprehensive error when API key is not correct ([#13](https://github.com/architects-toolkit/SmartHopper/issues/13))
- Fixed Changing Graft/Flatten from an output requires recomputing the component ([#7](https://github.com/architects-toolkit/SmartHopper/issues/7))
- Fixed Feature request: Store outputs and prevent from recalculating on file open ([#8](https://github.com/architects-toolkit/SmartHopper/issues/8))
- Fixed Bug: Multiple calls to SolveInstance cause multipe API calls (in dev branch) ([#24](https://github.com/architects-toolkit/SmartHopper/issues/24))

## [0.0.0-dev.250104] - 2025-01-04

### Added

- Added metrics for AI Provider and AI Model in AI-Powered components ([#11](https://github.com/architects-toolkit/SmartHopper/issues/11))

### Fixed

- Fixed bug with the Model input in AI-Powered components ([#3](https://github.com/architects-toolkit/SmartHopper/issues/3))
- Fixed model parameter handling in IAIProvider interface to ensure proper model selection across providers ([#3](https://github.com/architects-toolkit/SmartHopper/issues/3))
- Fixed issue with AI response metrics not returning the tokens used in all branches, but only the last one ([#2](https://github.com/architects-toolkit/SmartHopper/issues/2))

## [0.0.0-dev.250101] - 2025-01-01

### Added

- Initial release of SmartHopper
- Core plugin architecture for Grasshopper integration
- Base component framework for custom nodes
- GitHub Actions workflow for automated validation
  - Version format checking
  - Changelog updates verification
  - Conventional commit enforcement
- Comprehensive documentation and examples
  - README with setup instructions
  - CONTRIBUTING guidelines
