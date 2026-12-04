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
using SmartHopper.ProviderSdk.AIProviders;
using SmartHopper.ProviderSdk.Diagnostics;
using SmartHopper.ProviderSdk.Hosting;
using SmartHopper.ProviderSdk.Logging;
using SmartHopper.ProviderSdk.Settings;

namespace SmartHopper.Providers.Gemini
{
    /// <summary>
    /// Settings implementation for the Google Gemini provider.
    /// </summary>
    public class GeminiProviderSettings : AIProviderSettings
    {
        private readonly GeminiProvider provider;

        public GeminiProviderSettings(GeminiProvider provider)
            : base(provider)
        {
            this.provider = provider ?? throw new ArgumentNullException(nameof(provider));
        }

        /// <inheritdoc/>
        public override IEnumerable<SettingDescriptor> GetSettingDescriptors()
        {
            return new[]
            {
                new SettingDescriptor
                {
                    Name = "ApiKey",
                    Type = typeof(string),
                    DefaultValue = string.Empty,
                    IsSecret = true,
                    DisplayName = "API Key",
                    Section = "API",
                    Description = "Your Google AI API key. Get one at https://ai.google.dev/",
                },
                new SettingDescriptor
                {
                    Name = "Model",
                    Type = typeof(string),
                    DisplayName = "Model",
                    Section = "Model Settings",
                    Description = "The model to use for messages",
                }.Apply(d => d.SetLazyDefault(() => this.provider?.GetDefaultModel() ?? "gemini-2.5-flash")),
                new SettingDescriptor
                {
                    Name = "EnableStreaming",
                    Type = typeof(bool),
                    DefaultValue = true,
                    DisplayName = "Enable Streaming",
                    Section = "Model Settings",
                    Description = "Allow streaming responses for this provider. When enabled, you will receive the response as it is generated",
                },
                new SettingDescriptor
                {
                    Name = "MaxTokens",
                    Type = typeof(int),
                    DefaultValue = 2000,
                    DisplayName = "Max Tokens",
                    Section = "Model Settings",
                    Description = "Maximum number of tokens to generate. Set to 0 for unlimited.",
                    ControlParams = new NumericSettingDescriptorControl
                    {
                        UseSlider = false,
                        Min = 0,
                        Max = int.MaxValue,
                        Step = 1,
                    },
                },
                new SettingDescriptor
                {
                    Name = "Temperature",
                    Type = typeof(string),
                    DefaultValue = "1.0",
                    DisplayName = "Temperature",
                    Section = "Model Settings",
                    Description = "Controls randomness (0.0–2.0). Higher values make the output more random; lower values make it more deterministic. Google recommends keeping this value at 1.0.",
                },
                new SettingDescriptor
                {
                    Name = "ThinkingLevel",
                    Type = typeof(string),
                    DefaultValue = string.Empty,
                    DisplayName = "Thinking Level",
                    Section = "Model Settings",
                    Description = "Reasoning effort for thinking-capable models. Gemini 3: minimal, low, medium, high. Gemini 2.5: integer token budget as string (0=off). Empty leaves the API default. Value can be overridden per-request via the 'thinking_level' extra.",
                },
                new SettingDescriptor
                {
                    Name = "ServiceTier",
                    Type = typeof(string),
                    DefaultValue = "standard",
                    DisplayName = "Service Tier",
                    Section = "Model Settings",
                    Description = "Inference tier for GenerateContent requests: standard (default), flex (50% discount, 1-15 min), priority (premium, lower latency, but 75-100% more expensive than standard). Value can be overridden per-request via Extra Settings.",
                    AllowedValues = new[] { "standard", "flex", "priority" },
                },
                new SettingDescriptor
                {
                    Name = "SafetyLevel",
                    Type = typeof(string),
                    DefaultValue = "BLOCK_MEDIUM_AND_ABOVE",
                    DisplayName = "Safety Level",
                    Section = "Model Settings",
                    Description = "Default safety filter level for content moderation",
                    AllowedValues = new[] { "BLOCK_NONE", "BLOCK_ONLY_HIGH", "BLOCK_MEDIUM_AND_ABOVE", "BLOCK_LOW_AND_ABOVE", "HARM_BLOCK_THRESHOLD_UNSPECIFIED" },
                },
            };
        }

        /// <inheritdoc/>
        public override bool ValidateSettings(Dictionary<string, object> settings)
        {
            if (settings == null) return false;

            var showErrorDialogs = true;

            string apiKey = null;
            string model = null;

            if (settings.TryGetValue("ApiKey", out var apiKeyObj) && apiKeyObj != null)
            {
                apiKey = apiKeyObj.ToString();
            }

            if (settings.TryGetValue("Model", out var modelObj) && modelObj != null)
            {
                model = modelObj.ToString();
            }

            if (!this.ValidateMaxTokens(settings, showErrorDialogs))
            {
                return false;
            }

            if (!this.ValidateTemperature(settings, showErrorDialogs))
            {
                return false;
            }

            Logger.For<GeminiProviderSettings>().Trace($"Validating Gemini settings: API Key: {(apiKey == null ? "<null>" : "<set>")}, Model: {model}");
            return true;
        }
    }
}
