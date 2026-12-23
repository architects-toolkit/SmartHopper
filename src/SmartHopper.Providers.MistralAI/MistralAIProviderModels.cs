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
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using SmartHopper.ProviderSdk.AICall.Core.Requests;
using SmartHopper.ProviderSdk.AICall.Core.Returns;
using SmartHopper.ProviderSdk.AIModels;
using SmartHopper.ProviderSdk.AIProviders;

using SmartHopper.ProviderSdk.Logging;
namespace SmartHopper.Providers.MistralAI
{
    /// <summary>
    /// MistralAI provider-specific model management implementation.
    /// </summary>
    public class MistralAIProviderModels : AIProviderModels
    {
        private readonly MistralAIProvider mistralProvider;

        /// <summary>
        /// Initializes a new instance of the <see cref="MistralAIProviderModels"/> class.
        /// </summary>
        /// <param name="provider">The MistralAI provider instance.</param>
        public MistralAIProviderModels(MistralAIProvider provider)
            : base(provider)
        {
            this.mistralProvider = provider;
        }

        /// <inheritdoc/>
        public override Task<List<AIModelCapabilities>> RetrieveModels()
        {
            var provider = this.mistralProvider.Name.ToLowerInvariant();

            var models = new List<AIModelCapabilities>
            {
                // Released between September 2026 and December 2026

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-large-4-0",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.Reasoning | AICapability.JsonOutput,
                    Default = AICapability.Text2Text | AICapability.ToolChat | AICapability.Text2Json | AICapability.Image2Text,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = true,
                    Rank = 10000,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 6),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000007m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000021m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000007m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000035m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000105m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000035m),
                        },
                    },
                    Aliases = new List<string> { "mistral-large", "mistral-large-latest", "mistral-large-4", "mistral-large-4.0", "mistral-large-4-0:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-5-0-nano",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.Reasoning | AICapability.JsonOutput,
                    Verified = false,
                    Rank = 9995,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000000525m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000000625m),
                        },
                    },
                    Aliases = new List<string> { "mistral-5-nano" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-5-0-flash",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.Reasoning | AICapability.JsonOutput,
                    Verified = false,
                    Rank = 9990,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000105m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000125m),
                        },
                    },
                    Aliases = new List<string> { "mistral-5-flash" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "zai-glm-5-4",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.Reasoning | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9985,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000014m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000044m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000018m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000070m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000220m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000090m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek-v4-1-flash-1017",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.Reasoning | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9980,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 22),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000007m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000035m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "zai-glm-5-3-flash",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.Reasoning | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9975,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 22),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000014m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000044m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000014m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000070m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000220m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000070m),
                        },
                    },
                    Aliases = new List<string> { "zai-glm-5-3-flash:batch" },
                },



                // Released between June 2026 and September 2026

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "zai-glm-5-3",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9970,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 9, 15),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000014m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000044m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000014m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000070m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000220m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000070m),
                        },
                    },
                    Aliases = new List<string> { "zai-glm-5", "zai-glm-latest", "zai-glm-5-3:batch", "glm-5-latest", "glm-5-latest-short" },
                },



                // Released between March 2026 and June 2026

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-medium-2604",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.Reasoning | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9965,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 4, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                        },
                    },
                    Aliases = new List<string> { "mistral-medium-3-5-0", "mistral-medium", "mistral-medium-3-5", "mistral-medium-3.5", "mistral-medium-3", "mistral-vibe-cli-latest", "mistral-vibe-cli-with-tools", "magistral-medium-latest", "mistral-medium-latest", "mistral-medium-2604:batch" },
                },



                // Released between December 2025 and March 2026

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-small-2603",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.Reasoning | AICapability.JsonOutput,
                    Default = AICapability.Text2Text | AICapability.ToolChat | AICapability.Image2Text,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = true,
                    Rank = 9960,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 3, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000075m),
                        },
                    },
                    Aliases = new List<string> { "mistral-small", "mistral-small-latest", "magistral-small-latest", "mistral-vibe-cli-fast", "mistral-small-2603:batch" },
                    DiscouragedForTools = new List<string> { "script_generate", "script_edit" },
                },



                // Released between September 2025 and December 2025

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "ministral-3b-2512",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = false,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9955,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 12, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000005m),
                        },
                    },
                    Aliases = new List<string> { "ministral-3b-latest", "ministral-3b-2512:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "ministral-8b-2512",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = false,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9950,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 12, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000075m),
                        },
                    },
                    Aliases = new List<string> { "ministral-8b-latest", "ministral-8b-2512:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "ministral-14b-2512",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = false,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9945,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 12, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000002m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000010m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000010m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                        },
                    },
                    Aliases = new List<string> { "ministral-14b-latest", "ministral-14b-2512:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-large-2512",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9940,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 12, 1),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000025m),
                        },
                    },
                    Aliases = new List<string> { "mistral-large-veteran-2512", "mistral-large-2512:batch" },
                },



                // Released between June 2025 and September 2025

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "codestral-2508",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9935,
                    ContextLimit = 256000,
                    Created = new DateTime(2025, 8, 1),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000009m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000045m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                    Aliases = new List<string> { "codestral-latest", "mistral-code-latest", "mistral-code-fim-latest", "codestral-2508:batch" },
                },



                // Released before December 2024 or unknown release date

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "codestral-embed-2505",
                    Capabilities = AICapability.TextInput | AICapability.EmbedOutput,
                    Default = AICapability.EmbedOutput,
                    SupportsStreaming = false,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9930,
                    ContextLimit = 8192,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000075m),
                        },
                    },
                    Aliases = new List<string> { "codestral-embed", "codestral-embed-2505:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-embed-2312",
                    Capabilities = AICapability.TextInput | AICapability.EmbedOutput,
                    Default = AICapability.EmbedOutput,
                    SupportsStreaming = false,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9925,
                    ContextLimit = 8192,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000005m),
                        },
                    },
                    Aliases = new List<string> { "mistral-embed", "mistral-embed-2312:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "voxtral-mini-transcribe-3-0",
                    Capabilities = AICapability.SpeechInput | AICapability.TextOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Rank = 9920,
                    ContextLimit = 65536,
                    Aliases = new List<string> { "voxtral-mini-transcribe-3", "Voxtral Mini Transcribe 3.0" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "voxtral-mini-transcribe-3-1",
                    Capabilities = AICapability.SpeechInput | AICapability.TextOutput,
                    Verified = false,
                    Rank = 9915,
                    ContextLimit = 65536,
                    Aliases = new List<string> { "Voxtral Mini Transcribe 3.1" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "voxtral-mini-tts-3-0",
                    Capabilities = AICapability.TextInput | AICapability.SpeechOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Rank = 9910,
                    ContextLimit = 4096,
                    Aliases = new List<string> { "voxtral-mini-tts-3", "Voxtral Mini TTS 3.0" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "voxtral-mini-tts-3-1",
                    Capabilities = AICapability.TextInput | AICapability.SpeechOutput,
                    Verified = false,
                    Rank = 9905,
                    ContextLimit = 4096,
                    Aliases = new List<string> { "Voxtral Mini TTS 3.1" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "voxtral-small-transcribe-3-0",
                    Capabilities = AICapability.SpeechInput | AICapability.TextOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Rank = 9900,
                    ContextLimit = 65536,
                    Aliases = new List<string> { "voxtral-small-transcribe-3", "Voxtral Small Transcribe 3.0" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "voxtral-small-transcribe-3-1",
                    Capabilities = AICapability.SpeechInput | AICapability.TextOutput,
                    Verified = false,
                    Rank = 9895,
                    ContextLimit = 65536,
                    Aliases = new List<string> { "Voxtral Small Transcribe 3.1" },
                },



                // Deprecated models

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "devstral-2512",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = 0,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 12, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000004m),
                        },
                    },
                    Aliases = new List<string> { "devstral-medium-latest", "devstral-latest", "devstral-medium-251121", "mistral-code-agent-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-medium-2508",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    Verified = true,
                    Deprecated = true,
                    Rank = -5,
                    ContextLimit = 131072,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "devstral-medium-2507",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -10,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "devstral-small-2507",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -15,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "labs-leanstral-1-5-1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -20,
                    Aliases = new List<string> { "labs-leanstral-1-5" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "labs-leanstral-2603",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -25,
                    ContextLimit = 256000,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "magistral-medium-2509",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -30,
                    ContextLimit = 40000,
                    Aliases = new List<string> { "magistral-medium-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "magistral-small-2509",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -35,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-large-2411",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -40,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-medium-2505",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -45,
                    ContextLimit = 128000,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-moderation-2411",
                    Capabilities = AICapability.TextInput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -50,
                    ContextLimit = 128000,
                    Aliases = new List<string> { "mistral-moderation-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-moderation-2603",
                    Capabilities = AICapability.TextInput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -55,
                    ContextLimit = 131072,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-ocr-2505",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.ImageOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -60,
                    DiscouragedForTools = new List<string> { "*" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-ocr-2512",
                    Capabilities = AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.TextInput | AICapability.ImageOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -65,
                    ContextLimit = 16384,
                    Aliases = new List<string> { "mistral-ocr-3-0", "mistral-ocr-3", "Mistral OCR 3.0" },
                    DiscouragedForTools = new List<string> { "*" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-ocr-4-0",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.ImageOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -70,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-ocr-4-1",
                    Capabilities = AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.TextInput | AICapability.ImageOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -75,
                    ContextLimit = 16384,
                    Aliases = new List<string> { "mistral-ocr-4", "mistral-ocr-latest", "Mistral OCR 4.1" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistral-small-2506",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -80,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "open-mistral-nemo",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -85,
                    ContextLimit = 128000,
                    Aliases = new List<string> { "open-mistral-nemo-2407", "mistral-tiny-2407", "mistral-tiny-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "pixtral-large-2411",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -90,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                        },
                    },
                    Aliases = new List<string> { "pixtral-large-latest", "mistral-large-pixtral-2411" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "voxtral-mini-2507",
                    Capabilities = AICapability.SpeechInput | AICapability.AudioInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -95,
                    Aliases = new List<string> { "voxtral-mini-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "voxtral-mini-transcribe-2507",
                    Capabilities = AICapability.SpeechInput | AICapability.AudioInput | AICapability.TextOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -100,
                    Aliases = new List<string> { "voxtral-mini-2507" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "voxtral-mini-transcribe-2602",
                    Capabilities = AICapability.SpeechInput | AICapability.TextOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -105,
                    ContextLimit = 16384,
                    Aliases = new List<string> { "voxtral-mini-2602", "Voxtral Mini Transcribe" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "voxtral-mini-tts-2603",
                    Capabilities = AICapability.TextInput | AICapability.SpeechOutput | AICapability.FunctionCalling,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -110,
                    ContextLimit = 4096,
                    Aliases = new List<string> { "voxtral-mini-tts-latest", "Voxtral Mini TTS" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "voxtral-mini-tts-mellon-greek-2606-solutions",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.SpeechOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -115,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "voxtral-small-2507",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.AudioInput | AICapability.FunctionCalling,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -120,
                    ContextLimit = 32768,
                    Aliases = new List<string> { "voxtral-small-latest", "Voxtral Small Transcribe" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "zai-glm-5-2",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -125,
                    Aliases = new List<string> { "glm-5-2", "zai-glm-5-2:batch" },
                }
            };

            return Task.FromResult(models);
        }

        /// <inheritdoc/>
        public override bool SupportsApiModels => true;

        /// <inheritdoc/>
        public override async Task<List<string>> RetrieveApiModels()
        {
            try
            {
                Logger.For<MistralAIProviderModels>().Trace("[MistralAIProviderModels] RetrieveApiModels: preparing request to /models");
                var request = new AIRequestCall
                {
                    Endpoint = "/models",
                };

                var response = await this.mistralProvider.Call(request).ConfigureAwait(false);

                if (response == null)
                {
                    Logger.For<MistralAIProviderModels>().Trace("[MistralAIProviderModels] RetrieveApiModels: response null; returning empty list");
                    return new List<string>();
                }

                var raw = (response as AIReturn)?.Raw;
                if (raw == null)
                {
                    Logger.For<MistralAIProviderModels>().Trace("[MistralAIProviderModels] RetrieveApiModels: raw payload is null; returning empty list");
                    return new List<string>();
                }

                var data = raw["data"] as JArray;
                if (data == null)
                {
                    Logger.For<MistralAIProviderModels>().Trace($"[MistralAIProviderModels] RetrieveApiModels: 'data' array not found. Raw keys: {string.Join(", ", raw.Properties().Select(p => p.Name))}");
                    return new List<string>();
                }

                Logger.For<MistralAIProviderModels>().Trace($"[MistralAIProviderModels] RetrieveApiModels: data items count = {data.Count}");

                var models = new List<string>();
                int added = 0, skipped = 0, index = 0;
                foreach (var token in data)
                {
                    index++;
                    if (token is not JObject item)
                    {
                        skipped++;
                        Logger.For<MistralAIProviderModels>().Warning($"[MistralAIProviderModels] Item #{index} is not an object (type={token?.Type}); skipping");
                        continue;
                    }

                    try
                    {
                        var id = item["id"]?.ToString();
                        var name = item["name"]?.ToString();
                        var model = !string.IsNullOrWhiteSpace(id) ? id : name;

                        if (!string.IsNullOrWhiteSpace(model))
                        {
                            models.Add(model);
                            added++;
                        }
                        else
                        {
                            skipped++;
                            var keys = string.Join(", ", item.Properties().Select(p => p.Name));
                            Logger.For<MistralAIProviderModels>().Warning($"[MistralAIProviderModels] Item #{index} missing 'id' and 'name'. Keys: [{keys}]");
                        }
                    }
                    catch (Exception exItem)
                    {
                        skipped++;
                        Logger.For<MistralAIProviderModels>().Error($"[MistralAIProviderModels] Exception parsing item #{index}: {exItem.Message}");
                    }
                }

                var distinctSorted = models
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(m => m, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                Logger.For<MistralAIProviderModels>().Warning($"[MistralAIProviderModels] RetrieveApiModels: extracted {distinctSorted.Count} models (added={added}, skipped={skipped})");

                return distinctSorted;
            }
            catch (Exception ex)
            {
                Logger.For<MistralAIProviderModels>().Exception(ex, $"[MistralAIProviderModels] RetrieveApiModels: exception thrown; returning empty list. Details: {ex}");
                return new List<string>();
            }
        }
    }
}
