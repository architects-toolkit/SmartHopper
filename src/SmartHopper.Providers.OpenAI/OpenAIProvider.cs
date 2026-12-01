/*
 * SmartHopper - AI-powered Grasshopper Plugin
 * Copyright (C) 2024-2026 Marc Roca Musach
 *
 * This library is free software; you can redistribute it and/or
 * modify it under the terms of the GNU Lesser General Public
 * License as published by the Free Software Foundation; either
 * version 3 of the License, or (at your option) any later version.
 *
 * This library is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU
 * Lesser General Public License for more details.
 *
 * You should have received a copy of the GNU Lesser General Public License
 * along with this library; if not, see <https://www.gnu.org/licenses/lgpl-3.0.html>.
 */

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using SmartHopper.ProviderSdk.AICall.Batch;
using SmartHopper.ProviderSdk.AICall.Core;
using SmartHopper.ProviderSdk.AICall.Core.Base;
using SmartHopper.ProviderSdk.AICall.Core.Interactions;
using SmartHopper.ProviderSdk.AICall.Core.Requests;
using SmartHopper.ProviderSdk.AICall.Core.Returns;
using SmartHopper.ProviderSdk.AICall.JsonSchemas;
using SmartHopper.ProviderSdk.AICall.Metrics;
using SmartHopper.ProviderSdk.AIModels;
using SmartHopper.ProviderSdk.AIProviders;
using SmartHopper.ProviderSdk.Diagnostics;
using SmartHopper.ProviderSdk.Logging;
using SmartHopper.ProviderSdk.Streaming;
using SmartHopper.ProviderSdk.Utilities;

namespace SmartHopper.Providers.OpenAI
{
    /// <summary>
    /// OpenAI provider implementation for SmartHopper.
    /// </summary>
    public partial class OpenAIProvider : OpenAICompatibleProvider<OpenAIProvider>, IAIBatchProvider
    {
        #region Compiled Regex Patterns

        /// <summary>
        /// Regex pattern for detecting o-series models (o1, o3, o4, etc.).
        /// </summary>
        [GeneratedRegex(@"^o[0-9]", RegexOptions.IgnoreCase)]
        private static partial Regex OSeriesModelRegex();

        /// <summary>
        /// Regex pattern for detecting GPT-5 models.
        /// </summary>
        [GeneratedRegex(@"^gpt-5", RegexOptions.IgnoreCase)]
        private static partial Regex Gpt5ModelRegex();

        #endregion

        // Schema wrapper information is centralized in JsonSchemaService via AsyncLocal.

        /// <summary>
        /// Initializes a new instance of the <see cref="OpenAIProvider"/> class.
        /// </summary>
        private OpenAIProvider()
        {
            this.Models = new OpenAIProviderModels(this);

            // Register provider-specific JSON schema adapter
            JsonSchemaAdapterRegistry.Register(new OpenAICompatibleJsonSchemaAdapter(this.Name));
        }

        /// <summary>
        /// Gets the name of the provider.
        /// </summary>
        public override string Name => "OpenAI";

        /// <summary>
        /// Gets the default server URL for the provider.
        /// </summary>
        public override Uri DefaultServerUrl => new Uri("https://api.openai.com/v1");

        /// <summary>
        /// Gets a value indicating whether this provider is enabled and should be available for use.
        /// </summary>
        public override bool IsEnabled => true;

        /// <summary>
        /// Gets a value indicating whether this provider is configured in the current environment.
        /// OpenAI requires either a non-empty API key or a "Continue with ChatGPT" sign-in.
        /// </summary>
        public override bool IsConfigured => this.IsSettingConfigured("ApiKey") || this.IsChatGptConnected;

        /// <summary>
        /// Gets the provider's icon.
        /// </summary>
        public override Image Icon => this.LoadIconFromResources(Properties.Resources.openai_icon);

        /// <inheritdoc/>
        protected override IStreamingAdapter CreateStreamingAdapter()
        {
            return new OpenAIStreamingAdapter(this);
        }

        /// <inheritdoc/>
        protected override async Task<AIRequestCall> PreCallCoreAsync(AIRequestCall outbound, CancellationToken cancellationToken = default)
        {
            // First do the base PreCall.
            await base.PreCallCoreAsync(outbound, cancellationToken).ConfigureAwait(false);

            // Setup HTTP method, content type, and authentication
            outbound.HttpMethod = "POST";
            outbound.ContentType = "application/json";
            outbound.Authentication = "bearer";

            // Determine endpoint based on request capability and settings.
            // The Responses API is a superset of Chat Completions and is recommended by OpenAI
            // for all new projects. We default to /v1/responses for text, vision, tools, and JSON.
            // Only legacy endpoints (images, audio) and explicit overrides use other paths.
            if (outbound.Capability.HasFlag(AICapability.ImageOutput))
            {
                outbound.Endpoint = "/images/generations";
            }
            else if (outbound.Capability.HasFlag(AICapability.SpeechInput))
            {
                // Speech-to-Text (STT) endpoint
                outbound.Endpoint = "/audio/transcriptions";
            }
            else if (outbound.Capability.HasFlag(AICapability.SpeechOutput))
            {
                // Text-to-Speech (TTS) endpoint
                outbound.Endpoint = "/audio/speech";
            }
            else if (outbound.Capability.HasFlag(AICapability.AudioInput)
                     || outbound.Capability.HasFlag(AICapability.AudioOutput)
                     || (outbound.Body?.Interactions?.OfType<AIInteractionAudio>().Any() ?? false))
            {
                // Multimodal chat audio (input_audio content parts and modalities/audio
                // parameters) is only supported by Chat Completions; the Responses API
                // cannot carry audio payloads. Requests whose body already carries an
                // AIInteractionAudio are routed here regardless of the declared capability.
                outbound.Endpoint = "/chat/completions";
            }
            else if (outbound.Endpoint == "/models")
            {
                outbound.HttpMethod = "GET";
                outbound.RequestKind = AIRequestKind.Backoffice;
            }
            else if (string.Equals(outbound.Endpoint, "/chat/completions", StringComparison.OrdinalIgnoreCase)
                     || this.GetSetting<bool>("ForceChatCompletions"))
            {
                // Explicit Chat Completions override or user forcing legacy endpoint
                outbound.Endpoint = "/chat/completions";
            }
            else
            {
                // Default to Responses API for all text, vision, tool, and JSON requests.
                // This includes reasoning models, structured outputs, and function calling.
                outbound.Endpoint = "/responses";
            }

            // ChatGPT sign-in: resolve/refresh the OAuth grant and flag requests it serves.
            outbound = await this.PrepareChatGptAuthAsync(outbound, cancellationToken).ConfigureAwait(false);

            return outbound;
        }

        /// <inheritdoc/>
        public override string Encode(AIRequestCall request)
        {
            if (request.HttpMethod == "GET" || request.HttpMethod == "DELETE")
            {
                return "GET and DELETE requests do not use a request body";
            }

            // Handle different endpoints
            if (request.Endpoint.Contains("/images/generations"))
            {
                return this.FormatImageGenerationRequestBody(request);
            }
            else if (request.Endpoint.Contains("/audio/transcriptions"))
            {
                return this.FormatAudioTranscriptionRequestBody(request);
            }
            else if (request.Endpoint.Contains("/audio/speech"))
            {
                return this.FormatAudioSpeechRequestBody(request);
            }
            else if (request.Endpoint.Contains("/responses"))
            {
                var useChatGptCredential = string.Equals(
                    request.ResolvedCredentialTag, ChatGptCredentialTag, StringComparison.Ordinal);
                var input = this.BuildResponsesInput(request.Body.Interactions, useChatGptCredential);
                return this.FormatResponsesApiRequestBody(request, input);
            }
            else if (request.Endpoint.Contains("/chat/completions"))
            {
                var messages = this.BuildChatCompletionMessages(request.Body.Interactions);
                return this.FormatChatCompletionsRequestBody(request, messages);
            }
            else
            {
                throw new NotSupportedException($"Unsupported OpenAI origin: {request.Endpoint}");
            }
        }

        /// <inheritdoc/>
        public override string Encode(IAIInteraction interaction)
        {
            var messageObj = this.EncodeToJToken(interaction, OpenAIRequestFormat.Responses, useChatGptCredential: false);
            return messageObj?.ToString();
        }

        /// <summary>
        /// Defines which OpenAI API format to use when encoding interactions.
        /// </summary>
        private enum OpenAIRequestFormat
        {
            ChatCompletions,
            Responses,
        }

        /// <summary>
        /// Encodes a single interaction to the wire format of the selected OpenAI API.
        /// </summary>
        /// <param name="interaction">The interaction to encode.</param>
        /// <param name="format">The target API format.</param>
        /// <param name="useChatGptCredential">
        /// True when the request is authenticated with a ChatGPT sign-in token; the
        /// sign-in route rejects explicit "system" message items, so they are emitted
        /// as developer messages instead.
        /// </param>
        private JToken? EncodeToJToken(IAIInteraction interaction, OpenAIRequestFormat format, bool useChatGptCredential)
        {
            // Skip UI-only diagnostics
            if (interaction is AIInteractionRuntimeMessage)
            {
                return null;
            }

            // Responses API represents tool calls and tool results as standalone
            // items (no role / no content field) with their own type.
            // NOTE: AIInteractionToolResult inherits from AIInteractionToolCall, so it
            // must be checked first; otherwise tool results would be emitted as function_call.
            if (format == OpenAIRequestFormat.Responses)
            {
                if (interaction is AIInteractionToolResult toolResultResp)
                {
                    var outputImages = toolResultResp.GetModelImages();
                    JToken output = toolResultResp.Result?.ToString() ?? string.Empty;
                    if (outputImages.Count > 0)
                    {
                        var outputParts = new JArray
                        {
                            new JObject
                            {
                                ["type"] = "input_text",
                                ["text"] = output.ToString(),
                            },
                        };
                        foreach (var img in outputImages)
                        {
                            outputParts.Add(new JObject
                            {
                                ["type"] = "input_image",
                                ["image_url"] = $"data:{img.MimeType ?? "image/png"};base64,{img.ImageData}",
                            });
                        }

                        output = outputParts;
                    }

                    return new JObject
                    {
                        ["type"] = "function_call_output",
                        ["call_id"] = toolResultResp.Id,
                        ["output"] = output,
                    };
                }

                if (interaction is AIInteractionToolCall toolCallResp)
                {
                    return new JObject
                    {
                        ["type"] = "function_call",
                        ["call_id"] = toolCallResp.Id,
                        ["name"] = toolCallResp.Name,
                        ["arguments"] = toolCallResp.Arguments?.ToString() ?? "{}",
                    };
                }
            }

            var role = OpenAICompatibleRoleMapper.MapRoleOrThrow(interaction.Agent, this.Name);

            if (format == OpenAIRequestFormat.Responses
                && useChatGptCredential
                && string.Equals(role, "system", StringComparison.Ordinal))
            {
                // The ChatGPT sign-in route rejects explicit "system" message items;
                // developer messages carry the same semantics.
                role = "developer";
            }

            var messageObj = new JObject { ["role"] = role };

            // Handle different interaction types
            if (interaction is AIInteractionText textInteraction)
            {
                if (format == OpenAIRequestFormat.Responses)
                {
                    // Responses API requires 'output_text' for assistant messages and
                    // 'input_text' for user/system/developer messages.
                    var contentType = interaction.Agent == AIAgent.Assistant
                        ? "output_text"
                        : "input_text";
                    var contentArray = new JArray
                    {
                        new JObject
                        {
                            ["type"] = contentType,
                            ["text"] = textInteraction.Content ?? string.Empty,
                        },
                    };
                    messageObj["content"] = contentArray;
                }
                else
                {
                    messageObj["content"] = textInteraction.Content ?? string.Empty;
                }
            }
            else if (interaction is AIInteractionToolResult toolResultInteraction)
            {
                messageObj["tool_call_id"] = toolResultInteraction.Id;
                if (!string.IsNullOrWhiteSpace(toolResultInteraction.Name))
                {
                    messageObj["name"] = toolResultInteraction.Name;
                }

                messageObj["content"] = toolResultInteraction.Result?.ToString() ?? string.Empty;

                // Chat Completions tool messages are text-only; emit model-bound images as a
                // trailing user message. EncodeToJToken returns JToken, so a JArray is flattened
                // by BuildFormattedMessages into consecutive messages.
                var imageMessage = OpenAICompatibleImageCodec.ToUserImageMessage(toolResultInteraction.GetModelImages());
                if (imageMessage != null)
                {
                    return new JArray { messageObj, imageMessage };
                }
            }
            else if (interaction is AIInteractionToolCall toolCallInteraction)
            {
                var toolCallObj = new JObject
                {
                    ["id"] = toolCallInteraction.Id,
                    ["type"] = "function",
                    ["function"] = new JObject
                    {
                        ["name"] = toolCallInteraction.Name,

                        // OpenAI requires arguments as a JSON string; never null
                        ["arguments"] = toolCallInteraction.Arguments?.ToString() ?? "{}",
                    },
                };
                messageObj["tool_calls"] = new JArray { toolCallObj };
            }
            else if (interaction is AIInteractionImage imageInteraction)
            {
                // Handle image interactions (for vision models)
                string imageUrlValue;
                if (imageInteraction.ImageUrl != null)
                {
                    imageUrlValue = imageInteraction.ImageUrl.ToString();
                }
                else if (!string.IsNullOrWhiteSpace(imageInteraction.ImageData))
                {
                    // Construct a data URI from base64 data
                    var mimeType = imageInteraction.MimeType ?? "image/png";
                    imageUrlValue = $"data:{mimeType};base64,{imageInteraction.ImageData}";
                }
                else
                {
                    // No image data available; fall back to prompt text
                    messageObj["content"] = imageInteraction.OriginalPrompt ?? string.Empty;
                    imageUrlValue = null;
                }

                if (imageUrlValue != null)
                {
                    JObject imageBlock;
                    if (format == OpenAIRequestFormat.Responses)
                    {
                        imageBlock = new JObject
                        {
                            ["type"] = "input_image",
                            ["image_url"] = imageUrlValue,
                        };
                    }
                    else
                    {
                        imageBlock = new JObject
                        {
                            ["type"] = "image_url",
                            ["image_url"] = new JObject
                            {
                                ["url"] = imageUrlValue,
                            },
                        };
                    }

                    var contentArray = new JArray { imageBlock };
                    messageObj["content"] = contentArray;
                }
            }
            else if (interaction is AIInteractionAudio audioInteraction)
            {
                // OpenAI-compatible audio input: {"type":"input_audio","input_audio":{"data","format"}}
                var audioPart = OpenAICompatibleAudioCodec.ToInputAudioContentPart(audioInteraction);
                if (audioPart != null)
                {
                    messageObj["content"] = new JArray { audioPart };
                }
                else
                {
                    // No resolvable audio data; emit empty content rather than a bogus part
                    messageObj["content"] = string.Empty;
                }
            }
            else
            {
                // Fallback to empty string for unknown types
                messageObj["content"] = string.Empty;
            }

            return messageObj;
        }

        /// <summary>
        /// Builds the OpenAI <c>messages</c> array for the Chat Completions API.
        /// </summary>
        private JArray BuildChatCompletionMessages(IReadOnlyList<IAIInteraction> interactions)
        {
            return this.BuildFormattedMessages(interactions, OpenAIRequestFormat.ChatCompletions, useChatGptCredential: false);
        }

        /// <summary>
        /// Builds the OpenAI <c>input</c> array for the Responses API.
        /// </summary>
        private JArray BuildResponsesInput(IReadOnlyList<IAIInteraction> interactions, bool useChatGptCredential)
        {
            return this.BuildFormattedMessages(interactions, OpenAIRequestFormat.Responses, useChatGptCredential);
        }

        /// <summary>
        /// Builds the formatted message/input array from SmartHopper interactions.
        /// </summary>
        private JArray BuildFormattedMessages(IReadOnlyList<IAIInteraction> interactions, OpenAIRequestFormat format, bool useChatGptCredential)
        {
            var messages = new JArray();
            string formatName = format == OpenAIRequestFormat.Responses ? "Responses" : "ChatCompletions";

#if DEBUG
            try
            {
                int cnt = interactions?.Count ?? 0;
                int tc = interactions?.Count(i => i is AIInteractionToolCall) ?? 0;
                int tr = interactions?.Count(i => i is AIInteractionToolResult) ?? 0;
                int tx = interactions?.Count(i => i is AIInteractionText) ?? 0;
                Logger.For<OpenAIProvider>().Trace($"[OpenAI] BuildFormattedMessages ({formatName}): interactions={cnt} (toolCalls={tc}, toolResults={tr}, text={tx})");

                Logger.For<OpenAIProvider>().Trace($"[OpenAI] Full interaction sequence:");
                for (int debugIdx = 0; debugIdx < interactions.Count; debugIdx++)
                {
                    var it = interactions[debugIdx];
                    var typeStr = it switch
                    {
                        AIInteractionToolResult trDbg => $"ToolResult(id={trDbg.Id}, name={trDbg.Name})",
                        AIInteractionToolCall tcDbg => $"ToolCall(id={tcDbg.Id}, name={tcDbg.Name})",
                        AIInteractionText txtDbg => $"Text(agent={txtDbg.Agent}, len={txtDbg.Content?.Length ?? 0})",
                        AIInteractionRuntimeMessage rm => $"Diagnostic({rm.Severity})",
                        _ => it?.GetType().Name ?? "null"
                    };
                    Logger.For<OpenAIProvider>().Trace($"  [{debugIdx}] {typeStr}");
                }
            }
            catch
            {
                /* logging only */
            }

#endif

            // Merge System and Summary interactions before encoding
            var mergedInteractions = this.MergeSystemAndSummary(interactions);

            foreach (var interaction in mergedInteractions)
            {
                var token = this.EncodeToJToken(interaction, format, useChatGptCredential);
                if (token is JArray tokenArray)
                {
                    // A single interaction may expand to multiple messages (e.g. a tool result
                    // whose images must be sent as a trailing user message).
                    foreach (var item in tokenArray)
                    {
                        messages.Add(item);
                    }
                }
                else if (token != null)
                {
                    messages.Add(token);
                }
            }

#if DEBUG
            try
            {
                Logger.For<OpenAIProvider>().Trace($"[OpenAI] Final encoded {formatName} array ({messages.Count} items):");
                for (int idx = 0; idx < messages.Count; idx++)
                {
                    var msg = messages[idx] as JObject;
                    var role = msg?["role"]?.ToString() ?? "?";
                    var hasToolCalls = msg?["tool_calls"] != null;
                    var toolCallId = msg?["tool_call_id"]?.ToString();
                    var content = msg?["content"]?.ToString();
                    var preview = content != null ? (content.Length > 50 ? content.Substring(0, 50) + "..." : content) : string.Empty;

                    if (hasToolCalls)
                    {
                        var tcArray = msg?["tool_calls"] as JArray;
                        var tcCount = tcArray?.Count ?? 0;
                        var tcIds = tcArray?.Select(tc => tc?["id"]?.ToString()).Where(id => !string.IsNullOrEmpty(id)).ToList();
                        Logger.For<OpenAIProvider>().Error($"  [{idx}] role={role}, tool_calls={tcCount}, ids=[{string.Join(", ", tcIds ?? new List<string>())}]");
                    }
                    else if (!string.IsNullOrEmpty(toolCallId))
                    {
                        Logger.For<OpenAIProvider>().Error($"  [{idx}] role={role}, tool_call_id={toolCallId}, content={preview}");
                    }
                    else
                    {
                        Logger.For<OpenAIProvider>().Error($"  [{idx}] role={role}, content={preview}");
                    }
                }
            }
            catch
            {
                // Intentionally empty
            }
#endif

            return messages;
        }

        /// <inheritdoc/>
        public override List<IAIInteraction> Decode(JObject response)
        {
            var interactions = new List<IAIInteraction>();

            if (response == null)
            {
                return interactions;
            }

            try
            {
                // Handle provider error responses (e.g. batch items with status_code 4xx/5xx)
                // Format: {"error": {"message": "...", "type": "...", "code": "..."}}
                if (response["error"] is JObject errorObj)
                {
                    var msg = errorObj["message"]?.ToString()
                              ?? errorObj["type"]?.ToString()
                              ?? "Provider returned an error";
                    Logger.For<OpenAIProvider>().Error($"[OpenAI] Decode: provider error in response body: {msg}");
                    interactions.Add(new AIInteractionRuntimeMessage { Severity = SHRuntimeMessageSeverity.Error, Content = msg });
                    return interactions;
                }

                // Handle different response types based on the response structure
                if (response["data"] != null)
                {
                    // Image generation response - create a dummy request for processing
                    var dummyRequest = new AIRequestCall();
                    var body = AIBodyBuilder.Create()
                        .Add(new AIInteractionImage { Agent = AIAgent.Assistant })
                        .Build();
                    dummyRequest.Body = body;
                    return this.ProcessImageGenerationResponseData(response, dummyRequest);
                }
                else if (response["audio_data"] != null)
                {
                    // Speech generation payload. The /audio/speech endpoint returns raw binary
                    // audio which the HTTP pipeline normalizes into {"audio_data","mime_type"};
                    // Mistral-style JSON responses use the same envelope natively.
                    var speechAudio = OpenAICompatibleAudioCodec.TryDecodeAudioDataEnvelope(response);
                    if (speechAudio != null)
                    {
                        var metrics = this.DecodeMetrics(response);
                        if (string.IsNullOrEmpty(metrics.FinishReason))
                        {
                            metrics = metrics with { FinishReason = "stop" };
                        }

                        interactions.Add(speechAudio.WithMetrics(metrics));
                    }

                    return interactions;
                }
                else if (response["output"] != null)
                {
                    // Responses API output (e.g., reasoning models with reasoning summaries).
                    // Must be checked before the bare "text" sniff: the Responses API echoes
                    // the request's text config ({format, verbosity}) at top level, which a
                    // text-only check would mistake for a transcription payload.
                    return this.ProcessResponsesApiData(response);
                }
                else if (response["text"]?.Type == JTokenType.String && (response["task"] != null || response["choices"] == null))
                {
                    // Audio transcription response (STT): verbose payloads carry a "task" field;
                    // plain json responses only carry "text" plus usage metadata — and in both
                    // cases "text" is the transcript string itself, never a config object.
                    return this.ProcessAudioTranscriptionResponseData(response);
                }
                else if (response["choices"] != null)
                {
                    // Chat completion response
                    return this.ProcessChatCompletionsResponseData(response);
                }
            }
            catch (Exception ex)
            {
                Logger.For<OpenAIProvider>().Exception(ex, $"[OpenAI] Decode error: {ex.Message}");
            }

            return interactions;
        }

        /// <summary>
        /// Recursively adds additionalProperties=false to all object-type schemas in a JSON schema.
        /// OpenAI requires this for strict mode response_format.
        /// </summary>
        private static void InjectAdditionalPropertiesFalse(JToken token)
        {
            if (token is JObject obj)
            {
                var type = obj["type"]?.ToString();
                if (type == "object")
                {
                    // Only add if not already present
                    if (!obj.ContainsKey("additionalProperties"))
                    {
                        obj["additionalProperties"] = false;
                    }
                }

                // Recurse into all properties
                foreach (var property in obj.Properties().ToList())
                {
                    InjectAdditionalPropertiesFalse(property.Value);
                }
            }
            else if (token is JArray arr)
            {
                foreach (var item in arr)
                {
                    InjectAdditionalPropertiesFalse(item);
                }
            }
        }

        /// <summary>
        /// Recursively ensures every object-type schema node lists all its property keys in <c>required</c>.
        /// OpenAI strict mode requires <c>required</c> to include every key present in <c>properties</c>.
        /// Returns true if any injection was performed (to allow callers to emit a warning).
        /// </summary>
        private static bool InjectRequiredForAllProperties(JToken token)
        {
            var injected = false;

            if (token is JObject obj)
            {
                var type = obj["type"]?.ToString();
                if (type == "object" && obj["properties"] is JObject props)
                {
                    var existingRequired = obj["required"] as JArray ?? new JArray();
                    var existingKeys = new System.Collections.Generic.HashSet<string>(
                        existingRequired.Select(k => k.ToString()),
                        StringComparer.Ordinal);

                    var allKeys = props.Properties().Select(p => p.Name).ToList();
                    var missingKeys = allKeys.Where(k => !existingKeys.Contains(k)).ToList();

                    if (missingKeys.Count > 0)
                    {
                        var newRequired = new JArray(existingRequired);
                        foreach (var key in missingKeys)
                        {
                            newRequired.Add(key);
                        }

                        obj["required"] = newRequired;
                        injected = true;
                    }
                }

                // Recurse into all child tokens
                foreach (var property in obj.Properties().ToList())
                {
                    if (InjectRequiredForAllProperties(property.Value))
                    {
                        injected = true;
                    }
                }
            }
            else if (token is JArray arr)
            {
                foreach (var item in arr)
                {
                    if (InjectRequiredForAllProperties(item))
                    {
                        injected = true;
                    }
                }
            }

            return injected;
        }

        /// <summary>
        /// Formats request body for chat completions endpoint.
        /// </summary>
        private string FormatChatCompletionsRequestBody(AIRequestCall request, JArray messages)
        {
            var p = request.Parameters;

            int maxTokens = p?.MaxTokens ?? this.GetSetting<int>("MaxTokens");
            double temperature = p?.Temperature ?? this.GetSetting<double>("Temperature");
            string reasoningEffort = p?.Extras != null && p.Extras.TryGetValue("reasoning_effort", out var reToken)
                ? reToken?.ToString() ?? this.GetSetting<string>("ReasoningEffort") ?? "medium"
                : this.GetSetting<string>("ReasoningEffort") ?? "medium";

            string jsonSchema = request.Body.JsonOutputSchema;
            string? toolFilter = request.Body.ToolFilter;
            bool hasTools = !string.IsNullOrWhiteSpace(toolFilter);

            Logger.For<OpenAIProvider>().Trace($"[OpenAI] FormatRequestBody - Model: {request.Model}, MaxTokens: {maxTokens}, HasTools: {hasTools}");

            // Build request body for chat completions
            var requestBody = new JObject
            {
                ["model"] = request.Model,
                ["messages"] = messages,
            };

            // Request audio output when the task requires it (Text2Audio and similar):
            // chat completions needs modalities=["text","audio"] plus an audio voice/format config.
            if (request.Capability.HasFlag(AICapability.AudioOutput))
            {
                OpenAICompatibleAudioCodec.ApplyAudioOutputParameters(requestBody, p?.Extras);
            }

            // Configure tokens and parameters based on model family
            // - o-series (o1/o3/o4...) and gpt-5: use max_completion_tokens and reasoning_effort; omit temperature
            //   (the reasoning family rejects temperature/top_p/penalties/logprobs with HTTP 400)
            // - others: use max_tokens and temperature
            // reasoning_effort is officially supported alongside tools on o-series and gpt-5 models
            // (see https://platform.openai.com/docs/api-reference/chat/create and the GPT-5 cookbook).
            bool isReasoningFamily = OSeriesModelRegex().IsMatch(request.Model) || Gpt5ModelRegex().IsMatch(request.Model);
            if (isReasoningFamily)
            {
                requestBody["reasoning_effort"] = reasoningEffort;
                if (maxTokens > 0)
                {
                    requestBody["max_completion_tokens"] = maxTokens;
                }
            }
            else
            {
                // 0 means unlimited: omit the cap and let the API run to the model limit
                if (maxTokens > 0)
                {
                    requestBody["max_tokens"] = maxTokens;
                }

                requestBody["temperature"] = temperature;
            }

            // Apply all optional parameters from extras only.
            // Sampling extras are gated by the same model family: extras supplied by the
            // caller would otherwise re-introduce parameters the main path omits.
            if (p?.Extras != null)
            {
                if (!isReasoningFamily && p.Extras.TryGetValue("top_p", out var topPToken) && topPToken != null)
                {
                    requestBody["top_p"] = topPToken.Value<double?>();
                }

                if (!isReasoningFamily && p.Extras.TryGetValue("presence_penalty", out var ppToken) && ppToken != null)
                {
                    requestBody["presence_penalty"] = ppToken;
                }

                if (!isReasoningFamily && p.Extras.TryGetValue("frequency_penalty", out var fpToken) && fpToken != null)
                {
                    requestBody["frequency_penalty"] = fpToken;
                }

                if (!isReasoningFamily && p.Extras.TryGetValue("logprobs", out var logprobsToken) && logprobsToken != null)
                {
                    requestBody["logprobs"] = logprobsToken.Value<bool?>();
                }

                if (!isReasoningFamily && p.Extras.TryGetValue("top_logprobs", out var topLogprobsToken) && topLogprobsToken != null)
                {
                    requestBody["top_logprobs"] = topLogprobsToken.Value<int?>();
                }

                if (p.Extras.TryGetValue("prompt_cache_retention", out var cacheRetentionToken) && cacheRetentionToken != null)
                {
                    requestBody["prompt_cache_retention"] = cacheRetentionToken.ToString();
                }

                if (p.Extras.TryGetValue("prompt_cache_key", out var cacheKeyToken) && cacheKeyToken != null)
                {
                    requestBody["prompt_cache_key"] = cacheKeyToken.ToString();
                }
            }

            // Add response format if JSON schema is provided
            if (!string.IsNullOrEmpty(jsonSchema))
            {
                if (this.TryWrapJsonSchema(
                    jsonSchema,
                    out var wrappedSchema,
                    out var wrapperInfo,
                    schemaObj =>
                    {
                        InjectAdditionalPropertiesFalse(schemaObj);
                        if (InjectRequiredForAllProperties(schemaObj))
                        {
                            request.Messages.Add(new SHRuntimeMessage(
                                SHRuntimeMessageSeverity.Warning,
                                SHRuntimeMessageOrigin.Provider,
                                SHMessageCode.SchemaRequiredAutoAdded,
                                "Schema automatically updated: 'required' was extended to include all properties to comply with OpenAI strict mode."));
                            Logger.For<OpenAIProvider>().Warning("[OpenAI] InjectRequiredForAllProperties: auto-added missing keys to required arrays");
                        }
                    }))
                {
                    Logger.For<OpenAIProvider>().Trace($"[OpenAI] Schema wrapper info stored (central): IsWrapped={wrapperInfo.IsWrapped}, Type={wrapperInfo.WrapperType}, Property={wrapperInfo.PropertyName}");

                    requestBody["response_format"] = new JObject
                    {
                        ["type"] = "json_schema",
                        ["json_schema"] = new JObject
                        {
                            ["name"] = "response_schema",
                            ["schema"] = wrappedSchema,
                            ["strict"] = true,
                        },
                    };
                }
            }
            else
            {
                // No schema, so no wrapping needed
                JsonSchemaService.Instance.SetCurrentWrapperInfo(new SchemaWrapperInfo { IsWrapped = false });
            }

            // Add tools if requested
            if (hasTools)
            {
                var tools = this.GetFormattedTools(toolFilter, request.ToolSurface);
                this.ApplyOpenAICompatibleToolChoice(requestBody, request, tools, "OpenAI");
            }

            // Logger.For<OpenAIProvider>().Trace($"[OpenAI] ChatCompletions Request: {requestBody}");
            return requestBody.ToString();
        }

        /// <summary>
        /// Formats request body for the Responses API endpoint.
        /// Supports reasoning models with reasoning summaries.
        /// </summary>
        private string FormatResponsesApiRequestBody(AIRequestCall request, JArray input)
        {
            var p = request.Parameters;

            int maxTokens = p?.MaxTokens ?? this.GetSetting<int>("MaxTokens");
            string reasoningEffort = p?.Extras != null && p.Extras.TryGetValue("reasoning_effort", out var reToken)
                ? reToken?.ToString() ?? this.GetSetting<string>("ReasoningEffort") ?? "medium"
                : this.GetSetting<string>("ReasoningEffort") ?? "medium";
            string jsonSchema = request.Body.JsonOutputSchema;
            string? toolFilter = request.Body.ToolFilter;
            bool hasTools = !string.IsNullOrWhiteSpace(toolFilter);

            var useChatGptCredential = string.Equals(
                request.ResolvedCredentialTag, ChatGptCredentialTag, StringComparison.Ordinal);

            var requestBody = new JObject
            {
                ["model"] = request.Model,
                ["input"] = input,
            };


            if (useChatGptCredential)
            {
                // The ChatGPT sign-in route requires responses to be non-persisted;
                // the streaming adapter adds "stream": true for the SSE transport.
                requestBody["store"] = false;
            }
            else if (maxTokens > 0)
            {
                // 0 means unlimited: omit the cap and let the API run to the model limit
                requestBody["max_output_tokens"] = maxTokens;
            }

            // Reasoning configuration is only supported by o-series and GPT-5 models on the Responses API.
            // Sending "reasoning" to other models (e.g. gpt-4o-mini) produces an unsupported_parameter error.
            bool isReasoningFamily = OSeriesModelRegex().IsMatch(request.Model) || Gpt5ModelRegex().IsMatch(request.Model);
            if (isReasoningFamily)
            {
                var reasoningObj = new JObject
                {
                    ["effort"] = reasoningEffort,
                    ["summary"] = "auto",
                };

                requestBody["reasoning"] = reasoningObj;
            }

            // Apply optional parameters from extras. The reasoning family rejects the
            // sampling parameters (temperature/top_p/penalties) with HTTP 400, so caller
            // extras are dropped for those models just like the main path omits them.

            // (Skipped entirely on the ChatGPT sign-in route, which rejects these fields.)
            if (p?.Extras != null && !useChatGptCredential)
            {
                if (!isReasoningFamily && p.Extras.TryGetValue("top_p", out var topPToken) && topPToken != null)
                {
                    requestBody["top_p"] = topPToken.Value<double?>();
                }

                if (!isReasoningFamily && p.Extras.TryGetValue("presence_penalty", out var ppToken) && ppToken != null)
                {
                    requestBody["presence_penalty"] = ppToken;
                }

                if (!isReasoningFamily && p.Extras.TryGetValue("frequency_penalty", out var fpToken) && fpToken != null)
                {
                    requestBody["frequency_penalty"] = fpToken;
                }

                if (!isReasoningFamily && p.Extras.TryGetValue("temperature", out var tempToken) && tempToken != null)
                {
                    requestBody["temperature"] = tempToken.Value<double?>();
                }

                if (p.Extras.TryGetValue("prompt_cache_retention", out var cacheRetentionToken) && cacheRetentionToken != null)
                {
                    requestBody["prompt_cache_retention"] = cacheRetentionToken.ToString();
                }

                if (p.Extras.TryGetValue("prompt_cache_key", out var cacheKeyToken) && cacheKeyToken != null)
                {
                    requestBody["prompt_cache_key"] = cacheKeyToken.ToString();
                }
            }

            // Add response format if JSON schema is provided
            if (!string.IsNullOrEmpty(jsonSchema))
            {
                if (this.TryWrapJsonSchema(
                    jsonSchema,
                    out var wrappedSchema,
                    out _,
                    schemaObj =>
                    {
                        InjectAdditionalPropertiesFalse(schemaObj);
                        if (InjectRequiredForAllProperties(schemaObj))
                        {
                            request.Messages.Add(new SHRuntimeMessage(
                                SHRuntimeMessageSeverity.Warning,
                                SHRuntimeMessageOrigin.Provider,
                                SHMessageCode.SchemaRequiredAutoAdded,
                                "Schema automatically updated: 'required' was extended to include all properties to comply with OpenAI strict mode."));
                        }
                    }))
                {
                    requestBody["text"] = new JObject
                    {
                        ["format"] = new JObject
                        {
                            ["type"] = "json_schema",
                            ["name"] = "response_schema",
                            ["schema"] = wrappedSchema,
                            ["strict"] = true,
                        },
                    };
                }
            }
            else
            {
                JsonSchemaService.Instance.SetCurrentWrapperInfo(new SchemaWrapperInfo { IsWrapped = false });
            }

            // Add tools if requested
            if (hasTools)
            {
                var tools = this.GetFormattedTools(toolFilter, request.ToolSurface);
                if (tools != null && tools.Count > 0)
                {
                    requestBody["tools"] = this.ConvertToolsToResponsesFormat(tools);
                    this.ApplyOpenAICompatibleToolChoice(
                        requestBody,
                        request,
                        requestBody["tools"] as JArray,
                        "OpenAI");
                }
            }

            Logger.For<OpenAIProvider>().Trace($"[OpenAI] Responses API Request: {requestBody}");
            return requestBody.ToString();
        }

        /// <summary>
        /// Converts Chat Completions style tool definitions to Responses API format.
        /// Keeps non-function tools unchanged.
        /// </summary>
        /// <param name="tools">Tools formatted in generic provider shape.</param>
        /// <returns>Tools compatible with OpenAI Responses API.</returns>
        private JArray ConvertToolsToResponsesFormat(JArray tools)
        {
            var converted = new JArray();
            foreach (var token in tools)
            {
                if (token is not JObject tool)
                {
                    continue;
                }

                var type = tool["type"]?.ToString();
                if (!string.Equals(type, "function", StringComparison.OrdinalIgnoreCase))
                {
                    converted.Add(tool.DeepClone());
                    continue;
                }

                // Generic formatter emits { type:"function", function:{ ... } }.
                // Responses expects flattened function fields at the tool root.
                if (tool["function"] is JObject functionObj)
                {
                    var flattened = new JObject
                    {
                        ["type"] = "function",
                    };

                    if (functionObj["name"] != null)
                    {
                        flattened["name"] = functionObj["name"]!.DeepClone();
                    }

                    if (functionObj["description"] != null)
                    {
                        flattened["description"] = functionObj["description"]!.DeepClone();
                    }

                    if (functionObj["parameters"] != null)
                    {
                        // Tool function schemas are passed as-is. We do not enable
                        // OpenAI strict mode for function tools, so the full JSON-Schema
                        // vocabulary (default, format, patternProperties, etc.) is allowed.
                        flattened["parameters"] = functionObj["parameters"]!.DeepClone();
                    }

                    converted.Add(flattened);
                    continue;
                }

                converted.Add(tool.DeepClone());
            }

            return converted;
        }

        /// <summary>
        /// Formats request body for image generation endpoint.
        /// </summary>
        private string FormatImageGenerationRequestBody(AIRequestCall request)
        {
            // Define default values
            string prompt = string.Empty;
            string size = "1024x1024";
            string aspectRatio = null;

            // Get parameters from AIInteractionImage in interactions
            if (request.Body.Interactions.Count > 0)
            {
                var interaction = request.Body.Interactions.FirstOrDefault(i => i is AIInteractionImage);
                if (interaction is AIInteractionImage imageRequest)
                {
                    prompt = imageRequest.OriginalPrompt ?? string.Empty;
                    size = imageRequest.ImageSize ?? "1024x1024";
                    aspectRatio = imageRequest.AspectRatio;
                    Logger.For<OpenAIProvider>().Trace($"[OpenAI] Image parameters extracted: prompt='{prompt.Substring(0, Math.Min(50, prompt.Length))}...', size={size}, aspectRatio={aspectRatio}");
                }
                else
                {
                    // Fallback: treat first interaction content as prompt
                    var firstInteraction = request.Body.Interactions.First();
                    if (firstInteraction is AIInteractionText textInteraction)
                    {
                        prompt = textInteraction.Content ?? string.Empty;
                        Logger.For<OpenAIProvider>().Trace($"[OpenAI] Fallback: using text interaction as prompt: '{prompt.Substring(0, Math.Min(50, prompt.Length))}...'");
                    }
                }
            }
            else
            {
                Logger.For<OpenAIProvider>().Trace($"[OpenAI] No interactions found");
            }

            // Build request payload for image generation. Size and aspect ratio are
            // provider-agnostic inputs normalized to OpenAI's size vocabulary; unsupported
            // ratios snap to the closest supported size.
            var requestPayload = new JObject
            {
                ["model"] = request.Model,
                ["prompt"] = prompt,
                ["n"] = 1,
                ["size"] = ToOpenAiSize(size, aspectRatio, request.Model),
            };

            //   quality           -> quality (dall-e-3: standard|hd; gpt-image: low|medium|high|auto)
            //   background        -> background (gpt-image: transparent|opaque|auto)
            //   output_format     -> output_format (gpt-image: png|jpeg|webp)
            //   output_compression-> output_compression (gpt-image: 0-100, jpeg/webp)
            var extras = request.Parameters?.Extras;
            if (extras != null)
            {
                if (extras.TryGetValue("quality", out var qualityToken) && qualityToken != null)
                {
                    requestPayload["quality"] = qualityToken.ToString();
                }

                if (extras.TryGetValue("background", out var bgToken) && bgToken != null)
                {
                    requestPayload["background"] = bgToken.ToString();
                }

                if (extras.TryGetValue("output_format", out var fmtToken) && fmtToken != null)
                {
                    requestPayload["output_format"] = fmtToken.ToString();
                }

                if (extras.TryGetValue("output_compression", out var compToken) && compToken != null)
                {
                    requestPayload["output_compression"] = compToken.Value<int?>();
                }
            }

            Logger.For<OpenAIProvider>().Trace($"[OpenAI] ImageGeneration Request: {requestPayload}");
            return requestPayload.ToString();
        }

        /// <summary>
        /// Maps the provider-agnostic size/aspect-ratio inputs to an OpenAI <c>size</c> value.
        /// gpt-image models support <c>1024x1024</c>, <c>1536x1024</c>, <c>1024x1536</c> and
        /// <c>auto</c>; dall-e-3 supports <c>1024x1024</c>, <c>1792x1024</c>, <c>1024x1792</c>.
        /// Landscape/portrait ratios select the corresponding variant; anything else snaps to
        /// the closest supported size by aspect ratio.
        /// </summary>
        private static string ToOpenAiSize(string size, string aspectRatio, string model)
        {
            if (string.Equals(size?.Trim(), "auto", StringComparison.OrdinalIgnoreCase))
            {
                return "auto";
            }

            var isDallE3 = model?.IndexOf("dall-e-3", StringComparison.OrdinalIgnoreCase) >= 0;
            var landscape = isDallE3 ? "1792x1024" : "1536x1024";
            var portrait = isDallE3 ? "1024x1792" : "1024x1536";

            var ratio = ImageGenerationSpec.ResolveAspectRatio(aspectRatio, size);
            return ImageGenerationSpec.TryParseRatio(ratio, out var w, out var h)
                ? w > h ? landscape : w < h ? portrait : "1024x1024"
                : "1024x1024";
        }

        /// <summary>
        /// Formats request body for audio transcription (STT) endpoint.
        /// </summary>
        private string FormatAudioTranscriptionRequestBody(AIRequestCall request)
        {
            // For audio transcription, the API expects multipart/form-data
            // but we prepare the JSON structure here for the request body metadata
            var requestPayload = new JObject
            {
                ["model"] = request.Model,
                ["response_format"] = "json",
            };

            // Add optional language hint if provided in extras
            if (request.Parameters?.Extras != null)
            {
                if (request.Parameters.Extras.TryGetValue("language", out var langToken) && langToken != null)
                {
                    requestPayload["language"] = langToken.ToString();
                }

                if (request.Parameters.Extras.TryGetValue("prompt", out var promptToken) && promptToken != null)
                {
                    requestPayload["prompt"] = promptToken.ToString();
                }

                if (request.Parameters.Extras.TryGetValue("temperature", out var tempToken) && tempToken != null)
                {
                    requestPayload["temperature"] = tempToken.Value<double?>();
                }
            }

            // Fall back to the audio interaction's language hint when no explicit extra is set
            if (requestPayload["language"] == null)
            {
                var audioLanguage = request.Body?.Interactions?
                    .OfType<AIInteractionAudio>()
                    .LastOrDefault()?.LanguageHint;
                if (!string.IsNullOrWhiteSpace(audioLanguage))
                {
                    requestPayload["language"] = audioLanguage;
                }
            }

            Logger.For<OpenAIProvider>().Trace($"[OpenAI] AudioTranscription Request: {requestPayload}");
            return requestPayload.ToString();
        }

        /// <summary>
        /// Formats request body for audio speech (TTS) endpoint.
        /// </summary>
        private string FormatAudioSpeechRequestBody(AIRequestCall request)
        {
            // Get the text input from the request body
            string input = string.Empty;
            if (request.Body.Interactions.Count > 0)
            {
                var firstInteraction = request.Body.Interactions.FirstOrDefault(i => i is AIInteractionText);
                if (firstInteraction is AIInteractionText textInteraction)
                {
                    input = textInteraction.Content ?? string.Empty;
                }
            }

            // Default voice
            string voice = "alloy";
            string responseFormat = "mp3";
            double speed = 1.0;

            // Get voice and format from extras if provided
            if (request.Parameters?.Extras != null)
            {
                if (request.Parameters.Extras.TryGetValue("voice", out var voiceToken) && voiceToken != null)
                {
                    voice = voiceToken.ToString();
                }

                if (request.Parameters.Extras.TryGetValue("response_format", out var formatToken) && formatToken != null)
                {
                    responseFormat = formatToken.ToString();
                }

                if (request.Parameters.Extras.TryGetValue("speed", out var speedToken) && speedToken != null)
                {
                    speed = speedToken.Value<double?>() ?? 1.0;
                }
            }

            var requestPayload = new JObject
            {
                ["model"] = request.Model,
                ["input"] = input,
                ["voice"] = voice,
                ["response_format"] = responseFormat,
                ["speed"] = speed,
            };

            Logger.For<OpenAIProvider>().Trace($"[OpenAI] AudioSpeech Request: model={request.Model}, voice={voice}, input length={input.Length}");
            return requestPayload.ToString();
        }

        /// <summary>
        /// Decodes metrics from OpenAI response.
        /// </summary>
        private AIMetrics DecodeMetrics(JObject response)
        {
            return this.DecodeOpenAICompatibleMetrics(response);
        }

        /// <summary>
        /// Processes chat completions response data and converts to interactions.
        /// </summary>
        private List<IAIInteraction> ProcessChatCompletionsResponseData(JObject responseJson)
        {
            var interactions = new List<IAIInteraction>();

            try
            {
                Logger.For<OpenAIProvider>().Trace($"[OpenAI] ProcessChatCompletionsResponseData - Processing response");

                // Extract response content
                var choices = responseJson["choices"] as JArray;
                var firstChoice = choices?.FirstOrDefault() as JObject;
                var message = firstChoice?["message"] as JObject;

                if (message == null)
                {
                    Logger.For<OpenAIProvider>().Trace($"[OpenAI] No message in response: {responseJson}");
                    return interactions;
                }

                // Extract content from Chat Completions response.
                // Per official OpenAI docs, Chat Completions message.content is a string in responses.
                // Content arrays (if present) only contain text parts; reasoning is not exposed here.
                // Reasoning text is only available via the Responses API output array.
                string content = string.Empty;

                var contentToken = message["content"];
                if (contentToken is JArray contentArray)
                {
                    var contentParts = new List<string>();

                    foreach (var part in contentArray.OfType<JObject>())
                    {
                        var type = part["type"]?.ToString();
                        if (string.Equals(type, "text", StringComparison.OrdinalIgnoreCase))
                        {
                            var textVal = part["text"]?.ToString() ?? part["content"]?.ToString();
                            if (!string.IsNullOrEmpty(textVal)) contentParts.Add(textVal);
                        }
                        else if (string.Equals(type, "output_text", StringComparison.OrdinalIgnoreCase))
                        {
                            // OpenAI Responses-style content item; treat as normal assistant text
                            var textVal = part["text"]?.ToString();
                            if (!string.IsNullOrEmpty(textVal)) contentParts.Add(textVal);
                        }
                    }

                    content = string.Join(string.Empty, contentParts).Trim();
                }
                else if (contentToken != null)
                {
                    content = contentToken.ToString();
                }

                // Extract audio output produced via chat audio modalities (message.audio)
                var audioInteraction = OpenAICompatibleAudioCodec.ExtractAudioOutput(message, out var audioTranscript);
                if (string.IsNullOrWhiteSpace(content) && !string.IsNullOrWhiteSpace(audioTranscript))
                {
                    content = audioTranscript;
                }

                // Implement schema unwrapping if needed
                var wrapperInfo = JsonSchemaService.Instance.GetCurrentWrapperInfo();
                if (wrapperInfo != null && wrapperInfo.IsWrapped)
                {
                    Logger.For<OpenAIProvider>().Trace($"[OpenAI] Unwrapping response content using wrapper info (central): Type={wrapperInfo.WrapperType}, Property={wrapperInfo.PropertyName}");
                    content = JsonSchemaService.Instance.Unwrap(content, wrapperInfo);
                    Logger.For<OpenAIProvider>().Trace($"[OpenAI] Content after unwrapping: {content.Substring(0, Math.Min(100, content.Length))}...");
                }

                var metrics = this.DecodeMetrics(responseJson);

                var interaction = new AIInteractionText
                {
                    Agent = AIAgent.Assistant,
                    Content = content,
                    Reasoning = null,
                    Metrics = metrics,
                };

                interactions.Add(interaction);

                if (audioInteraction != null)
                {
                    interactions.Add(audioInteraction.WithMetrics(metrics));
                }

                // Add an AIInteractionToolCall for each tool call
                if (message["tool_calls"] is JArray tcs && tcs.Count > 0)
                {
                    foreach (JObject tc in tcs)
                    {
                        // OpenAI returns function.arguments as a JSON string; parse it into a JObject
                        JObject argsObj = null;
                        try
                        {
                            var argsToken = tc["function"]?["arguments"];
                            string argsStr = argsToken?.Type == JTokenType.String
                                ? argsToken.ToString()
                                : argsToken?.ToString();
                            if (!string.IsNullOrWhiteSpace(argsStr))
                            {
                                argsObj = JObject.Parse(argsStr);
                            }
                            else
                            {
                                // Prefer an empty object over null to simplify tool-side logic
                                argsObj = new JObject();
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.For<OpenAIProvider>().Exception(ex, $"[OpenAI] Warning: failed to parse tool_call arguments: {ex.Message}");

                            // Fallback to empty object to avoid null reference issues in tools
                            argsObj = new JObject();
                        }

                        var toolCall = new AIInteractionToolCall
                        {
                            Id = tc["id"]?.ToString(),
                            Name = tc["function"]?["name"]?.ToString(),
                            Arguments = argsObj,

                            // Chat Completions does not expose reasoning text
                            Reasoning = null,
                        };
                        interactions.Add(toolCall);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.For<OpenAIProvider>().Exception(ex, $"[OpenAI] ProcessChatCompletionsResponseData error: {ex.Message}");
            }

            return interactions;
        }

        /// <summary>
        /// Processes Responses API output data and converts to interactions.
        /// Handles reasoning items with summary arrays and message items with output_text content.
        /// </summary>
        private List<IAIInteraction> ProcessResponsesApiData(JObject responseJson)
        {
            var interactions = new List<IAIInteraction>();

            try
            {
                Logger.For<OpenAIProvider>().Trace("[OpenAI] ProcessResponsesApiData - Processing response");

                var output = responseJson["output"] as JArray;
                if (output == null)
                {
                    Logger.For<OpenAIProvider>().Error("[OpenAI] No output array in response");
                    return interactions;
                }

                var contentParts = new List<string>();
                var reasoningParts = new List<string>();
                var refusalParts = new List<string>();
                var toolCalls = new List<AIInteractionToolCall>();

                foreach (var item in output.OfType<JObject>())
                {
                    var type = item["type"]?.ToString();

                    if (string.Equals(type, "reasoning", StringComparison.OrdinalIgnoreCase))
                    {
                        // Extract reasoning summaries: summary array of {type, text}
                        var summary = item["summary"] as JArray;
                        if (summary != null)
                        {
                            foreach (var summaryItem in summary.OfType<JObject>())
                            {
                                var summaryText = summaryItem["text"]?.ToString();
                                if (!string.IsNullOrEmpty(summaryText))
                                {
                                    reasoningParts.Add(summaryText);
                                }
                            }
                        }

                        // Also support direct reasoning_text or text fields
                        var directText = item["reasoning_text"]?.ToString() ?? item["text"]?.ToString();
                        if (!string.IsNullOrEmpty(directText))
                        {
                            reasoningParts.Add(directText);
                        }
                    }
                    else if (string.Equals(type, "message", StringComparison.OrdinalIgnoreCase))
                    {
                        var role = item["role"]?.ToString();
                        var messageContent = item["content"] as JArray;
                        if (messageContent != null)
                        {
                            foreach (var contentItem in messageContent.OfType<JObject>())
                            {
                                var contentType = contentItem["type"]?.ToString();
                                if (string.Equals(contentType, "output_text", StringComparison.OrdinalIgnoreCase) ||
                                    string.Equals(contentType, "text", StringComparison.OrdinalIgnoreCase))
                                {
                                    var text = contentItem["text"]?.ToString();
                                    var parsed = contentItem["parsed"];
                                    if (string.IsNullOrEmpty(text) && parsed != null && parsed.Type != JTokenType.Null)
                                    {
                                        text = parsed.Type == JTokenType.String
                                            ? parsed.ToString()
                                            : parsed.ToString(Newtonsoft.Json.Formatting.None);
                                    }

                                    if (!string.IsNullOrEmpty(text))
                                    {
                                        contentParts.Add(text);
                                    }
                                }
                                else if (string.Equals(contentType, "refusal", StringComparison.OrdinalIgnoreCase))
                                {
                                    var refusal = contentItem["refusal"]?.ToString();
                                    if (!string.IsNullOrEmpty(refusal))
                                    {
                                        refusalParts.Add(refusal);
                                    }
                                }
                            }
                        }
                        else
                        {
                            // Fallback: direct content string
                            var directContent = item["content"]?.ToString();
                            if (!string.IsNullOrEmpty(directContent))
                            {
                                contentParts.Add(directContent);
                            }
                        }
                    }
                    else if (string.Equals(type, "function_call", StringComparison.OrdinalIgnoreCase))
                    {
                        // Responses API function call format
                        var callId = item["call_id"]?.ToString() ?? item["id"]?.ToString();
                        var name = item["name"]?.ToString();
                        var arguments = item["arguments"]?.ToString() ?? "{}";
                        if (string.IsNullOrWhiteSpace(name))
                        {
                            Logger.For<OpenAIProvider>().Trace($"[OpenAI] Warning: function_call item '{callId ?? "(unknown id)"}' has no name.");
                        }

                        JObject argsObj;
                        try
                        {
                            argsObj = JObject.Parse(arguments);
                        }
                        catch
                        {
                            argsObj = new JObject();
                        }

                        toolCalls.Add(new AIInteractionToolCall
                        {
                            Id = callId,
                            Name = name,
                            Arguments = argsObj,
                        });
                    }
                }

                string content = string.Join(string.Empty, contentParts).Trim();
                if (string.IsNullOrWhiteSpace(content) && refusalParts.Count > 0)
                {
                    content = string.Join("\n\n", refusalParts).Trim();
                }

                string reasoning = string.Join("\n\n", reasoningParts).Trim();

                if (!string.IsNullOrEmpty(content) || !string.IsNullOrEmpty(reasoning) || toolCalls.Count > 0)
                {
                    var metrics = this.DecodeMetrics(responseJson);

                    var interaction = new AIInteractionText
                    {
                        Agent = AIAgent.Assistant,
                        Content = content,
                        Reasoning = string.IsNullOrWhiteSpace(reasoning) ? null : reasoning,
                        Metrics = metrics,
                    };

                    interactions.Add(interaction);
                }

                foreach (var toolCall in toolCalls)
                {
                    interactions.Add(toolCall with
                    {
                        Reasoning = string.IsNullOrWhiteSpace(reasoning) ? null : reasoning,
                    });
                }
            }
            catch (Exception ex)
            {
                Logger.For<OpenAIProvider>().Exception(ex, $"[OpenAI] ProcessResponsesApiData error: {ex.Message}");
            }

            return interactions;
        }

        /// <summary>
        /// Processes image generation response data and converts to interactions.
        /// </summary>
        private List<IAIInteraction> ProcessImageGenerationResponseData(JObject responseJson, AIRequestCall request)
        {
            try
            {
                Logger.For<OpenAIProvider>().Error($"[OpenAI] PostCall - ImageGeneration response parsed successfully");

                var dataArray = responseJson["data"] as JArray;
                if (dataArray == null || dataArray.Count == 0)
                {
                    throw new Exception("No image data returned from OpenAI");
                }

                var imageData = dataArray[0];
                var imageUrl = imageData["url"]?.ToString() ?? string.Empty;
                var b64Json = imageData["b64_json"]?.ToString() ?? string.Empty;
                var revisedPrompt = imageData["revised_prompt"]?.ToString() ?? string.Empty;

                // Get original image request parameters
                var originalImageInteraction = request.Body.Interactions.FirstOrDefault(i => i is AIInteractionImage) as AIInteractionImage;

                // Create result interaction
                var resultInteraction = new AIInteractionImage
                {
                    Agent = AIAgent.Assistant,
                    OriginalPrompt = originalImageInteraction?.OriginalPrompt ?? string.Empty,
                    ImageSize = originalImageInteraction?.ImageSize ?? "1024x1024",
                    AspectRatio = originalImageInteraction?.AspectRatio,
                };

                // Set the result data from the API response. gpt-image models return
                // b64_json; dall-e returns a hosted url.
                resultInteraction = resultInteraction.WithResult(
                    imageUrl: imageUrl,
                    imageData: b64Json,
                    revisedPrompt: revisedPrompt);

                Logger.For<OpenAIProvider>().Trace($"[OpenAI] Final AIInteractionImage result: URL={imageUrl}, revisedPrompt='{revisedPrompt?.Substring(0, Math.Min(50, revisedPrompt?.Length ?? 0))}...'");

                return new List<IAIInteraction> { resultInteraction };
            }
            catch (Exception ex)
            {
                Logger.For<OpenAIProvider>().Exception(ex, $"[OpenAI] PostCall - Exception: {ex.Message}");
                throw new Exception($"Error processing OpenAI image response: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Processes audio transcription response data (STT) and converts to interactions.
        /// </summary>
        private List<IAIInteraction> ProcessAudioTranscriptionResponseData(JObject responseJson)
        {
            var interactions = new List<IAIInteraction>();

            try
            {
                Logger.For<OpenAIProvider>().Error($"[OpenAI] ProcessAudioTranscriptionResponseData - Processing response");

                // Extract transcribed text from response
                // OpenAI transcription response: {"text": "transcribed text", "task": "transcribe", ...}
                var text = responseJson["text"]?.ToString() ?? string.Empty;

                if (string.IsNullOrEmpty(text))
                {
                    Logger.For<OpenAIProvider>().Error($"[OpenAI] No transcription text in response: {responseJson}");
                    return interactions;
                }

                var metrics = this.DecodeMetrics(responseJson);
                if (string.IsNullOrEmpty(metrics.FinishReason))
                {
                    metrics = metrics with { FinishReason = "stop" };
                }

                var interaction = new AIInteractionText
                {
                    Agent = AIAgent.Assistant,
                    Content = text,
                    Metrics = metrics,
                };

                interactions.Add(interaction);

                Logger.For<OpenAIProvider>().Trace($"[OpenAI] Transcription result: '{text.Substring(0, Math.Min(50, text.Length))}...'");
            }
            catch (Exception ex)
            {
                Logger.For<OpenAIProvider>().Exception(ex, $"[OpenAI] ProcessAudioTranscriptionResponseData error: {ex.Message}");
            }

            return interactions;
        }

        /// <summary>
        /// Provider-scoped streaming adapter for OpenAI Chat Completions SSE.
        /// </summary>
        private sealed class OpenAIStreamingAdapter : AIProviderStreamingAdapter, IStreamingAdapter
        {
            private readonly OpenAIProvider provider;

            public OpenAIStreamingAdapter(OpenAIProvider provider)
                : base(provider)
            {
                this.provider = provider;
            }

            public async IAsyncEnumerable<AIReturn> StreamAsync(
                AIRequestCall request,
                StreamingOptions options,
                [EnumeratorCancellation] CancellationToken cancellationToken = default)
            {
                if (request == null)
                {
                    yield break;
                }

                // Prepare request via provider (sets endpoint, method, auth kind)
                request = await this.PrepareAsync(request, cancellationToken).ConfigureAwait(false);

                // Determine which API we're streaming against
                bool isResponsesApi = request.Endpoint.Contains("/responses", StringComparison.OrdinalIgnoreCase);
                bool isChatCompApi = request.Endpoint.Contains("/chat/completions", StringComparison.OrdinalIgnoreCase);

                // Only chat completions and responses are supported for streaming for now
                if (!isResponsesApi && !isChatCompApi)
                {
                    var unsupported = new AIReturn();
                    unsupported.CreateProviderError("Streaming is only supported for /responses and /chat/completion in this adapter.", request);
                    yield return unsupported;
                    yield break;
                }

                // Build request body and enable streaming
                JObject body;
                try
                {
                    body = JObject.Parse(this.Provider.Encode(request));
                }
                catch
                {
                    body = new JObject();
                }

                body["stream"] = true;

                // stream_options is only supported by Chat Completions
                if (isChatCompApi)
                {
                    // Ask OpenAI to include token usage in the final streaming chunk
                    // See: stream_options.include_usage = true
                    body["stream_options"] = new JObject
                    {
                        ["include_usage"] = true,
                    };
                }

                // Build URL with helper
                var fullUrl = this.BuildFullUrl(request.Endpoint);

                // Configure HTTP client and authentication via helpers
                using var httpClient = this.CreateHttpClient();
                AIReturn? authError = null;
                try
                {
                    var apiKey = !string.IsNullOrWhiteSpace(request.ResolvedCredential)
                        ? request.ResolvedCredential
                        : ((OpenAIProvider)this.Provider).GetApiKey();
                    this.ApplyAuthentication(httpClient, request.Authentication, apiKey);
                }
                catch (Exception ex)
                {
                    authError = new AIReturn();
                    authError.CreateProviderError(ex, request);
                }

                if (authError != null)
                {
                    yield return authError;
                    yield break;
                }

                using var httpRequest = this.CreateSsePost(fullUrl, body.ToString(), "application/json");

                HttpResponseMessage response;
                AIReturn? sendError = null;
                try
                {
                    response = await this.SendForStreamAsync(httpClient, httpRequest, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    sendError = new AIReturn();
                    sendError.CreateNetworkError(ex, request);
                    response = null!;
                }

                if (sendError != null)
                {
                    yield return sendError;
                    yield break;
                }

                // When the sign-in credential is rejected, retry once with the fallback
                // credential (a direct API key) before surfacing the error.
                var statusCode = (int)response.StatusCode;
                if (!response.IsSuccessStatusCode
                    && (statusCode == 401 || statusCode == 403)
                    && string.Equals(request.Authentication?.Trim(), "bearer", StringComparison.OrdinalIgnoreCase))
                {
                    var fallbackCredential = this.provider.GetAuthFallbackCredential(request);
                    if (!string.IsNullOrWhiteSpace(fallbackCredential))
                    {
                        Debug.WriteLine($"[OpenAI] Sign-in credential rejected ({statusCode}); retrying once with the API key");
                        response.Dispose();
                        httpClient.DefaultRequestHeaders.Authorization =
                            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", fallbackCredential);

                        // Re-encode for the API-key credential: the ChatGPT sign-in route uses
                        // a restricted Responses body that is not valid for the API-key path.
                        var fallbackRequest = request.CreateExecutionCopy();
                        fallbackRequest.ResolvedCredential = fallbackCredential;
                        fallbackRequest.ResolvedCredentialTag = null;
                        var retryBody = JObject.Parse(this.Provider.Encode(fallbackRequest));
                        retryBody["stream"] = true;
                        if (isChatCompApi)
                        {
                            retryBody["stream_options"] = new JObject
                            {
                                ["include_usage"] = true,
                            };
                        }

                        using var retryRequest = this.CreateSsePost(fullUrl, retryBody.ToString(), "application/json");
                        AIReturn? retryError = null;
                        try
                        {
                            response = await this.SendForStreamAsync(httpClient, retryRequest, cancellationToken).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            retryError = new AIReturn();
                            retryError.CreateNetworkError(ex.InnerException?.Message ?? ex.Message, request);
                            response = null!;
                        }

                        if (retryError != null)
                        {
                            yield return retryError;
                            yield break;
                        }
                    }
                }

                if (!response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    var (message, isNetworkLike) = AIProvider.ClassifyHttpError((int)response.StatusCode, response.ReasonPhrase, content, this.Provider);
                    var err = new AIReturn();
                    if (isNetworkLike)
                    {
                        err.CreateNetworkError(message, request);
                    }
                    else
                    {
                        err.CreateProviderError(message, request);
                    }

                    yield return err;
                    yield break;
                }

                // Streaming state
                var buffer = new StringBuilder();
                var lastEmit = DateTime.UtcNow;
                var firstChunk = true;
                bool hadReasoningOnlySegment = false; // Track if we emitted reasoning-only
                bool responsesTextSegmentClosed = false;
                string finalFinishReason = string.Empty;
                int promptTokens = 0;
                int completionTokens = 0;

                // Provider-local aggregate of assistant text
                var assistantAggregate = new AIInteractionText.Builder()
                    .WithResult(AIAgent.Assistant, string.Empty, string.Empty)
                    .CombineMetrics(new AIMetrics { Provider = this.Provider.Name, Model = request.Model });

                // Tool call accumulation (index -> partial)
                var toolCalls = new Dictionary<int, (string Id, string Name, StringBuilder Args)>();

                // Responses API tool call accumulation (item_id -> partial)
                var responsesToolCalls = new Dictionary<string, (string Id, string Name, StringBuilder Args)>();
                var responsesRefusalBuffer = new StringBuilder();

                // Helper local function to emit text chunk
                async IAsyncEnumerable<AIReturn> EmitAsync(string text, bool streamingStatus)
                {
                    if (string.IsNullOrEmpty(text)) yield break;

                    // Append to provider-local aggregate
                    assistantAggregate.AppendContent(text);

                    // Emit a snapshot copy to avoid aliasing across yields
                    var snapshot = assistantAggregate.Build();

                    var delta = new AIReturn
                    {
                        Request = request,
                        Status = streamingStatus ? AICallStatus.Streaming : AICallStatus.Processing,
                    };
                    delta.SetBody(new List<IAIInteraction> { snapshot });
                    yield return delta;
                    await Task.Yield();
                }

                // Helper to maybe flush buffer per options and return deltas to emit
                async Task<List<AIReturn>> FlushAsync(bool force)
                {
                    var results = new List<AIReturn>();
                    if (buffer.Length == 0) return results;
                    var elapsed = (DateTime.UtcNow - lastEmit).TotalMilliseconds;
                    if (force || !options.CoalesceTokens || buffer.Length >= options.PreferredChunkSize || elapsed >= options.CoalesceDelayMs)
                    {
                        var text = buffer.ToString();
                        buffer.Clear();
                        lastEmit = DateTime.UtcNow;
                        await foreach (var d in EmitAsync(text, streamingStatus: true).WithCancellation(cancellationToken))
                        {
                            results.Add(d);
                        }
                    }

                    return results;
                }

                // Yield initial processing state (optional)
                {
                    var initial = new AIReturn { Request = request, Status = AICallStatus.Processing };
                    initial.SetBody(new List<IAIInteraction>());
                    yield return initial;
                }

                // Determine idle timeout from request; fall back to shared default if invalid.
                var idleTimeout = TimeSpan.FromSeconds((double)(request.TimeoutSeconds > 0 ? request.TimeoutSeconds : TimeoutDefaults.DefaultTimeoutSeconds));
                await foreach (var data in this.ReadSseDataAsync(
                    response,
                    idleTimeout,
                    null,
                    cancellationToken).WithCancellation(cancellationToken))
                {
                    JObject parsed;
                    try
                    {
                        parsed = JObject.Parse(data);
                    }
                    catch
                    {
                        // Skip malformed chunk
                        continue;
                    }

                    // --- Responses API streaming format ---
                    var eventType = parsed["type"]?.ToString();
                    if (!string.IsNullOrEmpty(eventType))
                    {
                        if (string.Equals(eventType, "response.output_text.delta", StringComparison.OrdinalIgnoreCase))
                        {
                            responsesTextSegmentClosed = false;
                            var textDelta = parsed["delta"]?.ToString();
                            if (!string.IsNullOrEmpty(textDelta))
                            {
                                buffer.Append(textDelta);
                                if (firstChunk)
                                {
                                    firstChunk = false;
                                    var emitted = await FlushAsync(force: true).ConfigureAwait(false);
                                    foreach (var d in emitted)
                                    {
                                        yield return d;
                                    }
                                }
                                else
                                {
                                    var emitted = await FlushAsync(force: false).ConfigureAwait(false);
                                    foreach (var d in emitted)
                                    {
                                        yield return d;
                                    }
                                }
                            }
                        }
                        else if (string.Equals(eventType, "response.content.delta", StringComparison.OrdinalIgnoreCase))
                        {
                            responsesTextSegmentClosed = false;
                            var textDelta = parsed["delta"]?.ToString();
                            if (!string.IsNullOrEmpty(textDelta))
                            {
                                buffer.Append(textDelta);
                                if (firstChunk)
                                {
                                    firstChunk = false;
                                    var emitted = await FlushAsync(force: true).ConfigureAwait(false);
                                    foreach (var d in emitted)
                                    {
                                        yield return d;
                                    }
                                }
                                else
                                {
                                    var emitted = await FlushAsync(force: false).ConfigureAwait(false);
                                    foreach (var d in emitted)
                                    {
                                        yield return d;
                                    }
                                }
                            }
                        }
                        else if (string.Equals(eventType, "response.output_text.done", StringComparison.OrdinalIgnoreCase))
                        {
                            // Explicitly close current text interaction segment (before potential tool calls).
                            var textDone = parsed["text"]?.ToString();
                            if (!string.IsNullOrEmpty(textDone) && buffer.Length == 0)
                            {
                                buffer.Append(textDone);
                            }

                            var emitted = await FlushAsync(force: true).ConfigureAwait(false);
                            foreach (var d in emitted)
                            {
                                yield return d;
                            }

                            if (!responsesTextSegmentClosed &&
                                (!string.IsNullOrEmpty(assistantAggregate.Content) || !string.IsNullOrEmpty(assistantAggregate.Reasoning)))
                            {
                                var completeSnapshot = assistantAggregate.Build() with { Time = DateTime.UtcNow };

                                var completeDelta = new AIReturn
                                {
                                    Request = request,
                                    Status = AICallStatus.Finished,
                                };
                                completeDelta.SetBody(new List<IAIInteraction> { completeSnapshot });
                                yield return completeDelta;
                                responsesTextSegmentClosed = true;
                                await Task.Yield();
                            }
                        }
                        else if (string.Equals(eventType, "response.refusal.delta", StringComparison.OrdinalIgnoreCase))
                        {
                            responsesTextSegmentClosed = false;
                            var refusalDelta = parsed["delta"]?.ToString();
                            if (!string.IsNullOrEmpty(refusalDelta))
                            {
                                responsesRefusalBuffer.Append(refusalDelta);
                                buffer.Append(refusalDelta);

                                if (firstChunk)
                                {
                                    firstChunk = false;
                                    var emitted = await FlushAsync(force: true).ConfigureAwait(false);
                                    foreach (var d in emitted)
                                    {
                                        yield return d;
                                    }
                                }
                                else
                                {
                                    var emitted = await FlushAsync(force: false).ConfigureAwait(false);
                                    foreach (var d in emitted)
                                    {
                                        yield return d;
                                    }
                                }
                            }
                        }
                        else if (string.Equals(eventType, "response.refusal.done", StringComparison.OrdinalIgnoreCase))
                        {
                            var refusalDone = parsed["refusal"]?.ToString();
                            if (string.IsNullOrEmpty(refusalDone) && responsesRefusalBuffer.Length > 0)
                            {
                                refusalDone = responsesRefusalBuffer.ToString();
                            }

                            if (!string.IsNullOrEmpty(refusalDone) && buffer.Length == 0)
                            {
                                buffer.Append(refusalDone);
                            }

                            var emitted = await FlushAsync(force: true).ConfigureAwait(false);
                            foreach (var d in emitted)
                            {
                                yield return d;
                            }

                            if (!responsesTextSegmentClosed &&
                                (!string.IsNullOrEmpty(assistantAggregate.Content) || !string.IsNullOrEmpty(assistantAggregate.Reasoning)))
                            {
                                var completeSnapshot = assistantAggregate.Build() with { Time = DateTime.UtcNow };

                                var completeDelta = new AIReturn
                                {
                                    Request = request,
                                    Status = AICallStatus.Finished,
                                };
                                completeDelta.SetBody(new List<IAIInteraction> { completeSnapshot });
                                yield return completeDelta;
                                responsesTextSegmentClosed = true;
                                await Task.Yield();
                            }
                        }
                        else if (string.Equals(eventType, "response.completed", StringComparison.OrdinalIgnoreCase))
                        {
                            var responseObj = parsed["response"] as JObject;
                            if (responseObj?["usage"] is JObject)
                            {
                                var usageMetrics = this.provider.DecodeOpenAICompatibleMetrics(responseObj);
                                promptTokens = usageMetrics.InputTokensPrompt + usageMetrics.InputTokensCached;
                                completionTokens = usageMetrics.OutputTokens;
                                assistantAggregate.CombineMetrics(usageMetrics with
                                {
                                    Provider = this.Provider.Name,
                                    Model = request.Model,
                                });
                            }

                            finalFinishReason = "stop";
                        }
                        else if (string.Equals(eventType, "error", StringComparison.OrdinalIgnoreCase))
                        {
                            var err = parsed["error"] as JObject;
                            var errMsg = err?["message"]?.ToString() ?? "Unknown streaming error";
                            var errorReturn = new AIReturn();
                            errorReturn.CreateProviderError(errMsg, request);
                            yield return errorReturn;
                            yield break;
                        }
                        else if (string.Equals(eventType, "response.output_item.added", StringComparison.OrdinalIgnoreCase))
                        {
                            var item = parsed["item"] as JObject;
                            if (string.Equals(item?["type"]?.ToString(), "function_call", StringComparison.OrdinalIgnoreCase))
                            {
                                var itemId = item["id"]?.ToString();
                                var callId = item["call_id"]?.ToString();
                                var name = item["name"]?.ToString();
                                if (string.IsNullOrWhiteSpace(name))
                                {
                                    Logger.For<OpenAIStreamingAdapter>().Trace($"[OpenAI] Warning: streaming function_call item '{callId ?? itemId ?? "(unknown id)"}' has no name.");
                                }

                                if (!string.IsNullOrEmpty(itemId))
                                {
                                    responsesToolCalls[itemId] = (Id: callId ?? itemId, Name: name ?? string.Empty, Args: new StringBuilder());
                                }
                            }
                        }
                        else if (string.Equals(eventType, "response.function_call_arguments.delta", StringComparison.OrdinalIgnoreCase))
                        {
                            var itemId = parsed["item_id"]?.ToString();
                            var funcArgsDelta = parsed["delta"]?.ToString();
                            if (!string.IsNullOrEmpty(itemId) && responsesToolCalls.TryGetValue(itemId, out var entry))
                            {
                                if (!string.IsNullOrEmpty(funcArgsDelta)) entry.Args.Append(funcArgsDelta);
                                responsesToolCalls[itemId] = entry;

                                // Flush text before switching to tool calls
                                var flushed = await FlushAsync(force: true).ConfigureAwait(false);
                                foreach (var d in flushed) yield return d;

                                // Emit current tool call snapshot
                                var interactions = new List<IAIInteraction>();
                                foreach (var kv in responsesToolCalls.OrderBy(k => k.Key))
                                {
                                    var (id, name, argsSb) = kv.Value;
                                    JObject argsObj = null;
                                    var argsStr = argsSb.ToString();
                                    try
                                    {
                                        if (!string.IsNullOrWhiteSpace(argsStr))
                                        {
                                            argsObj = JObject.Parse(argsStr);
                                        }
                                    }
                                    catch
                                    {
                                        // Partial JSON, ignore
                                    }

                                    interactions.Add(new AIInteractionToolCall { Id = id, Name = name, Arguments = argsObj });
                                }

                                var tcDelta = new AIReturn { Request = request, Status = AICallStatus.CallingTools };
                                tcDelta.SetBody(interactions);
                                yield return tcDelta;
                            }
                        }
                        else if (string.Equals(eventType, "response.output_item.done", StringComparison.OrdinalIgnoreCase))
                        {
                            var item = parsed["item"] as JObject;
                            if (string.Equals(item?["type"]?.ToString(), "function_call", StringComparison.OrdinalIgnoreCase))
                            {
                                var itemId = item["id"]?.ToString();
                                var finalArgs = item["arguments"]?.ToString();
                                if (!string.IsNullOrEmpty(itemId) && responsesToolCalls.TryGetValue(itemId, out var entry))
                                {
                                    if (!string.IsNullOrEmpty(finalArgs))
                                    {
                                        entry.Args.Clear();
                                        entry.Args.Append(finalArgs);
                                        responsesToolCalls[itemId] = entry;
                                    }

                                    // Emit final snapshot for all tool calls
                                    var interactions = new List<IAIInteraction>();
                                    foreach (var kv in responsesToolCalls.OrderBy(k => k.Key))
                                    {
                                        var (id, name, argsSb) = kv.Value;
                                        JObject argsObj = null;
                                        var argsStr = argsSb.ToString();
                                        try
                                        {
                                            if (!string.IsNullOrWhiteSpace(argsStr))
                                            {
                                                argsObj = JObject.Parse(argsStr);
                                            }
                                        }
                                        catch
                                        {
                                            // Partial JSON, ignore
                                        }

                                        interactions.Add(new AIInteractionToolCall { Id = id, Name = name, Arguments = argsObj });
                                    }

                                    var tcDelta = new AIReturn { Request = request, Status = AICallStatus.CallingTools };
                                    tcDelta.SetBody(interactions);
                                    yield return tcDelta;
                                }
                            }
                            else if (string.Equals(item?["type"]?.ToString(), "message", StringComparison.OrdinalIgnoreCase))
                            {
                                // Structured outputs may provide parsed content on message done.
                                var messageContent = item?["content"] as JArray;
                                if (messageContent != null)
                                {
                                    foreach (var contentItem in messageContent.OfType<JObject>())
                                    {
                                        var contentType = contentItem["type"]?.ToString();
                                        if (string.Equals(contentType, "output_text", StringComparison.OrdinalIgnoreCase) ||
                                            string.Equals(contentType, "text", StringComparison.OrdinalIgnoreCase))
                                        {
                                            var parsedContent = contentItem["parsed"];
                                            if (parsedContent != null && parsedContent.Type != JTokenType.Null)
                                            {
                                                var structured = parsedContent.Type == JTokenType.String
                                                    ? parsedContent.ToString()
                                                    : parsedContent.ToString(Newtonsoft.Json.Formatting.None);

                                                if (!string.IsNullOrWhiteSpace(structured) && buffer.Length == 0)
                                                {
                                                    buffer.Append(structured);
                                                    var emitted = await FlushAsync(force: true).ConfigureAwait(false);
                                                    foreach (var d in emitted)
                                                    {
                                                        yield return d;
                                                    }
                                                }
                                            }
                                        }
                                        else if (string.Equals(contentType, "refusal", StringComparison.OrdinalIgnoreCase))
                                        {
                                            var refusal = contentItem["refusal"]?.ToString();
                                            if (!string.IsNullOrWhiteSpace(refusal))
                                            {
                                                responsesRefusalBuffer.Append(refusal);
                                                if (buffer.Length == 0)
                                                {
                                                    buffer.Append(refusal);
                                                    var emitted = await FlushAsync(force: true).ConfigureAwait(false);
                                                    foreach (var d in emitted)
                                                    {
                                                        yield return d;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }

                        continue;
                    }

                    var choices = parsed["choices"] as JArray;
                    var choice = choices?.FirstOrDefault() as JObject;
                    var delta = choice?["delta"] as JObject;
                    var finishReason = choice?["finish_reason"]?.ToString();
                    bool hasFinish = !string.IsNullOrEmpty(finishReason);
                    if (hasFinish) finalFinishReason = finishReason;

                    // Usage metrics (only present in final chunk when include_usage=true)
                    var usage = parsed["usage"] as JObject;
                    if (usage != null)
                    {
                        var usageMetrics = this.provider.DecodeOpenAICompatibleMetrics(parsed);
                        promptTokens = usageMetrics.InputTokensPrompt + usageMetrics.InputTokensCached;
                        completionTokens = usageMetrics.OutputTokens;

                        // Update aggregate metrics
                        assistantAggregate.CombineMetrics(usageMetrics with
                        {
                            Provider = this.Provider.Name,
                            Model = request.Model,
                        });
                    }

                    // Content streaming - handle both plain strings and structured content arrays
                    var contentToken = delta?["content"];
                    if (contentToken != null)
                    {
                        bool hasReasoningUpdate = false;
                        bool hasContentUpdate = false;

                        // Check if content is a structured array (o-series models with reasoning)
                        if (contentToken is JArray contentArray)
                        {
                            foreach (var part in contentArray.OfType<JObject>())
                            {
                                var type = part["type"]?.ToString();
                                if (string.Equals(type, "reasoning", StringComparison.OrdinalIgnoreCase) ||
                                    string.Equals(type, "thinking", StringComparison.OrdinalIgnoreCase))
                                {
                                    // Extract reasoning/thinking content
                                    var reasoningText = part["text"]?.ToString() ?? part["content"]?.ToString();
                                    if (!string.IsNullOrEmpty(reasoningText))
                                    {
                                        assistantAggregate.AppendReasoning( reasoningText);
                                        hasReasoningUpdate = true;
                                        Logger.For<OpenAIStreamingAdapter>().Trace($"[OpenAI] Streaming reasoning chunk: {reasoningText.Substring(0, Math.Min(50, reasoningText.Length))}...");
                                    }
                                }
                                else if (string.Equals(type, "text", StringComparison.OrdinalIgnoreCase) ||
                                         string.Equals(type, "output_text", StringComparison.OrdinalIgnoreCase))
                                {
                                    // Extract regular text content
                                    var textVal = part["text"]?.ToString() ?? part["content"]?.ToString();
                                    if (!string.IsNullOrEmpty(textVal))
                                    {
                                        buffer.Append(textVal);
                                        hasContentUpdate = true;
                                    }
                                }
                            }
                        }
                        else
                        {
                            // Plain string content (non-reasoning models)
                            var contentDelta = contentToken.ToString();
                            if (!string.IsNullOrEmpty(contentDelta))
                            {
                                buffer.Append(contentDelta);
                                hasContentUpdate = true;
                            }
                        }

                        // Flush if we have content OR emit reasoning-only snapshot
                        if (hasContentUpdate)
                        {
                            // If we had a reasoning-only segment, complete it first to trigger segmentation
                            if (hadReasoningOnlySegment)
                            {
                                // Emit completed reasoning-only interaction to set boundary flag
                                var reasoningComplete = assistantAggregate.Build() with
                                {
                                    Content = string.Empty,
                                    Time = DateTime.UtcNow,
                                };

                                var completeDelta = new AIReturn
                                {
                                    Request = request,
                                    Status = AICallStatus.Finished,
                                };
                                completeDelta.SetBody(new List<IAIInteraction> { reasoningComplete });
                                yield return completeDelta;
                                await Task.Yield();

                                hadReasoningOnlySegment = false;
                            }

                            if (firstChunk)
                            {
                                firstChunk = false;

                                // Force immediate first emit for snappy UX
                                var emitted = await FlushAsync(force: true).ConfigureAwait(false);
                                foreach (var d in emitted)
                                {
                                    yield return d;
                                }
                            }
                            else
                            {
                                var emitted = await FlushAsync(force: false).ConfigureAwait(false);
                                foreach (var d in emitted)
                                {
                                    yield return d;
                                }
                            }
                        }
                        else if (hasReasoningUpdate)
                        {
                            // Emit reasoning-only snapshot (no text content yet)
                            var snapshot = assistantAggregate.Build();

                            var reasoningDelta = new AIReturn
                            {
                                Request = request,
                                Status = AICallStatus.Streaming,
                            };
                            reasoningDelta.SetBody(new List<IAIInteraction> { snapshot });
                            yield return reasoningDelta;
                            await Task.Yield();

                            hadReasoningOnlySegment = true; // Mark that we have a reasoning segment
                        }
                    }

                    // Tool calls streaming
                    var tcArray = delta?["tool_calls"] as JArray;
                    if (tcArray != null)
                    {
                        foreach (var t in tcArray.OfType<JObject>())
                        {
                            var idx = t["index"]?.Value<int?>() ?? 0;
                            if (!toolCalls.TryGetValue(idx, out var entry))
                            {
                                entry = (Id: string.Empty, Name: string.Empty, Args: new StringBuilder());
                                toolCalls[idx] = entry;
                            }

                            // id
                            var idVal = t["id"]?.ToString();
                            if (!string.IsNullOrEmpty(idVal)) entry.Id = idVal;

                            var func = t["function"] as JObject;
                            if (func != null)
                            {
                                var name = func["name"]?.ToString();
                                if (!string.IsNullOrEmpty(name)) entry.Name = name;
                                var args = func["arguments"]?.ToString();
                                if (!string.IsNullOrEmpty(args)) entry.Args.Append(args);
                            }

                            toolCalls[idx] = entry; // update
                        }

                        // If we know we're heading to tool calls, flush text first
                        var emittedTc = await FlushAsync(force: true).ConfigureAwait(false);
                        foreach (var d in emittedTc)
                        {
                            yield return d;
                        }

                        // Emit current tool call snapshot with CallingTools status
                        var interactions = new List<IAIInteraction>();
                        foreach (var kv in toolCalls.OrderBy(k => k.Key))
                        {
                            var (id, name, argsSb) = kv.Value;
                            JObject argsObj = null;
                            var argsStr = argsSb.ToString();
                            try
                            {
                                if (!string.IsNullOrWhiteSpace(argsStr))
                                {
                                    argsObj = JObject.Parse(argsStr);
                                }
                            }
                            catch
                            {
                                // Partial JSON, ignore
                            }

                            interactions.Add(new AIInteractionToolCall { Id = id, Name = name, Arguments = argsObj });
                        }

                        var tcDelta = new AIReturn { Request = request, Status = AICallStatus.CallingTools };
                        tcDelta.SetBody(interactions);
                        yield return tcDelta;
                    }
                }

                // Final flush
                var finalEmitted = await FlushAsync(force: true).ConfigureAwait(false);
                foreach (var d in finalEmitted)
                {
                    yield return d;
                }

                // Emit final Finished marker with the complete assistant interaction
                var final = new AIReturn
                {
                    Request = request,
                    Status = AICallStatus.Finished,
                };
                var finalMetrics = new AIMetrics
                {
                    Provider = this.Provider.Name,
                    Model = request.Model,
                    FinishReason = string.IsNullOrEmpty(finalFinishReason) ? "stop" : finalFinishReason,
                    Quantities = AIMetrics.QuantitiesOf(
                        (AIQuantityKey.TextInput, AIPriceUnit.Token, promptTokens),
                        (AIQuantityKey.TextOutput, AIPriceUnit.Token, completionTokens)),
                };

                // Align aggregate metrics finish reason as well
                assistantAggregate.CombineMetrics( new AIMetrics { FinishReason = finalMetrics.FinishReason });

                // Build final body with text and tool calls
                var finalBuilder = AIBodyBuilder.Create();

                // Add text interaction if present
                if (!string.IsNullOrEmpty(assistantAggregate.Content) || !string.IsNullOrEmpty(assistantAggregate.Reasoning))
                {
                    var finalSnapshot = assistantAggregate.Build();
                    finalBuilder.Add(finalSnapshot, markAsNew: false);
                }

                // Add tool calls if present (already marked as NOT new since they were yielded)
                foreach (var kv in toolCalls.OrderBy(k => k.Key))
                {
                    var (id, name, argsSb) = kv.Value;
                    JObject argsObj = null;
                    var argsStr = argsSb.ToString();
                    try
                    {
                        if (!string.IsNullOrWhiteSpace(argsStr))
                        {
                            argsObj = JObject.Parse(argsStr);
                        }
                    }
                    catch
                    {
                        // Partial JSON
                    }

                    finalBuilder.Add(new AIInteractionToolCall { Id = id, Name = name, Arguments = argsObj }, markAsNew: false);
                }

                // Add Responses API tool calls if present
                foreach (var kv in responsesToolCalls.OrderBy(k => k.Key))
                {
                    var (id, name, argsSb) = kv.Value;
                    JObject argsObj = null;
                    var argsStr = argsSb.ToString();
                    try
                    {
                        if (!string.IsNullOrWhiteSpace(argsStr))
                        {
                            argsObj = JObject.Parse(argsStr);
                        }
                    }
                    catch
                    {
                        // Partial JSON
                    }

                    finalBuilder.Add(new AIInteractionToolCall { Id = id, Name = name, Arguments = argsObj }, markAsNew: false);
                }

                final.SetBody(finalBuilder.Build());

                // Ensure the call's usage is represented on an interaction even when the turn
                // produced only tool calls (usage already on the text interaction is kept).
                final.AttachUsageMetrics(finalMetrics);
                yield return final;
            }
        }

        #region IAIBatchProvider

        /// <inheritdoc/>
        public async Task<AIBatchSubmission> SubmitBatchAsync(IReadOnlyList<(string CustomId, AIRequestCall Request)> items, CancellationToken cancellationToken = default)
        {
            if (items == null || items.Count == 0) throw new ArgumentException("At least one item is required", nameof(items));

            // Build multi-line JSONL: one line per request
            var jsonlBuilder = new System.Text.StringBuilder();
            string firstEncodedBody = null;
            var customIds = new List<string>();

            string batchEndpoint = null;

            foreach (var (customId, request) in items)
            {
                var (preparedRequest, bodyObj) = await this.EncodeBatchItemAsync(request, cancellationToken).ConfigureAwait(false);
                if (string.Equals(preparedRequest.ResolvedCredentialTag, ChatGptCredentialTag, StringComparison.Ordinal))
                {
                    // Batch upload/job endpoints are submitted with the configured API key,
                    // so every JSONL item must use the API-key request shape rather than the
                    // restricted ChatGPT-sign-in shape selected by normal Responses calls.
                    preparedRequest = preparedRequest.CreateExecutionCopy();
                    bodyObj = JObject.Parse(this.Encode(preparedRequest));
                }

                if (firstEncodedBody == null) firstEncodedBody = bodyObj.ToString();

                // Derive the endpoint from the prepared request (e.g. /responses or /chat/completions).
                // OpenAI batch requires all lines to target the same endpoint.
                var endpoint = preparedRequest.Endpoint;
                if (!endpoint.StartsWith("/v1/", StringComparison.OrdinalIgnoreCase))
                {
                    endpoint = "/v1" + endpoint;
                }

                if (batchEndpoint == null)
                {
                    batchEndpoint = endpoint;
                }
                else if (!string.Equals(batchEndpoint, endpoint, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"[OpenAI] Batch items must all use the same endpoint. Expected '{batchEndpoint}', found '{endpoint}'.");
                }

                var batchLine = new JObject
                {
                    ["custom_id"] = customId,
                    ["method"] = "POST",
                    ["url"] = endpoint,
                    ["body"] = bodyObj,
                };
                jsonlBuilder.AppendLine(batchLine.ToString(Newtonsoft.Json.Formatting.None));
                customIds.Add(customId);
            }

            var jsonlBytes = Encoding.UTF8.GetBytes(jsonlBuilder.ToString());

            var apiKey = this.GetApiKey();
            using var client = this.CreateBatchHttpClient();
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

            // Step 1: Upload JSONL file to /v1/files
            using var multipart = new MultipartFormDataContent();
            multipart.Add(new StringContent("batch"), "purpose");
            var fileByteContent = new ByteArrayContent(jsonlBytes);
            fileByteContent.Headers.ContentType =
                new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
            multipart.Add(fileByteContent, "file", "batch_input.jsonl");

            var uploadUrl = this.BuildFullUrl("/files");
            var uploadResponse = await client.PostAsync(uploadUrl, multipart, cancellationToken).ConfigureAwait(false);
            var uploadContent = await uploadResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (!uploadResponse.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"[OpenAI] Batch file upload failed ({(int)uploadResponse.StatusCode}): {uploadContent}");
            }

            var uploadResult = JObject.Parse(uploadContent);
            var fileId = uploadResult["id"]?.ToString()
                ?? throw new InvalidOperationException("[OpenAI] Batch file upload response missing 'id'");

            // Step 2: Create batch job
            var batchBody = new JObject
            {
                ["input_file_id"] = fileId,
                ["endpoint"] = batchEndpoint ?? "/v1/responses",
                ["completion_window"] = "24h",
            };

            var batchUrl = this.BuildFullUrl("/batches");
            var batchResponse = await client.PostAsync(
                batchUrl,
                new StringContent(batchBody.ToString(), Encoding.UTF8, "application/json"),
                cancellationToken).ConfigureAwait(false);
            var batchContent = await batchResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (!batchResponse.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"[OpenAI] Batch creation failed ({(int)batchResponse.StatusCode}): {batchContent}");
            }

            var batchResult = JObject.Parse(batchContent);
            var batchId = batchResult["id"]?.ToString()
                ?? throw new InvalidOperationException("[OpenAI] Batch creation response missing 'id'");

            Logger.For<OpenAIStreamingAdapter>().Trace($"[OpenAI] Batch submitted: batchId={batchId}, count={items.Count}");
            return new AIBatchSubmission(batchId, this.Name, firstEncodedBody, (IReadOnlyList<string>)customIds.AsReadOnly());
        }

        /// <inheritdoc/>
        public async Task<AIBatchStatus> GetBatchStatusAsync(AIBatchSubmission submission, CancellationToken cancellationToken = default)
        {
            if (submission == null) throw new ArgumentNullException(nameof(submission));

            var apiKey = this.GetApiKey();
            using var client = this.CreateBatchHttpClient();
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

            var statusUrl = this.BuildFullUrl($"/batches/{submission.BatchId}");
            var response = await client.GetAsync(statusUrl, cancellationToken).ConfigureAwait(false);
            var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                return new AIBatchStatus(submission.BatchId, AIBatchState.Failed, $"HTTP {(int)response.StatusCode}: {content}");
            }

            var json = JObject.Parse(content);
            var status = json["status"]?.ToString() ?? string.Empty;
            Logger.For<OpenAIStreamingAdapter>().Trace($"[OpenAI] Batch status check: id={submission.BatchId}, status={status}");

            switch (status.ToLowerInvariant())
            {
                case "validating":
                case "in_progress":
                case "finalizing":
                {
                    var requestCounts = json["request_counts"] as JObject;
                    int? completedCount = requestCounts?["completed"]?.Value<int>();
                    return new AIBatchStatus(submission.BatchId, AIBatchState.InProgress, completedCount: completedCount);
                }

                case "completed":
                {
                    var outputFileId = json["output_file_id"]?.ToString();
                    var errorFileId = json["error_file_id"]?.ToString();
                    if (string.IsNullOrEmpty(outputFileId) && string.IsNullOrEmpty(errorFileId))
                    {
                        return new AIBatchStatus(submission.BatchId, AIBatchState.Failed, "Batch completed but neither output_file_id nor error_file_id is present");
                    }

                    // Download both output and error files via the public interface method;
                    // parsing/merging is delegated to ParseBatchResultsFiles.
                    IReadOnlyList<string> files;
                    try
                    {
                        files = await this.DownloadBatchResultsAsync(submission, cancellationToken).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        return new AIBatchStatus(submission.BatchId, AIBatchState.Failed, $"Failed to download batch result files: {ex.Message}");
                    }

                    var parsed = this.ParseBatchResultsFiles(files, submission.BatchId);
                    if ((parsed.Results?.Count ?? 0) == 0 && (parsed.Messages?.Count ?? 0) == 0)
                    {
                        return new AIBatchStatus(submission.BatchId, AIBatchState.Failed, "No results found in batch output/error files");
                    }

                    return parsed;
                }

                case "failed":
                    return new AIBatchStatus(submission.BatchId, AIBatchState.Failed, json["errors"]?.ToString());

                case "expired":
                    return new AIBatchStatus(submission.BatchId, AIBatchState.Expired);

                case "cancelling":
                case "cancelled":
                    return new AIBatchStatus(submission.BatchId, AIBatchState.Cancelled);

                default:
                    return new AIBatchStatus(submission.BatchId, AIBatchState.Submitted);
            }
        }

        /// <inheritdoc/>
        public async Task CancelBatchAsync(AIBatchSubmission submission, CancellationToken cancellationToken = default)
        {
            if (submission == null) throw new ArgumentNullException(nameof(submission));

            var apiKey = this.GetApiKey();
            using var client = this.CreateBatchHttpClient();
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

            var cancelUrl = this.BuildFullUrl($"/batches/{submission.BatchId}/cancel");
            var response = await client.PostAsync(cancelUrl, null, cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                Logger.For<OpenAIStreamingAdapter>().Warning($"[OpenAI] Batch cancel failed ({(int)response.StatusCode}): {content}");
                throw new InvalidOperationException($"HTTP {(int)response.StatusCode}: {content}");
            }
            else
            {
                Logger.For<OpenAIStreamingAdapter>().Trace($"[OpenAI] Batch {submission.BatchId} cancelled successfully");
            }
        }

        /// <inheritdoc/>
        public async Task<IReadOnlyList<string>> DownloadBatchResultsAsync(AIBatchSubmission submission, CancellationToken cancellationToken = default)
        {
            if (submission == null) throw new ArgumentNullException(nameof(submission));

            var apiKey = this.GetApiKey();
            using var client = this.CreateBatchHttpClient();
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

            // Re-fetch batch status to obtain output_file_id and error_file_id.
            var statusUrl = this.BuildFullUrl($"/batches/{submission.BatchId}");
            var statusResponse = await client.GetAsync(statusUrl, cancellationToken).ConfigureAwait(false);
            var statusContent = await statusResponse.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!statusResponse.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"HTTP {(int)statusResponse.StatusCode}: {statusContent}");
            }

            var statusJson = JObject.Parse(statusContent);
            var outputFileId = statusJson["output_file_id"]?.ToString();
            var errorFileId = statusJson["error_file_id"]?.ToString();

            var files = new List<string>(2);

            // Canonical order: success output first, error file last.
            foreach (var fileId in new[] { outputFileId, errorFileId })
            {
                if (string.IsNullOrEmpty(fileId))
                {
                    continue;
                }

                var fileUrl = this.BuildFullUrl($"/files/{fileId}/content");
                var fileResponse = await client.GetAsync(fileUrl, cancellationToken).ConfigureAwait(false);
                var fileContent = await fileResponse.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!fileResponse.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException($"Failed to download file '{fileId}' ({(int)fileResponse.StatusCode}): {fileContent}");
                }

                if (!string.IsNullOrWhiteSpace(fileContent))
                {
                    files.Add(fileContent);
                }
            }

            return files;
        }

        /// <inheritdoc/>
        public AIBatchStatus ParseBatchResultsFiles(IReadOnlyList<string> fileContents, string batchId = null)
        {
            if (fileContents == null || fileContents.Count == 0)
            {
                return new AIBatchStatus(batchId, AIBatchState.Failed, "No file contents provided");
            }

            var merged = new Dictionary<string, JObject>();
            var messages = new List<SHRuntimeMessage>();

            foreach (var content in fileContents)
            {
                AIBatchStatusMerge.MergeInto(this.ParseSingleBatchResultFile(content, batchId), merged, messages);
            }

            return new AIBatchStatus(
                batchId,
                new System.Collections.ObjectModel.ReadOnlyDictionary<string, JObject>(merged),
                messages.Count > 0 ? messages.AsReadOnly() : null);
        }

        /// <summary>
        /// Parses a single OpenAI batch result JSONL file. Each line has the shape
        /// <c>{"custom_id":"sh-...", "response":{"status_code":N, "body":{...}}, "error":...}</c>.
        /// Success bodies (2xx) populate <see cref="AIBatchStatus.Results"/>; non-2xx lines emit
        /// provider-origin error <see cref="SHRuntimeMessage"/>s. Finish reasons (e.g., "length")
        /// are extracted from successful responses and surfaced as warnings.
        /// </summary>
        private AIBatchStatus ParseSingleBatchResultFile(string content, string batchId)
        {
            var results = new Dictionary<string, JObject>();
            var messages = new List<SHRuntimeMessage>();

            foreach (var resultLine in JsonFormatHelper.ParseJsonLines(content))
            {
                var lineCustomId = resultLine["custom_id"]?.ToString();
                if (string.IsNullOrEmpty(lineCustomId))
                {
                    continue;
                }

                var responseObj = resultLine["response"] as JObject;
                var statusCode = responseObj?["status_code"]?.Value<int>() ?? 0;
                var resultBody = AIBatchResultParser.ExtractResponseBody(responseObj?["body"], out var rawBody);

                if (statusCode >= 200 && statusCode < 300 && resultBody != null)
                {
                    results[lineCustomId] = resultBody;

                    // Canonical finish-reason normalization covers both Chat
                    // Completions and Responses API shapes.
                    var finishReason = AIFinishReason.FromOpenAIResponse(resultBody);

                    if (AIFinishReason.IsAbnormal(finishReason))
                    {
                        messages.Add(new SHRuntimeMessage(
                            SHRuntimeMessageSeverity.Warning,
                            SHRuntimeMessageOrigin.Provider,
                            SHMessageCode.BatchItemFinishReason,
                            $"Batch item {lineCustomId}: completed with finish_reason='{finishReason}'"));
                    }
                }
                else
                {
                    // Shared extraction: the error field may be an object, a
                    // scalar, or null — indexing ["message"] on a scalar JValue
                    // throws InvalidOperationException. Some providers also return
                    // {"object":"error","message":…} directly as the body.
                    var errorMsg = AIBatchResultParser.ExtractItemErrorMessage(resultBody?["error"])
                        ?? AIBatchResultParser.ExtractItemErrorMessage(resultBody)
                        ?? AIBatchResultParser.ExtractItemErrorMessage(resultLine["error"])
                        ?? rawBody
                        ?? $"HTTP {statusCode}";
                    messages.Add(new SHRuntimeMessage(
                        SHRuntimeMessageSeverity.Error,
                        SHRuntimeMessageOrigin.Provider,
                        SHMessageCode.BatchItemError,
                        $"{AIBatchResultParser.ItemMessagePrefix}{lineCustomId}: {errorMsg}"));
                }
            }

            return new AIBatchStatus(batchId, results, messages);
        }

        #endregion

        /// <inheritdoc/>
        public override IEnumerable<AIExtraDescriptor> GetExtraDescriptors()
        {
            return new[]
            {
                // OpenAI-specific parameters
                new AIExtraDescriptor(
                    "reasoning_effort",
                    "Reasoning Effort",
                    "Reasoning token budget for o-series and gpt-5 models. 'low' is fastest, 'high' is most thorough.",
                    typeof(string),
                    "medium",
                    new[] { "low", "medium", "high" }),

                // General parameters (shared across providers)
                new AIExtraDescriptor(
                    "top_p",
                    "Top P",
                    "Nucleus sampling parameter (0.0–1.0). Lower values make output more focused; higher values more diverse. Leave empty to use default.",
                    typeof(double),
                    null),
                new AIExtraDescriptor(
                    "frequency_penalty",
                    "Frequency Penalty",
                    "Penalizes frequent tokens (-2.0 to 2.0). Positive values reduce repetition.",
                    typeof(double),
                    null),
                new AIExtraDescriptor(
                    "presence_penalty",
                    "Presence Penalty",
                    "Penalizes tokens already in the text (-2.0 to 2.0). Positive values encourage new topics.",
                    typeof(double),
                    null),
                new AIExtraDescriptor(
                    "logprobs",
                    "Log Probabilities",
                    "Return log probabilities of output tokens. Useful for analyzing model confidence.",
                    typeof(bool),
                    null),
                new AIExtraDescriptor(
                    "top_logprobs",
                    "Top Logprobs",
                    "Number of most likely tokens to return log probabilities for (0–20). Requires logprobs=true.",
                    typeof(int),
                    null),

                // OpenAI prompt caching parameters
                new AIExtraDescriptor(
                    "prompt_cache_retention",
                    "Cache Retention",
                    "Cache retention policy for repeated prompt prefixes. 'in_memory' (5-10 min, default) or '24h' (extended, for gpt-4.1+). Recommended for batch jobs.",
                    typeof(string),
                    null,
                    new[] { "in_memory", "24h" }),
                new AIExtraDescriptor(
                    "prompt_cache_key",
                    "Cache Key",
                    "Optional string to improve cache routing when many requests share a long common prefix. Combine with '24h' retention for batch jobs.",
                    typeof(string),
                    null),

                // Image generation parameters (gpt-image family)
                new AIExtraDescriptor(
                    "quality",
                    "Image Quality",
                    "Image render quality for gpt-image/dall-e image requests.",
                    typeof(string),
                    null,
                    new[] { "low", "medium", "high", "auto", "standard", "hd" }),
                new AIExtraDescriptor(
                    "background",
                    "Image Background",
                    "Background handling for gpt-image requests: 'transparent', 'opaque', or 'auto'.",
                    typeof(string),
                    null,
                    new[] { "transparent", "opaque", "auto" }),
                new AIExtraDescriptor(
                    "output_format",
                    "Output Format",
                    "Image output encoding for gpt-image requests: 'png', 'jpeg', or 'webp'.",
                    typeof(string),
                    null,
                    new[] { "png", "jpeg", "webp" }),
                new AIExtraDescriptor(
                    "output_compression",
                    "Output Compression",
                    "Compression level (0-100) for jpeg/webp image outputs. Ignored for png.",
                    typeof(int),
                    null),
            };
        }
    }
}
