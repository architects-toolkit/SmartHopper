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
using System.Linq;
using Newtonsoft.Json.Linq;
using SmartHopper.ProviderSdk.AICall.Core.Base;
using SmartHopper.ProviderSdk.AICall.Core.Interactions;
using SmartHopper.ProviderSdk.AICall.Metrics;
using SmartHopper.ProviderSdk.AIModels;
using SmartHopper.ProviderSdk.Diagnostics;

using SmartHopper.ProviderSdk.Logging;
namespace SmartHopper.Providers.Gemini
{
    public sealed partial class GeminiProvider
    {
        /// <inheritdoc/>
        public override List<IAIInteraction> Decode(JObject responseObject)
        {
            try
            {
                var result = new List<IAIInteraction>();

                if (responseObject == null)
                {
                    return result;
                }

                // Handle provider error responses (e.g. batch items with status_code 4xx/5xx).
                // Gemini error shape: {"error": {"code": N, "message": "...", "status": "..."}}
                if (responseObject["error"] is JObject errorObj)
                {
                    var errMsg = errorObj["message"]?.ToString()
                              ?? errorObj["status"]?.ToString()
                              ?? "Provider returned an error";
                    Logger.For<GeminiProvider>().Warning($"[Gemini] Decode: provider error in response body: {errMsg}");
                    result.Add(new AIInteractionRuntimeMessage { Severity = SHRuntimeMessageSeverity.Error, Content = errMsg });
                    return result;
                }

                // Extract usage metadata from response
                this.ExtractUsageMetadata(result, responseObject);

                var candidates = responseObject["candidates"] as JArray;
                if (candidates == null || candidates.Count == 0)
                {
                    return result;
                }

                var candidate = candidates[0] as JObject;
                if (candidate == null)
                {
                    return result;
                }

                var content = candidate["content"] as JObject;
                if (content != null)
                {
                    var parts = content["parts"] as JArray;
                    if (parts != null)
                    {
                        var textParts = new List<string>();
                        JObject textSignature = null;
                        JObject danglingSignature = null;

                        foreach (var part in parts.OfType<JObject>())
                        {
                            var isThought = part["thought"]?.Value<bool>() == true;
                            var signature = SignatureProviderData(part);
                            var partProducedInteraction = false;

                            if (part.ContainsKey("text"))
                            {
                                var text = part["text"]?.ToString();
                                if (!string.IsNullOrWhiteSpace(text) && !isThought)
                                {
                                    textParts.Add(text);
                                    textSignature = signature ?? textSignature;
                                    partProducedInteraction = true;
                                }
                            }

                            if (isThought && part.ContainsKey("text"))
                            {
                                var reasoning = part["text"]?.ToString();
                                if (!string.IsNullOrWhiteSpace(reasoning))
                                {
                                    result.Add(new AIInteractionText
                                    {
                                        Agent = AIAgent.Assistant,
                                        Reasoning = reasoning,
                                        ProviderData = signature,
                                    });
                                    partProducedInteraction = true;
                                }
                            }

                            if (part.ContainsKey("functionCall"))
                            {
                                var funcCall = part["functionCall"] as JObject;
                                if (funcCall != null)
                                {
                                    var toolCall = new AIInteractionToolCall
                                    {
                                        Agent = AIAgent.ToolCall,
                                        Id = funcCall["id"]?.ToString() ?? string.Empty,
                                        Name = funcCall["name"]?.ToString() ?? string.Empty,
                                        Arguments = funcCall["args"] as JObject ?? new JObject(),
                                        ProviderData = signature,
                                    };
                                    result.Add(toolCall);
                                    partProducedInteraction = true;
                                }
                            }

                            var inlineData = part["inlineData"] as JObject ?? part["inline_data"] as JObject;
                            if (inlineData != null)
                            {
                                var data = inlineData["data"]?.ToString();
                                var mimeType = inlineData["mimeType"]?.ToString()
                                               ?? inlineData["mime_type"]?.ToString()
                                               ?? "image/jpeg";

                                if (!string.IsNullOrWhiteSpace(data))
                                {
                                    // Check if this is audio data
                                    if (mimeType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
                                    {
                                        byte[]? audioBytes = null;
                                        try
                                        {
                                            audioBytes = Convert.FromBase64String(data);
                                        }
                                        catch (FormatException)
                                        {
                                            // Malformed base64; still surface the interaction without data.
                                        }

                                        // Gemini TTS returns raw PCM (audio/L16); wrap it in a WAV
                                        // container so downstream consumers get a playable format.
                                        var effectiveMimeType = mimeType;
                                        if (audioBytes != null && mimeType.StartsWith("audio/L16", StringComparison.OrdinalIgnoreCase))
                                        {
                                            var rate = ExtractSampleRate(mimeType, 24000);
                                            audioBytes = WrapPcmInWav(audioBytes, rate);
                                            effectiveMimeType = "audio/wav";
                                        }

                                        // Dedicated audio responses must carry a finish reason so
                                        // aggregated call metrics validate.
                                        var finishReason = candidate["finishReason"]?.ToString();
                                        var audioMetrics = new AIMetrics
                                        {
                                            FinishReason = string.IsNullOrWhiteSpace(finishReason)
                                                ? "stop"
                                                : finishReason.ToLowerInvariant(),
                                        };

                                        result.Add(new AIInteractionAudio
                                        {
                                            Agent = AIAgent.Assistant,
                                            Data = audioBytes,
                                            MimeType = effectiveMimeType,
                                            Metrics = audioMetrics,
                                            ProviderData = signature,
                                        });
                                        Logger.For<GeminiProvider>().Trace($"[GeminiProvider] Decoded audio response: {mimeType}");
                                    }
                                    else
                                    {
                                        // Image data
                                        result.Add(new AIInteractionImage
                                        {
                                            Agent = AIAgent.Assistant,
                                            ImageData = data,
                                            MimeType = mimeType,
                                            ProviderData = signature,
                                        });
                                    }

                                    partProducedInteraction = true;
                                }
                            }

                            if (!partProducedInteraction && signature != null)
                            {
                                danglingSignature ??= signature;
                            }
                        }

                        if (textParts.Count > 0)
                        {
                            result.Add(new AIInteractionText
                            {
                                Agent = AIAgent.Assistant,
                                Content = string.Join(string.Empty, textParts),
                                ProviderData = textSignature,
                            });
                        }

                        // A signature-only trailing part belongs to the turn's last produced
                        // interaction: it must round-trip even when it carries no content.
                        if (danglingSignature != null && result.Count > 0 && result[result.Count - 1] is AIInteractionBase last)
                        {
                            var merged = last.ProviderData != null
                                ? (JObject)last.ProviderData.DeepClone()
                                : new JObject();
                            merged["thoughtSignature"] ??= danglingSignature["thoughtSignature"];
                            result[result.Count - 1] = last with { ProviderData = merged };
                        }
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                Logger.For<GeminiProvider>().Exception(ex, $"Error decoding Gemini response: {ex.Message}");
                return new List<IAIInteraction>();
            }
        }

        /// <summary>
        /// Builds <see cref="IAIInteraction.ProviderData"/> carrying the part's
        /// <c>thoughtSignature</c> when present. Gemini requires the signature to be
        /// echoed back verbatim on subsequent requests (multi-turn tool calling).
        /// </summary>
        /// <param name="part">The response content part to inspect.</param>
        /// <returns>A <see cref="JObject"/> with the signature, or null when absent.</returns>
        private static JObject SignatureProviderData(JObject part)
        {
            var sig = part?["thoughtSignature"]?.ToString()
                      ?? part?["thought_signature"]?.ToString();
            return string.IsNullOrWhiteSpace(sig)
                ? null
                : new JObject { ["thoughtSignature"] = sig };
        }

        /// <summary>
        /// Extracts the <c>rate</c> parameter from an <c>audio/L16</c> MIME type
        /// (e.g. "audio/L16;codec=pcm;rate=24000").
        /// </summary>
        /// <param name="mimeType">The reported MIME type.</param>
        /// <param name="defaultRate">The sample rate to use when none is declared.</param>
        /// <returns>The declared or default sample rate in Hz.</returns>
        private static int ExtractSampleRate(string mimeType, int defaultRate)
        {
            if (!string.IsNullOrWhiteSpace(mimeType))
            {
                foreach (var segment in mimeType.Split(';'))
                {
                    var trimmed = segment.Trim();
                    if (trimmed.StartsWith("rate=", StringComparison.OrdinalIgnoreCase) &&
                        int.TryParse(trimmed.Substring("rate=".Length), out var rate) &&
                        rate > 0)
                    {
                        return rate;
                    }
                }
            }

            return defaultRate;
        }

        /// <summary>
        /// Wraps raw 16-bit mono PCM samples (Gemini's <c>audio/L16</c> payload) in a standard
        /// RIFF/WAV container so the audio is playable by regular consumers.
        /// </summary>
        /// <param name="pcmData">Little-endian signed 16-bit PCM samples.</param>
        /// <param name="sampleRate">The sample rate in Hz.</param>
        /// <returns>A complete WAV file byte array.</returns>
        private static byte[] WrapPcmInWav(byte[] pcmData, int sampleRate)
        {
            const int numChannels = 1;
            const int bitsPerSample = 16;
            var byteRate = sampleRate * numChannels * bitsPerSample / 8;
            var blockAlign = (short)(numChannels * bitsPerSample / 8);
            var dataSize = pcmData?.Length ?? 0;

            using (var stream = new System.IO.MemoryStream(44 + dataSize))
            using (var writer = new System.IO.BinaryWriter(stream))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataSize);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1); // PCM format
                writer.Write((short)numChannels);
                writer.Write(sampleRate);
                writer.Write(byteRate);
                writer.Write(blockAlign);
                writer.Write((short)bitsPerSample);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(dataSize);
                if (dataSize > 0)
                {
                    writer.Write(pcmData!);
                }

                writer.Flush();
                return stream.ToArray();
            }
        }

        /// <summary>
        /// Extracts usage metadata from the Gemini response and attaches it to the last interaction.
        /// </summary>
        private void ExtractUsageMetadata(List<IAIInteraction> interactions, JObject jObject)
        {
            try
            {
                var usageMetadata = jObject["usageMetadata"] as JObject;
                if (usageMetadata == null)
                {
                    return;
                }

                var metrics = new AIMetrics
                {
                    Provider = this.Name,
                    Model = jObject["modelVersion"]?.ToString() ?? jObject["model"]?.ToString(),
                };

                var promptTokenCount = usageMetadata["promptTokenCount"]?.Value<int>() ?? 0;
                if (promptTokenCount > 0)
                {
                    metrics = metrics.WithQuantity(AIQuantityKey.TextInput, AIPriceUnit.Token, promptTokenCount);
                }

                var candidatesTokenCount = usageMetadata["candidatesTokenCount"]?.Value<int>() ?? 0;
                if (candidatesTokenCount > 0)
                {
                    metrics = metrics.WithQuantity(AIQuantityKey.TextOutput, AIPriceUnit.Token, candidatesTokenCount);
                }

                // Extract thinking tokens (thoughtsTokenCount) for models that support thinking
                var thoughtsTokenCount = usageMetadata["thoughtsTokenCount"]?.Value<int>() ?? 0;
                if (thoughtsTokenCount > 0)
                {
                    metrics = metrics.WithQuantity(AIQuantityKey.InternalReasoning, AIPriceUnit.Token, thoughtsTokenCount);
                }

                // Modality detail arrays: [{modality:"AUDIO"|"IMAGE"|"VIDEO"|"TEXT",
                // tokenCount:n}] — non-text subsets move to their own kind so
                // they bill at modality rates, not text rates.
                metrics = SubtractModalityTokens(metrics, usageMetadata["promptTokensDetails"] as JArray, inputSide: true);
                metrics = SubtractModalityTokens(metrics, usageMetadata["candidatesTokensDetails"] as JArray, inputSide: false);

                // cachedContentTokenCount is a subset of promptTokenCount — move it out of
                // the text bucket so cached input bills at the cache_read rate (implicit
                // and explicit context caching both surface through this counter).
                var cachedContentTokenCount = usageMetadata["cachedContentTokenCount"]?.Value<int>() ?? 0;
                if (cachedContentTokenCount > 0)
                {
                    var textInputRemaining = Math.Max(0, metrics.Quantity(AIQuantityKey.TextInput, AIPriceUnit.Token) - cachedContentTokenCount);
                    metrics = metrics
                        .WithQuantity(AIQuantityKey.CacheRead, AIPriceUnit.Token, cachedContentTokenCount)
                        .WithQuantity(AIQuantityKey.TextInput, AIPriceUnit.Token, textInputRemaining);
                }

                // Surface the first candidate's raw finishReason on the metrics interaction so
                // aggregated call metrics carry the terminal reason, not just token counts.
                // Keep the wire value verbatim — FinishReasonNormalizeResponsePolicy canonicalizes.
                var finishReason = (jObject["candidates"] as JArray)?.OfType<JObject>()
                    .FirstOrDefault()?["finishReason"]?.ToString();
                if (!string.IsNullOrWhiteSpace(finishReason))
                {
                    metrics = metrics with { FinishReason = finishReason };
                }

                if (metrics.InputTokensPrompt > 0 || metrics.OutputTokensGeneration > 0)
                {
                    // Store metrics in a temporary interaction that will be merged with the actual response
                    var metricsInteraction = new AIInteractionText
                    {
                        Agent = AIAgent.Assistant,
                        Content = string.Empty,
                        Metrics = metrics,
                    };
                    interactions.Add(metricsInteraction);
                    Logger.For<GeminiProvider>().Trace($"[GeminiProvider] Extracted usage metadata: InputTokens={metrics.InputTokensPrompt}, OutputTokens={metrics.OutputTokensGeneration}, ReasoningTokens={metrics.OutputTokensReasoning}");
                }
            }
            catch (Exception ex)
            {
                Logger.For<GeminiProvider>().Exception(ex, $"[GeminiProvider] Error extracting usage metadata: {ex.Message}");
            }
        }

        /// <summary>
        /// Records a Gemini <c>*TokensDetails</c> modality array: non-text
        /// modality tokens move from the text bucket to their own kind so
        /// overlapping buckets never double-bill.
        /// </summary>
        private static AIMetrics SubtractModalityTokens(AIMetrics metrics, JArray details, bool inputSide)
        {
            if (details == null)
            {
                return metrics;
            }

            var textKind = inputSide ? AIQuantityKey.TextInput : AIQuantityKey.TextOutput;
            foreach (var detail in details.OfType<JObject>())
            {
                var modality = detail["modality"]?.ToString();
                var count = detail["tokenCount"]?.Value<int>() ?? 0;
                if (count <= 0)
                {
                    continue;
                }

                var kind = inputSide
                    ? modality switch
                    {
                        "AUDIO" => AIQuantityKey.AudioInput,
                        "IMAGE" => AIQuantityKey.ImageInput,
                        "VIDEO" => AIQuantityKey.VideoInput,
                        _ => null,
                    }
                    : modality switch
                    {
                        "AUDIO" => AIQuantityKey.AudioOutput,
                        "IMAGE" => AIQuantityKey.ImageOutput,
                        "VIDEO" => AIQuantityKey.VideoOutput,
                        _ => null,
                    };
                if (kind == null)
                {
                    continue;
                }

                var textRemaining = Math.Max(0, metrics.Quantity(textKind, AIPriceUnit.Token) - count);
                metrics = metrics
                    .WithQuantity(kind, AIPriceUnit.Token, count)
                    .WithQuantity(textKind, AIPriceUnit.Token, textRemaining);
            }

            return metrics;
        }
    }
}
