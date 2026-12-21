# AICapability

Defines the capabilities that an AI model can support, using flags enum for flexible capability composition.

---

## Metadata

| Property | Value |
| --- | --- |
| **Source Code** | `src/SmartHopper.Infrastructure/AIModels/AICapability.cs` |
| **Since Version** | ? |
| **Last Updated** | 2026-12-21 |
| **Documentation Maintainer** | Devin AI |

_Note: This documentation was written by AI on its own. It may contain some mistakes. If you would like to help, read this documentation and delete this comment if everything is okay._

---

## Why Read This?

This document defines how SmartHopper determines what operations a specific AI model can perform. Capabilities are used for model selection, component validation, and provider feature detection.

**You should read this if you:**

- Are implementing a new AI provider and need to declare model capabilities
- Want to understand why certain models appear in or are excluded from selection menus
- Are building components that require specific AI capabilities (text, images, audio, tools)

---

## End-User Guide

### What Are AI Capabilities?

AI capabilities describe what a model can do. When you select a provider and model in SmartHopper, the system checks whether that model supports the operation you're trying to perform.

For example:

- **Text generation** requires `TextInput` and `TextOutput`
- **Image generation** requires `ImageOutput`
- **Vision (image understanding)** requires `ImageInput` and `TextOutput`
- **Tool calling** requires `FunctionCalling`

### How Capabilities Affect Model Selection

SmartHopper automatically filters models based on the capability required by a component:

- **AI2Text components**: Only show models with `TextOutput`
- **AI2Img components**: Only show models with `ImageOutput`
- **AI tools**: Require models with `FunctionCalling`

If a model doesn't support the required capability, it won't appear in the model selection menu for that component.

### Visual Guide

<!-- PLACEHOLDER: Screenshot showing model selection dropdown filtered by capability -->
<!-- - Component: AI2Text with model menu open -->
<!-- - Notice: Only models with TextOutput capability are shown -->

### Common Questions

**Q: Why can't I see my favorite model in the list?**
A: The model may not support the capability required by the component. For example, GPT-4 without vision won't appear in AI2Text when an image is connected.

**Q: Can I force a model to be used even if it lacks the declared capability?**
A: No, this is a safety feature. However, you can override model selection in advanced scenarios using the Settings input.

**Q: What's the difference between AudioInput and SpeechInput?**
A: `SpeechInput` marks models that support the provider's dedicated speech-to-text path (e.g. `/audio/transcriptions`). `AudioInput` is for general audio (music, sound effects) in multimodal chat requests. They are independent flags: a chat-audio model does not automatically qualify for the dedicated speech endpoints, and a dedicated transcription model does not necessarily accept audio in chat.

---

## Developer Reference

### API Overview

```csharp
[Flags]
public enum AICapability
{
    None = 0,
    TextInput = 1 << 0,
    ImageInput = 1 << 1,
    AudioInput = 1 << 2,
    VideoInput = 1 << 3,
    TextOutput = 1 << 4,
    ImageOutput = 1 << 5,
    AudioOutput = 1 << 6,
    JsonOutput = 1 << 7,
    FunctionCalling = 1 << 8,
    Reasoning = 1 << 9,
    SpeechInput = 1 << 10,
    SpeechOutput = 1 << 11,
    VideoOutput = 1 << 12,
    EmbedOutput = 1 << 13,

    // Composite capabilities
    Text2Text = TextInput | TextOutput,
    ToolChat = Text2Text | FunctionCalling,
    ReasoningChat = Text2Text | Reasoning,
    ToolReasoningChat = Text2Text | Reasoning | FunctionCalling,
    Text2Json = TextInput | JsonOutput,
    Text2Image = TextInput | ImageOutput,
    Text2Speech = TextInput | SpeechOutput,
    Speech2Text = SpeechInput | TextOutput,
    Audio2Text = AudioInput | TextOutput,
    Text2Audio = TextInput | AudioOutput,
    Image2Text = ImageInput | TextOutput,
    Image2Image = ImageInput | ImageOutput,
}

```

### Individual Capabilities

| Flag | Bit | Description |
| --- | --- | --- |
| `None` | 0 | No capabilities; placeholder value |
| `TextInput` | 1 << 0 | Supports text prompts and content input |
| `ImageInput` | 1 << 1 | Supports image understanding/vision |
| `SpeechInput` | 1 << 10 | Supports the dedicated speech-to-text path (voice input) |
| `AudioInput` | 1 << 2 | Supports general audio input in multimodal chat (independent of SpeechInput) |
| `VideoInput` | 1 << 3 | Supports video understanding/analysis |
| `TextOutput` | 1 << 4 | Can generate text output |
| `ImageOutput` | 1 << 5 | Can generate images |
| `SpeechOutput` | 1 << 11 | Supports the dedicated text-to-speech path |
| `AudioOutput` | 1 << 6 | Can generate general audio in multimodal chat (independent of SpeechOutput) |
| `JsonOutput` | 1 << 7 | Can produce structured JSON |
| `FunctionCalling` | 1 << 8 | Supports tool/function calling |
| `Reasoning` | 1 << 9 | Supports enhanced reasoning/thinking |
| `VideoOutput` | 1 << 12 | Can generate video |
| `EmbedOutput` | 1 << 13 | Can produce embedding vectors |

### Composite Capabilities

| Composite | Constituent Flags | Use Case |
| --- | --- | --- |
| `Text2Text` | TextInput \| TextOutput | Standard chat/completion |
| `ToolChat` | Text2Text \| FunctionCalling | Chat with tool calling |
| `ReasoningChat` | Text2Text \| Reasoning | Chat with reasoning |
| `ToolReasoningChat` | Text2Text \| Reasoning \| FunctionCalling | Full-featured chat |
| `Text2Json` | TextInput \| JsonOutput | Structured output |
| `Text2Image` | TextInput \| ImageOutput | Image generation |
| `Text2Speech` | TextInput \| SpeechOutput | Text-to-speech |
| `Speech2Text` | SpeechInput \| TextOutput | Speech recognition |
| `Audio2Text` | AudioInput \| TextOutput | General audio understanding |
| `Text2Audio` | TextInput \| AudioOutput | General audio generation |
| `Image2Text` | ImageInput \| TextOutput | Vision/image description |
| `Image2Image` | ImageInput \| ImageOutput | Image editing |

### Extension Methods

```csharp
public static class AICapabilityExtensions
{
    // Formats capabilities for logging (e.g., "TextInput, TextOutput, FunctionCalling")
    public static string ToDetailedString(this AICapability capabilities);

    // Derives the input-modality capabilities required by a set of interactions
    // (AIInteractionImage → ImageInput, AIInteractionAudio → AudioInput; other kinds add none)
    public static AICapability RequiredInputCapabilities(this IEnumerable<IAIInteraction> interactions);
}

```

### Code Examples

#### Checking a Single Capability

```csharp
var modelCapabilities = AICapability.TextInput | AICapability.TextOutput;
bool canChat = (modelCapabilities & AICapability.TextOutput) == AICapability.TextOutput;
// true

```

#### Checking Multiple Capabilities

```csharp
var required = AICapability.TextInput | AICapability.ImageOutput;
var model = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageOutput;

bool supportsAll = (model & required) == required;
// true - model has both TextInput and ImageOutput

```

#### Using Composite Capabilities

```csharp
// Register a model that supports image generation
var capabilities = AICapability.Text2Image;

// This automatically includes TextInput and ImageOutput
var hasImageOut = capabilities.HasFlag(AICapability.ImageOutput);
// true

```

### Automated Registry Updates

`tools/Update-ProviderModels.ps1` maps OpenRouter `architecture.input_modalities`, `architecture.output_modalities`, and `supported_parameters` into registry flags. OpenRouter exposes a generic `audio` modality but does not distinguish dedicated speech from multimodal chat audio, so the updater applies provider-aware rules:

- OpenAI transcription/Whisper and TTS model identifiers map to `SpeechInput` or `SpeechOutput` instead of general audio.
- MistralAI Voxtral transcription models retain `AudioInput` and explicitly add `SpeechInput`; TTS models use `SpeechOutput`.
- Gemini models with audio input add `SpeechInput` because speech recognition uses Gemini's multimodal chat path; Gemini TTS identifiers use `SpeechOutput`.
- OpenRouter-provider models remain general `AudioInput`/`AudioOutput` because the adapter does not implement dedicated speech transport.
- OpenRouter metadata refreshes preserve hand-curated `SpeechInput`/`SpeechOutput` flags for provider-native registries. Inferred flags are listed in automated PRs for review.

Validation checks that every `Default` composite is satisfied by the same model's declared constituent flags. `Text2Speech` therefore requires `SpeechOutput`, while `Text2Audio` requires `AudioOutput`.

Pricing refresh is entries-first only (`smarthopper-models/2`): `tools/ProviderModelPricing.psm1` parses and emits `AIModelPricing` `Entries` (`AIPriceEntry` kind/unit/amount) for `Pricing`/`BatchPricing` and maps the OpenRouter snake_case rate surface onto `(kind, unit)` keys. Flat-field pricing in seed tables fails validation loudly; the deterministic module tests in `tools/tests/ProviderModelPricing.Tests.ps1` run in the `check-provider-models` workflow.

Cache pricing is model-specific evidence, not a generic batch-SKU consequence. OpenRouter can expose cache fields on a `:batch` variant even when the provider documents the model as not supporting context caching; those entries must not be imported into seed `Pricing` or `BatchPricing`. The Gemini image-generation seeds intentionally omit cache rates for that reason.

### Error Handling

| --- | --- | --- |
| `InvalidOperationException` | Capability check failed unexpectedly | Verify enum values aren't corrupted |
| Model not in list | Model lacks required capability | Check capability flags in model registration |

---

## Architecture & Design

### Design Rationale

**Problem**: Need a flexible way to describe model capabilities that:

- Allows combining multiple capabilities (e.g., text + image input)
- Is efficient to check (single bitwise AND operation)
- Is extensible (new capabilities can be added without breaking existing code)

**Approach**: Use `[Flags]` enum with bitwise composition.

**Trade-offs**:

- **Benefit**: Fast capability checks, compact representation
- **Benefit**: Natural composition via OR operations
- **Cost**: Limited to 32/64 flags (sufficient for current use)
- **Cost**: Requires understanding of bitwise operations

### System Relationships

```text
[Provider Plugin] --registers--> [AIModelCapabilities] --uses--> [AICapability]
                                              |
                                              v
[AI Component] <--queries-- [AIModelCapabilityRegistry] <--filters by--> [AICapability]

```

### Design Patterns

- **[Flags Enum](https://docs.microsoft.com/en-us/dotnet/api/system.flagsattribute)**: Enables efficient composition and checking
- **Composite Pattern**: Higher-level capabilities (e.g., `Text2Text`) compose lower-level ones

### Related Documentation

- [AIModelCapabilities](./AIModelCapabilities.md) -- model registration and capability declaration
- [ProviderManager](./ProviderManager.md) -- global provider registry
- [Architecture.md](../Architecture.md) -- provider system overview
