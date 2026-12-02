# MCP Server

Loopback-only MCP transport that exposes SmartHopper's existing `AITool` catalog to external MCP clients without reimplementing GhJSON or the in-process tool pipeline.

---

## Metadata

| Property | Value |
| --- | --- |
| **Source Code** | `src/SmartHopper.Infrastructure/Mcp/` |
| **Since Version** | ? |
| **Last Updated** | 2026-09-21 |
| **Documentation Maintainer** | Devin AI |

_Note: This documentation was written by AI on its own. It may contain some mistakes. If you would like to help, read this documentation and delete this comment if everything is okay._

---

## Why Read This?

Read this if you want to understand how SmartHopper's existing tools are exposed over MCP, how the loopback server is started and stopped, and which tools are hidden by default because they mutate the Grasshopper canvas.

You should also read this if you are:

- wiring the `SmartHopperMcpServerComponent` into a Grasshopper definition
- adding or renaming `AITool` implementations that should appear in MCP
- changing the server's security posture, tool allow-list behavior, or mutating-tool policy
- debugging how `tools/list` and `tools/call` map to `AIToolManager` and `AIToolCall`
- adding static MCP resources or prompts

## End-User Guide

### Overview

SmartHopper's MCP surface is opt-in and local-only. A Grasshopper component starts a shared server on loopback, and MCP clients connect to that server to discover and invoke SmartHopper tools.

The user-facing component is `SmartHopperMcpServerComponent` in `src/SmartHopper.Components/Mcp/`. It exposes the server through these inputs and outputs:

- Inputs:
  - `Enable` — starts or stops the shared server.
  - `Port` — TCP port to bind on loopback.
  - `BearerToken` — optional static bearer token.
  - `Allow Editing` (`AE`) — whether tools marked as mutating may be exposed.
  - `Auto-approve changes` (`AA`) — when true, canvas mutations requested through this server are applied without showing the review dialog. Undo is still recorded. Defaults to false.
  - `Allow View Control` (`AV`) — when true, tools in the `Canvas.ViewControl` category (`canvas_view`) are exposed so clients can move the canvas viewport. Defaults to false.
  - `Allow External Tools` (`ET`) — when true, tools annotated `openWorldHint` (local file reads/writes, URL fetches, AI provider calls) are exposed. Defaults to false.
- Outputs:
  - `Url` — the loopback endpoint when running: `http://127.0.0.1:<port>/mcp`. No LAN URL is advertised.
  - `Status` — a short status string.

### Default Configuration

| Setting | Default | Notes |
| --- | --- | --- |
| Port | `26929` | Matches Cordyceps' default for easier documentation parity. |
| Bearer token | empty | Empty means no bearer auth; loopback-only still applies. |
| Enabled tools | `null` | Null or empty means the full read-only surface is eligible. |
| Allow editing (`ExposeMutatingTools`) | `false` | Mutating tools stay hidden unless explicitly allowed. |
| Auto-approve changes (`BypassMutationsApproval`) | `false` | Opt-in per server instance; skips the review dialog for mutations requested through that server. |
| Allow view control (`AllowViewControl`) | `false` | `Canvas.ViewControl`-category tools (`canvas_view`) stay hidden unless explicitly allowed. |
| Allow external tools (`AllowExternalTools`) | `false` | `openWorldHint`-annotated tools stay hidden unless explicitly allowed. |
| Server name | `smarthopper` | Reported during MCP `initialize`. |
| Server version | assembly informational version fallback | Can be overridden from options. |
| Bind address | loopback only | Always `127.0.0.1`, never wildcard or LAN addresses. |

### Security Posture

- **Loopback only.** The raw `TcpListener` always binds `127.0.0.1`; it shares no http.sys state and needs no URL ACL, firewall exception or elevation.
- **No native LAN transport.** Bearer authentication does not encrypt HTTP; no option can make the listener public, even with a token. An intentionally configured remote workflow must use an authenticated encrypted tunnel to loopback, not a plaintext forwarding proxy.
- **Loopback peer guard.** Non-loopback peers are always rejected as defence in depth.
- **Loopback `Host` guard.** Only literal loopback and `localhost` names pass; machine hostnames, LAN addresses and DNS aliases are rejected.
- **Cross-origin guard.** Requests carrying a non-loopback `Origin` or `Referer` header are rejected. Browsers always attach `Origin` to `fetch()` POSTs, so a website cannot drive the tool surface even when no bearer token is configured; MCP clients send neither header.
- **Bearer token optional.** If a token is configured, requests without `Authorization: Bearer ...` are rejected with HTTP 401. When no token is set, the component's `Status` output explicitly warns that any local process can call the server.
- **Read-only by default.** Tools that alter the canvas are hidden unless `Allow Editing` (`ExposeMutatingTools`) is enabled.
- **Viewport control is opt-in.** `Canvas.ViewControl`-category tools such as `canvas_view` are hidden unless `Allow View Control` (`AllowViewControl`) is enabled, even though they do not mutate the document.
- **External interaction is opt-in.** Tools annotated `openWorldHint` — local file reads/writes (`file2md`, `rhino_read_3dm`, `rhino_get_geometry_3dm`, `gh_document_open`, `gh_document_save`), arbitrary URL fetches (`web2md`, Discourse tools), and AI provider calls (`gh_generate`, `script_generate`, `script_edit`, `script_review`, `img2text`, `providers_models`) — are hidden unless `Allow External Tools` (`AllowExternalTools`) is enabled, so an unauthenticated loopback client cannot read arbitrary files, reach the network, or spend provider credits. Canvas-scoped reads such as `gh_get` or the screenshot tools are unaffected because they only expose the document the server already owns.
- **Disabled tools are never exposed.** If `AITool.Enabled` is `false`, the tool is hidden from MCP regardless of the allow-list or mutating-tool policy.
- **Tool surfaces are enforced.** Tools without `AIToolSurface.Mcp`, including WebChat control tools such as `plan_propose` and internal-only component-backing tools (`text2text`, `text2boolean`, `text2json`, `textlist2boolean`, `list_filter`, `text2img`, `speech_generate`), remain hidden even when named in an MCP allow-list.
- **Allow-list overrides the mutating, view-control, and external-tool filters.** If `EnabledTools` is set, only those tools are exposed; this overrides `ExposeMutatingTools`, `AllowViewControl`, and `AllowExternalTools` but not the `Enabled` flag.
- **No file-system or shell access.** MCP only exposes existing `IAIToolProvider` tools.
- **No payload logging.** Requests are logged without GhJSON payload contents.
- **Review-by-default for mutations.** Even with `Allow Editing` on, every canvas mutation still goes through the consent review unless the serving component explicitly enables `Auto-approve changes`.

### What Mutating Tools Mean

A tool is considered mutating when its `AITool.MutatesCanvas` flag is `true`.

- `true` is the default for new tools.
- Read-only, query, validation, and transformation tools should set `mutatesCanvas: false`.
- MCP exposure uses the flag instead of name-prefix heuristics.

That means tools such as `gh_get`, `gh_list_components`, `gh_list_categories`, `gh_diff`, `gh_patch_validate`, `canvas_screenshot`, and `viewport_screenshot` stay visible by default, while canvas-changing tools remain hidden unless explicitly enabled. Separately, `Canvas.ViewControl`-category tools (`canvas_view`) are hidden by default because they move the user's viewport — they require `AllowViewControl` even though `MutatesCanvas` is `false` — and `openWorldHint` tools that interact with the local file system, the network, or AI providers (`file2md`, `web2md`, `gh_document_open`, `gh_document_save`, `script_review`, `img2text`, `providers_models`, the Discourse readers) require `AllowExternalTools`.

### What Enabled Means

A tool is considered enabled when its `AITool.Enabled` flag is `true` (the default). Tools marked `enabled: false` are hidden from both the in-process provider tool list and the MCP `tools/list` endpoint. This is used for experimental or unsupported tools regardless of their category.

## Developer Reference

### Tool Mapping

`JsonRpcDispatcher` exposes the following MCP methods:

| MCP method | SmartHopper behavior |
| --- | --- |
| `initialize` | Returns protocol version `2025-03-26`, server name, version, supported capabilities, and an `instructions` field warning that the session is bound to the document hosting the server component (see Document Lifetime Binding below). |
| `tools/list` | Uses `AIToolMcpAdapter.BuildDescriptors()` to project the `AIToolManager` catalog. Each tool descriptor includes `inputSchema`, `outputSchema`, `tags`, and MCP `annotations`. |
| `tools/call` | Resolves the named tool, builds `AIToolCall`, executes it through the adapter, and wraps the result in MCP content — ordered native `image` blocks for typed `ToolResultImage` images (and legacy screenshot payloads) followed by a `text` block, `text` otherwise. |
| `notifications/initialized` | Acknowledged as a notification. |
| `ping` | Lightweight health check. |
| `resources/list` | Returns static documentation URIs exposed by `IMcpResourceProvider`. |
| `resources/read` | Returns `{ "contents": [ { "uri", "mimeType", "text" } ] }` for the requested URI. |
| `prompts/list` | Returns reusable prompt names and descriptions from `IMcpPromptProvider`. |
| `prompts/get` | Returns `{ "description", "messages": [ { "role", "content": { "type", "text" } } ] }` for the requested prompt name. |
| `GET /health` | HTTP-only endpoint returning `{"status":"ok"}`; not a JSON-RPC method. |

### Tool Metadata

Every `AITool` now carries metadata that the adapter projects into the MCP `tools/list` response:

| Field | Source | Purpose |
| --- | --- | --- |
| `description` | `AITool.Description` | Prefixed with `[Read-only]` or `[Mutates canvas]` and appended with category tags for broad client compatibility. |
| `inputSchema` | `AITool.ParametersSchema` | JSON schema for tool arguments. |
| `outputSchema` | `AITool.OutputSchema` | JSON schema describing the successful call's MCP `structuredContent` contract. Binary payloads projected into native MCP content blocks must not be required here. |
| `tags` | `AITool.Tags` | Category and behavior tags (e.g., `canvas`, `scripting`, `read-only`, `mutating`). |
| `annotations` | `AITool.Annotations` | MCP hints: `readOnlyHint`, `destructiveHint`, `openWorldHint`, `idempotentHint`, `title`. |

Two self-documenting tools help clients discover the surface:

- `smarthopper_readme` — returns topic-based operational instructions (renamed from `instruction_get`).
- `smarthopper_workflows` — returns canonical tool chains for common tasks.
- `smarthopper_tool_help` — returns metadata for a specific tool by name.

### `tools/call` Payload Contract

The adapter expects MCP clients to send a tool name and a JSON object of arguments. That object is forwarded directly into `AIToolCall.Arguments`.

1. MCP sends `{"method":"tools/call","params":{"name":"gh_get","arguments":{...}}}`.
2. `JsonRpcDispatcher` resolves the tool by name.
3. `AIToolMcpAdapter` checks the tool exists, then `AITool.Enabled`, then `EnabledTools`, then `ExposeMutatingTools`/`AITool.MutatesCanvas` and `AllowViewControl`/`AITool.Category`.
4. `AIToolMcpAdapter` builds an `AIToolCall` and invokes it through the configured executor (`AIToolCall.Exec()` by default).
5. The adapter extracts the last `AIInteractionToolResult` from `AIReturn.Body` and returns it as the MCP response payload; if no tool result is present, the adapter falls back to the first Tool/Provider/Network error or an empty object.

Results carrying typed `ToolResultImage` entries (`McpToolCallResult.Images`, populated from the result interaction's images by `AIToolMcpAdapter`) emit each model-visible image (`SendToModel`, non-empty data, `image/*` MIME) as a native MCP `image` content block (`{type:"image", data, mimeType}`) in production order, **before** the `text` block carrying the JSON payload. Image bytes never appear in the JSON payload or `structuredContent`; `structuredContent` carries the compact payload metadata plus `nativeImageOrder`, the asset IDs of the emitted model-visible blocks in order, so clients can correlate blocks with descriptors. When the result reports helper/enrichment metrics (`ExtraMetrics`), they are forwarded verbatim under `_meta["smarthopper/helperUsage"]` on success **and** error results — never inside text or structured content.

For document tools (`file2md`, `web2md`), the payload describes visual evidence through the `consumerSupportsImages` tri-state contract: `true` yields native image blocks for model-visible renders/assets; `false` produces page-linked textual visual evidence through the configured vision helper and emits no native image blocks; omitted reports `consumerCapability: "unknown"` with `clientAdaptationRequired: true`, preserving the original evidence without an unconsented provider call. MCP image-block transport never implies the remote model accepts images — the client decides consumption.

Internally, `canvas_screenshot`, `viewport_screenshot`, and `canvas_hi-res_screenshot` produce `{ imageBase64, mimeType, width, height }` (plus `viewName` for a Rhino viewport). The dispatcher maps that payload to one native `image` block and strips the binary field from both the metadata text block and `structuredContent`; the screenshot tools' advertised `outputSchema` therefore describes only the remaining metadata (`mimeType`, `imageAudience`, dimensions, optional `viewName`/`savedTo`) and must not require `imageBase64`. Ordinary JSON results stay text-only. Both tools accept an optional `savePath` that also writes the PNG to disk (creating parent directories) and reports the normalized path as `savedTo`. Capture is marshalled to Rhino's UI thread and dimensions are limited to 4096 pixels per axis. Screenshot payloads can contain sensitive project information; use bearer authentication when other local processes are not trusted and avoid forwarding captures to external services without user intent.

### Idempotent Mutation Retries

Mutating `tools/call` invocations accept an optional `requestId` argument. `McpMutationReservations` binds each `(server generation, session, tool, requestId)` to the first reserved document binding and outcome for ~10 minutes (bounded per session). A retry with the same key and identical arguments joins or replays the recorded operation — including an in-flight one, which it observes with a bounded budget (`operation_in_progress` while still owned) — so a dropped connection cannot apply the same canvas change twice. The same key with different arguments is an `idempotency_conflict`. `requestId` is ignored for read-only tools and on non-MCP surfaces; replay guarantees end at reservation expiry or server restart.

### Document Lifetime Binding

The server's lifetime is owned by the component instance inside the hosting document (`McpServerLifecycle` ref-count). When the Grasshopper canvas swaps to another document the host document receives `GH_DocumentContext.Unloaded`, the component releases its hold, and the last holder's release stops the server — mid-request if a call is in flight. This makes document-activation tools self-severing over MCP: `gh_document_new`, `gh_document_switch` and `gh_document_open` can never return their result when the document being left hosts the last enabled server component.

Mitigations:

- The `initialize` result's `instructions` field warns clients that the session lives only while the host document is shown.
- `GhDocumentAccess.Describe` reports `hostsMcpServer` per document (surfaced by `gh_document_list`, `gh_document_new`, `gh_document_open`).
- On the MCP surface (`AIToolSurface.Mcp`), `GhDocumentTools.ThrowIfDisconnectsMcp` refuses document activation with an actionable error whenever the current document hosts the last enabled server component. Passing `allowDisconnect: true` proceeds anyway; Chat/Direct surfaces, already-active targets, and multi-host setups (another open document also hosts an enabled component, so the shared server survives) are unaffected.

The server restarts automatically when the host document is shown again in the canvas: the reload schedules a solution, `SolveInstance` re-acquires the lifecycle slot, and the component reports `Running` again.

### Auto-Approve Consent Policy

`McpServerOptions.BypassMutationsApproval` (component input `Auto-approve changes`) flows into `MutationInvocationContext.BypassMutationsApproval` when the adapter builds the call. `ConsentGate.RequestAsync` short-circuits before presenter resolution when `Surface == AIToolSurface.Mcp` and the flag is set, returning `Approved` with every proposal item key — the review dialog is never invoked and undo recording is unaffected. Any other surface, or an MCP server with the flag off, keeps the interactive review.

### Compact Validation Errors

When argument validation fails (`SHRuntimeMessageOrigin.Validation`), the MCP error payload includes only the called tool's `expectedSchema` plus the error message — the full tool catalog is never echoed inside an error response.

### Shared Agent Knowledge, Resources, and Prompts

`AgentKnowledgeCatalog` is the canonical runtime source for Grasshopper and SmartHopper guidance. It reads immutable Markdown embedded under `src/SmartHopper.Infrastructure/Resources/Mcp/` and serves three consumers:

1. `StaticMcpResourceProvider` projects catalog documents as MCP `docs:///` resources.
2. The in-process `smarthopper_readme` and `smarthopper_workflows` AITools return the same documents to WebChat agents.
3. `WebChatUtils.CreateWebChatRequest` prepends the internal `assistant-core` document to every WebChat system prompt before caller/user specialization.

This prevents MCP, the canvas assistant, and `AIChatComponent` from maintaining divergent copies of foundational knowledge or workflows.

Resources include:

- `docs:///grasshopper-foundations` — components, parameters, wires, dependency flow, and solution behavior.
- `docs:///grasshopper-data-trees` — item/list/tree structure, paths, access modes, and matching.
- `docs:///grasshopper-definition-design` — algorithm design, organization, robustness, and maintenance.
- `docs:///grasshopper-geometry` — units, tolerances, domains, directions, and geometry types.
- `docs:///grasshopper-debugging` and `docs:///grasshopper-performance` — diagnosis and optimization.
- `docs:///grasshopper-scripting-csharp`, `docs:///grasshopper-scripting-python`, and `docs:///grasshopper-scripting-vb` — language-specific script-component guidance.
- `docs:///smarthopper-tool-strategy`, `docs:///smarthopper-providers`, `docs:///smarthopper-research`, and `docs:///source-policy` — SmartHopper operation and evidence rules.
- `docs:///smarthopper-readme` and `docs:///smarthopper-workflows` — topic index and canonical tool chains.
- `docs:///ghjson-schema` — GhJSON/GhPatch specification linked from `SmartHopper.Core.Grasshopper/Resources/GhJsonSpec/v1.0/specification.md`.
- `docs:///tool-help/{toolName}` — live per-tool metadata produced by `smarthopper_tool_help`.

`assistant-core` is deliberately not listed as an MCP resource. MCP clients opt into behavior through prompts, while WebChat always receives the core through request composition.

Prompts (`StaticMcpPromptProvider`):

- `prompts:///grasshopper-expert`
- `prompts:///definition-builder`
- `prompts:///canvas-debugger`
- `prompts:///script-writer`
- `prompts:///performance-reviewer`

Prompts remain pure behavioral templates: they refer to resources and tools but do not execute them. External source material is curated and embedded at build time instead of fetched automatically during prompt construction.

### Thread Safety and Concurrency

The dispatcher splits methods into two lanes. Control-plane methods (`initialize`, `ping`, `notifications/*`, `tools/list`) are never gated and always answer promptly. Long-running methods (`tools/call`, `resources/*`, `prompts/*` — provider callbacks may touch the document, so they are not assumed UI-independent) must be admitted into a bounded lane of 12 slots within ~1 s; excess calls are rejected promptly with a `server_busy` internal error rather than queued unboundedly. With the transport cap at 16 concurrent requests, this keeps at least 4 slots of headroom for control methods under full tool saturation.

Canvas-commit serialization is not the dispatcher's job: document writes are serialized per bound document by `GrasshopperMutationUndoCoordinator`, the shared mutation coordinator used by MCP, chat, and direct tool surfaces alike. Mutations bound to different documents may proceed concurrently. The actual UI thread marshalling, when required by a tool, is handled by the tool's execution path (the default executor invokes `AIToolCall.Exec()`); UI admission is bounded via `BoundedUiPost`, which reports `canvas_busy` on overload instead of queuing late callbacks.

```csharp
var options = new McpServerOptions
{
    Port = 26929,
    BearerToken = null,
    ExposeMutatingTools = false,
    AllowViewControl = false,
    EnabledTools = null,
    ServerName = "smarthopper",
};
```

```csharp
var adapter = new AIToolMcpAdapter(options);
var server = McpServerLifecycle.Acquire(this, options);
try
{
    var descriptors = adapter.BuildDescriptors();
}
finally
{
    McpServerLifecycle.Release(this, options.Port);
}
```

`McpServerLifecycle` is ref-counted:

- `Acquire(object key, McpServerOptions options)` starts the shared server for a port when needed.
- `Release(object key, int port)` stops it when the last holder leaves.
- `Find(int port)` returns the currently running instance, if any.

### Code-Level Notes

- `McpServerOptions.Clone()` is used when the lifecycle creates the shared server, so later input edits do not mutate a running instance.
- `AIToolMcpAdapter.IsExposed(string toolName)` returns `false` for unknown tools.
- `BuildDescriptors()` sorts descriptors by name after filtering.
- `ExecuteAsync()` returns a tool error if the adapter cannot resolve or run the requested tool.
- `AITool.Enabled` is the master on/off switch; disabled tools are never exposed via MCP or in-process provider calls.
- `McpServerOptions.EnabledTools` is an allow-list; when non-empty, it overrides the mutating-tool policy but not the `Enabled` flag.
- Mutating-tool gating comes from `AITool.MutatesCanvas`, not from tool-name prefixes.
- `ParseSchema()` falls back to a minimal `{"type":"object"}` schema when a tool's `ParametersSchema` is missing or invalid.
- `McpServer` enforces request limits during the read, not after: headers are capped at 16 KiB, `POST /mcp` requires an explicit `Content-Length` (411 otherwise) of at most 256 KiB (413 above), and every socket read/write is bounded by a 15 s timeout so stalled clients cannot hold connections open.
- At most 16 requests run concurrently; extra connections get HTTP 503 and are closed.
- The accept loop applies backoff after transient errors and stops cleanly — setting `IsRunning` to `false` — after 20 consecutive failures, so a dead server never reports itself as running.

### Representative API Usage

```csharp
var options = new McpServerOptions
{
    Port = 26929,
    BearerToken = "",
    ExposeMutatingTools = false,
};

var adapter = new AIToolMcpAdapter(options, () => AIToolManager.GetTools(), call => call.Exec());
var descriptors = adapter.BuildDescriptors();
```

```csharp
var server = McpServerLifecycle.Acquire(this, options);
var running = McpServerLifecycle.Find(options.Port);
if (running != null)
{
    // server is shared across all holders of the same port
}
McpServerLifecycle.Release(this, options.Port);
```

## Architecture & Design

### Architecture Overview

MCP is an additional client surface, not a replacement for SmartHopper's existing tool pipeline. The server sits on top of the current `AIToolManager` and reuses the same `AITool` implementations that Grasshopper already uses.

The main design goals are:

1. keep GhJSON schema work inside existing tools and `ghjson-dotnet`
2. keep the transport loopback-only and opt-in
3. keep canvas mutations serialized on the UI thread
4. keep read-only tools visible by default while mutating tools stay hidden unless opted in

### Project Layout

Phase 1 is implemented under `src/SmartHopper.Infrastructure/Mcp/` rather than a separate project.

- `McpServer.cs` — loopback HTTP transport over a raw `TcpListener`, loopback peer/Host/Origin guards, bearer-token auth, request limits, concurrency cap, per-request I/O timeouts
- `JsonRpcDispatcher.cs` — MCP method dispatch and result shaping
- `AIToolMcpAdapter.cs` — projects `AIToolManager` into MCP descriptors and calls
- `McpServerOptions.cs` — port, token, allow-list, mutating-tool, auto-approve, and view-control settings
- `McpServerLifecycle.cs` — ref-counted singleton server manager
- `McpToolCallCache.cs` — ~10-minute in-memory idempotency cache for mutating `tools/call` retries keyed by `requestId`
- `McpToolDescriptor.cs` / `McpToolCallResult.cs` — protocol DTOs
- `McpResource.cs` / `McpPrompt.cs` / `McpPromptMessage.cs` — resource and prompt DTOs
- `IMcpResourceProvider.cs` / `IMcpPromptProvider.cs` — provider contracts
- `EmbeddedMcpResourceLoader.cs` — discovers and reads embedded Markdown content by file name
- `AgentKnowledgeCatalog.cs` — canonical document/topic/workflow registry and WebChat core-prompt composer
- `StaticMcpResourceProvider.cs` / `StaticMcpPromptProvider.cs` — MCP adapters over embedded knowledge and prompts
- `Resources/Mcp/**/*.md` — compiled-in Markdown content for resources and prompts
- `McpToolExecutor.cs` — helper that executes AITools for `docs:///tool-help/{toolName}` content

The component entry point lives in `src/SmartHopper.Components/Mcp/SmartHopperMcpServerComponent.cs`.

### Phased Rollout

| Phase | Deliverable | Scope |
| --- | --- | --- |
| 0 | Design doc | No code. |
| 1 | Transport and tool bridge | Loopback server, `tools/list`, `tools/call`, read-only tools by default. |
| 2 | Resources | `resources/list`, `resources/read`, embedded docs. |
| 3 | Prompts | `prompts/list`, `prompts/get`. |
| 4 | LAN exposure removed | Loopback-only transport. The component input and options surface are gone; nothing can request a non-loopback bind. |
| 5 | Streamable HTTP / SSE | Long-running streaming transport support. |

Phases 2 and 3 are implemented as static providers sourced from existing AITools and `/docs` Markdown.

### Decision Points

- **Project placement.** Phase 1 ships under Infrastructure, not as a separate `SmartHopper.Mcp` project.
- **Default port.** `26929` is kept for parity with Cordyceps.
- **Mutating tools off by default.** `McpServerOptions.ExposeMutatingTools = false` and `AITool.MutatesCanvas` control exposure.
- **View-control tools off by default.** `McpServerOptions.AllowViewControl = false` and `AITool.Category == "Canvas.ViewControl"` gate viewport-control tools such as `canvas_view`.
- **Component path.** The component lives at `SmartHopper.Components/Mcp/SmartHopperMcpServerComponent.cs`.
- **Component-name aliasing.** The orchestration layer already handles aliasing through `ComponentNameAliases` in `SmartHopper.Core.Grasshopper.Utils.Canvas`; no extra MCP-side alias layer is introduced.
- **Shared agent knowledge.** `AgentKnowledgeCatalog` owns stable embedded guidance and workflow parsing. MCP resources, in-process instruction tools, and WebChat prompt composition consume that catalog instead of maintaining separate copies. The GhJSON spec remains linked from the existing `SmartHopper.Core.Grasshopper` snapshot. MCP prompts stay pure and refer clients to resources/tools for focused content.

### Relationship to GhJSON and Cordyceps

- `ghjson-dotnet` remains the single source of truth for GhJSON.
- SmartHopper does not import `GhJSON.Core` or `GhJSON.Grasshopper` from the MCP transport layer.
- The transport shape is structurally adapted from Cordyceps, but tool discovery is projected from `AIToolManager` instead of reflection-based attributes.
- Existing SmartHopper tools remain the source of behavior; MCP only exposes them.

### Open Questions

1. **Tool namespacing.** The current plan keeps tool names unchanged in phase 1.
2. **Tool schema source.** `AITool.ParametersSchema` is already a JSON Schema string and is parsed into a JSON object for MCP (resolved in phase 1).
3. **GhJSON responses.** A future phase may add a `mimeType` for GhJSON payloads.
4. **Settings UI.** Port and token inputs are surfaced via the component first; a centralized settings UI can come later.
5. **CI coverage.** Infrastructure tests cover the adapter, dispatcher, and options; the HTTP listener path remains an integration concern.

### References

- [Architecture overview](../Architecture.md)
- [Tool catalogue](../Tools/index.md)
- [Cordyceps source](https://github.com/brookstalley/cordyceps)
- [MCP specification](https://modelcontextprotocol.io/)
- [GhJSON specification](https://github.com/architects-toolkit/ghjson-spec)
- [`ghjson-dotnet`](https://github.com/architects-toolkit/ghjson-dotnet)
