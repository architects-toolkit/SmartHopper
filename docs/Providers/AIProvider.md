# AIProvider (base class)

Abstract base class implementing `IAIProvider` with shared initialization, settings, and HTTP orchestration.

---

## Metadata

| Property | Value |
| --- | --- |
| **Source Code** | `src/SmartHopper.Infrastructure/Providers/AIProvider.cs` |
| **Since Version** | ? |
| **Last Updated** | 2026-08-21 |
| **Documentation Maintainer** | Devin AI |

_Note: This documentation was written by AI on its own. It may contain some mistakes. If you would like to help, read this documentation and delete this comment if everything is okay._

---

## Why Read This?

`AIProvider` is the heart of every SmartHopper AI integration. It defines the template-method pipeline that turns a SmartHopper request into an external API call and back again. If you are building or extending a provider, you will spend most of your time overriding methods from this class.

**You should read this if you:**

- Are implementing a new AI provider
- Need to understand how requests are encoded, sent, and decoded
- Want to customize model selection, settings handling, or HTTP behavior
- Are investigating provider initialization or metrics collection

---

## End-User Guide

### Purpose

Offer a template-method style pipeline for providers: register models, load settings, encode → call → decode, and record metrics.

### Highlights

- Initialization (`InitializeProviderAsync`)
  - Retrieves `Models.RetrieveModels()`.
  - Registers provider models and capabilities with `AIModelCapabilityRegistry` (single source of truth).
  - Loads default setting values from descriptors and merges with stored settings.
- Settings helpers
  - `GetSetting<T>(key)` with type conversion and recursion guard.
  - `SetSetting(key, value)` persists to `SmartHopperSettings` within provider scope.
  - `RefreshCachedSettings(settings)` merges external updates into the cached dictionary.
  - `IEnumerable<SettingDescriptor> GetSettingDescriptors()` via `ProviderManager.GetProviderSettings(Name)`.
  - `IEnumerable<ProviderSurfaceElement> GetSurface()` — ordered dialog surface via the provider's settings object; default wraps non-hidden descriptors; `Section` optionally groups contiguous rows under headings.
- Default model resolution
  - `GetDefaultModel(requiredCapability, useSettings)` validates capability with `AIModelCapabilityRegistry`.
  - It reads the configured model straight from the injected settings cache — never through `GetSetting("Model")` — so providers whose `Model` descriptor lazily defaults to `GetDefaultModel()` (e.g. Ollama, LocalAI) do not re-enter the method and trip the recursion guard.
- Provider-scoped model selection
  - `SelectModel(requiredCapability, requestedModel)` resolves the concrete API-ready model.
  - Default implementation delegates to centralized `AIModelCapabilityRegistry.SelectBestModel` to keep policy consistent while hiding the singleton behind the provider interface. Providers may override.
- HTTP/API orchestration
  - `Call(request)` handles PreCallAsync, validation, `CallApi`, metrics, PostCall.
  - `CallApi` supports GET, POST, DELETE, PATCH, Bearer auth, JSON content. Request content is built by the virtual `BuildRequestContent(request)` hook — the default wraps `EncodedRequestBody` as `StringContent`; providers override it for non-JSON payloads such as `multipart/form-data` uploads. Successful `audio/*` responses (and `/audio/speech` responses with a non-textual media type) are read as bytes and normalized into an `{"audio_data","mime_type"}` JSON envelope so `Decode` implementations can surface them as `AIInteractionAudio`.
  - `AuthenticationErrorMessage` optionally supplies provider-owned plain text for HTTP 401. `ClassifyHttpError(..., IAIProvider)` uses it in place of generic authentication text and the server body.
- Batch API support
  - Providers can implement `IAIBatchProvider` to expose multi-item submission, status polling, cancellation, result download, and JSONL parsing.
- Tools formatting
  - `GetFormattedTools(toolFilter)` converts registered AITools to function definitions for provider APIs.
  - Disabled tools (`AITool.Enabled == false`) are filtered out before the category filter is applied.
- Abstracts
  - `Encode(AIRequestCall)`, `Encode(IAIInteraction)`, `Decode(string)`, `DefaultServerUrl`.
- Generic singleton variant `AIProvider<T>`
  - Provides `Instance` for providers that prefer a static singleton access pattern.
- OpenAI-compatible generic variant `OpenAICompatibleProvider<T>`
  - Extends `AIProvider<T>` with shared tool-choice, token metrics, and JSON-schema wrapping helpers.
  - `DecodeOpenAICompatibleMetrics` returns `OutputTokensGeneration` net of `OutputTokensReasoning`, because OpenAI-compatible APIs report `reasoning_tokens` as a subset of `completion_tokens`/`output_tokens`; `AIMetrics.OutputTokens` sums both.
  - `BuildRequestContent` sends `/audio/transcriptions` requests as `multipart/form-data`: the audio bytes come from the request's last `AIInteractionAudio` (resolved via `OpenAICompatibleAudioCodec.TryResolveAudioBytes`) and scalar fields are copied from the encoded JSON metadata body, so providers keep their own field names without duplicating the multipart plumbing. When the metadata carries a `file_url` field (e.g. from a request extra), it becomes the audio source and no `file` part is attached — endpoints accept exactly one source. Numeric fields are formatted with the invariant culture; a request with neither resolvable audio bytes nor `file_url` throws `InvalidOperationException` before any HTTP call so the failure surfaces as an actionable provider error.

### Extending

Override `Encode/Decode/PreCallAsync/PostCall` and set `DefaultServerUrl`.
Use `SelectModel(...)` for model resolution in requests/components. Use `Models` to implement provider-specific retrieval/capabilities.

### Security & reliability

- Bearer token pulled from settings (`ApiKey`) with clear error if missing.
- A safe authentication message is trimmed, 1–300 characters, and contains no control or Unicode format characters, URL markers (`://`, `www.`, `mailto:`, `javascript:`, `data:`), email addresses, or domain names. Unsafe messages fall back to the name-based classifier; the override is not clickable and replaces rather than appends the server body.
- Exceptions are wrapped with provider context for easier diagnostics.
- Metrics include provider name, model, completion time.

---

## Developer Reference

`AIProvider` is an abstract class. Concrete providers must override encoding and decoding, and can optionally override the call lifecycle hooks.

```csharp
public class OpenAIProvider : AIProvider
{
    public override string Name => "openai";
    protected override string DefaultServerUrl => "<https://api.openai.com/v1";>

    protected override object Encode(AIRequestCall request)
    {
        return new
        {
            model = request.Model,
            messages = request.Messages.Select(m => new { role = m.Role, content = m.Content }),
            tools = GetFormattedTools(request.ToolFilter)
        };
    }

    protected override AIReturn<string> Decode(string responseBody)
    {
        var json = JObject.Parse(responseBody);
        var content = json["choices"]?[0]?["message"]?["content"]?.ToString();
        return new AIReturn<string> { Result = content };
    }
}

```

```csharp
// Using the generic singleton variant
public class MySingletonProvider : AIProvider<MySingletonProvider>
{
    // Access via MySingletonProvider.Instance anywhere in the provider assembly
    public override string Name => "mysingleton";

    public override async Task<AIRequestCall> PreCallAsync(
        AIRequestCall request,
        CancellationToken cancellationToken = default)
    {
        // Add custom headers or logging before the API call
        request = await base.PreCallAsync(request, cancellationToken).ConfigureAwait(false);
        return request;
    }

    protected override async Task PostCall(AIRequestCall request, AIReturn<string> response)
    {
        // Log metrics or transform response after the API call
        await base.PostCall(request, response);
    }
}

```

---

## Architecture & Design

`AIProvider` uses the Template Method pattern to enforce a consistent request lifecycle across all providers while allowing provider-specific customization at each step.

The lifecycle is:

1. **PreCallAsync** — provider-specific request preparation
2. **Encode** — convert `AIRequestCall` into provider-specific JSON/body
3. **CallApi** — HTTP call with Bearer auth, retry, and timeout handling
4. **PostCall** — provider-specific response cleanup or logging
5. **Decode** — convert raw response into `AIReturn<T>`

Settings are cached per-provider to avoid repeated deserialization, and `AIModelCapabilityRegistry` is used as the single source of truth so that model selection policy lives in one place rather than being duplicated in every provider.

The generic singleton variant (`AIProvider<T>`) is a convenience for providers that are naturally singletons, avoiding DI container complexity in plugin-loaded assemblies.
