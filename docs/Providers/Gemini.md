# Google Gemini Provider

The Google Gemini provider integrates Google's Gemini AI models into SmartHopper, supporting text generation, image generation, structured outputs, tool calling, and batch processing.

---

## Metadata

| Property | Value |
| --- | --- |
| **Source Code** | `src/SmartHopper.Providers.Gemini/GeminiProvider.cs` |
| **Since Version** | 2.0.0 |
| **Last Updated** | 2026-09-10 |
| **Documentation Maintainer** | Marc Roca Musach |

_Note: This documentation was written by AI on its own. It may contain some mistakes. If you would like to help, read this documentation and delete this comment if everything is okay._

---

## Why Read This?

This document explains how to configure and use the Google Gemini provider to access Gemini models within SmartHopper. It covers text generation, image generation, batch processing, structured outputs, and thinking/reasoning configuration.

**You should read this if you:**

- Want to use Gemini models (Gemini 3.1, 2.5, 2.0, or 1.5) inside SmartHopper
- Need to generate images or process batch jobs
- Plan to use structured outputs with JSON schema
- Want to configure thinking levels or extra generation parameters

---

## End-User Guide

### Features

- **Models**: Gemini 3.1, Gemini 2.5, Gemini 2.0, and Gemini 1.5 models
- **Text Generation**: Full support for text-to-text conversations
- **Image Generation**: Generate images using Gemini image models
- **Structured Outputs**: JSON schema support with Gemini's JSON Schema subset
- **Tool Calling**: Function calling with structured arguments
- **Thinking/Reasoning**: Extended thinking with configurable thinking levels
- **Batch Processing**: Asynchronous batch job submission and status polling
- **Streaming**: Real-time response streaming via Server-Sent Events (SSE)

### Configuration

#### API Key

Get your API key from [Google AI Studio](https://ai.google.dev/):

1. Visit https://ai.google.dev/
2. Click "Get API key"
3. Create a new API key
4. Copy the key into SmartHopper's Google provider settings

#### Settings

In the settings dialog, connection and endpoint options are grouped under **API**, while model and generation defaults are grouped under **Model Settings**.

- **API Key**: Your Google AI API key (required)
- **Model**: Select from available Gemini models (default: `gemini-2.5-flash`)
- **Enable Streaming**: Allow streaming responses (default: enabled)
- **Max Tokens**: Maximum output tokens (default: 2000, minimum: 0 — 0 means unlimited; model-specific API limits still apply)
- **Temperature**: Controls randomness (0.0–2.0, default: 1.0)

#### Extra Parameters

- **Thinking Level**: Gemini 3 (`minimal`/`low`/`medium`/`high`) or Gemini 2.5 (integer budget)
- **Batch Priority**: Priority for batch jobs (0 = default)
- **Image Aspect Ratio**: For image generation (e.g., `16:9`, `1:1`)
- **Image Size**: For image generation (e.g., `1K`, `2K`, `4K`)
- **Top-K Sampling**: Top-K parameter for sampling
- **Top-P Sampling**: Top-P (nucleus) parameter
- **Random Seed**: For deterministic outputs
- **Safety Level**: Content safety filter level

### Model Capabilities

#### Gemini 3.1 (Preview)

- **gemini-3.1-pro-preview**: Full-featured flagship model
- **gemini-3.1-flash-preview**: Fast, efficient model
- **gemini-3-pro-image-preview**: Image generation with reasoning
- **gemini-3.1-flash-image-preview**: Fast image generation

#### Gemini 2.5 (Stable)

- **gemini-2.5-pro**: High-quality text generation
- **gemini-2.5-flash**: Recommended default for most tasks
- **gemini-2.5-flash-image**: Image generation
- **gemini-2.5-flash-lite**: Lightweight, fast model

#### Gemini 2.0 & 1.5 (Stable/Deprecated)

- **gemini-2.0-flash**: Stable, verified model
- **gemini-1.5-pro**: Deprecated but available
- **gemini-1.5-flash**: Deprecated but available

### JSON Schema Support

Gemini supports a subset of JSON Schema for structured outputs:

**Supported types**: `string`, `number`, `integer`, `boolean`, `object`, `array`, `null`

**Supported keywords**: `title`, `description`, `properties`, `required`, `additionalProperties`, `enum`, `format`, `minimum`, `maximum`, `items`, `prefixItems`, `minItems`, `maxItems`

**Note**: Gemini 2.0 models require `propertyOrdering` array for proper structure (auto-injected by the provider).

### Thinking/Reasoning

Configure thinking levels for extended reasoning. The **Thinking Level** provider setting applies globally; a per-request `thinking_level` extra overrides it (same precedence pattern as **Service Tier**). Either source emits `generationConfig.thinkingConfig` with `includeThoughts: true`, so billed thinking tokens come back as visible reasoning text on `AIInteractionText.Reasoning` (rendered in chat).

- **Gemini 3**: `minimal`, `low`, `medium`, `high` → `thinkingConfig.thinkingLevel`
- **Gemini 2.5**: integer token budget as string (e.g., `"8192"` for an 8K token budget, `"0"` to disable) → `thinkingConfig.thinkingBudget`
- **Empty** (default): no `thinkingConfig` emitted — the API default applies

Cached prompt tokens surface separately in metrics: `usageMetadata.cachedContentTokenCount` (implicit and explicit context caching) decodes into the `cache_read` quantity and is subtracted from `text_input`, so cached input bills at the cache rate instead of the full text rate.

### Image Generation

For image generation models:

1. Select an image model (e.g., `gemini-3.1-flash-image`)
2. Set request capability to `ImageOutput`
3. Size and aspect ratio map to `imageConfig.imageSize`/`aspectRatio` automatically from the shared inputs; `negative_prompt` and `media_resolution` (Gemini 3+ only) are available as extras
4. Images are returned as base64-encoded data in the response

### Authentication

The provider uses Google's `x-goog-api-key` authentication header. Your API key is automatically applied from the settings.

### Error Handling

Common errors:

- **Invalid API Key**: Verify your API key is correct and has appropriate permissions
- **Rate Limiting**: Implement exponential backoff for retries
- **Model Not Available**: Check that the selected model is available in your region
- **Quota Exceeded**: Check your Google Cloud project quotas

### References

- [Google AI API Documentation](https://ai.google.dev/api?hl=en)
- [Gemini 3 Developer Guide](https://ai.google.dev/gemini-api/docs/gemini-3)
- [Image Generation Guide](https://ai.google.dev/gemini-api/docs/image-generation)
- [Batch Processing Guide](https://ai.google.dev/gemini-api/docs/batch-processing)

---

## Developer Reference

### Batch Processing

Submit multiple requests as a batch through `IAIBatchProvider.SubmitBatchAsync` and poll with `GetBatchStatusAsync`. For a complete Gemini batch example, see `src/SmartHopper.Components.Test/Providers/TestGeminiBatchCallComponent.cs`.

Optional: Set `batch_priority` in extras (0 = default, higher = higher priority).

### Streaming

Streaming is enabled by default. Responses are streamed in real-time via SSE. For a concrete example, see `docs/Providers/AICall/Streaming.md` and `src/SmartHopper.Providers.Gemini/GeminiProvider.Streaming.cs`.

### Tool Calling

Gemini supports function calling via native `tools` and `tool_choice` parameters. The provider translates SmartHopper tool definitions into Gemini's format and handles structured argument parsing.

---

## Architecture & Design

The Gemini provider implements the `IAIProvider` interface and translates SmartHopper's generic request/response model into Google's Gemini API format. Key architectural decisions include:

- **JSON Schema Subset Mapping**: Tool declarations emit canonical JSON Schema under Gemini's `parametersJsonSchema` field (mutually exclusive with the restricted `parameters` proto), so shared tool schemas — including shapes like `type: ["integer","string"]` — pass through unmodified. Structured-output schemas keep the subset-mapped representation with `propertyOrdering` injected for Gemini 2.0 models.
- **Thought-Signature Round-Trip**: Part-level `thoughtSignature` values returned on model parts are captured into `IAIInteraction.ProviderData` at decode (non-streaming and SSE streaming paths share the decoder) and re-emitted verbatim on the same part when history is re-encoded, as Gemini 3+ tool continuations require. The signature is opaque provider state — never surfaced as reasoning text, tool arguments, or component output.
- **Thinking Level Translation**: Thinking levels are translated into Gemini-specific parameters. For Gemini 2.5 Flash, string values (`minimal`, `low`, `medium`, `high`) are used. For Gemini 2.5 Pro, integer token budgets are passed directly.
- **Image Output Handling**: Image generation responses are decoded from base64-encoded data and surfaced as `AIInteractionImage` instances with appropriate MIME types.
- **Audio Output Handling**: `SpeechOutput`/`AudioOutput` requests are routed to `:generateContent` with `responseModalities: ["AUDIO"]` and `speechConfig`. `inlineData`/`inline_data` response parts with `audio/*` MIME types decode to `AIInteractionAudio`; raw `audio/L16` PCM payloads are wrapped in a WAV container (sample rate from the MIME parameters, defaulting to 24 kHz) so results are directly playable. Logical endpoints such as `fallback:stt` or `speech_generate` fall through to capability-based routing; only endpoints beginning with `/` are treated as literal API paths. Streaming requests use `:streamGenerateContent?alt=sse` and parse `data:`-prefixed SSE lines.
- **Batch Job Management**: Batch submissions are tracked via job IDs with configurable priority levels. The provider polls state transitions and surfaces results through `AIBatchStatus`.
- **Safety Filtering**: Content safety levels are mapped to Gemini's safety category thresholds, allowing per-request control over filtered content.
