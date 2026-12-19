# Chat UI (Full WebView)

Chat UI architecture and interactions after migrating to a fully WebView-based interface.

---

## Metadata

| Property | Value |
| --- | --- |
| **Source Code** | `src/SmartHopper.Core/UI/Chat/` |
| **Since Version** | ? |
| **Last Updated** | 2026-11-01 |
| **Documentation Maintainer** | Devin AI |

_Note: This documentation was written by AI on its own. It may contain some mistakes. If you would like to help, read this documentation and delete this comment if everything is okay._

---

## Why Read This?

This document describes the chat UI architecture and its interactions after migrating to a fully WebView-based interface. It covers the bridge between JavaScript and C#, DOM update strategies, and performance optimizations.

**You should read this if you:**

- Are working on the chat UI, WebView integration, or conversation rendering
- Need to understand how JS events are bridged to C# and how DOM updates are marshaled
- Are debugging threading, streaming lifecycle, or WebView performance issues

---

## End-User Guide

The chat window is now a **full WebView UI** (no Eto input controls). The page shell — status line, scrollable transcript, attachment strip, and composer (attach/send/cancel) — is provided by the vendored **chat-ui toolkit** (`window.ChatUI`, `Resources/vendor/chat-ui.iife.js`), while `Resources/js/chat-bridge.js` mounts it and exposes the compatibility globals the host drives.

User actions originate in the WebView's JavaScript and are bridged to C# via a **custom URL scheme** handled in the host:

- `sh://event?type=send&text=...`
- `sh://event?type=clear`
- `sh://event?type=cancel`
- Clipboard helper: `clipboard://copy?text=...`

C# intercepts these URLs using `WebView.DocumentLoading` and cancels navigation, then routes the action to the appropriate host method.

### Clipboard

`chat-bridge.js` uses `clipboard://copy?text=...` for code-block copy. The host intercepts it and sets system clipboard text, then shows a toast in the WebView.

### Consumers

`CanvasButton` and `AIChatComponent` open/reuse the dialog via `WebChatUtils`. They receive incremental `ChatUpdated` snapshots to surface transcript/metrics in Grasshopper.

### Rendering contracts

For the canonical documentation of interaction contracts (`IAIRenderInteraction`, `IAIKeyedInteraction`, concrete interaction types), see:

- `docs/Providers/AICall/interactions.md`

This page references rendering at a high level and leaves type-level details to the Interactions documentation.

### Document tracking

"Active document", "Switched to" and "Canvas changed since the last AI response" cards are `AIInteractionDocumentEvent` entries. See [Chat Document Tracking](./DocumentTracking.md).

---

## Developer Reference

### Separation of Concerns

- `ConversationSession` is the single source of truth for conversation history and for orchestrating provider calls and tool passes.
- `WebChatUtils.CreateWebChatRequest` composes the system prompt before creating the dialog. It prepends the mandatory embedded `assistant-core` knowledge through `AgentKnowledgeCatalog`, then appends caller or user specialization and enables the default runtime-context providers.
- Focused Grasshopper guidance is available to the agent through the `smarthopper_readme` and `smarthopper_workflows` instruction tools, backed by the same embedded catalog exposed through MCP.
- For non-trivial work, the model may call the Chat-only `plan_propose` tool (`AgentPlanning` category). WebChat renders an approval card and keeps the tool call pending until the user approves, rejects, or cancels.
- Plan approval permits continuing with the approach but does not approve later canvas mutations; each mutation receives a separate graphical review.
- `plan_tasks` (`AgentPlanning`) renders the active task plan as a native `card:task_plan` in the transcript, showing goal, completed/total count, and per-task status until replaced or reset.
- `ask_user` (`AgentPlanning`) renders a blocking question card with 2–4 options plus a free-text field; the tool call waits until the user answers or the run is cancelled, through the `IUserQuestionPresenter` invocation seam.
- `canvas_point` (`Canvas.ViewControl`) pans/zooms the Grasshopper viewport to components or a region and draws an 8-second border highlight via `CanvasPointerService`; the chat card's "Show on canvas" button replays it through `CanvasPointerBridge`.
- The four conductor tools (`spawn_subagent`, `send_to_subagent`, `wait_subagents`, `list_subagents`, all `AgentPlanning`, Chat-surface only) delegate focused work to background subagents owned by the dialog's `SubagentHost`. Each worker runs a child `ConversationSession` cloned from the parent request minus conductor tools, with no presenters — so consent-gated canvas mutations fail closed and workers cannot spawn recursively. A finished run leaves a visible evidence line in the transcript (`subagent 'x' reported back`) and, when no turn is in flight, automatically wakes the conversation with a terse user marker plus the full report delivered as a system interaction; `wait_subagents` collects a result inline and marks it delivered so no wake fires. A "still working" hint shows while workers remain active, wake chains are capped, and closing the chat cancels all runs.
- After each completed turn, the ephemeral `SuggestedPromptsSpecialTurn` (non-streaming, tool-less, `Text2Json`-gated, bounded history digest) produces 0–3 suggestion chips rendered as a native `suggestions` part at the end of the transcript; clicking a chip fills the input without sending. Toggled by `EnableSuggestedPrompts` in Canvas Assistant settings.
- `HtmlChatRenderer` (+ `ChatResourceManager`) converts `IAIInteraction` instances to HTML message bubbles. Markdig is used for Markdown -> HTML.
- `WebChatDialog` is a thin host adapter:
  - Loads initial HTML (CSS/JS inline) via `HtmlChatRenderer.GetInitialHtml()`.
  - Handles JS -> host events (send/clear/cancel/clipboard) in `WebView.DocumentLoading`.
  - Calls session methods and injects UI updates back using `ExecuteScript(...)` (`addMessage`, `replaceLastMessageByRole`, `setStatus`, `setProcessing`).
- `WebChatObserver` implements `IConversationObserver` and bridges `ConversationSession` streaming/partials/tool events to the WebView DOM incrementally.

### Host dialog initialization and event routing

```csharp
public class WebChatDialog
{
    private WebView _webView;
    private ConversationSession _session;
    private HtmlChatRenderer _renderer;

    public void Initialize()
    {
        _webView.DocumentLoading += OnDocumentLoading;
        _webView.LoadHtml(_renderer.GetInitialHtml());
    }

    private void OnDocumentLoading(object sender, DocumentLoadingEventArgs e)
    {
        if (e.Uri.Scheme == "sh")
        {
            e.Cancel = true;
            var query = HttpUtility.ParseQueryString(e.Uri.Query);
            switch (query["type"])
            {
                case "send": HandleSend(query["text"]); break;
                case "clear": HandleClear(); break;
                case "cancel": HandleCancel(); break;
            }
        }
        else if (e.Uri.Scheme == "clipboard")
        {
            e.Cancel = true;
            var text = query["text"];
            RhinoApp.SetClipboardText(text);
            InjectToast("Copied to clipboard");
        }
    }

    private void InjectToast(string message)
    {
        RhinoApp.InvokeOnUiThread(() =>
        {
            _webView.ExecuteScript($"showToast('{message}');");
        });
    }
}

```

### Observer bridging to WebView

```csharp
public class WebChatObserver : IConversationObserver
{
    private WebView _webView;

    public void OnDelta(AIReturn delta)
    {
        var html = HtmlChatRenderer.RenderInteraction(delta.Body.GetLastInteraction());
        var key = delta.Body.GetLastInteraction().GetStreamKey();
        RhinoApp.InvokeOnUiThread(() =>
        {
            _webView.ExecuteScript($"upsertMessage('{key}', {EscapeJsString(html)});");
        });
    }

    public void OnInteractionCompleted(AIReturn result)
    {
        // Finalize streaming aggregates and update metrics
    }

    public void OnToolCall(AIInteractionToolCall toolCall)
    {
        var html = HtmlChatRenderer.RenderInteraction(toolCall);
        RhinoApp.InvokeOnUiThread(() =>
        {
            _webView.ExecuteScript($"addMessage({EscapeJsString(html)});");
        });
    }

    public void OnFinal(AIReturn result)
    {
        RhinoApp.InvokeOnUiThread(() =>
        {
            _webView.ExecuteScript("setProcessing(false);");
        });
    }
}

```

### Host ↔ JS API

For the complete and authoritative API between the WebView and host, see:

- `docs/UI/Chat/WebView-Bridge.md`

This Chat UI overview intentionally avoids duplicating the detailed function lists to keep a single source of truth.

### Bridge & Schemes

- See: [WebView <-> Host Bridge](./WebView-Bridge.md)
  - Custom URL schemes: `sh://event`, `clipboard://copy`
  - Query encoding and routing
  - Threading rules and deferring actions from `DocumentLoading`

### Threading

All UI work (including `ExecuteScript`) is marshaled via `RhinoApp.InvokeOnUiThread(...)`. DOM updates are serialized by the dialog to avoid re-entrancy into the WebView's script engine.

### Performance pipeline (high level)

- The host minimizes WebView re-entrancy by enqueueing DOM operations (`RunWhenWebViewReady(...)`) and draining them in small batches.
- The drain scheduling is debounced to coalesce bursts of updates into fewer WebView script injections.
- `ExecuteScript(...)` enforces a small concurrency gate to avoid piling scripts into the WebView.

On the WebView side (`chat-bridge.js`):

- Message mutations (`addMessage`, `upsertMessage`, `upsertMessageAfter`, `replaceLastMessageByRole`) are enqueued and flushed using `requestAnimationFrame` (with a small timeout fallback).
- Rendering work is reduced using:
  - Template cloning for repeated HTML.
  - A keyed LRU cache + sampled diff checks to skip redundant DOM updates.
  - Optional patch payloads (JSON `{ patch, html }`) to append/replace only message content during streaming instead of re-sending full bubbles.
  - A max message HTML length cap to prevent huge DOM inserts.
- Lightweight perf counters are sampled to keep overhead low; only outlier renders are logged.

These changes also mitigate issue #261 ("ui eventually freezes on opening webchat").

---

## Architecture & Design

- Paths
  - C# host: `src/SmartHopper.Core/UI/Chat/WebChatDialog.cs`
  - Observer: `src/SmartHopper.Core/UI/Chat/WebChatObserver.cs`
  - Rendering: `src/SmartHopper.Core/UI/Chat/HtmlChatRenderer.cs`
  - Resources: `src/SmartHopper.Core/UI/Chat/Resources/`
    - CSS: `css/chat-styles.css` (legacy bubbles/cards + a small toolkit-shell adaptation block); `css/chat-theme.css` (cloud "Blueprint" theme — palette tokens, the verbatim cloud chat stylesheet scoped to `.chat-ui[data-theme='cloud']`, and plugin adaptations for the legacy `.message` DOM)
    - Vendored toolkit: `vendor/chat-ui.iife.js` (byte-for-byte `@architects-toolkit/chat-ui@0.2.0` browser build; see `vendor/THIRD_PARTY_NOTICES.md` for the artifact hashes)
    - JS: `js/chat-bridge.js` (compat globals + toolkit mount); `js/chat-script.js` is retained on disk but no longer injected
    - Sanitizer: `js/purify.min.js` (DOMPurify, loaded as a data URI)
    - HTML templates: `templates/chat-template.html`, `templates/message-template.html`, `templates/error-template.html`
  - Conversation/session: `src/SmartHopper.Infrastructure/AICall/Sessions/ConversationSession.cs`
  - Utilities/lifecycle: `src/SmartHopper.Core/UI/Chat/WebChatUtils.cs`

### Rendering Interaction Types

Supported via `HtmlChatRenderer.RenderInteraction(...)` and CSS classes:

- `AIInteractionText` -> Markdown content (with optional reasoning panel)
- `AIInteractionToolCall` -> tool card: one-line call digest `name(params)` in the collapsed peek, plus a collapsible parameter table (`<details class="tool-io tool-args">`) when arguments are structured (nested values or >3 params); argument-less calls render the header sentence only
- `AIInteractionToolResult` -> merged card upserted into the originating call's card: `name(params) → done|failed` digest, parameter table, error callout on failures, and the result as colorized pretty JSON in an open `<details class="tool-io tool-result">` with a "Copy raw" button (`data-copy` carries the compact wire JSON → `clipboard://copy` bridge)
- `AIInteractionImage` -> `<img>` with caption/alt text
- `AIInteractionError` -> styled error bubble

Tool cards emit HTML directly (Markdig passes it through; DOMPurify's html profile allows `details`/`summary`/`table`/`button`/`data-*`). Copying a whole tool message uses a dedicated plain-text channel (`GetCopyTextForRender`) so the clipboard gets readable `args → result` content instead of markup.

Each message uses role classes like `.message.user`, `.message.assistant`, `.message.system`, `.message.tool`, enabling distinct styling.

### chat-ui toolkit shell and the html-part bridge

The transcript and composer are owned by the vendored chat-ui toolkit (`vendor/chat-ui.iife.js`, MIT — see `vendor/THIRD_PARTY_NOTICES.md`), mounted by `chat-bridge.js` into `#chat-root` via `ChatUI.createChatView(container, { transport, placeholder, theme: 'cloud', features, partRenderers })`. `theme: 'cloud'` stamps `data-theme='cloud'` on the `.chat-ui` root, activating the scoped cloud "Blueprint" rules in `css/chat-theme.css` (loaded through the `{{cssTheme}}` template placeholder; composer reads/writes go through the handle's `setComposerText`/`setComposerEnabled` API rather than DOM pokes):

- **Shell (toolkit-native):** `.cui-status` line, `.cui-messages` scroll list with pin/jump-to-bottom handling, `.cui-attachments` staged-chip strip, `.cui-composer` (autosizing input, send/cancel, attach, model picker `select.cui-model` behind `features.modelPicker` + `setModels`), `.cui-context-card` (fed by `setContextUsage`), quote chip, `.cui-queue` outgoing-message panel (`features.queue`, fed by `setQueue`) — the host owns the queue; the panel only renders it.
- **Message bodies (structured decomposition):** incoming `.message` bubble HTML is sniffed by `partsForHtml()` in `chat-bridge.js` and decomposed into canonical parts — short, block-free notice-role bubbles (`system`/`summary`/`info`/`warning`/`error`/`debug`) become `evidence` parts; a meaningful metrics footer (`.metrics-icon` not `.hidden`) becomes a `usage` part appended after the (footer-stripped) body; everything else stays a single `html` part. The custom `partRenderers.html` sanitizes via DOMPurify and emits the markup raw (single-root `.message` becomes the part element; multi-root payloads get a `.cui-part-html` wrapper), stamping `data-key` from the interaction `domKey` so the keyed upsert/patch pipeline can address it.
- **Plugin cards (native parts):** `showPlanConsent` → `card:approval`, `updateTaskPlan` → `card:task_plan`, `showUserQuestion` → `card:question`, `showSuggestedPrompts` → `suggestions` part, `showCanvasPointer` → `evidence` + `meta.actions` row. Card/button reports travel through `transport.messageAction` and are re-mapped to the identical `sh://event` URLs by `routeMessageAction` (the `_pluginCards` registry translates toolkit interaction ids back to host entity ids, and question chip answers recover their `choice` index). `resolvePlanConsent`/`resolveUserQuestion`/`resolveAutonomyContinue` freeze the rendered card via `data-iid` lookup. `showAutonomyContinue` reuses `card:approval` (kind `consent`, `autonomy-N` refIds) for the budget-exhaustion continue/stop prompt — the host routes those ids to `ResolveAutonomyConsent`, which appends a persisted user authorization and resends on approve.
- **Bridge globals (unchanged C# contract):** every `ExecuteScript` target (`addMessage`, `upsertMessage`, `upsertMessageAfter`, `getAllMessageKeys`, `resetMessages`, cards, attachments, autonomy, status/processing, …) keeps its exact name and semantics — see [WebView <-> Host Bridge](./WebView-Bridge.md). `setModels(models, selected)` is an additional forward-compat global feeding the composer model picker.
- **DOM-key contract:** the toolkit's `.cui-messages` node is renamed to `#chat-container` at init, so all legacy selectors, loaders, and raw children keep working verbatim. Every toolkit `.cui-msg` is stamped `data-iid` (interaction id) and `data-key` (when a `domKey` exists), so `getAllMessageKeys()`/`findExistingMessageByKey` address keyed native-part messages (evidence etc.) that carry no `.message` element. Plugin/notice cards only get `data-iid` and stay out of `getAllMessageKeys`. Keyed inserts/upserts delegate to `addInteraction`/`updateInteraction`; `upsertMessageAfter` and patch payloads are handled at DOM level to preserve ordering and in-place patching (patch-in-place only applies when the payload maps to a single html part).
- **Transport:** `send`/`cancel`/`attach`/`detach`/`consent`/`question`/`canvas_pointer`/`regen`/`update`/`extend_autonomy` keep emitting the same `sh://event`/`clipboard://copy` URLs; `selectModel` adds `sh://event?type=model&model=...` (host route is opt-in — currently logged as an unknown event type) and the queue row callbacks `removeQueued`/`editQueued`/`sendQueuedNow` emit `sh://event?type=queue&action=remove|edit|submit-now&id=...` (see `WebView-Bridge.md` for the full queue contract). Composer shortcuts handled in a document capture-phase keydown: Ctrl/Cmd+Enter with text emits `type=send&text=...&now=1` (jump the queue), and Enter on an empty composer emits `type=queue&action=send-next` (send the queue head now). Attachment bytes stay host-side (toolkit chips are visual mirrors correlated by pending id inside `meta`).
- **Sent-message editing:** chat-ui `0.2.0` includes an opt-in `messageEditing` primitive, but SmartHopper does not enable it yet. Adoption requires canonical/raw user text plus a host-owned authoritative transcript rewrite, downstream-turn removal, cancellation, and regeneration path; the view must not truncate history locally.
- **Session queue:** sends that arrive while a turn runs wait FIFO in the host's `_messageQueue` (attachments follow the entry) and promote automatically on turn settle through the same `_pendingUserMessage`/`_attachmentsForNextSend` staging path — an idle send is unchanged. While a turn runs the composer stays editable (type-ahead): the send button relabels to "Queue" next to Stop, and each busy send lands as a panel row. The panel also shows agent-injected entries — `send_to_subagent` instructions queued for a busy worker (`mode: "queue"`, or `"on-the-fly"` fallback) — with a `meta.agent` byline; `send_to_subagent` with `mode: "on-the-fly"` injects straight into the worker's live session when no tool call is pending. Row actions round-trip through `type=queue` events and mutate the host-owned state (remove/edit/submit-now → `TryApplyPendingAction` for worker rows); `submit-now`/`send-next`/`now=1` sends route through `PromoteQueueHeadNow()`, which cancels a live turn so the promoted message submits next (or promotes directly when idle). Turn-settled UI pushes go through `PushTurnSettledUiState`, which decides engaged-vs-idle at DOM-queue drain time so queue sends and autonomy updates cannot flip the composer back to Send mid-turn. Queued user sends always win over subagent wake turns (`HasPendingUserInput`).

### Streaming lifecycle and re-keying

- During streaming, assistant token deltas are surfaced via `IConversationObserver.OnDelta(...)` and aggregated under a constant stream key computed via `GetStreamKey()`; the UI updates the same DOM node using `upsertMessage(key, ...)`.

- After streaming ends, `ConversationSession` persists a single stable snapshot and surfaces it via `OnInteractionCompleted(...)`/`OnFinal(...)`. The streaming bubble is replaced with a finalized message keyed by the interaction's **dedup key** (`GetDedupKey()`):

  - This prevents new assistant turns from overwriting previous replies and ensures accurate history replay.

Notes:

- Non-assistant interactions (tool calls/results, system, errors) are appended only once persisted by the session.

- DOM updates are serialized and marshaled to Rhino's UI thread to avoid WebView re-entrancy.
