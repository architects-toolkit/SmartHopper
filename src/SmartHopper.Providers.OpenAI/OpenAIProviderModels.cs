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
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using SmartHopper.ProviderSdk.AICall.Core.Requests;
using SmartHopper.ProviderSdk.AICall.Core.Returns;
using SmartHopper.ProviderSdk.AIModels;
using SmartHopper.ProviderSdk.AIProviders;

namespace SmartHopper.Providers.OpenAI
{
    /// <summary>
    /// OpenAI provider-specific model management implementation.
    /// </summary>
    public class OpenAIProviderModels : AIProviderModels
    {
        private readonly OpenAIProvider openAIProvider;

        /// <summary>
        /// Initializes a new instance of the <see cref="OpenAIProviderModels"/> class.
        /// </summary>
        /// <param name="provider">The OpenAI provider instance.</param>
        public OpenAIProviderModels(OpenAIProvider provider)
            : base(provider)
        {
            this.openAIProvider = provider;
        }

        /// <inheritdoc/>
        public override Task<List<AIModelCapabilities>> RetrieveModels()
        {
            var provider = this.openAIProvider.Name.ToLowerInvariant();

            var models = new List<AIModelCapabilities>
            {
                // Released between September 2026 and December 2026

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-6.1-sol",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = true,
                    Rank = 10000,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 27),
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
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000010m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "gpt-6.1-sol:batch", "gpt-6-1-sol" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-6.1-terra",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9995,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 10, 13),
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
                    Aliases = new List<string> { "gpt-6.1-terra:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-6.2-sol",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9990,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 11, 2),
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
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000010m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "gpt-6.2-sol:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-6.3-astra",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9985,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 12, 6),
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
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000040m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000020m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000020m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "gpt-6.3-astra:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-6.2-astra",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9980,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 10, 31),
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
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000040m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000020m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000020m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "gpt-6.2-astra:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-live-1.2",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.VideoInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    Verified = false,
                    Rank = 9975,
                    Created = new DateTime(2026, 12, 15),
                    DiscouragedForTools = new List<string> { "*" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-6.3-astra-healthcare",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9970,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 12, 5),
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
                    Model = "gpt-6-luna-healthcare",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9965,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 11, 19),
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
                    Model = "gpt-6.1-terra-healthcare",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9960,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 11, 19),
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
                    Model = "gpt-live-1.1",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.AudioOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Rank = 9955,
                    Created = new DateTime(2026, 11, 18),
                    DiscouragedForTools = new List<string> { "*" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-6.2-sol-healthcare",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9950,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 11, 2),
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
                    Model = "gpt-6.2-astra-healthcare",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9945,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 10, 31),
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
                    Model = "gpt-image-2.6-flare",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.ImageOutput,
                    Default = AICapability.Text2Image | AICapability.Image2Image,
                    SupportsStreaming = true,
                    Verified = false,
                    Rank = 9940,
                    Created = new DateTime(2026, 10, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000125m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-image-2.6-sunburst",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.ImageOutput,
                    Default = AICapability.Text2Image | AICapability.Image2Image,
                    SupportsStreaming = true,
                    Verified = false,
                    Rank = 9935,
                    Created = new DateTime(2026, 10, 28),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000125m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-6.1-sol-healthcare",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9930,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 10, 26),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-6-astra-healthcare",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = false,
                    Verified = false,
                    Rank = 9925,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 10, 16),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000001m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },



                // Released between June 2026 and September 2026

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-6-luna",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    Default = AICapability.Text2Text | AICapability.ToolChat | AICapability.ReasoningChat | AICapability.ToolReasoningChat | AICapability.Text2Json | AICapability.Image2Text,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = true,
                    Rank = 9920,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 14),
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
                    Aliases = new List<string> { "gpt-6-luna:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-6-sol",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9915,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 9, 14),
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
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000010m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000010m),
                            new AIPriceEntry("cache_write", AIPriceUnit.Token, 0.00000125m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "gpt-6-sol:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-6-astra",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9910,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 8, 27),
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
                    Aliases = new List<string> { "gpt-6-astra:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-image-2.5-flare-2026-09-08",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.ImageOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Rank = 9905,
                    Created = new DateTime(2026, 9, 8),
                    Aliases = new List<string> { "gpt-image-2.5-flare", "gpt-image-2-5-flare", "gpt-image-2.5-flare-latest", "gpt-image-2-5-flare-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-image-2.5-sunburst-2026-09-08",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.ImageOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Rank = 9900,
                    Created = new DateTime(2026, 9, 8),
                    Aliases = new List<string> { "gpt-image-2.5-sunburst", "gpt-image-2-5-sunburst", "gpt-image-2.5-sunburst-latest", "gpt-image-2-5-sunburst-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-live-transcribe",
                    Capabilities = AICapability.SpeechInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Rank = 9895,
                    Created = new DateTime(2026, 7, 27),
                    DiscouragedForTools = new List<string> { "*" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-transcribe",
                    Capabilities = AICapability.SpeechInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Rank = 9890,
                    ContextLimit = 16000,
                    Created = new DateTime(2026, 7, 27),
                },



                // Released between March 2026 and June 2026

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.6-luna",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9885,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 6, 23),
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
                    Aliases = new List<string> { "gpt-5.6-luna:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.6-terra",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9880,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 6, 23),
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
                    Aliases = new List<string> { "gpt-5.6-terra:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.6-sol",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9875,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 6, 23),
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
                    Aliases = new List<string> { "gpt-5.6-sol:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.5-2026-04-23",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9870,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 4, 22),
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
                    Aliases = new List<string> { "gpt-5.5", "gpt-5-5", "gpt-5.5-latest", "gpt-5-5-latest", "gpt-5.5-2026-04-23:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.5-pro-2026-04-23",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9865,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 4, 22),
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
                    Aliases = new List<string> { "gpt-5.5-pro", "gpt-5-5-pro", "gpt-5.5-pro-latest", "gpt-5-5-pro-latest", "gpt-5.5-pro-2026-04-23:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "chat-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    Verified = false,
                    Rank = 9860,
                    ContextLimit = 128000,
                    Created = new DateTime(2026, 5, 2),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00003m),
                        },
                    },
                    Aliases = new List<string> { "chat" },
                },



                // Released between December 2025 and March 2026

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.4-mini-2026-03-17",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9855,
                    ContextLimit = 400000,
                    Created = new DateTime(2026, 3, 14),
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
                    Aliases = new List<string> { "gpt-5.4-mini", "gpt-5-4-mini", "gpt-5.4-mini-latest", "gpt-5-4-mini-latest", "gpt-5.4-mini-2026-03-17:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.4-2026-03-05",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9850,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 3, 4),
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
                    Aliases = new List<string> { "gpt-5.4", "gpt-5-4", "gpt-5.4-latest", "gpt-5-4-latest", "gpt-5.4-2026-03-05:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.4-pro-2026-03-05",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9845,
                    ContextLimit = 1050000,
                    Created = new DateTime(2026, 3, 4),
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
                    Aliases = new List<string> { "gpt-5.4-pro", "gpt-5-4-pro", "gpt-5.4-pro-latest", "gpt-5-4-pro-latest", "gpt-5.4-pro-2026-03-05:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-audio-1.5",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.FunctionCalling,
                    SupportsStreaming = false,
                    Verified = false,
                    Rank = 9840,
                    ContextLimit = 128000,
                    Created = new DateTime(2026, 2, 20),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00001m),
                        },
                    },
                },



                // Released between September 2025 and December 2025

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.2-2025-12-11",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9835,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 12, 9),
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
                    Aliases = new List<string> { "gpt-5.2", "gpt-5.2-latest", "gpt-5.2-2025-12-11:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.2-pro-2025-12-11",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Rank = 9830,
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
                    Aliases = new List<string> { "gpt-5.2-pro", "gpt-5.2-pro-latest", "gpt-5.2-pro-2025-12-11:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5-search-api-2025-10-14",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Rank = 9825,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 10, 9),
                    Aliases = new List<string> { "gpt-5-search-api", "gpt-5-search-api-latest" },
                },



                // Released before December 2024 or unknown release date

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "omni-moderation-2024-09-26",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput,
                    SupportsStreaming = false,
                    Verified = false,
                    Rank = 9820,
                    Created = new DateTime(2024, 11, 27),
                    Aliases = new List<string> { "omni-moderation-latest", "omni-moderation" },
                    DiscouragedForTools = new List<string> { "*" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "text-embedding-3-large",
                    Capabilities = AICapability.TextInput | AICapability.EmbedOutput,
                    Default = AICapability.EmbedOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Rank = 9815,
                    Created = new DateTime(2024, 1, 22),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "text-embedding-3-small",
                    Capabilities = AICapability.TextInput | AICapability.EmbedOutput,
                    Default = AICapability.EmbedOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Rank = 9810,
                    Created = new DateTime(2024, 1, 22),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tts-1-1106",
                    Capabilities = AICapability.TextInput | AICapability.SpeechOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Rank = 9805,
                    ContextLimit = 2000,
                    Created = new DateTime(2023, 11, 3),
                    Aliases = new List<string> { "tts-1.1106", "tts-1-1106-latest", "tts-1.1106-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tts-1-hd-1106",
                    Capabilities = AICapability.TextInput | AICapability.SpeechOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Rank = 9800,
                    ContextLimit = 2000,
                    Created = new DateTime(2023, 11, 3),
                },



                // Deprecated models

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-live-1",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = 0,
                    Created = new DateTime(2026, 9, 8),
                    DiscouragedForTools = new List<string> { "*" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-image-2-2026-04-21",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.ImageOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -5,
                    Created = new DateTime(2026, 4, 17),
                    Aliases = new List<string> { "gpt-image-2", "gpt-image-2-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.4-nano-2026-03-17",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -10,
                    ContextLimit = 400000,
                    Created = new DateTime(2026, 3, 14),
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
                    Aliases = new List<string> { "gpt-5.4-nano", "gpt-5-4-nano", "gpt-5.4-nano-latest", "gpt-5-4-nano-latest", "gpt-5.4-nano-2026-03-17:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.3-codex",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -15,
                    ContextLimit = 400000,
                    Created = new DateTime(2026, 2, 8),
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
                    Model = "gpt-5.2-codex",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -20,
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
                    Model = "gpt-5.1-codex-mini",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -25,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 11, 13),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000025m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-audio-mini-2025-12-15",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    Default = AICapability.Audio2Text,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -30,
                    ContextLimit = 128000,
                    Created = new DateTime(2025, 12, 15),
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
                    Aliases = new List<string> { "gpt-audio-mini", "gpt-audio-mini-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.1-codex-max",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -35,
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
                    Model = "gpt-5.1-codex",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -40,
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
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.1-2025-11-13",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -45,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 11, 10),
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
                    Aliases = new List<string> { "gpt-5.1", "gpt-5.1-latest", "gpt-5.1-2025-11-13:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4o-mini-transcribe-2025-03-20",
                    Capabilities = AICapability.SpeechInput | AICapability.TextOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -50,
                    ContextLimit = 16000,
                    Created = new DateTime(2025, 12, 13),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4o-mini-transcribe-2025-12-15",
                    Capabilities = AICapability.SpeechInput | AICapability.TextOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -55,
                    ContextLimit = 16000,
                    Created = new DateTime(2025, 12, 13),
                    Aliases = new List<string> { "gpt-4o-mini-transcribe", "gpt-4o-mini-transcribe-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4o-mini-tts-2025-03-20",
                    Capabilities = AICapability.TextInput | AICapability.SpeechOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -60,
                    ContextLimit = 2000,
                    Created = new DateTime(2025, 12, 13),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4o-mini-tts-2025-12-15",
                    Capabilities = AICapability.TextInput | AICapability.SpeechOutput,
                    Default = AICapability.Text2Speech,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -65,
                    ContextLimit = 2000,
                    Created = new DateTime(2025, 12, 13),
                    Aliases = new List<string> { "gpt-4o-mini-tts", "gpt-4o-mini-tts-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5-pro-2025-10-06",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -70,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 10, 3),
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
                    Aliases = new List<string> { "gpt-5-pro", "gpt-5-pro-latest", "gpt-5-pro-2025-10-06:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5-mini-2025-08-07",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = true,
                    Deprecated = true,
                    Rank = -75,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 8, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000025m),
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
                    Aliases = new List<string> { "gpt-5-mini", "gpt-5-mini-latest", "gpt-5-mini-2025-08-07:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5-nano-2025-08-07",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -80,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 8, 5),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000005m),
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
                    Aliases = new List<string> { "gpt-5-nano", "gpt-5-nano-latest", "gpt-5-nano-2025-08-07:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5-2025-08-07",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -85,
                    ContextLimit = 400000,
                    Created = new DateTime(2025, 8, 1),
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
                    Aliases = new List<string> { "gpt-5", "gpt-5-latest", "gpt-5-2025-08-07:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-audio-2025-08-28",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -90,
                    ContextLimit = 128000,
                    Created = new DateTime(2025, 8, 27),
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
                    Aliases = new List<string> { "gpt-audio", "gpt-audio-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4.1-nano-2025-04-14",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -95,
                    ContextLimit = 1047576,
                    Created = new DateTime(2025, 4, 14),
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000004m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000025m),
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
                    Aliases = new List<string> { "gpt-4.1-nano", "gpt-4.1-nano-latest", "gpt-4.1-nano-2025-04-14:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4.1-mini-2025-04-14",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -100,
                    ContextLimit = 1047576,
                    Created = new DateTime(2025, 4, 10),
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
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000005m),
                            new AIPriceEntry("tool:web_search", AIPriceUnit.Invocation, 0.01m),
                        },
                    },
                    Aliases = new List<string> { "gpt-4.1-mini", "gpt-4.1-mini-latest", "gpt-4.1-mini-2025-04-14:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4.1-2025-04-14",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -105,
                    ContextLimit = 1047576,
                    Created = new DateTime(2025, 4, 10),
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
                    Aliases = new List<string> { "gpt-4.1", "gpt-4.1-latest", "gpt-4.1-2025-04-14:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4o-transcribe-diarize",
                    Capabilities = AICapability.SpeechInput | AICapability.TextOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -110,
                    ContextLimit = 16000,
                    Created = new DateTime(2025, 6, 24),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "o3-pro-2025-06-10",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -115,
                    ContextLimit = 200000,
                    Created = new DateTime(2025, 6, 5),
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
                    Aliases = new List<string> { "o3-pro", "o3-pro-latest", "o3-pro-2025-06-10:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "o3-2025-04-16",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -120,
                    ContextLimit = 200000,
                    Created = new DateTime(2025, 4, 8),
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
                    Aliases = new List<string> { "o3", "o3-latest", "o3-2025-04-16:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4o-2024-11-20",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -125,
                    ContextLimit = 128000,
                    Created = new DateTime(2025, 2, 12),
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
                    Model = "gpt-4o-transcribe",
                    Capabilities = AICapability.SpeechInput | AICapability.TextOutput,
                    Default = AICapability.Speech2Text,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -130,
                    ContextLimit = 16000,
                    Created = new DateTime(2025, 3, 15),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "dall-e-3",
                    Capabilities = AICapability.TextInput | AICapability.ImageOutput,
                    SupportsStreaming = false,
                    Verified = true,
                    Deprecated = true,
                    Rank = -135,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4o-mini-2024-07-18",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.JsonOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -140,
                    ContextLimit = 128000,
                    Created = new DateTime(2024, 7, 16),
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
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.0000000375m),
                        },
                    },
                    Aliases = new List<string> { "gpt-4o-mini", "gpt-4o-mini-latest", "gpt-4o-mini-2024-07-18:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4o-2024-08-06",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -145,
                    ContextLimit = 128000,
                    Created = new DateTime(2024, 8, 4),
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
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000625m),
                        },
                    },
                    Aliases = new List<string> { "gpt-4o-latest", "gpt-4o", "gpt-4o-2024-08-06:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4o-2024-05-13",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -150,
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
                    BatchPricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000025m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.0000075m),
                        },
                    },
                    Aliases = new List<string> { "gpt-4o-2024-05-13:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "tts-1-hd",
                    Capabilities = AICapability.TextInput | AICapability.SpeechOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -155,
                    ContextLimit = 2000,
                    Created = new DateTime(2023, 11, 3),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-3.5-turbo-16k",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -160,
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
                    Model = "gpt-4",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -165,
                    ContextLimit = 8192,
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
                    Model = "tts-1",
                    Capabilities = AICapability.TextInput | AICapability.SpeechOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -170,
                    ContextLimit = 2000,
                    Created = new DateTime(2023, 4, 19),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "whisper-1",
                    Capabilities = AICapability.SpeechInput | AICapability.TextOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -175,
                    Created = new DateTime(2023, 2, 27),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "text-embedding-ada-002",
                    Capabilities = AICapability.TextInput | AICapability.EmbedOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -180,
                    Created = new DateTime(2022, 12, 16),
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "babbage-002",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -185,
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
                    Model = "chatgpt-4o-latest",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -190,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000015m),
                        },
                    },
                    Aliases = new List<string> { "chatgpt-4o" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "chatgpt-image-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput,
                    Verified = false,
                    Deprecated = true,
                    Rank = -195,
                    ContextLimit = 128000,
                    Aliases = new List<string> { "chatgpt-image" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "codex-mini-latest",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -200,
                    ContextLimit = 200000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.0000015m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.000000375m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000006m),
                        },
                    },
                    Aliases = new List<string> { "codex-mini" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "dall-e-2",
                    Capabilities = AICapability.TextInput | AICapability.ImageOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -205,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "davinci-002",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -210,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000002m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.000002m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-3.5-turbo",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = false,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -215,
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
                    Aliases = new List<string> { "gpt-3.5-turbo:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-3.5-turbo-0125",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -220,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-3.5-turbo-1106",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -225,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-3.5-turbo-instruct",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -230,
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
                    Model = "gpt-3.5-turbo-instruct-0914",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -235,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4-0613",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -240,
                    ContextLimit = 8192,
                    Aliases = new List<string> { "gpt-4.0613", "gpt-4-0613-latest", "gpt-4.0613-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4-turbo-2024-04-09",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -245,
                    ContextLimit = 128000,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.00001m),
                            new AIPriceEntry("text_output", AIPriceUnit.Token, 0.00003m),
                        },
                    },
                    Aliases = new List<string> { "gpt-4-turbo", "gpt-4-turbo-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4o-audio-preview-2024-12-17",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.FunctionCalling,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -250,
                    ContextLimit = 128000,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4o-audio-preview-2025-06-03",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.FunctionCalling,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -255,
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
                    Aliases = new List<string> { "gpt-4o-audio-preview", "gpt-4o-audio-preview-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4o-mini-audio-preview-2024-12-17",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.FunctionCalling,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -260,
                    ContextLimit = 128000,
                    Aliases = new List<string> { "gpt-4o-mini-audio-preview", "gpt-4o-mini-audio-preview-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4o-mini-search-preview-2025-03-11",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -265,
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
                    Aliases = new List<string> { "gpt-4o-mini-search-preview", "gpt-4o-mini-search-preview-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-4o-search-preview-2025-03-11",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -270,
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
                    Aliases = new List<string> { "gpt-4o-search-preview", "gpt-4o-search-preview-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5-chat-latest",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.ImageInput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -275,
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
                    Aliases = new List<string> { "gpt-5-chat" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5-codex",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -280,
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
                    Aliases = new List<string> { "gpt-5-codex:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.1-chat-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -285,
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
                    Aliases = new List<string> { "gpt-5.1-chat" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.2-chat-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -290,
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
                    Aliases = new List<string> { "gpt-5.2-chat" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-5.3-chat-latest",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -295,
                    ContextLimit = 400000,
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
                    Aliases = new List<string> { "gpt-5.3-chat" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-audio-mini-2025-10-06",
                    Capabilities = AICapability.TextInput | AICapability.AudioInput | AICapability.TextOutput | AICapability.AudioOutput | AICapability.FunctionCalling,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -300,
                    ContextLimit = 128000,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-image-1",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.ImageOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -305,
                    Pricing = new AIModelPricing
                    {
                        Entries =
                        {
                            new AIPriceEntry("text_input", AIPriceUnit.Token, 0.000005m),
                            new AIPriceEntry("cache_read", AIPriceUnit.Token, 0.00000125m),
                        },
                    },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-image-1-mini",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.ImageOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -310,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "gpt-image-1.5",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.ImageOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -315,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "o1-2024-12-17",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -320,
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
                    Aliases = new List<string> { "o1", "o1-latest", "o1-2024-12-17:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "o1-pro-2025-03-19",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -325,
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
                    Aliases = new List<string> { "o1-pro", "o1-pro-latest", "o1-pro-2025-03-19:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "o3-deep-research-2025-06-26",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -330,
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
                    Aliases = new List<string> { "o3-deep-research", "o3-deep-research-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "o3-mini-2025-01-31",
                    Capabilities = AICapability.TextInput | AICapability.TextOutput | AICapability.JsonOutput | AICapability.FunctionCalling | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -335,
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
                    Aliases = new List<string> { "o3-mini", "o3-mini-latest", "o3-mini-2025-01-31:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "o4-mini-2025-04-16",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    SupportsBatch = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -340,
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
                    Aliases = new List<string> { "o4-mini", "o4-mini-latest", "o4-mini-2025-04-16:batch" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "o4-mini-deep-research-2025-06-26",
                    Capabilities = AICapability.TextInput | AICapability.ImageInput | AICapability.TextOutput | AICapability.FunctionCalling | AICapability.JsonOutput | AICapability.Reasoning,
                    SupportsStreaming = true,
                    Verified = false,
                    Deprecated = true,
                    Rank = -345,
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
                    Aliases = new List<string> { "o4-mini-deep-research", "o4-mini-deep-research-latest" },
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "sora-2",
                    Capabilities = AICapability.TextInput | AICapability.VideoOutput,
                    Default = AICapability.VideoOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -350,
                },

                new AIModelCapabilities
                {
                    Provider = provider,
                    Model = "sora-2-pro",
                    Capabilities = AICapability.TextInput | AICapability.VideoOutput,
                    Default = AICapability.VideoOutput,
                    SupportsStreaming = false,
                    Verified = false,
                    Deprecated = true,
                    Rank = -355,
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

                var response = await this.openAIProvider.Call(request).ConfigureAwait(false);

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
                    var model = id;
                    if (!string.IsNullOrWhiteSpace(model))
                    {
                        models.Add(model);
                    }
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
