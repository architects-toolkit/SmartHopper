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

namespace SmartHopper.Providers.MistralAI
{
    public sealed class MistralAIProvider : OpenAICompatibleProvider<MistralAIProvider>, IAIBatchProvider
    {
        private MistralAIProvider()
        {
            this.Models = new MistralAIProviderModels(this);

            // Register provider-specific JSON schema adapter
            JsonSchemaAdapterRegistry.Register(new OpenAICompatibleJsonSchemaAdapter(this.Name));
        }

        /// <summary>
        /// Gets the name of the provider.
        /// </summary>
        public override string Name => "MistralAI";

        /// <summary>
        /// Gets the default server URL for the provider.
        /// </summary>
        public override Uri DefaultServerUrl => new Uri("https://api.mistral.ai/v1");

        /// <summary>
        /// Gets a value indicating whether gets whether this provider is enabled and should be available for use.
        /// </summary>
        public override bool IsEnabled => true;

        /// <summary>
        /// Gets a value indicating whether this provider is configured in the current environment.
        /// MistralAI requires a non-empty API key.
        /// </summary>
        public override bool IsConfigured => this.IsSettingConfigured("ApiKey");

        /// <summary>
        /// Gets the provider's icon.
        /// </summary>
        public override Image Icon => this.LoadIconFromResources(Properties.Resources.mistralai_icon);

        /// <summary>
        /// <inheritdoc/>
        protected override IStreamingAdapter CreateStreamingAdapter()
        {
            return new MistralAIStreamingAdapter(this);
        }

        /// <inheritdoc/>
        protected override async Task<AIRequestCall> PreCallCoreAsync(AIRequestCall outbound, CancellationToken cancellationToken = default)
        {
            // First do the base PreCall.
            await base.PreCallCoreAsync(outbound, cancellationToken).ConfigureAwait(false);

            switch (outbound.Endpoint)
            {
                case "/models":
                    outbound.HttpMethod = "GET";
                    outbound.RequestKind = AIRequestKind.Backoffice;
                    break;
                default:
                    // Determine endpoint based on request capability
                    if (outbound.Capability.HasFlag(AICapability.SpeechInput))
                    {
                        // Speech-to-Text (STT) endpoint
                        outbound.Endpoint = "/audio/transcriptions";
                    }
                    else if (outbound.Capability.HasFlag(AICapability.SpeechOutput))
                    {
                        // Text-to-Speech (TTS) endpoint
                        outbound.Endpoint = "/audio/speech";
                    }
                    else
                    {
                        // Default to chat completions
                        outbound.Endpoint = "/chat/completions";
                    }

                    outbound.HttpMethod = "POST";
                    break;
            }

            outbound.ContentType = "application/json";
            outbound.Authentication = "bearer";

            return outbound;
        }

        /// <inheritdoc/>
        public override string Encode(IAIInteraction interaction)
        {
            // Reuse a single conversion path to the Mistral chat message format
            try
            {
                var token = this.EncodeToJToken(interaction);
                return token?.ToString() ?? string.Empty;
            }
            catch (Exception ex)
            {
                Logger.For<MistralAIProvider>().Exception(ex, $"[MistralAI] Encode error: {ex.Message}");
                return string.Empty;
            }
        }

        /// <summary>
        /// Converts a single interaction to a Mistral chat message object (JToken).
        /// Returns null for interactions that should not be sent (e.g., UI-only errors).
        /// </summary>
        private JToken? EncodeToJToken(IAIInteraction interaction)
        {
            if (interaction == null)
            {
                return null;
            }

            // UI-only diagnostics must not be sent to providers
            if (interaction is AIInteractionRuntimeMessage)
            {
                return null;
            }

            // Map role
            var role = OpenAICompatibleRoleMapper.MapRole(interaction.Agent);
            if (role == null)
            {
                // Unknown/unsupported -> skip
                return null;
            }

            var messageObj = new JObject { ["role"] = role };

            // Handle content and tool fields per interaction type
            if (interaction is AIInteractionText textInteraction)
            {
                messageObj["content"] = textInteraction.Content ?? string.Empty;
            }
            else if (interaction is AIInteractionToolResult toolResultInteraction)
            {
                messageObj["tool_call_id"] = toolResultInteraction.Id;
                if (!string.IsNullOrWhiteSpace(toolResultInteraction.Name))
                {
                    messageObj["name"] = toolResultInteraction.Name;
                }

                messageObj["content"] = toolResultInteraction.Result?.ToString() ?? string.Empty;

                // Tool messages are text-only; model-bound images go in a trailing user message.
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
                        ["arguments"] = toolCallInteraction.Arguments is JToken jt
                            ? jt.ToString()
                            : (toolCallInteraction.Arguments?.ToString() ?? string.Empty),
                    },
                };
                messageObj["tool_calls"] = new JArray { toolCallObj };

                // For thinking-enabled models, include reasoning in content array
                if (!string.IsNullOrWhiteSpace(toolCallInteraction.Reasoning))
                {
                    var contentArray = new JArray
                    {
                        new JObject
                        {
                            ["type"] = "thinking",
                            ["thinking"] = new JArray
                            {
                                new JObject
                                {
                                    ["type"] = "text",
                                    ["text"] = toolCallInteraction.Reasoning,
                                },
                            },
                        },
                    };
                    messageObj["content"] = contentArray;
                }
                else
                {
                    messageObj["content"] = string.Empty;
                }
            }
            else if (interaction is AIInteractionImage imageInteraction)
            {
                // Vision input: send image using OpenAI-compatible image_url content block
                string imageUrlValue = null;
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

                if (imageUrlValue != null)
                {
                    messageObj["content"] = new JArray
                    {
                        new JObject
                        {
                            ["type"] = "image_url",
                            ["image_url"] = new JObject
                            {
                                ["url"] = imageUrlValue,
                            },
                        },
                    };
                }
                else
                {
                    // No image data; fall back to prompt text
                    messageObj["content"] = imageInteraction.OriginalPrompt ?? string.Empty;
                }
            }
            else if (interaction is AIInteractionAudio audioInteraction)
            {
                // Mistral Voxtral chat accepts audio as {"type":"input_audio","input_audio":"<base64>"}
                // where input_audio is a base64 string (optionally data-URI prefixed) or URL.
                if (OpenAICompatibleAudioCodec.TryResolveAudioData(audioInteraction, out var base64Audio, out _) &&
                    !string.IsNullOrWhiteSpace(base64Audio))
                {
                    messageObj["content"] = new JArray
                    {
                        new JObject
                        {
                            ["type"] = "input_audio",
                            ["input_audio"] = base64Audio,
                        },
                    };
                }
                else
                {
                    // No resolvable audio data; emit empty content rather than a bogus part
                    messageObj["content"] = string.Empty;
                }
            }
            else
            {
                // Fallback: empty content
                messageObj["content"] = string.Empty;
            }

            return messageObj;
        }

        /// <inheritdoc/>
        public override string Encode(AIRequestCall request)
        {
            if (request.HttpMethod == "GET" || request.HttpMethod == "DELETE")
            {
                return "GET and DELETE requests do not use a request body";
            }

            // Dedicated audio endpoints carry their own request contracts.
            if (request.Endpoint?.Contains("/audio/speech", StringComparison.OrdinalIgnoreCase) == true)
            {
                return this.FormatAudioSpeechRequestBody(request);
            }

            if (request.Endpoint?.Contains("/audio/transcriptions", StringComparison.OrdinalIgnoreCase) == true)
            {
                return this.FormatAudioTranscriptionRequestBody(request);
            }

            // Encode request body for Mistral. Supports string and AIText content in interactions.
            var p = request.Parameters;

            int maxTokens = p?.MaxTokens ?? this.GetSetting<int>("MaxTokens");
            double temperature = p?.Temperature ?? this.GetSetting<double>("Temperature");
            if (double.IsNaN(temperature) || temperature < 0 || temperature > 1.5)
            {
                temperature = 0.5;
            }

            string jsonSchema = request.Body.JsonOutputSchema;
            string? toolFilter = request.Body.ToolFilter;

            Logger.For<MistralAIProvider>().Trace($"[MistralAI] Encode - Model: {request.Model}, MaxTokens: {maxTokens}");

            // Merge System and Summary interactions before encoding
            var mergedInteractions = this.MergeSystemAndSummary(request.Body.Interactions);

            // Format messages for Mistral API (reuse per-interaction encoder)
            var convertedMessages = new JArray();
            foreach (var interaction in mergedInteractions)
            {
                var token = this.EncodeToJToken(interaction);
                if (token is JArray tokenArray)
                {
                    // One interaction may expand to multiple messages (e.g. tool result images).
                    foreach (var item in tokenArray)
                    {
                        convertedMessages.Add(item);
                    }
                }
                else if (token != null)
                {
                    convertedMessages.Add(token);
                }
            }

            // Create request body for Mistral API
            var requestBody = new JObject
            {
                ["model"] = request.Model,
                ["messages"] = convertedMessages,
                ["temperature"] = temperature,
            };

            // 0 means unlimited: omit the cap and let the API run to the model limit
            if (maxTokens > 0)
            {
                requestBody["max_tokens"] = maxTokens;
            }

            // Apply optional parameters from extras only
            if (p?.Extras != null)
            {
                // Mistral uses random_seed, not seed
                if (p.Extras.TryGetValue("random_seed", out var seedToken) && seedToken != null)
                {
                    requestBody["random_seed"] = seedToken.Value<int?>();
                }

                if (p.Extras.TryGetValue("top_p", out var topPToken) && topPToken != null)
                {
                    requestBody["top_p"] = topPToken.Value<double?>();
                }

                if (p.Extras.TryGetValue("frequency_penalty", out var freqPenaltyToken) && freqPenaltyToken != null)
                {
                    requestBody["frequency_penalty"] = freqPenaltyToken.Value<double?>();
                }

                if (p.Extras.TryGetValue("presence_penalty", out var presPenaltyToken) && presPenaltyToken != null)
                {
                    requestBody["presence_penalty"] = presPenaltyToken.Value<double?>();
                }

                if (p.Extras.TryGetValue("safe_prompt", out var spToken) && spToken != null)
                {
                    requestBody["safe_prompt"] = spToken;
                }
            }

            // Priority: 1) Extra settings per-request, 2) Global provider setting
            bool hasExplicitReasoningEffort = false;
            var reasoningEffort = this.GetSetting<string>("ReasoningEffort");

            if (p?.Extras != null &&
                p.Extras.TryGetValue("reasoning_effort", out var reToken) &&
                reToken != null)
            {
                hasExplicitReasoningEffort = true;
                reasoningEffort = reToken.ToString();
            }

            if (!string.IsNullOrWhiteSpace(reasoningEffort))
            {
                // Forward only when the model can accept the parameter: a registered reasoning
                // model, or an explicit per-request override on an unregistered model (escape
                // hatch for reasoning models the registry does not know yet). Registered models
                // known to lack reasoning never receive it — it would be rejected or ignored.
                var modelCaps = AIModelCapabilityRegistry.Instance?.GetCapabilities(this.Name, request.Model);
                var supportsReasoning = modelCaps?.HasCapability(AICapability.Reasoning) == true;
                if (supportsReasoning || (hasExplicitReasoningEffort && modelCaps == null))
                {
                    // Accepted values differ per model (e.g. Mistral Large 4 rejects 'none' with
                    // HTTP 400) — normalize to the closest valid effort before sending.
                    var normalizedEffort = NormalizeReasoningEffort(modelCaps?.Model ?? request.Model, reasoningEffort);
                    if (!string.Equals(normalizedEffort, reasoningEffort, StringComparison.OrdinalIgnoreCase))
                    {
                        Logger.For<MistralAIProvider>().Trace($"[MistralAIProvider] Reasoning effort '{reasoningEffort}' is not supported by model '{request.Model}'; normalized to '{normalizedEffort}'.");
                        reasoningEffort = normalizedEffort;
                    }

                    requestBody["reasoning_effort"] = reasoningEffort;
                    Logger.For<MistralAIProvider>().Trace($"[MistralAIProvider] Using reasoning effort: {reasoningEffort}");
                }
                else
                {
                    Logger.For<MistralAIProvider>().Trace($"[MistralAIProvider] Model '{request.Model}' does not support reasoning; omitting reasoning_effort.");
                }
            }

            // Add JSON schema if provided (centralized wrapping)
            if (!string.IsNullOrWhiteSpace(jsonSchema))
            {
                if (this.TryWrapJsonSchema(jsonSchema, out var wrappedSchema, out var wrapperInfo))
                {
                    Logger.For<MistralAIProvider>().Trace($"[MistralAI] Schema wrapper info stored (central): IsWrapped={wrapperInfo.IsWrapped}, Type={wrapperInfo.WrapperType}, Property={wrapperInfo.PropertyName}");

                    // Mistral supports json_object response_format; we guide with a system message including wrapped schema
                    requestBody["response_format"] = new JObject { ["type"] = "json_object" };

                    var systemMessage = new JObject
                    {
                        ["role"] = "system",
                        ["content"] = "The response must be a valid JSON object that strictly follows this schema: " + wrappedSchema.ToString(Newtonsoft.Json.Formatting.None),
                    };
                    convertedMessages.Insert(0, systemMessage);
                }
            }
            else
            {
                // No schema, so no wrapping needed
                JsonSchemaService.Instance.SetCurrentWrapperInfo(new SchemaWrapperInfo { IsWrapped = false });
            }

            // Add tools if requested
            if (!string.IsNullOrWhiteSpace(toolFilter))
            {
                var tools = this.GetFormattedTools(toolFilter, request.ToolSurface);
                this.ApplyOpenAICompatibleToolChoice(requestBody, request, tools, "MistralAI");
            }

            // Logger.For<MistralAIProvider>().Trace($"[MistralAI] Request: {requestBody}");
            return requestBody.ToString();
        }

        /// <summary>
        /// Normalizes a requested reasoning effort to a value the target model actually
        /// accepts, so an invalid value is never sent on the wire. Per Mistral docs:
        /// <c>mistral-large-4*</c> accepts only <c>low|medium|high</c> (<c>none</c> returns
        /// HTTP 400 — the documented migration maps it to <c>low</c>, and omitting the
        /// parameter means <c>high</c>); <c>zai-glm-5-3*</c> accepts <c>low|high|max</c>
        /// (no <c>none</c>); all other reasoning-capable Mistral models (magistral,
        /// mistral-small-2603, mistral-medium-2604, …) accept <c>none|high</c>.
        /// </summary>
        /// <param name="model">Canonical model name (aliases already resolved).</param>
        /// <param name="effort">Requested reasoning effort.</param>
        /// <returns>A wire-safe reasoning effort for the model.</returns>
        private static string NormalizeReasoningEffort(string model, string effort)
        {
            var value = (effort ?? string.Empty).Trim().ToLowerInvariant();
            var canonical = (model ?? string.Empty).Trim().ToLowerInvariant();

            if (canonical.StartsWith("mistral-large-4", StringComparison.Ordinal))
            {
                return value switch
                {
                    "low" or "medium" or "high" => value,
                    "none" or "minimal" => "low",
                    _ => "high",
                };
            }

            if (canonical.StartsWith("zai-glm-5-3", StringComparison.Ordinal))
            {
                return value switch
                {
                    "low" or "high" or "max" => value,
                    "none" or "minimal" => "low",
                    "medium" => "high",
                    _ => "high",
                };
            }

            return value switch
            {
                "none" or "high" => value,
                "low" or "minimal" => "none",
                _ => "high",
            };
        }

        /// <summary>
        /// Preset voice sent when a TTS request supplies neither <c>voice_id</c>/<c>voice</c>
        /// extras nor <c>ref_audio</c>. Mistral has no server-side default; this slug is a
        /// documented Voxtral preset accepted by both TTS 2 and TTS 3 models.
        /// </summary>
        private const string DefaultSpeechVoiceId = "gb_jane_neutral";

        /// <summary>
        /// Formats the request body for the Mistral <c>/audio/speech</c> (TTS) endpoint.
        /// Expected shape: { model, input, voice_id?, ref_audio?, response_format, stream }.
        /// </summary>
        /// <param name="request">The prepared request.</param>
        /// <returns>The serialized JSON request body.</returns>
        private string FormatAudioSpeechRequestBody(AIRequestCall request)
        {
            // Get the text input from the request body
            string input = string.Empty;
            if (request.Body?.Interactions != null)
            {
                var textInteraction = request.Body.Interactions.OfType<AIInteractionText>()
                    .LastOrDefault(i => !string.IsNullOrWhiteSpace(i.Content));
                input = textInteraction?.Content ?? string.Empty;
            }

            string? voiceId = null;
            string responseFormat = "mp3";
            bool stream = false;

            if (request.Parameters?.Extras != null)
            {
                // Accept both the provider-agnostic "voice" extra and Mistral's "voice_id".
                if (request.Parameters.Extras.TryGetValue("voice_id", out var voiceIdToken) &&
                    !string.IsNullOrWhiteSpace(voiceIdToken?.ToString()))
                {
                    voiceId = voiceIdToken.ToString();
                }
                else if (request.Parameters.Extras.TryGetValue("voice", out var voiceToken) &&
                    !string.IsNullOrWhiteSpace(voiceToken?.ToString()))
                {
                    voiceId = voiceToken.ToString();
                }

                if (request.Parameters.Extras.TryGetValue("response_format", out var formatToken) &&
                    !string.IsNullOrWhiteSpace(formatToken?.ToString()))
                {
                    responseFormat = formatToken.ToString();
                }
                else if (request.Parameters.Extras.TryGetValue("format", out var altFormatToken) &&
                    !string.IsNullOrWhiteSpace(altFormatToken?.ToString()))
                {
                    responseFormat = altFormatToken.ToString();
                }

                if (request.Parameters.Extras.TryGetValue("stream", out var streamToken) && streamToken != null)
                {
                    stream = streamToken.Type == JTokenType.Boolean
                        ? streamToken.Value<bool>()
                        : bool.TryParse(streamToken.ToString(), out var s) && s;
                }
            }

            var requestPayload = new JObject
            {
                ["model"] = request.Model,
                ["input"] = input,
                ["response_format"] = responseFormat,
                ["stream"] = stream,
            };

            // Voice cloning reference: accept an explicit ref_audio extra, otherwise reuse an
            // audio interaction from the body as the reference clip.
            string? refAudioValue = null;
            if (request.Parameters?.Extras != null &&
                request.Parameters.Extras.TryGetValue("ref_audio", out var refToken) &&
                !string.IsNullOrWhiteSpace(refToken?.ToString()))
            {
                refAudioValue = refToken.ToString();
            }
            else
            {
                var refAudio = request.Body?.Interactions?.OfType<AIInteractionAudio>().LastOrDefault();
                if (refAudio != null &&
                    OpenAICompatibleAudioCodec.TryResolveAudioData(refAudio, out var refBase64, out _))
                {
                    refAudioValue = refBase64;
                }
            }

            // Mistral requires either voice_id or ref_audio — there is no server-side default.
            if (string.IsNullOrWhiteSpace(voiceId) && refAudioValue == null)
            {
                voiceId = DefaultSpeechVoiceId;
            }

            if (!string.IsNullOrWhiteSpace(voiceId))
            {
                requestPayload["voice_id"] = voiceId;
            }

            if (refAudioValue != null)
            {
                requestPayload["ref_audio"] = refAudioValue;
            }

            Debug.WriteLine($"[MistralAI] AudioSpeech Request: model={request.Model}, voice_id={voiceId ?? "(none, ref_audio)"}, input length={input.Length}");
            return requestPayload.ToString();
        }

        /// <summary>
        /// Decodes usage metrics from a Mistral response, defaulting the finish reason to
        /// <c>"stop"</c> for dedicated audio responses that carry no <c>choices</c> array.
        /// </summary>
        /// <param name="response">The provider response object.</param>
        /// <returns>Metrics with a valid finish reason.</returns>
        private AIMetrics DecodeMetricsOrStop(JObject response)
        {
            var metrics = this.DecodeMetrics(response);
            if (metrics == null || string.IsNullOrEmpty(metrics.FinishReason))
            {
                metrics = (metrics ?? new AIMetrics()) with { FinishReason = "stop" };
            }

            return metrics;
        }

        /// <summary>
        /// Formats the metadata JSON for the Mistral <c>/audio/transcriptions</c> (STT) endpoint.
        /// The endpoint consumes <c>multipart/form-data</c>; this JSON body is converted into
        /// form fields by <see cref="OpenAICompatibleProvider{T}.BuildRequestContent"/> while the
        /// audio bytes come from the request's <see cref="AIInteractionAudio"/>.
        /// </summary>
        /// <param name="request">The prepared request.</param>
        /// <returns>The serialized JSON metadata body.</returns>
        private string FormatAudioTranscriptionRequestBody(AIRequestCall request)
        {
            var requestPayload = new JObject
            {
                ["model"] = request.Model,
            };

            if (request.Parameters?.Extras != null)
            {
                if (request.Parameters.Extras.TryGetValue("language", out var langToken) &&
                    !string.IsNullOrWhiteSpace(langToken?.ToString()))
                {
                    requestPayload["language"] = langToken.ToString();
                }

                if (request.Parameters.Extras.TryGetValue("prompt", out var promptToken) &&
                    !string.IsNullOrWhiteSpace(promptToken?.ToString()))
                {
                    requestPayload["prompt"] = promptToken.ToString();
                }

                if (request.Parameters.Extras.TryGetValue("temperature", out var tempToken) && tempToken != null)
                {
                    requestPayload["temperature"] = tempToken.Value<double?>();
                }

                if (request.Parameters.Extras.TryGetValue("diarize", out var diarizeToken) && diarizeToken != null)
                {
                    requestPayload["diarize"] = diarizeToken.Type == JTokenType.Boolean
                        ? diarizeToken.Value<bool>()
                        : bool.TryParse(diarizeToken.ToString(), out var d) && d;
                }

                if (request.Parameters.Extras.TryGetValue("timestamp_granularities", out var tgToken) &&
                    tgToken is JArray tgArray)
                {
                    requestPayload["timestamp_granularities"] = tgArray;
                }

                if (request.Parameters.Extras.TryGetValue("context_bias", out var cbToken) &&
                    cbToken is JArray cbArray)
                {
                    requestPayload["context_bias"] = cbArray;
                }

                if (request.Parameters.Extras.TryGetValue("file_url", out var fileUrlToken) &&
                    !string.IsNullOrWhiteSpace(fileUrlToken?.ToString()))
                {
                    requestPayload["file_url"] = fileUrlToken.ToString();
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

            Debug.WriteLine($"[MistralAI] AudioTranscription Request: model={request.Model}");
            return requestPayload.ToString();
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
                // Format: {"message": "...", "object": "error"} or {"error": {"message": "..."}}
                if (response["error"] is JObject errorObj)
                {
                    var msg = errorObj["message"]?.ToString()
                              ?? errorObj["type"]?.ToString()
                              ?? "Provider returned an error";
                    Logger.For<MistralAIProvider>().Warning($"[MistralAI] Decode: provider error in response body: {msg}");
                    interactions.Add(new AIInteractionRuntimeMessage { Severity = SHRuntimeMessageSeverity.Error, Content = msg });
                    return interactions;
                }

                if (response["message"] != null && response["code"] != null)
                {
                    var msg = response["message"]?.ToString() ?? "Provider returned an error";
                    Logger.For<MistralAIProvider>().Warning($"[MistralAI] Decode: provider error in response body: {msg}");
                    interactions.Add(new AIInteractionRuntimeMessage { Severity = SHRuntimeMessageSeverity.Error, Content = msg });
                    return interactions;
                }

                // Speech generation response: { "audio_data": "<base64>" }
                if (response["audio_data"] != null)
                {
                    var speechAudio = OpenAICompatibleAudioCodec.TryDecodeAudioDataEnvelope(response);
                    if (speechAudio != null)
                    {
                        interactions.Add(speechAudio.WithMetrics(this.DecodeMetricsOrStop(response)));
                    }

                    return interactions;
                }

                // Transcription response: { "text": "...", "model": ..., "usage": ... }
                if (response["text"] != null && response["choices"] == null)
                {
                    var transcription = response["text"]?.ToString();
                    if (!string.IsNullOrEmpty(transcription))
                    {
                        interactions.Add(new AIInteractionText
                        {
                            Agent = AIAgent.Assistant,
                            Content = transcription,
                            Metrics = this.DecodeMetricsOrStop(response),
                        });
                    }

                    return interactions;
                }

                var choices = response["choices"] as JArray;
                var firstChoice = choices?.FirstOrDefault() as JObject;
                var message = firstChoice?["message"] as JObject;

                if (message == null)
                {
                    return interactions;
                }

                // Extract content and reasoning (thinking) parts from Mistral's structured content array
                string content = string.Empty;
                string reasoning = string.Empty;

                var contentToken = message["content"];
                if (contentToken is JArray contentArray)
                {
                    var contentParts = new List<string>();
                    var reasoningParts = new List<string>();

                    foreach (var part in contentArray.OfType<JObject>())
                    {
                        var type = part["type"]?.ToString();
                        if (string.Equals(type, "thinking", StringComparison.OrdinalIgnoreCase))
                        {
                            var thinkingToken = part["thinking"];
                            if (thinkingToken is JArray thinkingArray)
                            {
                                foreach (var t in thinkingArray)
                                {
                                    if (t is JObject to && string.Equals(to["type"]?.ToString(), "text", StringComparison.OrdinalIgnoreCase))
                                    {
                                        var textVal = to["text"]?.ToString();
                                        if (!string.IsNullOrEmpty(textVal))
                                        {
                                            reasoningParts.Add(textVal);
                                        }
                                    }
                                    else
                                    {
                                        var textVal = t?.ToString();
                                        if (!string.IsNullOrEmpty(textVal)) reasoningParts.Add(textVal);
                                    }
                                }
                            }
                        }
                        else if (string.Equals(type, "text", StringComparison.OrdinalIgnoreCase))
                        {
                            var textVal = part["text"]?.ToString();
                            if (!string.IsNullOrEmpty(textVal)) contentParts.Add(textVal);
                        }
                    }

                    content = string.Join(string.Empty, contentParts).Trim();
                    reasoning = string.Join("\n\n", reasoningParts).Trim();
                }
                else if (contentToken != null)
                {
                    // Fallback: content as plain string
                    content = contentToken.ToString();
                }

                // Unwrap response content if schema was wrapped centrally
                var wrapperInfo = JsonSchemaService.Instance.GetCurrentWrapperInfo();
                if (wrapperInfo != null && wrapperInfo.IsWrapped)
                {
                    Logger.For<MistralAIProvider>().Trace($"[MistralAI] Unwrapping response content using wrapper info (central): Type={wrapperInfo.WrapperType}, Property={wrapperInfo.PropertyName}");
                    content = JsonSchemaService.Instance.Unwrap(content, wrapperInfo);
                }

                var metrics = this.DecodeMetrics(response);

                var interaction = new AIInteractionText
                {
                    Agent = AIAgent.Assistant,
                    Content = content,
                    Reasoning = string.IsNullOrWhiteSpace(reasoning) ? null : reasoning,
                    Metrics = metrics,
                };

                interactions.Add(interaction);

                // Add an AIInteractionToolCall for each tool call
                if (message["tool_calls"] is JArray tcs && tcs.Count > 0)
                {
                    foreach (JObject tc in tcs)
                    {
                        // Mistral may return function.arguments as a JSON string; parse when necessary
                        var func = tc["function"] as JObject;
                        var argsToken = func?[(object)"arguments"];
                        JObject? argsObj = null;
                        if (argsToken is JObject ao)
                        {
                            argsObj = ao;
                        }
                        else if (argsToken != null)
                        {
                            var s = argsToken.Type == JTokenType.String ? argsToken.ToString() : argsToken.ToString(Newtonsoft.Json.Formatting.None);
                            if (string.IsNullOrWhiteSpace(s))
                            {
                                // Treat empty string as empty object to satisfy schema presence
                                argsObj = new JObject();
                            }
                            else
                            {
                                try
                                {
                                    argsObj = JObject.Parse(s);
                                }
                                catch
                                {
                                    // Leave null if unparsable
                                }
                            }
                        }

                        var toolCall = new AIInteractionToolCall
                        {
                            Id = tc["id"]?.ToString(),
                            Name = func?[(object)"name"]?.ToString(),
                            Arguments = argsObj,
                            Reasoning = string.IsNullOrWhiteSpace(reasoning) ? null : reasoning,
                        };
                        interactions.Add(toolCall);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.For<MistralAIProvider>().Exception(ex, $"[MistralAI] Decode error: {ex.Message}");
            }

            return interactions;
        }

        /// <inheritdoc/>
        private AIMetrics DecodeMetrics(JObject response)
        {
            return this.DecodeOpenAICompatibleMetrics(response);
        }

        /// <summary>
        /// Streaming adapter for MistralAI chat completions using SSE.
        /// </summary>
        private sealed class MistralAIStreamingAdapter : AIProviderStreamingAdapter, IStreamingAdapter
        {
            private readonly MistralAIProvider provider;

            public MistralAIStreamingAdapter(MistralAIProvider provider)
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

                // Prepare through provider pipeline (sets endpoint/method/auth)
                request = await this.PrepareAsync(request, cancellationToken).ConfigureAwait(false);

                // Support chat completions endpoint only
                if (!string.Equals(request.Endpoint, "/chat/completions", StringComparison.Ordinal))
                {
                    var unsupported = new AIReturn();
                    unsupported.CreateError($"Streaming not supported for endpoint '{request.Endpoint}'. Use /chat/completions.", request);
                    yield return unsupported;
                    yield break;
                }

                // Build request body and enable streaming
                JObject bodyObj;
                AIReturn? bodyError = null;
                try
                {
                    var body = this.provider.Encode(request);
                    bodyObj = string.IsNullOrWhiteSpace(body) ? new JObject() : JObject.Parse(body);
                }
                catch (Exception ex)
                {
                    bodyObj = new JObject();
                    bodyError = new AIReturn();
                    bodyError.CreateProviderError(ex, request, "Failed to prepare streaming body");
                }

                if (bodyError != null)
                {
                    yield return bodyError;
                    yield break;
                }

                bodyObj["stream"] = true;

                var url = this.BuildFullUrl(request.Endpoint);
                using var client = this.CreateHttpClient();
                AIReturn? authError = null;
                try
                {
                    this.ApplyAuthentication(client, request.Authentication, this.provider.GetApiKey());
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

                using var httpReq = this.CreateSsePost(url, bodyObj.ToString());
                HttpResponseMessage response;
                AIReturn? sendError = null;
                try
                {
                    response = await this.SendForStreamAsync(client, httpReq, cancellationToken).ConfigureAwait(false);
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

                // Emit initial processing state (helps UI prepare)
                var initial = new AIReturn { Request = request, Status = AICallStatus.Processing };
                initial.SetBody(new List<IAIInteraction>());
                yield return initial;

                var textBuffer = new StringBuilder();
                var haveStreamedAny = false;
                bool hadReasoningOnlySegment = false; // Track if we emitted reasoning-only

                // Collect metrics from streaming (Mistral includes usage in the last chunk per docs)
                var streamMetrics = new AIMetrics
                {
                    Provider = this.provider.Name,
                    Model = request.Model,
                };
                string? lastFinishReason = null;

                // Provider-local aggregate of assistant text
                var assistantBuilder = new AIInteractionText.Builder
                {
                    Agent = AIAgent.Assistant,
                    Content = string.Empty,
                    Reasoning = string.Empty,
                    Metrics = new AIMetrics { Provider = this.provider.Name, Model = request.Model },
                };

                // Tool call accumulation for final body
                var toolCallsList = new List<AIInteractionToolCall>();
                var toolCallFragments = new Dictionary<int, (string Id, string Name, StringBuilder Args)>();
                var toolCallsEmitted = false;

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

                    // Mistral chat stream is expected to contain choices[].delta or choices[].message fragments
                    var choices = parsed["choices"] as JArray;
                    var choice = choices?.FirstOrDefault() as JObject;
                    if (choice == null)
                    {
                        continue;
                    }

                    // Capture model if present on any chunk
                    var modelVal = parsed["model"]?.ToString();
                    if (!string.IsNullOrEmpty(modelVal))
                    {
                        streamMetrics = streamMetrics with { Model = modelVal };
                    }

                    // Capture usage metrics if present (Mistral returns usage in the last chunk)
                    if (parsed["usage"] is JObject)
                    {
                        var usageMetrics = this.provider.DecodeOpenAICompatibleMetrics(parsed);
                        streamMetrics = streamMetrics with
                        {
                            Quantities = usageMetrics.Quantities,
                            ReportedCosts = usageMetrics.ReportedCosts,
                            EstimatedCosts = null,
                        };

                        // Update aggregate metrics as they become available
                        assistantBuilder.CombineMetrics(usageMetrics with
                        {
                            Provider = this.provider.Name,
                            Model = streamMetrics.Model,
                        });
                    }

                    // Try delta.content (string or array); fallback to message.content
                    string newText = string.Empty;
                    string newReasoning = string.Empty;
                    var delta = choice["delta"] as JObject;
                    if (delta != null)
                    {
                        var contentToken = delta["content"];
                        if (contentToken is JArray contentArray)
                        {
                            foreach (var part in contentArray.OfType<JObject>())
                            {
                                var type = part["type"]?.ToString();
                                if (string.Equals(type, "thinking", StringComparison.OrdinalIgnoreCase))
                                {
                                    // Extract thinking/reasoning content
                                    var thinkingToken = part["thinking"];
                                    if (thinkingToken is JArray thinkingArray)
                                    {
                                        foreach (var t in thinkingArray)
                                        {
                                            if (t is JObject to && string.Equals(to["type"]?.ToString(), "text", StringComparison.OrdinalIgnoreCase))
                                            {
                                                var textVal = to["text"]?.ToString();
                                                if (!string.IsNullOrEmpty(textVal))
                                    {
                                        newReasoning += textVal;
                                    }
                                            }
                                            else
                                            {
                                                var textVal = t?.ToString();
                                                if (!string.IsNullOrEmpty(textVal))
                                    {
                                        newReasoning += textVal;
                                    }
                                            }
                                        }
                                    }
                                    else
                                    {
                                        var textVal = thinkingToken?.ToString();
                                        if (!string.IsNullOrEmpty(textVal))
                                    {
                                        newReasoning += textVal;
                                    }
                                    }
                                }
                                else if (string.Equals(type, "text", StringComparison.OrdinalIgnoreCase))
                                {
                                    var t = part["text"]?.ToString();
                                    if (!string.IsNullOrEmpty(t)) newText += t;
                                }
                            }
                        }
                        else if (contentToken != null)
                        {
                            newText = contentToken.ToString();
                        }

                        if (delta["tool_calls"] is JArray tcs && tcs.Count > 0)
                        {
                            foreach (var tcTok in tcs.OfType<JObject>())
                            {
                                var idx = tcTok["index"]?.Value<int?>() ?? 0;
                                if (!toolCallFragments.TryGetValue(idx, out var entry))
                                {
                                    entry = (Id: string.Empty, Name: string.Empty, Args: new StringBuilder());
                                }

                                var idVal = tcTok["id"]?.ToString();
                                if (!string.IsNullOrEmpty(idVal))
                                {
                                    entry.Id = idVal;
                                }

                                var func = tcTok["function"] as JObject;
                                if (func != null)
                                {
                                    var nameVal = func[(object)"name"]?.ToString();
                                    if (!string.IsNullOrEmpty(nameVal))
                                    {
                                        entry.Name = nameVal;
                                    }

                                    var argsTok = func[(object)"arguments"];
                                    if (argsTok != null)
                                    {
                                        var frag = argsTok.Type == JTokenType.String
                                            ? argsTok.ToString()
                                            : argsTok.ToString(Newtonsoft.Json.Formatting.None);
                                        if (!string.IsNullOrEmpty(frag))
                                        {
                                            entry.Args.Append(frag);
                                        }
                                    }
                                }

                                toolCallFragments[idx] = entry;
                            }
                        }
                    }
                    else
                    {
                        var message = choice["message"] as JObject;
                        var content = message?["content"];
                        if (content is JArray contentArray)
                        {
                            foreach (var part in contentArray.OfType<JObject>())
                            {
                                if (string.Equals(part["type"]?.ToString(), "text", StringComparison.OrdinalIgnoreCase))
                                {
                                    var t = part["text"]?.ToString();
                                    if (!string.IsNullOrEmpty(t)) newText += t;
                                }
                            }
                        }
                        else if (content != null)
                        {
                            newText = content.ToString();
                        }
                    }

                    // Append reasoning/content deltas and track updates
                    bool hasReasoningUpdate = false;
                    bool hasContentUpdate = false;

                    if (!string.IsNullOrEmpty(newReasoning))
                    {
                        assistantBuilder.AppendReasoning(newReasoning);
                        hasReasoningUpdate = true;
                        Logger.For<MistralAIStreamingAdapter>().Trace($"[MistralAI] Streaming reasoning chunk: {newReasoning.Substring(0, Math.Min(50, newReasoning.Length))}...");
                    }

                    if (!string.IsNullOrEmpty(newText))
                    {
                        textBuffer.Append(newText);

                        // Append to provider-local aggregate and emit a snapshot
                        assistantBuilder.AppendContent(newText);
                        hasContentUpdate = true;
                    }

                    if (hasContentUpdate)
                    {
                        // If we had a reasoning-only segment, complete it first to trigger segmentation
                        if (hadReasoningOnlySegment)
                        {
                            // Emit completed reasoning-only interaction to set boundary flag
                            var reasoningComplete = new AIInteractionText
                            {
                                Agent = assistantBuilder.Agent,
                                Content = string.Empty,
                                Reasoning = assistantBuilder.Reasoning,
                                Time = DateTime.UtcNow,
                                Metrics = new AIMetrics
                                {
                                    Provider = assistantBuilder.Metrics.Provider,
                                    Model = assistantBuilder.Metrics.Model,
                                    Quantities = AIMetrics.QuantitiesOf((AIQuantityKey.InternalReasoning, AIPriceUnit.Token, assistantBuilder.Metrics.OutputTokensReasoning)),
                                },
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

                        var snapshot = new AIInteractionText
                        {
                            Agent = assistantBuilder.Agent,
                            Content = assistantBuilder.Content,
                            Reasoning = assistantBuilder.Reasoning,
                            Metrics = new AIMetrics
                            {
                                Provider = assistantBuilder.Metrics.Provider,
                                Model = assistantBuilder.Metrics.Model,
                                FinishReason = assistantBuilder.Metrics.FinishReason,
                                Quantities = assistantBuilder.Metrics.Quantities,
                                ReportedCosts = assistantBuilder.Metrics.ReportedCosts,
                                CompletionTime = assistantBuilder.Metrics.CompletionTime,
                            },
                        };

                        var deltaRet = new AIReturn
                        {
                            Request = request,
                            Status = AICallStatus.Streaming,
                        };
                        deltaRet.SetBody(new List<IAIInteraction> { snapshot });
                        yield return deltaRet;
                        haveStreamedAny = true;
                    }
                    else if (hasReasoningUpdate)
                    {
                        // Emit reasoning-only snapshot (no text content yet)
                        var snapshot = new AIInteractionText
                        {
                            Agent = assistantBuilder.Agent,
                            Content = assistantBuilder.Content,
                            Reasoning = assistantBuilder.Reasoning,
                            Metrics = new AIMetrics
                            {
                                Provider = assistantBuilder.Metrics.Provider,
                                Model = assistantBuilder.Metrics.Model,
                                FinishReason = assistantBuilder.Metrics.FinishReason,
                                Quantities = assistantBuilder.Metrics.Quantities,
                                ReportedCosts = assistantBuilder.Metrics.ReportedCosts,
                                CompletionTime = assistantBuilder.Metrics.CompletionTime,
                            },
                        };

                        var deltaRet = new AIReturn
                        {
                            Request = request,
                            Status = AICallStatus.Streaming,
                        };
                        deltaRet.SetBody(new List<IAIInteraction> { snapshot });
                        yield return deltaRet;

                        hadReasoningOnlySegment = true; // Mark that we have a reasoning segment
                        haveStreamedAny = true;
                    }

                    // Handle finish reason if present to emit final status later (record before potential break)
                    var finishReason = choice["finish_reason"]?.ToString();
                    if (!string.IsNullOrEmpty(finishReason))
                    {
                        lastFinishReason = finishReason;
                    }

                    if (!toolCallsEmitted && !string.IsNullOrEmpty(finishReason) && string.Equals(finishReason, "tool_calls", StringComparison.OrdinalIgnoreCase))
                    {
                        var toolInteractions = new List<IAIInteraction>();
                        foreach (var kv in toolCallFragments.OrderBy(k => k.Key))
                        {
                            var (id, name, argsSb) = kv.Value;
                            JObject? argsObj = null;
                            var argsStr = argsSb?.ToString() ?? string.Empty;
                            if (!string.IsNullOrWhiteSpace(argsStr))
                            {
                                try
                                {
                                    argsObj = JObject.Parse(argsStr);
                                }
                                catch
                                {
                                    argsObj = new JObject();
                                }
                            }

                            var toolCall = new AIInteractionToolCall
                            {
                                Id = id,
                                Name = name,
                                Arguments = argsObj,
                                Agent = AIAgent.ToolCall,
                            };

                            toolInteractions.Add(toolCall);
                            toolCallsList.Add(toolCall);
                        }

                        if (toolInteractions.Count > 0)
                        {
                            var tcDelta = new AIReturn { Request = request, Status = AICallStatus.CallingTools };
                            tcDelta.SetBody(toolInteractions);
                            yield return tcDelta;
                            haveStreamedAny = true;
                        }

                        toolCallsEmitted = true;
                        break;
                    }

                    if (!string.IsNullOrEmpty(finishReason) && string.Equals(finishReason, "stop", StringComparison.OrdinalIgnoreCase))
                    {
                        break;
                    }
                }

                // Emit final finished state with complete assistant interaction
                var final = new AIReturn
                {
                    Request = request,
                    Status = AICallStatus.Finished,
                };

                // Attach metrics so UI can display usage after streaming completes
                streamMetrics = streamMetrics with { FinishReason = lastFinishReason ?? (haveStreamedAny ? "stop" : streamMetrics.FinishReason) };

                // Align aggregate finish reason
                assistantBuilder.CombineMetrics(new AIMetrics { FinishReason = streamMetrics.FinishReason });

                // Build final body with text and tool calls
                var finalBuilder = AIBodyBuilder.Create();

                // Add text interaction if present
                if (!string.IsNullOrEmpty(assistantBuilder.Content) || !string.IsNullOrEmpty(assistantBuilder.Reasoning))
                {
                    var finalSnapshot = new AIInteractionText
                    {
                        Agent = assistantBuilder.Agent,
                        Content = assistantBuilder.Content,
                        Reasoning = assistantBuilder.Reasoning,
                        Metrics = new AIMetrics
                        {
                            Provider = assistantBuilder.Metrics.Provider,
                            Model = assistantBuilder.Metrics.Model,
                            FinishReason = assistantBuilder.Metrics.FinishReason,
                            Quantities = assistantBuilder.Metrics.Quantities,
                            ReportedCosts = assistantBuilder.Metrics.ReportedCosts,
                            CompletionTime = assistantBuilder.Metrics.CompletionTime,
                        },
                    };
                    finalBuilder.Add(finalSnapshot, markAsNew: false);
                }

                // Add tool calls if present (already marked as NOT new since they were yielded)
                foreach (var tc in toolCallsList)
                {
                    finalBuilder.Add(tc, markAsNew: false);
                }

                final.SetBody(finalBuilder.Build());

                // Ensure the call's usage is represented on an interaction even when the turn
                // produced only tool calls (usage already on the text interaction is kept).
                final.AttachUsageMetrics(streamMetrics);
                yield return final;
            }
        }

        #region IAIBatchProvider

        /// <inheritdoc/>
        public async Task<AIBatchSubmission> SubmitBatchAsync(IReadOnlyList<(string CustomId, AIRequestCall Request)> items, CancellationToken cancellationToken = default)
        {
            if (items == null || items.Count == 0) throw new ArgumentException("At least one item is required", nameof(items));

            // MistralAI batch API requires:
            // 1. Upload JSONL file to /v1/files with purpose="batch"
            // 2. Create batch job with input_files array containing file ID
            // JSONL format: {"custom_id": "...", "body": {...chat params without model...}}
            var jsonlBuilder = new StringBuilder();
            string firstEncodedBody = null;
            string jobModel = null;
            var customIds = new List<string>();

            foreach (var (customId, request) in items)
            {
                var (preparedRequest, bodyObj) = await this.EncodeBatchItemAsync(request, cancellationToken).ConfigureAwait(false);
                if (firstEncodedBody == null) firstEncodedBody = bodyObj.ToString();

                // Extract model from first item for job-level field
                if (jobModel == null) jobModel = bodyObj["model"]?.ToString() ?? preparedRequest.Model;
                bodyObj.Remove("model"); // Model goes at job level, not in each request

                var jsonlLine = new JObject
                {
                    ["custom_id"] = customId,
                    ["body"] = bodyObj,
                };
                jsonlBuilder.AppendLine(jsonlLine.ToString(Newtonsoft.Json.Formatting.None));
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
                throw new InvalidOperationException($"[MistralAI] Batch file upload failed ({(int)uploadResponse.StatusCode}): {uploadContent}");
            }

            var uploadResult = JObject.Parse(uploadContent);
            var fileId = uploadResult["id"]?.ToString()
                ?? throw new InvalidOperationException("[MistralAI] Batch file upload response missing 'id'");

            Logger.For<MistralAIStreamingAdapter>().Trace($"[MistralAI] Batch file uploaded: fileId={fileId}, size={jsonlBytes.Length} bytes");

            // Step 2: Create batch job with uploaded file
            var batchBody = new JObject
            {
                ["input_files"] = new JArray(fileId),
                ["model"] = jobModel,
                ["endpoint"] = "/v1/chat/completions",
            };

            var batchUrl = this.BuildFullUrl("/batch/jobs");
            var batchResponse = await client.PostAsync(
                batchUrl,
                new StringContent(batchBody.ToString(), Encoding.UTF8, "application/json"),
                cancellationToken).ConfigureAwait(false);
            var batchContent = await batchResponse.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (!batchResponse.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"[MistralAI] Batch creation failed ({(int)batchResponse.StatusCode}): {batchContent}");
            }

            var batchResult = JObject.Parse(batchContent);
            var batchId = batchResult["id"]?.ToString()
                ?? throw new InvalidOperationException("[MistralAI] Batch creation response missing 'id'");

            Logger.For<MistralAIStreamingAdapter>().Trace($"[MistralAI] Batch submitted: batchId={batchId}, count={items.Count}");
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

            var statusUrl = this.BuildFullUrl($"/batch/jobs/{submission.BatchId}");
            var response = await client.GetAsync(statusUrl, cancellationToken).ConfigureAwait(false);
            var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                return new AIBatchStatus(submission.BatchId, AIBatchState.Failed, $"HTTP {(int)response.StatusCode}: {content}");
            }

            var json = JObject.Parse(content);
            var status = json["status"]?.ToString() ?? string.Empty;
            Logger.For<MistralAIStreamingAdapter>().Trace($"[MistralAI] Batch status check: id={submission.BatchId}, status={status}");

            switch (status.ToUpperInvariant())
            {
                case "QUEUED":
                case "RUNNING":
                case "CANCELLATION_REQUESTED":
                {
                    int? completedCount = json["succeeded_requests"]?.Value<int>();
                    return new AIBatchStatus(submission.BatchId, AIBatchState.InProgress, completedCount: completedCount);
                }

                case "SUCCESS":
                {
                    var outputFileId = json["output_file"]?.ToString();
                    var errorFileId = json["error_file"]?.ToString();
                    if (string.IsNullOrEmpty(outputFileId) && string.IsNullOrEmpty(errorFileId))
                    {
                        return new AIBatchStatus(submission.BatchId, AIBatchState.Failed, "Batch succeeded but neither output_file nor error_file is present");
                    }

                    // Delegate download + parse to the interface methods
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

                case "FAILED":
                    return new AIBatchStatus(submission.BatchId, AIBatchState.Failed, json["error"]?.ToString());

                case "TIMEOUT_EXCEEDED":
                    return new AIBatchStatus(submission.BatchId, AIBatchState.Expired);

                case "CANCELLED":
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

            var cancelUrl = this.BuildFullUrl($"/batch/jobs/{submission.BatchId}/cancel");
            var response = await client.PostAsync(cancelUrl, null, cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                var cancelContent = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                Logger.For<MistralAIStreamingAdapter>().Warning($"[MistralAI] Batch cancel failed ({(int)response.StatusCode}): {cancelContent}");
                throw new InvalidOperationException($"HTTP {(int)response.StatusCode}: {cancelContent}");
            }
            else
            {
                Logger.For<MistralAIStreamingAdapter>().Trace($"[MistralAI] Batch job {submission.BatchId} cancelled successfully");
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

            // Re-fetch batch status to obtain output_file and error_file.
            var statusUrl = this.BuildFullUrl($"/batch/jobs/{submission.BatchId}");
            var statusResponse = await client.GetAsync(statusUrl, cancellationToken).ConfigureAwait(false);
            var statusContent = await statusResponse.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!statusResponse.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"HTTP {(int)statusResponse.StatusCode}: {statusContent}");
            }

            var statusJson = JObject.Parse(statusContent);
            var outputFileId = statusJson["output_file"]?.ToString();
            var errorFileId = statusJson["error_file"]?.ToString();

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
        /// Parses a single Mistral batch result JSONL file. Line shape matches OpenAI:
        /// <c>{"custom_id":"sh-...", "response":{"status_code":N, "body":{...}}, "error":...}</c>.
        /// Finish reasons (e.g., "length") are extracted from successful responses and surfaced as warnings.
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

                // Mistral output may wrap response inside "response"."body" or directly;
                // the body itself may be a JSON-encoded string rather than an object.
                var resultBody = AIBatchResultParser.ExtractResponseBody(responseObj?["body"], out var rawBody)
                    ?? AIBatchResultParser.ExtractResponseBody(resultLine["body"], out rawBody);

                if (statusCode >= 200 && statusCode < 300 && resultBody != null)
                {
                    results[lineCustomId] = resultBody;

                    // Extract finish_reason and surface as warning for non-stop reasons
                    var choices = resultBody["choices"] as JArray;
                    var firstChoice = choices?.FirstOrDefault() as JObject;
                    var finishReason = firstChoice?["finish_reason"]?.ToString();

                    if (!string.IsNullOrEmpty(finishReason) && finishReason != "stop")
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
                    // throws InvalidOperationException. Mistral also returns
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
                // Mistral-specific parameters
                new AIExtraDescriptor(
                    "reasoning_effort",
                    "Reasoning Effort",
                    "Controls the depth of reasoning for supported models. Accepted values depend on the model: 'none' and 'high' for most reasoning-capable Mistral models; 'low', 'medium' and 'high' for Mistral Large 4 (omitting the parameter means 'high'). Values are normalized per model so an invalid value is never sent. Overrides the global provider setting.",
                    typeof(string),
                    "none",
                    new[] { "none", "low", "medium", "high" }),

                // General parameters (shared across providers)
                new AIExtraDescriptor(
                    "random_seed",
                    "Random Seed",
                    "Reproducibility seed for deterministic sampling. Mistral uses random_seed instead of seed. Leave empty for random.",
                    typeof(int),
                    null),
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

                // Mistral-specific parameters
                new AIExtraDescriptor(
                    "safe_prompt",
                    "Safe Prompt",
                    "Inject a safety system prompt before all conversations to reduce unsafe responses.",
                    typeof(bool),
                    null),
            };
        }
    }
}
