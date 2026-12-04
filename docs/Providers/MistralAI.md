# MistralAI Provider

The MistralAI provider integrates Mistral AI models into SmartHopper, supporting text generation, vision, tool calling, structured outputs, and streaming.

---

## Metadata

| Property | Value |
| --- | --- |
| **Source Code** | `src/SmartHopper.Infrastructure/Providers/MistralAI/MistralAIProvider.cs` |
| **Since Version** | ? |
| **Last Updated** | 2026-06-14 |
| **Documentation Maintainer** | Devin AI |

_Note: This documentation was written by AI on its own. It may contain some mistakes. If you would like to help, read this documentation and delete this comment if everything is okay._

---

## Why Read This?

This documentation covers the MistralAI provider for SmartHopper, explaining how to configure and use Mistral AI models within the ecosystem. You should read it if you plan to use Mistral models for text generation, vision tasks, or tool calling in your SmartHopper workflows.

**You should read this if you:**

- Want to use Mistral AI models in SmartHopper
- Need to configure the MistralAI provider settings
- Are troubleshooting MistralAI integration issues

---

## End-User Guide

### Features

- **Models**: mistral-small, mistral-medium, ministral, codestral, devstral, and more
- **Text Generation**: Full support for text-to-text conversations
- **Vision**: Image input support for select models (e.g., mistral-small-2603)
- **Structured Outputs**: JSON schema support via response_format
- **Tool Calling**: Function calling with structured arguments
- **Streaming**: Real-time response streaming via Server-Sent Events (SSE)
- **Audio**: Speech-to-text (voxtral) and text-to-speech capabilities

### Configuration

#### API Key

Get your API key from [Mistral AI Console](https://console.mistral.ai/):

1. Visit <https://console.mistral.ai/>
2. Sign up or log in
3. Navigate to API keys
4. Create a new key and copy it into SmartHopper's MistralAI provider settings

#### Settings

In the settings dialog, connection and endpoint options are grouped under **API**, while model and generation defaults are grouped under **Model Settings**.

- **API Key**: Your MistralAI API key (required)
- **Model**: Select from available MistralAI models (default resolved from registry)
- **Enable Streaming**: Allow streaming responses (default: enabled)
- **Max Tokens**: Maximum output tokens (default: 2000, minimum: 0 — 0 means unlimited; model-specific API limits still apply)
- **Temperature**: Controls randomness (0.0–1.5, default: 0.5)

### JSON Schema Support

MistralAI supports JSON schema for structured outputs via `response_format` with `type: "json_object"`. The provider automatically wraps schemas and injects system guidance to enforce valid JSON responses.

### Streaming

Streaming is enabled by default. Responses are streamed in real-time via SSE. For a concrete example using `IStreamingAdapter` or `ConversationSession.Stream`, see `docs/Providers/AICall/Streaming.md` and `src/SmartHopper.Providers.MistralAI/MistralAIProvider.Streaming.cs`.

### Tool Calling

MistralAI supports function calling via OpenAI-compatible `tools` and `tool_choice` parameters. Forced tool calls are supported using the `tool_choice` object format:

```json
{
    "type": "function",
    "function": { "name": "tool_name" }
}

```

### Authentication

The provider uses Bearer token authentication. Your API key is automatically applied from settings.

### Error Handling

Common errors:

- **Invalid API Key**: Verify your API key is correct and active
- **Rate Limiting**: Implement exponential backoff for retries
- **Model Not Available**: Check that the selected model is available in your region
- **Context Exceeded**: Use shorter prompts or models with larger context windows

---

## Developer Reference

### Provider Initialization

```csharp
public class MistralAIProvider : AIProvider
{
    // Provider implementation handles HTTP client, authentication,
    // request encoding/decoding, and model management through AIProvider base class.
}
```

### Sending a Chat Completion Request

```csharp
var body = AIBodyBuilder.Create()
    .AddUser("Explain quantum computing")
    .Build();

var request = new AIRequestCall
{
    Provider = "mistralai",
    Model = "mistral-small-latest",
    Capability = AICapability.Text2Text,
    Body = body,
    Parameters = new AIRequestParameters
    {
        Temperature = 0.7,
        MaxTokens = 1000,
    },
};

var response = await provider.Call(request);
Console.WriteLine(response.Body.GetLastAssistantText());
```

---

## Architecture & Design

The MistralAI provider implements the `AIProvider` base class and communicates with the Mistral AI REST API over HTTPS. It translates SmartHopper's internal `AIRequestCall` objects into Mistral-compatible request payloads and parses responses back into the standard SmartHopper response format.

Structured output support is achieved by injecting a system message that instructs the model to return valid JSON, combined with the `response_format` parameter. Streaming responses are handled by reading Server-Sent Events (SSE) from the API and yielding chunks as they arrive.

Audio requests route by capability: `SpeechInput` goes to `/audio/transcriptions` as a `multipart/form-data` file upload (shared `OpenAICompatibleProvider` transport), `SpeechOutput` goes to `/audio/speech` with Mistral's JSON body (`input`, `voice_id`, `ref_audio`, `response_format`), and everything else uses `/chat/completions`. Voxtral audio input is encoded as `input_audio` content parts with base64 data; `AIInteractionAudio.LanguageHint` feeds the transcription `language` field when no explicit extra is set. Speech responses (`audio_data` envelopes or binary audio normalized by the shared pipeline) decode to `AIInteractionAudio`; transcription responses decode to assistant text.

## References

- [Mistral AI API Documentation](https://docs.mistral.ai/)
- [Mistral AI Console](https://console.mistral.ai/)
