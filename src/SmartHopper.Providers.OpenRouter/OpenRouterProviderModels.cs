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
namespace SmartHopper.Providers.OpenRouter
{
    /// <summary>
    /// OpenRouter provider-specific model management.
    /// Uses provider/model naming (e.g., "openai/gpt-5-mini").
    /// </summary>
    public class OpenRouterProviderModels : AIProviderModels
    {
        private readonly OpenRouterProvider openRouterProvider;

        public OpenRouterProviderModels(OpenRouterProvider provider)
            : base(provider)
        {
            this.openRouterProvider = provider ?? throw new ArgumentNullException(nameof(provider));
        }

        /// <inheritdoc/>
        public override Task<List<AIModelCapabilities>> RetrieveModels()
        {
            var provider = this.openRouterProvider.Name.ToLowerInvariant();

            var models = new List<AIModelCapabilities>
            {
                // Released between October 2026 and January 2027

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-large-4-0",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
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
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openrouter/auto",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.ImageOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9995,
                    ContextLimit = 2000000,
                    Created = new DateTime(2026, 11, 5),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openrouter/auto-code",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.ImageOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9990,
                    ContextLimit = 2000000,
                    Created = new DateTime(2026, 11, 5),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "prime-intellect/intellect-4:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9985,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "scaledown/toolcall-fast",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9980,
                    ContextLimit = 100000,
                    Created = new DateTime(2026, 12, 15),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/lyria-4",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9975,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 15),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("request", AIPriceUnit.Invocation, 0.1m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~recursive/flint-latest:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9970,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 12, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "recursive/flint-v1.1:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9965,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 12, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "scaledown/toolcall:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9960,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 12, 1),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "liquid/lfm-3-1.7b:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9955,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 11, 6),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-3.5-super-vl:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9950,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 10, 15),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "scaledown/extract",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9945,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 10, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "scaledown/summarize",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9940,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 10, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "thinkingmachines/inkling-2-mini",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9935,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000002475m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000099m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001176m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v4.1-flash-1214",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9930,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000006m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0m),
                        },
                    },
                    Aliases = new List<string> { "deepseek/deepseek-v4.1-flash-1214:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "upstage/solar-mini-4-5",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9925,
                    ContextLimit = 524288,
                    Created = new DateTime(2026, 11, 24),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "prism-ml/ternary-bonsai-2-9b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9920,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 10, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000013m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tencent/hy4.1-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9915,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 24),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000035m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000001405m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen4-35b-a3b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9910,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000012m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000018m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000002m),
                        },
                    },
                    Aliases = new List<string> { "qwen/qwen4-35b-a3b:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen4-35b-a3b:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9905,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000029m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000175m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000000145m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tencent/hy4-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9900,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "liquid/lfm-3-1.7b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9895,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 11, 6),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "thinkingmachines/inkling-2-mini:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9890,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 11, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000024m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000002838m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "subquadratic/subq-savant-1.5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9885,
                    ContextLimit = 4194304,
                    Created = new DateTime(2026, 12, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-5-nano",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9880,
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
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v4.1-flash-1017",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9875,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000111m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000035m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000149m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000029m),
                        },
                    },
                    Aliases = new List<string> { "deepseek/deepseek-v4.1-flash-1017:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta/muse-ember-1.1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9870,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 8),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000007m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000035m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "prime-intellect/intellect-4",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9865,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-3.5-super-vl",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9860,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 15),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000047m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta/muse-ember",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9855,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000004m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.0025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "particle-ai/particle-1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9850,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000007m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-haiku-5.5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9845,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 10, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-haiku-5.5:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-5-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9840,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000021m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "ricursiveai/ripple-65b-preview",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9835,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 11, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "minimax/minimax-m3.1-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9830,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "liquid/lfm-2.5-24b-a2b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9825,
                    ContextLimit = 128000,
                    Created = new DateTime(2026, 10, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000007m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "kt/midm-k-3.0-pro",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9820,
                    ContextLimit = 261795,
                    Created = new DateTime(2026, 11, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-3.2-air",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9815,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 11, 25),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "xiaomi/mimo-v2.6-flash-mopd",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9810,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 23),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "thinkingmachines/inkling-2-small:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9805,
                    ContextLimit = 524288,
                    Created = new DateTime(2026, 11, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "thinkingmachines/inkling-2-small",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9800,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "reflection/beam-1.0-501b-a23b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9795,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000026m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v4.1-flash-1214:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9790,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000021m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000011m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000021m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "baidu/ernie-5.5-flash-preview",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9785,
                    ContextLimit = 1024000,
                    Created = new DateTime(2026, 11, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000028m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000113m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000028m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "moonshotai/kimi-k3.2-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9780,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 25),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta/muse-glimmer-1.5:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9775,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000039m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta/muse-glimmer-1.5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9770,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "motif-technologies/motif-3",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9765,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 11, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v4.1-flash-1017:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9760,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5.3-flashx-legal",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9755,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000037m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tencent/hy4",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9750,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000417m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012505m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000021m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tencent/hy4.1-flash:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9745,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 24),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000024m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nex-agi/nex-ic",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9740,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 12, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000024m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000012m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "river/river-1-base",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9735,
                    ContextLimit = 1048576,
                    Created = new DateTime(2027, 1, 1),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "radixark/daisyrose-27b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9730,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 11, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "stepfun/step-5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9725,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000027m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "amazon/ergo-1.0",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9720,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 1),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.012m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000409m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001226m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                    Aliases = new List<string> { "amazon/ergo-1.0:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "elorian/glimpse",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9715,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 10, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "minimax/minimax-m4",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9710,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 3),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000031m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "baidu/ernie-light-dt-1.0-intl",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9705,
                    ContextLimit = 1024000,
                    Created = new DateTime(2026, 11, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000113m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000394m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000113m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta/muse-spark-open",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9700,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 15),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000425m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen4-max",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9695,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 11, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001425m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000004275m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000007125m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000178125m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5.4:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9690,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 12, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000014m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000044m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025998m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5.4",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9685,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000014m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000044m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000026m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6.1-terra",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9680,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 10, 26),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6.1-terra:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6.1-terra-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9675,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 10, 26),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6.1-terra-pro:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "amazon/ergo-1.0:tee",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9670,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 1),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000016m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000505m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000544m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/pixtral-large-2502",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9665,
                    ContextLimit = 128000,
                    Created = new DateTime(2026, 11, 20),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~moonshotai/kimi-pro-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9660,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "moonshotai/kimi-k3.1-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9655,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 23),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000372m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005583m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                    Aliases = new List<string> { "moonshotai/kimi-k3.1-pro:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-omni-1.2-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.VideoOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9650,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 11, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000009m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-omni-1.1-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.VideoOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9645,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 11, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000009m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-sonnet-5.6",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9640,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 12, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-sonnet-5.6:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6.2-sol",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9635,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 11, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6.2-sol:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6.2-sol-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9630,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 11, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6.2-sol-pro:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~google/gemini-helium-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9625,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000015m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-helium",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9620,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000015m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.00000075m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.0000000375m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000375m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-helium:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-4-hydrogen",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9615,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 12),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000015m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.00000075m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.0000000375m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000375m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-4-hydrogen:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~moonshotai/kimi-pro-latest:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9610,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000027m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000135m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000027m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "moonshotai/kimi-k3.1-pro:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9605,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 23),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000027m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000135m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000027m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-opus-5.6",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9600,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 12, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-opus-5.6:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta/muse-wonder",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9595,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 12),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.0025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~google/gemini-neon-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9590,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.000003m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-4-neon",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9585,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.000003m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000015m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-4-neon:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "juice/juice-1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9580,
                    ContextLimit = 32000,
                    Created = new DateTime(2026, 12, 15),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000022m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~google/gemini-carbon-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9575,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.000004m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000375m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-4-carbon",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9570,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.000004m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000375m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.000002m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-4-carbon:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-4-argon",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9565,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000375m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.000004m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.000002m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-4-argon:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-nano-banana-3",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.ImageOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9560,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 12, 8),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("image_output", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("image_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-nano-banana-3:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-nano-banana-2.1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.ImageOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9555,
                    ContextLimit = 65536,
                    Created = new DateTime(2026, 10, 6),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("image_output", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("image_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-nano-banana-2-1", "google/gemini-nano-banana-2.1:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6.3-astra",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9550,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 12, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6.3-astra:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6.2-astra",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9545,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 11, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6.2-astra:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6.2-astra-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9540,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 11, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6.2-astra-pro:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-fable-5.2",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9535,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 11, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-fable-5.2:batch" },
                },



                // Released between July 2026 and October 2026

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "typesafe/jev-router",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9530,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 9, 25),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/switchyard",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9525,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 9, 21),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openrouter/auto-beta",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.ImageOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9520,
                    ContextLimit = 2000000,
                    Created = new DateTime(2026, 7, 17),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~z-ai/glm-latest:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9515,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5.3:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9510,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-3.5-lightning:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9505,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 8, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~deepseek/deepseek-flash-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9500,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 9, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.7-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9495,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 7, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000013m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000006m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000038m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inference-net/schematron-v2-turbo",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9490,
                    ContextLimit = 128000,
                    Created = new DateTime(2026, 9, 12),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "ibm-granite/granite-4.2-8b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9485,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 8, 31),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-3.5-lightning",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9480,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 8, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000016m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tencent/hy-mt2-1.8b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9475,
                    ContextLimit = 8192,
                    Created = new DateTime(2026, 8, 20),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000044m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000177m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~deepseek/deepseek-v4-flash-latest",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9470,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 1),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000018m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v4-flash-0731",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9465,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 7, 31),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000018m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000048m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000144m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000012m),
                        },
                    },
                    Aliases = new List<string> { "deepseek/deepseek-v4-flash-0731:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inference-net/schematron-v2-small",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9460,
                    ContextLimit = 128000,
                    Created = new DateTime(2026, 9, 12),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000023m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~z-ai/glm-flash-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9455,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5.3-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9450,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 26),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000023m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000068m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000009m),
                        },
                    },
                    Aliases = new List<string> { "z-ai/glm-5.3-flash:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "xiaomi/mimo-v2.6-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9445,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 9, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000014m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000028m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000028m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tencent/hy-mt2-30b-a3b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9440,
                    ContextLimit = 8192,
                    Created = new DateTime(2026, 8, 20),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000074m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000295m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tencent/hy-mt2-7b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9435,
                    ContextLimit = 8192,
                    Created = new DateTime(2026, 8, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000074m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000295m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.8-omni-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9430,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 9, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000047m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000016m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.8-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9425,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 8, 26),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000047m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000016m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6-luna",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9420,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 22),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6-luna:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6-luna-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9415,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 22),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6-luna-pro:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "prism-ml/ternary-bonsai-2-27b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9410,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 9, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000375m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~openai/gpt-luna-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9405,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~z-ai/glm-flash-latest:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9400,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000012m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5.3-flash:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9395,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 26),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000012m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v4.1-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9390,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 9, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000013m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000059m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000002m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000004m),
                        },
                    },
                    Aliases = new List<string> { "deepseek/deepseek-v4.1-flash:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "upstage/solar-pro4",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9385,
                    ContextLimit = 524288,
                    Created = new DateTime(2026, 8, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v4-flash-vision-exp",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9380,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002156m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006468m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000069m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000011m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000033m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000035m),
                        },
                    },
                    Aliases = new List<string> { "deepseek/deepseek-v4-flash-vision-exp:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "xiaomi/mimo-v2.6-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9375,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 9, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000435m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000087m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000036m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~deepseek/deepseek-flash-latest:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9370,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 9, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000021m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000011m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000021m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-3.1-flash",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9365,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000008m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta/muse-glimmer-30b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9360,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 8, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000004m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000024m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000096m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000032m),
                        },
                    },
                    Aliases = new List<string> { "meta/muse-glimmer-30b:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.6-luna",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    Default = AICapability.Text2Text | AICapability.Text2Json | AICapability.ToolChat | AICapability.ReasoningChat | AICapability.ToolReasoningChat,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9355,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 7, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.6-luna:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.6-luna-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9350,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 7, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.6-luna-pro:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5.3-flashx",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9345,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 9, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000037m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.8-27b:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9340,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 8, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001632m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "aion-labs/aion-3.5-mini",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9335,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 9, 23),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000007m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000014m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000018m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "aion-labs/aion-3.0-mini",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9330,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 7, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000007m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000014m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000018m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "perceptron/perceptron-mk1.5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9325,
                    ContextLimit = 36864,
                    Created = new DateTime(2026, 9, 25),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "cohere/command-a-plus",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9320,
                    ContextLimit = 192000,
                    Created = new DateTime(2026, 9, 22),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5.3",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9315,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000000774m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001554m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000765m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000028m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001249m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000061m),
                        },
                    },
                    Aliases = new List<string> { "z-ai/glm-5.3:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.8-27b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9310,
                    ContextLimit = 1024000,
                    Created = new DateTime(2026, 8, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000196m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000059m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000053125m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000012m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                    Aliases = new List<string> { "qwen/qwen3.8-27b:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "bytedance-seed/seed-2-1-turbo",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9305,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 8, 12),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3.5-flash-lite",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9300,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 7, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000003m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.00000015m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-3.5-flash-lite:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~deepseek/deepseek-pro-latest",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9295,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 9, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000132m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000396m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000044m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v4-pro-0813",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9290,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 12),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000132m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000396m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000044m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000066m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000198m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000022m),
                        },
                    },
                    Aliases = new List<string> { "deepseek/deepseek-v4-pro-0813:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta/muse-spark-1.3",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9285,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 9, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000425m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta/muse-spark-1.2",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9280,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000425m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.0025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta/muse-spark-1.1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9275,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 7, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000425m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.0025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~z-ai/glm-latest:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9270,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 8, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000014m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000044m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025998m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~z-ai/glm-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9265,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000014m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000044m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000026m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~openai/gpt-terra-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9260,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "thinkingmachines/inkling",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9255,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 7, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000027m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000405m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000017m),
                        },
                    },
                    Aliases = new List<string> { "thinkingmachines/inkling:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5.3-prime",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9250,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 9, 23),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000168m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000528m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000336m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5.3:tee",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9245,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000018m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000575m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000045m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "aion-labs/aion-3.5",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9240,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 9, 23),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000075m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-4.7",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9235,
                    ContextLimit = 500000,
                    Created = new DateTime(2026, 9, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000016m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000048m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                        },
                    },
                    Aliases = new List<string> { "x-ai/grok-4.7:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "sakana/fugu-max",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9230,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 9, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.007m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.8-max-0902",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9225,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 9, 3),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000115m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000345m),
                        },
                    },
                    Aliases = new List<string> { "qwen/qwen3.8-max-0902:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-4.6",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9220,
                    ContextLimit = 500000,
                    Created = new DateTime(2026, 8, 12),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000016m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000048m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                        },
                    },
                    Aliases = new List<string> { "x-ai/grok-4.6:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~x-ai/grok-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9215,
                    ContextLimit = 500000,
                    Created = new DateTime(2026, 7, 8),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-4.5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9210,
                    ContextLimit = 500000,
                    Created = new DateTime(2026, 7, 8),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "aion-labs/aion-3.0",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9205,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 7, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000075m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "xiaomi/mimo-v2.6-pro-ultraspeed",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9200,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 9, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000435m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000087m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000036m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6.1-sol",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9195,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 29),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6.1-sol:batch", "openai/gpt-6-1-sol" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6.1-sol-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9190,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 29),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6.1-sol-pro:batch", "openai/gpt-6-1-sol-pro" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-sonnet-5.5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9185,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 9, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-sonnet-5.5:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6-sol",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9180,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 22),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6-sol:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6-sol-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9175,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 22),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6-sol-pro:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~openai/gpt-sol-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9170,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3.8-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9165,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 9, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.000000825m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000015m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.00000075m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-3.8-flash:batch", "google/gemini-3-8-flash" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.8-max-prime",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9160,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 9, 23),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.6-terra",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9155,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 7, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.6-terra:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.6-terra-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9150,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 7, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.6-terra-pro:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "moonshotai/kimi-k3",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9145,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 7, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000192m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000159m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000182m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000228m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000114m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000228m),
                        },
                    },
                    Aliases = new List<string> { "moonshotai/kimi-k3:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-opus-5.5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9140,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 9, 22),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-opus-5.5:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-opus-5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9135,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 7, 24),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000003125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-opus-5:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "sakana/fugu-ultra-v2",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9130,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 9, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.6-sol",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9125,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 7, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000003125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.6-sol:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.6-sol-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9120,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 7, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000003125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.6-sol-pro:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~openai/gpt-astra-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9115,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6-astra",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9110,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6-astra:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-6-astra-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9105,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-6-astra-pro:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-fable-5.1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9100,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 9, 1),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-fable-5.1:batch" },
                },



                // Released between April 2026 and July 2026

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openrouter/fusion",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9095,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 6, 13),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openrouter/pareto-code",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9090,
                    ContextLimit = 2000000,
                    Created = new DateTime(2026, 4, 21),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-3-ultra-550b-a55b:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9085,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 6, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-3-nano-omni-30b-a3b-reasoning:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9080,
                    ContextLimit = 256000,
                    Created = new DateTime(2026, 4, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-4-26b-a4b-it:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9075,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 4, 3),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-4-26b-a4b-it:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9070,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 4, 3),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000032m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000117m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000000864m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-4-26b-a4b-it",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9065,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 4, 3),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000032878m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000120553m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000009225m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v4-flash",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9060,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 4, 24),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000009m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000018m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000018m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~anthropic/claude-haiku-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9055,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 4, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.6-35b-a3b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9050,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 4, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000012m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000009m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000108m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.6-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9045,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 4, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001875m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001125m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000234375m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001875m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "stepfun/step-3.7-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9040,
                    ContextLimit = 256000,
                    Created = new DateTime(2026, 5, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000115m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-3-ultra-550b-a55b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9035,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 6, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000006m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000036m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                        },
                    },
                    Aliases = new List<string> { "nvidia/nemotron-3-ultra-550b-a55b:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "minimax/minimax-m3",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9030,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 5, 31),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000006m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000224m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000088m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000448m),
                        },
                    },
                    Aliases = new List<string> { "minimax/minimax-m3:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.7-plus",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9025,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 6, 3),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000032m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000128m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000064m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000004m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000023m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000092m),
                        },
                    },
                    Aliases = new List<string> { "qwen/qwen3.7-plus:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "perceptron/perceptron-mk1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9020,
                    ContextLimit = 32768,
                    Created = new DateTime(2026, 5, 12),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.5-plus-20260420",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9015,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 4, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000018m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000375m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3.1-flash-lite",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    Default = AICapability.Audio2Text,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9010,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 5, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.00000025m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.000000125m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000125m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-3.1-flash-lite:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-4.3",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9005,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 4, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000016m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                        },
                    },
                    Aliases = new List<string> { "x-ai/grok-4.3:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v4-pro",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9000,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 4, 24),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000013m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000026m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.6-27b:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8995,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 4, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000031m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000304m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001178m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.6-27b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8990,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 4, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000032m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000032m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "moonshotai/kimi-k2.6",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8985,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 4, 20),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000065m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000341m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "moonshotai/kimi-k2.7-code",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8980,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 6, 12),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000063m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000035m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000095m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000019m),
                        },
                    },
                    Aliases = new List<string> { "moonshotai/kimi-k2.7-code:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.7-max",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8975,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 5, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001475m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000004425m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000295m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000184375m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~openai/gpt-mini-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8970,
                    ContextLimit = 400000,
                    Created = new DateTime(2026, 4, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000045m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5.2",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8965,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 6, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000065m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000052m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000055m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000322m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000989m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000109m),
                        },
                    },
                    Aliases = new List<string> { "z-ai/glm-5.2:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5.1:tee",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8960,
                    ContextLimit = 202752,
                    Created = new DateTime(2026, 4, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000195m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000062m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000312m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-sonnet-5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8955,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 6, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-sonnet-5:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~anthropic/claude-sonnet-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8950,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 4, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~google/gemini-flash-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8945,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 4, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3.5-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8940,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 5, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000009m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.000009m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000015m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000045m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.00000075m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000045m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-3.5-flash:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~moonshotai/kimi-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8935,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 4, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000192m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000159m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000182m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~anthropic/claude-opus-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8930,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 4, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-opus-4.8",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8925,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 5, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000003125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-opus-4.8:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-opus-4.7",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8920,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 4, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000003125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-opus-4.7:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~google/gemini-pro-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8915,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 4, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000375m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "sakana/fugu-ultra",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8910,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 6, 24),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-chat-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8905,
                    ContextLimit = 400000,
                    Created = new DateTime(2026, 5, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8900,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 4, 24),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.5:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3.1-flash-lite-image",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.ImageOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    Default = AICapability.Text2Image | AICapability.Image2Image | AICapability.Image2Text,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8895,
                    ContextLimit = 65536,
                    Created = new DateTime(2026, 6, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("image_output", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("image_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-3.1-flash-lite-image:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~anthropic/claude-fable-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8890,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 6, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.4-image-2",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.ImageOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8885,
                    ContextLimit = 272000,
                    Created = new DateTime(2026, 4, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("image_output", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-fable-5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8880,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 6, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-fable-5:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3.1-flash-image",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.ImageOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8875,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 6, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("image_output", AIPriceUnit.Token, 0.00006m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-3-1-flash-image" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3-pro-image",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.ImageOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8870,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 6, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000012m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("image_output", AIPriceUnit.Token, 0.00012m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.000012m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.5-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8865,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 4, 24),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00018m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00009m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.5-pro:batch" },
                },



                // Released between January 2026 and April 2026

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-4-31b-it:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8860,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 4, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/lyria-3-clip-preview",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8855,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 3, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("request", AIPriceUnit.Invocation, 0.04m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/lyria-3-pro-preview",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.JsonOutput,
                    Default = AICapability.Text2Audio,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8850,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 3, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("request", AIPriceUnit.Invocation, 0.08m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openrouter/free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8845,
                    ContextLimit = 200000,
                    Created = new DateTime(2026, 2, 1),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "rekaai/reka-edge",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8840,
                    ContextLimit = 16384,
                    Created = new DateTime(2026, 3, 20),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-4-31b-it",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8835,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 4, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000083m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000014m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000042m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000039m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000097m),
                        },
                    },
                    Aliases = new List<string> { "google/gemma-4-31b-it:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.5-flash-02-23",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8830,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 2, 25),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000065m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000026m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000008125m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-4-31b-it:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8825,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 4, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000095m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000029m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005605m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-3-super-120b-a12b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8820,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 3, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "bytedance-seed/seed-2.0-mini",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8815,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 2, 26),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-small-2603",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8810,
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
                    Aliases = new List<string> { "mistralai/mistral-small-2603:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-coder-next:tee",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8805,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 2, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000011m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000495m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-coder-next",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8800,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 2, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000012m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000007m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.5-35b-a3b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8795,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 2, 25),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000014m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "minimax/minimax-m2.5",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8790,
                    ContextLimit = 65536,
                    Created = new DateTime(2026, 2, 12),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.5-27b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8785,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 2, 25),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000195m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000156m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000027m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.5-plus-02-15",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8780,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 2, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000026m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000156m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000325m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "aion-labs/aion-2.0",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8775,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 2, 23),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000016m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "minimax/minimax-m2.7",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8770,
                    ContextLimit = 196608,
                    Created = new DateTime(2026, 3, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000018m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000042m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.5-27b:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8765,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 2, 25),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000225m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000188m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005625m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8760,
                    ContextLimit = 204800,
                    Created = new DateTime(2026, 2, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000192m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000012m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.6-plus",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8755,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 4, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000325m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000195m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000040625m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000325m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "bytedance-seed/seed-2.0-lite",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8750,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 3, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.5-122b-a10b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8745,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 2, 25),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000026m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000208m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-4.20",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8740,
                    ContextLimit = 2000000,
                    Created = new DateTime(2026, 3, 31),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-4.20-multi-agent",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8735,
                    ContextLimit = 2000000,
                    Created = new DateTime(2026, 3, 31),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.5-397b-a17b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8730,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 2, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000036m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.4-mini",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8725,
                    ContextLimit = 400000,
                    Created = new DateTime(2026, 3, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000045m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000375m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000225m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.4-mini:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "writer/palmyra-x5",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8720,
                    ContextLimit = 1040000,
                    Created = new DateTime(2026, 1, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.2-codex",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8715,
                    ContextLimit = 400000,
                    Created = new DateTime(2026, 1, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000175m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000014m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000175m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.4",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8710,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 3, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.4:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-sonnet-4.6",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8705,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 2, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000001875m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-sonnet-4.6:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3.1-pro-preview-customtools",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8700,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 2, 25),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000012m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000375m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.000012m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.000002m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3.1-pro-preview",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8695,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 2, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000012m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000375m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.000012m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.000002m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.000001m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-3.1-pro-preview:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-opus-4.6",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8690,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 2, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000003125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-opus-4.6:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.4-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8685,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 3, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00018m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00009m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.4-pro:batch" },
                },



                // Released between October 2025 and January 2026

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/ministral-3b-2512",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8680,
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
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/ministral-8b-2512",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8675,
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
                    Aliases = new List<string> { "mistralai/ministral-8b-2512:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/ministral-14b-2512",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8670,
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
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-oss-safeguard-20b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8665,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 10, 29),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000007m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000009m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-vl-30b-a3b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8660,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 10, 6),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-vl-30b-a3b-instruct:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8655,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 10, 6),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000017m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000065m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000085m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-4.6v",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8650,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 12, 8),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000009m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-large-2512",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8645,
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
                    Aliases = new List<string> { "mistralai/mistral-large-2512:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.1-codex-mini",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8640,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 11, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "amazon/nova-2-lite-v1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8635,
                    ContextLimit = 1000000,
                    Created = new DateTime(2025, 12, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000033m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000275m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "relace/relace-search",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8630,
                    ContextLimit = 256000,
                    Created = new DateTime(2025, 12, 8),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3-flash-preview",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8625,
                    ContextLimit = 1048576,
                    Created = new DateTime(2025, 12, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000005m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.00000025m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-3-flash-preview:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v3.2:tee",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8620,
                    ContextLimit = 163840,
                    Created = new DateTime(2025, 12, 1),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000142m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000047m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002982m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-haiku-4.5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8615,
                    ContextLimit = 200000,
                    Created = new DateTime(2025, 10, 15),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-haiku-4.5:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.1-codex-max",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8610,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 12, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.1-codex",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8605,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 11, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000013m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.2",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8600,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 12, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000175m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000014m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000175m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000875m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000007m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000875m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.2:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "perplexity/sonar-pro-search",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8595,
                    ContextLimit = 200000,
                    Created = new DateTime(2025, 10, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.018m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-opus-4.5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8590,
                    ContextLimit = 200000,
                    Created = new DateTime(2025, 11, 24),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000003125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-opus-4.5:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/voxtral-small-24b-2507",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8585,
                    ContextLimit = 32768,
                    Created = new DateTime(2025, 10, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.2-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8580,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 12, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000021m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000168m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000105m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000084m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.2-pro:batch" },
                },



                // Released between July 2025 and October 2025

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-oss-20b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8575,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 8, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000013m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000024m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000112m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000012m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-oss-20b:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "bytedance/ui-tars-1.5-7b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8570,
                    ContextLimit = 128000,
                    Created = new DateTime(2025, 7, 22),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-30b-a3b-instruct-2507:tee",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8565,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 7, 29),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000032m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-30b-a3b-instruct-2507",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8560,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 7, 29),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000032m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-oss-120b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8555,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 8, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000009m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000036m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000185m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000000296m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000136m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000148m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-oss-120b:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "cognitivecomputations/dolphin-mistral-24b-venice-edition",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8550,
                    ContextLimit = 128000,
                    Created = new DateTime(2025, 7, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000045m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "thedrummer/cydonia-24b-v4.1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8545,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 9, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-oss-120b:tee",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8540,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 8, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000012m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000042m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-235b-a22b-2507",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8535,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 7, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000009m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000055m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-coder-30b-a3b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8530,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 7, 31),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-chat-v3.1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8525,
                    ContextLimit = 163840,
                    Created = new DateTime(2025, 8, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000095m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000013m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-coder-flash",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8520,
                    ContextLimit = 1000000,
                    Created = new DateTime(2025, 9, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000195m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000975m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000039m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000024375m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-coder",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8515,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 7, 23),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-next-80b-a3b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8510,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 9, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000009m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000011m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000007m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-4.5-air",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8505,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 7, 25),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000011m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "morph/morph-v3-fast",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8500,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 7, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                        },
                    },
                    Aliases = new List<string> { "morph/morph-v3-fast:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "relace/relace-apply-3",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8495,
                    ContextLimit = 256000,
                    Created = new DateTime(2025, 9, 26),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000085m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000125m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-vl-235b-a22b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8490,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 9, 23),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000021m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000019m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "morph/morph-v3-large",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8485,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 7, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000009m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000019m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000045m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000095m),
                        },
                    },
                    Aliases = new List<string> { "morph/morph-v3-large:batch" },
                },



                // Released between April 2025 and July 2025

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta-llama/llama-guard-4-12b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8480,
                    ContextLimit = 163840,
                    Created = new DateTime(2025, 4, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000018m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000018m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-small-3.2-24b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8475,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 6, 20),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                        },
                    },
                    Aliases = new List<string> { "mistralai/mistral-small-3-2-24b-instruct" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-14b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8470,
                    ContextLimit = 40960,
                    Created = new DateTime(2025, 4, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000012m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000024m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-32b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8465,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 4, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000028m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta-llama/llama-4-scout",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8460,
                    ContextLimit = 327680,
                    Created = new DateTime(2025, 4, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4.1-nano",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8455,
                    ContextLimit = 1047576,
                    Created = new DateTime(2025, 4, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-4.1-nano:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-30b-a3b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8450,
                    ContextLimit = 40960,
                    Created = new DateTime(2025, 4, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000012m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta-llama/llama-4-maverick",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8445,
                    ContextLimit = 524288,
                    Created = new DateTime(2025, 4, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000035m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000017m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-r1-0528",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8440,
                    ContextLimit = 163840,
                    Created = new DateTime(2025, 5, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000215m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000035m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4.1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8435,
                    ContextLimit = 1047576,
                    Created = new DateTime(2025, 4, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-4.1:batch" },
                },



                // Released between January 2025 and April 2025

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-3-4b-it",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8430,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 3, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-small-24b-instruct-2501",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8425,
                    ContextLimit = 32768,
                    Created = new DateTime(2025, 1, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000008m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-3-12b-it",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8420,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 3, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "rekaai/reka-flash-3",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8415,
                    ContextLimit = 65536,
                    Created = new DateTime(2025, 3, 12),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-3-27b-it",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8410,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 3, 12),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000045m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-small-3.1-24b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8405,
                    ContextLimit = 128000,
                    Created = new DateTime(2025, 3, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000351m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000555m),
                        },
                    },
                    Aliases = new List<string> { "mistralai/mistral-small-3-1-24b-instruct" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen-plus",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8400,
                    ContextLimit = 1000000,
                    Created = new DateTime(2025, 2, 1),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000026m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000078m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000052m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000325m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "thedrummer/skyfall-36b-v2",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8395,
                    ContextLimit = 32768,
                    Created = new DateTime(2025, 3, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000055m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-chat-v3-0324",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8390,
                    ContextLimit = 163840,
                    Created = new DateTime(2025, 3, 24),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000011m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen2.5-vl-72b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8385,
                    ContextLimit = 128000,
                    Created = new DateTime(2025, 2, 1),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "perplexity/sonar",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8380,
                    ContextLimit = 127072,
                    Created = new DateTime(2025, 1, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "aion-labs/aion-rp-llama-3.1-8b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8375,
                    ContextLimit = 32768,
                    Created = new DateTime(2025, 2, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000016m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "perplexity/sonar-deep-research",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8370,
                    ContextLimit = 128000,
                    Created = new DateTime(2025, 3, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "perplexity/sonar-reasoning-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8365,
                    ContextLimit = 128000,
                    Created = new DateTime(2025, 3, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "cohere/command-a",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8360,
                    ContextLimit = 256000,
                    Created = new DateTime(2025, 3, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "perplexity/sonar-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8355,
                    ContextLimit = 200000,
                    Created = new DateTime(2025, 3, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                        },
                    },
                },



                // Released before January 2025 or unknown release date

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-nemo",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8350,
                    ContextLimit = 131072,
                    Created = new DateTime(2024, 7, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000029m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-nemo:tee",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8345,
                    ContextLimit = 131072,
                    Created = new DateTime(2024, 7, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "sao10k/l3-lunaris-8b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8340,
                    ContextLimit = 8192,
                    Created = new DateTime(2024, 8, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta-llama/llama-3.1-8b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8335,
                    ContextLimit = 131072,
                    Created = new DateTime(2024, 7, 23),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000008m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gryphe/mythomax-l2-13b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8330,
                    ContextLimit = 4096,
                    Created = new DateTime(2023, 7, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000011m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "amazon/nova-micro-v1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8325,
                    ContextLimit = 128000,
                    Created = new DateTime(2024, 12, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000035m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "cohere/command-r7b-12-2024",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8320,
                    ContextLimit = 128000,
                    Created = new DateTime(2024, 12, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000000375m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "amazon/nova-lite-v1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8315,
                    ContextLimit = 300000,
                    Created = new DateTime(2024, 12, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000024m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "thedrummer/unslopnemo-12b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8310,
                    ContextLimit = 1024000,
                    Created = new DateTime(2024, 11, 8),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen-2.5-72b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8305,
                    ContextLimit = 32768,
                    Created = new DateTime(2024, 9, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000036m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "cohere/command-r-08-2024",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8300,
                    ContextLimit = 128000,
                    Created = new DateTime(2024, 8, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4o-mini",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8295,
                    ContextLimit = 128000,
                    Created = new DateTime(2024, 7, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000003m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-4o-mini:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4o-mini-2024-07-18",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8290,
                    ContextLimit = 128000,
                    Created = new DateTime(2024, 7, 18),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-2-27b-it",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8285,
                    ContextLimit = 8192,
                    Created = new DateTime(2024, 7, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000065m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000065m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta-llama/llama-3.1-70b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8280,
                    ContextLimit = 131072,
                    Created = new DateTime(2024, 7, 23),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000072m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000072m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta-llama/llama-3.3-70b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8275,
                    ContextLimit = 131072,
                    Created = new DateTime(2024, 12, 6),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000059m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000079m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000295m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen-2.5-coder-32b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8270,
                    ContextLimit = 32768,
                    Created = new DateTime(2024, 11, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000066m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-chat",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8265,
                    ContextLimit = 163840,
                    Created = new DateTime(2024, 12, 26),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002574m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000010287m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "amazon/nova-pro-v1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8260,
                    ContextLimit = 300000,
                    Created = new DateTime(2024, 12, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000032m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4o-2024-11-20",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8255,
                    ContextLimit = 128000,
                    Created = new DateTime(2024, 11, 20),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000125m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "cohere/command-r-plus-08-2024",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8250,
                    ContextLimit = 128000,
                    Created = new DateTime(2024, 8, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4o-2024-08-06",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 8245,
                    ContextLimit = 128000,
                    Created = new DateTime(2024, 8, 6),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000125m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4o",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 8240,
                    ContextLimit = 128000,
                    Created = new DateTime(2024, 5, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000125m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-4o:batch" },
                },



                // Deprecated models

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "particle-ai/particle-1:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = 0,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 10, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/lingsante-3.1-air-vl",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -5,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 11, 26),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000012m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000036m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000024m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-3.2-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -10,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 11, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000009m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "scaledown/toolcall-fast:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -15,
                    ContextLimit = 100000,
                    Created = new DateTime(2026, 12, 15),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta/muse-ember-1.1:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -20,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 8),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "stealth/tinsel-alpha",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -25,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 12, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~google/gemini-hydrogen-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -30,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 11, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000015m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "upstage/solar-pro-4-contributor",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -35,
                    ContextLimit = 524288,
                    Created = new DateTime(2026, 11, 24),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000009m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000036m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000018m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "baidu/ernie-5.5-flash-preview:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -40,
                    ContextLimit = 1024000,
                    Created = new DateTime(2026, 11, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nex-agi/nex-n2.6",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -45,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 11, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000012m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000024m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-mythos-5.2",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -50,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 11, 9),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000010m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-mythos-5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -55,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 10, 29),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000625m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-mythos-5.1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -60,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 10, 29),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000625m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.6-cyber",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -65,
                    ContextLimit = 400000,
                    Created = new DateTime(2026, 10, 29),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000015625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "recursive/flint-v1.0:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -70,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 10, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "moondream/moondream3-preview",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -75,
                    ContextLimit = 32000,
                    Created = new DateTime(2026, 10, 15),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "moondream/moondream3.1-9b-a2b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -80,
                    ContextLimit = 32000,
                    Created = new DateTime(2026, 10, 15),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~unbiased/pareto-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -85,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 10, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000032m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "stepfun/step-5-preview",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -90,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 10, 8),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000027m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "upstage/solar-mini4",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -95,
                    ContextLimit = 524288,
                    Created = new DateTime(2026, 9, 23),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.8-2.4t-a95b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -100,
                    ContextLimit = 1000000,
                    Created = new DateTime(2026, 8, 12),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                        },
                    },
                    Aliases = new List<string> { "qwen/qwen3.8-2.4t-a95b:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3.7-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -105,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000015m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.00000075m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-3.7-flash:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3.6-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -110,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 7, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000015m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.00000075m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-3.6-flash:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "fireworks/ember-1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -115,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 9, 24),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-3.0-flash-vl",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -120,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 9, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000018m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000012m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nex-agi/nex-n2.5-mini",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -125,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 9, 8),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nex-agi/nex-n2.5-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -130,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 9, 8),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta/muse-spark-1.3-contributor",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -135,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 9, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.0025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tencent/hy4-preview",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -140,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000834m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002501m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000042m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta/muse-spark-1.2-contributor",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -145,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 8, 21),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.0025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "sakana/sakana-namazu",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -150,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 8, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000019m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.007m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-3.0-tiny",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -155,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 8, 6),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000045m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "thinkingmachines/inkling-small",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -160,
                    ContextLimit = 524288,
                    Created = new DateTime(2026, 7, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000045m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000036m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000096m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000008m),
                        },
                    },
                    Aliases = new List<string> { "thinkingmachines/inkling-small:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-3.0-flash",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -165,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 7, 23),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000021m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000063m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000042m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "moonshotai/kimi-k3:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -170,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 7, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000185m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000095m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000140045m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tencent/hy3",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -175,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 7, 6),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000132m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000528m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000033m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5.1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -180,
                    ContextLimit = 204800,
                    Created = new DateTime(2026, 4, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000119m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000374m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-medium-3-5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -185,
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
                    Aliases = new List<string> { "mistralai/mistral-medium-3-5:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-3.5-content-safety",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -190,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 6, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~moonshotai/kimi-latest:tee",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -195,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 4, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000185m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000095m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000140045m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.5-9b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -200,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 3, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000085m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000765m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000017m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000025m),
                        },
                    },
                    Aliases = new List<string> { "qwen/qwen3.5-9b:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-4.7-flash",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -205,
                    ContextLimit = 131072,
                    Created = new DateTime(2026, 1, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000000605m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.4-nano",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -210,
                    ContextLimit = 400000,
                    Created = new DateTime(2026, 3, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000625m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.4-nano:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "moonshotai/kimi-k2.5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -215,
                    ContextLimit = 262144,
                    Created = new DateTime(2026, 1, 27),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5v-turbo",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -220,
                    ContextLimit = 202752,
                    Created = new DateTime(2026, 4, 1),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000024m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-audio-mini",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -225,
                    ContextLimit = 128000,
                    Created = new DateTime(2026, 1, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000024m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("audio_output", AIPriceUnit.Token, 0.0000024m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.3-codex",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -230,
                    ContextLimit = 400000,
                    Created = new DateTime(2026, 2, 24),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000175m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000014m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000175m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-audio",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -235,
                    ContextLimit = 128000,
                    Created = new DateTime(2026, 1, 19),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000032m),
                            new AIPriceEntry("audio_output", AIPriceUnit.Token, 0.000064m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5-turbo",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -240,
                    ContextLimit = 202752,
                    Created = new DateTime(2026, 3, 15),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000024m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3.1-flash-lite-preview",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -245,
                    ContextLimit = 1048576,
                    Created = new DateTime(2026, 3, 3),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.00000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3.1-flash-image-preview",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.ImageOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -250,
                    ContextLimit = 65536,
                    Created = new DateTime(2026, 2, 26),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("image_output", AIPriceUnit.Token, 0.00006m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v3.2",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -255,
                    ContextLimit = 163840,
                    Created = new DateTime(2025, 12, 1),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000026m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000038m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000013m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-vl-8b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -260,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 10, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000012m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-4.7",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -265,
                    ContextLimit = 202752,
                    Created = new DateTime(2025, 12, 22),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000175m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000008m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -270,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 11, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000625m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5.1:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-2.5-flash-image",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.ImageOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -275,
                    ContextLimit = 32768,
                    Created = new DateTime(2025, 10, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("image_output", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000003m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-3-nano-30b-a3b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -280,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 12, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000024m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000012m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.2-chat",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -285,
                    ContextLimit = 128000,
                    Created = new DateTime(2025, 12, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000175m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000014m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000175m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/devstral-2512",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -290,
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
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openrouter/bodybuilder",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -295,
                    ContextLimit = 128000,
                    Created = new DateTime(2025, 12, 5),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-3-pro-image-preview",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.ImageOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -300,
                    ContextLimit = 65536,
                    Created = new DateTime(2025, 11, 20),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000012m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("image_output", AIPriceUnit.Token, 0.00012m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.000012m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "amazon/nova-premier-v1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -305,
                    ContextLimit = 1000000,
                    Created = new DateTime(2025, 10, 31),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000625m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5-image-mini",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.ImageOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -310,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 10, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("image_output", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5-image",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.ImageOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -315,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 10, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("image_output", AIPriceUnit.Token, 0.00004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -320,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 10, 6),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00012m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00006m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5-pro:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5-nano",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -325,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 8, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5-nano:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v3.2-exp",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -330,
                    ContextLimit = 163840,
                    Created = new DateTime(2025, 9, 29),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000027m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000041m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-2.5-flash-lite",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -335,
                    ContextLimit = 1048576,
                    Created = new DateTime(2025, 7, 22),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000001m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.035m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-2.5-flash-lite:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v3.1-terminus",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -340,
                    ContextLimit = 163840,
                    Created = new DateTime(2025, 9, 22),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000027m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000135m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-4.6",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -345,
                    ContextLimit = 202752,
                    Created = new DateTime(2025, 9, 30),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5-mini",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -350,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 8, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5-mini:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tngtech/deepseek-r1t2-chimera",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -355,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 7, 8),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002625m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -360,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 8, 7),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000625m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-sonnet-4.5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -365,
                    ContextLimit = 1000000,
                    Created = new DateTime(2025, 9, 29),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000001875m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-sonnet-4.5:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-opus-4.1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -370,
                    ContextLimit = 200000,
                    Created = new DateTime(2025, 8, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00001875m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000375m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000009375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "anthropic/claude-opus-4.1:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "moonshotai/kimi-k2-0905",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -375,
                    ContextLimit = 262144,
                    Created = new DateTime(2025, 9, 4),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nousresearch/hermes-4-405b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -380,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 8, 26),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-4.5v",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -385,
                    ContextLimit = 65536,
                    Created = new DateTime(2025, 8, 11),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000018m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000011m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/codestral-2508",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -390,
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
                    Aliases = new List<string> { "mistralai/codestral-2508:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-4.5",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -395,
                    ContextLimit = 131072,
                    Created = new DateTime(2025, 7, 25),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000022m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000011m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4.1-mini",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -400,
                    ContextLimit = 1047576,
                    Created = new DateTime(2025, 4, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000016m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-4.1-mini:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-2.5-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -405,
                    ContextLimit = 1048576,
                    Created = new DateTime(2025, 6, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000000833333333333333m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.0000003m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-2.5-flash:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-2.5-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -410,
                    ContextLimit = 1048576,
                    Created = new DateTime(2025, 6, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000375m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.00000125m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000625m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.000000625m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000000625m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                    Aliases = new List<string> { "google/gemini-2.5-pro:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/o3-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -415,
                    ContextLimit = 200000,
                    Created = new DateTime(2025, 6, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00008m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00004m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/o3-pro:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-2.5-pro-preview",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -420,
                    ContextLimit = 1048576,
                    Created = new DateTime(2025, 6, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000375m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                            new AIPriceEntry("image_input", AIPriceUnit.Item, 0.00000125m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/o3",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -425,
                    ContextLimit = 200000,
                    Created = new DateTime(2025, 4, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/o3:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-saba",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -430,
                    ContextLimit = 32768,
                    Created = new DateTime(2025, 2, 17),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "microsoft/phi-4",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -435,
                    ContextLimit = 16384,
                    Created = new DateTime(2025, 1, 10),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000007m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta-llama/llama-3.2-3b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -440,
                    ContextLimit = 131072,
                    Created = new DateTime(2024, 9, 25),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000033m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4o-2024-05-13",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -445,
                    ContextLimit = 128000,
                    Created = new DateTime(2024, 5, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-large-2407",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -450,
                    ContextLimit = 131072,
                    Created = new DateTime(2024, 11, 19),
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
                    Model = "anthracite-org/magnum-v4-72b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -455,
                    ContextLimit = 32768,
                    Created = new DateTime(2024, 10, 22),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "sao10k/l3.1-euryale-70b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -460,
                    ContextLimit = 131072,
                    Created = new DateTime(2024, 8, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000085m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000085m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mixtral-8x22b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -465,
                    ContextLimit = 65536,
                    Created = new DateTime(2024, 4, 17),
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
                    Model = "mistralai/mistral-large",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -470,
                    ContextLimit = 128000,
                    Created = new DateTime(2024, 2, 26),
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
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-3.5-turbo-0613",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -475,
                    ContextLimit = 4095,
                    Created = new DateTime(2024, 1, 25),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-3.5-turbo-16k",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -480,
                    ContextLimit = 16385,
                    Created = new DateTime(2023, 8, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mancer/weaver",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -485,
                    ContextLimit = 8000,
                    Created = new DateTime(2023, 8, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "undi95/remm-slerp-l2-13b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -490,
                    ContextLimit = 6144,
                    Created = new DateTime(2023, 7, 22),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -495,
                    ContextLimit = 8191,
                    Created = new DateTime(2023, 5, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "~openai/gpt-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -500,
                    ContextLimit = 1050000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "ai21/jamba-large-1.7",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -505,
                    ContextLimit = 256000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000008m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "aion-labs/aion-1.0",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -510,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000008m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "aion-labs/aion-1.0-mini",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -515,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000007m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "alfredpros/codellama-7b-instruct-solidity",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -520,
                    ContextLimit = 131072,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "alibaba/tongyi-deepresearch-30b-a3b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -525,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000009m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000045m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000009m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "allenai/olmo-3-32b-think",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -530,
                    ContextLimit = 65536,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "allenai/olmo-3.1-32b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -535,
                    ContextLimit = 65536,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "alpindale/goliath-120b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -540,
                    ContextLimit = 6144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-3-haiku",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -545,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-3.5-haiku",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -550,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000008m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-3.7-sonnet",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -555,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-3.7-sonnet:thinking",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -560,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-opus-4",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -565,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00001875m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000375m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000009375m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-opus-4.6-fast",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -570,
                    ContextLimit = 1000000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-opus-4.7-fast",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -575,
                    ContextLimit = 1000000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-opus-4.8-fast",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -580,
                    ContextLimit = 1000000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-opus-5-fast",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -585,
                    ContextLimit = 1000000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "anthropic/claude-sonnet-4",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -590,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000001875m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "apodex/apodex-1.1-mini:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -595,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "arcee-ai/coder-large",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -600,
                    ContextLimit = 32768,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "arcee-ai/maestro-reasoning",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -605,
                    ContextLimit = 131072,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "arcee-ai/spotlight",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -610,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000016m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "arcee-ai/trinity-large-preview",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -615,
                    ContextLimit = 131000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000045m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "arcee-ai/trinity-large-thinking",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -620,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "arcee-ai/trinity-mini",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -625,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000045m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "arcee-ai/virtuoso-large",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -630,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "baidu/ernie-4.5-21b-a3b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -635,
                    ContextLimit = 120000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000007m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000028m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "baidu/ernie-4.5-21b-a3b-thinking",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -640,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000007m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000028m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "baidu/ernie-4.5-300b-a47b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -645,
                    ContextLimit = 123000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000028m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000011m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "baidu/ernie-4.5-vl-28b-a3b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -650,
                    ContextLimit = 30000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000014m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000056m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "baidu/ernie-4.5-vl-424b-a47b",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -655,
                    ContextLimit = 123000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000042m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000125m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "baidu/qianfan-ocr-fast:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -660,
                    ContextLimit = 65536,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "bytedance-seed/seed-1.6",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -665,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "bytedance-seed/seed-1.6-flash",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -670,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000045m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "bytedance-seed/seed-2.0-code",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -675,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "cognitivecomputations/dolphin-mistral-24b-venice-edition:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -680,
                    ContextLimit = 32768,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "cohere/north-mini-code:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -685,
                    ContextLimit = 256000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepcogito/cogito-v2.1-671b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -690,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000125m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-r1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -695,
                    ContextLimit = 64000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000007m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-r1-distill-llama-70b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -700,
                    ContextLimit = 8192,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000008m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-r1-distill-qwen-32b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -705,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000029m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000029m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "deepseek/deepseek-v3.2-speciale",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -710,
                    ContextLimit = 163840,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "dots-studio/dots-3-note-preview:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -715,
                    ContextLimit = 512000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "essentialai/rnj-1-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -720,
                    ContextLimit = 32768,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-2.0-flash-001",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -725,
                    ContextLimit = 1000000,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-2.0-flash-lite-001",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -730,
                    ContextLimit = 1048576,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-2.5-flash-lite-preview-09-2025",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -735,
                    ContextLimit = 1048576,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000008333333333333334m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemini-2.5-pro-preview-05-06",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -740,
                    ContextLimit = 1048576,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("image_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("audio_cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000375m),
                            new AIPriceEntry("internal_reasoning", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-3-12b-it:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -745,
                    ContextLimit = 32768,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-3-27b-it:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -750,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-3-4b-it:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -755,
                    ContextLimit = 32768,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-3n-e2b-it:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -760,
                    ContextLimit = 8192,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-3n-e4b-it",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -765,
                    ContextLimit = 32768,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "google/gemma-3n-e4b-it:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -770,
                    ContextLimit = 8192,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "ibm-granite/granite-4.0-h-micro",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -775,
                    ContextLimit = 131000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000017m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000112m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "ibm-granite/granite-4.1-8b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -780,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inception/mercury-2",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -785,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inception/mercury-2.5",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -790,
                    ContextLimit = 260000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inception/mercury-2.5-preview",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -795,
                    ContextLimit = 260000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inception/mercury-3",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -800,
                    ContextLimit = 1000000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000035m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-2.6-1t",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -805,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000625m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-2.6-1t:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -810,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-2.6-flash",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -815,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-3.0-flash-fin",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -820,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000042m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000001232m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000084m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-3.0-flash-fin:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -825,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-3.0-flash-sante",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -830,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000042m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000001232m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000084m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-3.0-flash-sante:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -835,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-3.0-flash-vl:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -840,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-3.0-flash:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -845,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ling-3.2-flash:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -850,
                    ContextLimit = 1048576,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ring-2.6-1t",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -855,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000625m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inclusionai/ring-2.6-1t:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -860,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inflection/inflection-3-pi",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -865,
                    ContextLimit = 8000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "inflection/inflection-3-productivity",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -870,
                    ContextLimit = 8000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "kwaipilot/kat-coder-air-v2.5",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -875,
                    ContextLimit = 256000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "kwaipilot/kat-coder-pro-v2",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -880,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "kwaipilot/kat-coder-pro-v2.5",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -885,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000074m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000296m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "liquid/lfm-2-24b-a2b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -890,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000012m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "liquid/lfm-2.5-1.2b-instruct:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -895,
                    ContextLimit = 32768,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "liquid/lfm-2.5-1.2b-thinking:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -900,
                    ContextLimit = 32768,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "liquid/lfm-2.5-2.6b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -905,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000035m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "liquid/lfm-2.5-2.6b:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -910,
                    ContextLimit = 65536,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meituan/longcat-2.0",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -915,
                    ContextLimit = 1048756,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta-llama/llama-3-70b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -920,
                    ContextLimit = 8192,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000051m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000074m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta-llama/llama-3-8b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -925,
                    ContextLimit = 8192,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000014m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta-llama/llama-3.2-11b-vision-instruct",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -930,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000345m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000345m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta-llama/llama-3.2-1b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -935,
                    ContextLimit = 60000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000027m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000201m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta-llama/llama-3.2-3b-instruct:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -940,
                    ContextLimit = 131072,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta-llama/llama-3.3-70b-instruct:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -945,
                    ContextLimit = 131072,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "meta-llama/llama-guard-3-8b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -950,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000048m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "microsoft/phi-4-mini-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -955,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000035m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000008m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "microsoft/wizardlm-2-8x22b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -960,
                    ContextLimit = 65535,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000062m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000062m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "minimax/minimax-01",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -965,
                    ContextLimit = 1000192,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000011m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "minimax/minimax-m1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -970,
                    ContextLimit = 1000000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000055m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000022m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "minimax/minimax-m2",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -975,
                    ContextLimit = 204800,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000255m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000102m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "minimax/minimax-m2-her",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -980,
                    ContextLimit = 65536,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "minimax/minimax-m2.1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -985,
                    ContextLimit = 204800,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "minimax/minimax-m2.5:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -990,
                    ContextLimit = 196608,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "minimax/minimax-m2.7:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -995,
                    ContextLimit = 196608,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "minimax/minimax-m3:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1000,
                    ContextLimit = 1048576,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/devstral-medium",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1005,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/devstral-small",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1010,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/ministral-8b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1015,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000075m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-7b-instruct-v0.1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1020,
                    ContextLimit = 2824,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-large-2411",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1025,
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
                    Model = "mistralai/mistral-medium-3",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1030,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000044m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000022m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000044m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mistral-medium-3.1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1035,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000044m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000022m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000044m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000002m),
                        },
                    },
                    Aliases = new List<string> { "mistralai/mistral-medium-3.1:batch", "mistralai/mistral-medium-3-1" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/mixtral-8x7b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1040,
                    ContextLimit = 32768,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "mistralai/pixtral-large-2411",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1045,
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
                    Model = "moonshotai/kimi-k2",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1050,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000057m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000023m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "moonshotai/kimi-k2-thinking",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1055,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nex-agi/deepseek-v3.1-nex-n1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1060,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000135m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nex-agi/nex-n2-mini",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1065,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nex-agi/nex-n2-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1070,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nex-agi/nex-n2-pro:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1075,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nex-agi/nex-n2.5-mini:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1080,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nex-agi/nex-n2.5-pro:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1085,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nousresearch/hermes-2-pro-llama-3-8b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1090,
                    ContextLimit = 8192,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000014m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000014m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nousresearch/hermes-3-llama-3.1-405b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1095,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nousresearch/hermes-3-llama-3.1-405b:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1100,
                    ContextLimit = 131072,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nousresearch/hermes-3-llama-3.1-70b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1105,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000007m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000007m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nousresearch/hermes-4-70b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1110,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000013m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/llama-3.3-nemotron-super-49b-v1.5",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1115,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-3-nano-30b-a3b:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1120,
                    ContextLimit = 256000,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-3-super-120b-a12b:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1125,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-3.5-content-safety:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1130,
                    ContextLimit = 128000,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-nano-12b-v2-vl:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1135,
                    ContextLimit = 128000,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-nano-9b-v2",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1140,
                    ContextLimit = 131072,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "nvidia/nemotron-nano-9b-v2:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1145,
                    ContextLimit = 128000,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-3.5-turbo",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1150,
                    ContextLimit = 16385,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000015m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000075m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-3.5-turbo:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-3.5-turbo-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1155,
                    ContextLimit = 4095,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4-0314",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1160,
                    ContextLimit = 8191,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4-1106-preview",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1165,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4-turbo",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1170,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00003m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-4-turbo:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4-turbo-preview",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1175,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4o-audio-preview",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1180,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("audio_input", AIPriceUnit.Token, 0.00004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4o-mini-search-preview",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1185,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.0275m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-4o-search-preview",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1190,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.035m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5-chat",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1195,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5-codex",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1200,
                    ContextLimit = 400000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000625m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000625m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/gpt-5-codex:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.1-chat",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1205,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-5.3-chat",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1210,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000175m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000014m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000175m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-oss-120b:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1215,
                    ContextLimit = 131072,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/gpt-oss-20b:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1220,
                    ContextLimit = 131072,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/o1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1225,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/o1:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/o1-pro",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1230,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0006m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000075m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0003m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/o1-pro:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/o3-deep-research",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1235,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/o3-mini",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1240,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000011m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000044m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000055m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000055m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000022m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000275m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/o3-mini:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/o3-mini-high",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1245,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000011m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000044m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000055m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000055m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000022m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000275m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/o3-mini-high:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/o4-mini",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1250,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000011m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000044m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000275m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000055m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000022m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/o4-mini:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/o4-mini-deep-research",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1255,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000008m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openai/o4-mini-high",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1260,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000011m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000044m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000275m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000055m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000022m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001375m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "openai/o4-mini-high:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "openrouter/owl-alpha",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1265,
                    ContextLimit = 1048756,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "poolside/laguna-m.1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1270,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "poolside/laguna-m.1:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1275,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "poolside/laguna-s-2.1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1280,
                    ContextLimit = 1048576,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000009m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000018m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000009m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "poolside/laguna-s-2.1:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1285,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "poolside/laguna-xs-2.1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1290,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000006m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000012m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "poolside/laguna-xs-2.1:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1295,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "poolside/laguna-xs.2",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1300,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "poolside/laguna-xs.2:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1305,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "prime-intellect/intellect-3",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1310,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000011m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen-2.5-7b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1315,
                    ContextLimit = 32768,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen-max",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1320,
                    ContextLimit = 32768,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000104m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000416m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000208m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen-plus-2025-07-28",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1325,
                    ContextLimit = 1000000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000026m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000078m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000325m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen-plus-2025-07-28:thinking",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1330,
                    ContextLimit = 1000000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000026m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000078m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen-turbo",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1335,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000000325m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000013m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000065m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen-vl-max",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1340,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000052m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000208m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen-vl-plus",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1345,
                    ContextLimit = 32768,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-235b-a22b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1350,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000455m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000182m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-235b-a22b-thinking-2507",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1355,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000045m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000035m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-30b-a3b-thinking-2507",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1360,
                    ContextLimit = 81920,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000024m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000008m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-8b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1365,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000117m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000455m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-coder-plus",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1370,
                    ContextLimit = 1000000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000065m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000325m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000013m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000008125m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-coder:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1375,
                    ContextLimit = 1048576,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-max",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1380,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000078m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000039m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000156m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000000975m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-max-thinking",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1385,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000078m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000039m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-next-80b-a3b-instruct:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1390,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-next-80b-a3b-thinking",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1395,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-vl-235b-a22b-thinking",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1400,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000004m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-vl-30b-a3b-thinking",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1405,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000029m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-vl-32b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1410,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000000104m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000000416m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3-vl-8b-thinking",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1415,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000018m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000021m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.6-max-preview",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1420,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001027m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006162m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000128375m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.8-27b:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1425,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "qwen/qwen3.8-max",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1430,
                    ContextLimit = 1000000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.0000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "sao10k/l3-euryale-70b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1435,
                    ContextLimit = 8192,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000148m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000148m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "sao10k/l3.1-70b-hanami-x1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1440,
                    ContextLimit = 16000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "sao10k/l3.3-euryale-70b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1445,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000065m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000075m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "stealth/ox-alpha",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1450,
                    ContextLimit = 1048576,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "stealth/space-bunny-alpha",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1455,
                    ContextLimit = 1000000,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "stepfun/step-3.5-flash",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1460,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "switchpoint/router",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1465,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000085m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000034m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tencent/hunyuan-a13b-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1470,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000014m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00000057m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tencent/hy3-preview",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1475,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000018m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tencent/hy3:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1480,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "thedrummer/rocinante-12b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1485,
                    ContextLimit = 65536,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "thinkingmachines/inkling-2-small:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1490,
                    ContextLimit = 1048576,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "thinkingmachines/inkling-small:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1495,
                    ContextLimit = 1048576,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "thinkingmachines/inkling:free",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1500,
                    ContextLimit = 1048576,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "unbiased/pareto",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1505,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "unbiased/pareto-26.10",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1510,
                    ContextLimit = 1048576,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000032m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "unbiased/pareto-26.10-preview",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1515,
                    ContextLimit = 1048576,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000008m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000032m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000003m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "unbiased/pareto-26.9",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1520,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000025m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "upstage/solar-pro-3",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1525,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000015m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000015m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-3",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1530,
                    ContextLimit = 131072,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-3-beta",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1535,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000012m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000012m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-3-mini",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1540,
                    ContextLimit = 131072,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000006m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-3-mini-beta",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1545,
                    ContextLimit = 1000000,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-4",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1550,
                    ContextLimit = 256000,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-4-fast",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1555,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-4.1-fast",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1560,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-build-0.1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1565,
                    ContextLimit = 256000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.005m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "x-ai/grok-code-fast-1",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1570,
                    ContextLimit = 65536,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "xiaomi/mimo-v2-flash",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1575,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "xiaomi/mimo-v2-omni",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1580,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000008m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "xiaomi/mimo-v2-pro",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1585,
                    ContextLimit = 1048576,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000003m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "xiaomi/mimo-v2.5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1590,
                    ContextLimit = 1000000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000008m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "xiaomi/mimo-v2.5-pro",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1595,
                    ContextLimit = 262144,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000048m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000018m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000096m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "xingchen-agi/xing4.0-29b-a4b:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1600,
                    ContextLimit = 262144,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-4-32b",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1605,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000001m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-4.5-air:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1610,
                    ContextLimit = 131072,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "z-ai/glm-5.2:free",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -1615,
                    ContextLimit = 32768,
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
                var request = new AIRequestCall
                {
                    Endpoint = "/models",
                };

                var response = await this.openRouterProvider.Call(request).ConfigureAwait(false);

                Logger.For<OpenRouterProviderModels>().Trace("[OpenRouterProviderModels] RetrieveApiModels response received: " + (response != null));

                if (response == null)
                {
                    return new List<string>();
                }

                var raw = (response as AIReturn)?.Raw;
                if (raw == null)
                {
                    return new List<string>();
                }

                var data = raw["data"] as JArray;
                if (data == null)
                {
                    return new List<string>();
                }

                var models = new List<string>();
                foreach (var item in data.OfType<JObject>())
                {
                    var id = item["id"]?.ToString();
                    if (string.IsNullOrWhiteSpace(id))
                    {
                        continue;
                    }

                    // :batch catalog variants are pricing/capability descriptors,
                    // not request model IDs — the Batch API takes the base slug and
                    // resolves the variant itself, so offering the suffixed id only
                    // produces guaranteed model_not_found errors. The base entry
                    // always exists as its own catalog row; batch capability is
                    // already flagged on it in the seeded registry via Aliases +
                    // SupportsBatch. (:free variants stay: they are valid request ids.)
                    if (id.EndsWith(":batch", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    models.Add(id);
                }

                return models
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(m => m, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
            catch
            {
                return new List<string>();
            }
        }
    }
}
