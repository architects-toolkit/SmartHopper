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
using SmartHopper.ProviderSdk.AIProviders;
using SmartHopper.ProviderSdk.Diagnostics;
using SmartHopper.ProviderSdk.Hosting;
using SmartHopper.ProviderSdk.Logging;
using SmartHopper.ProviderSdk.Settings;

namespace SmartHopper.Providers.MistralAI
{
    /// <summary>
    /// Provides settings for the MistralAI provider.
    /// </summary>
    public class MistralAIProviderSettings : AIProviderSettings
    {
        private readonly MistralAIProvider provider;

        /// <summary>
        /// Initializes a new instance of the <see cref="MistralAIProviderSettings"/> class.
        /// </summary>
        /// <param name="provider">The MistralAI provider instance.</param>
        public MistralAIProviderSettings(MistralAIProvider provider)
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
                    Description = "Your MistralAI API key. Get one at https://console.mistral.ai/",
                },
                new SettingDescriptor
                {
                    Name = "Model",
                    Type = typeof(string),
                    DisplayName = "Model",
                    Section = "Model Settings",
                    Description = "The model to use for completions",
                }.Apply(d => d.SetLazyDefault(() => this.provider.GetDefaultModel())),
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
                    DefaultValue = "0.5",
                    DisplayName = "Temperature",
                    Section = "Model Settings",
                    Description = "Controls randomness (0.0–1.5). Higher values like 1.5 will make the output more random, while lower values like 0.2 will make it more focused and deterministic.",
                },
                new SettingDescriptor
                {
                    Name = "ReasoningEffort",
                    Type = typeof(string),
                    DefaultValue = "none",
                    DisplayName = "Reasoning Effort",
                    Section = "Model Settings",
                    Description = "Controls the depth of reasoning for supported models. Mistral Large 4 accepts 'low', 'medium' and 'high' (omitting the parameter means 'high'); other reasoning-capable Mistral models accept 'none' and 'high'. Values are normalized per model so an invalid value is never sent. Value can be overridden per-request via Extra Settings.",
                    AllowedValues = new[] { "none", "low", "medium", "high" },
                },
            };
        }

        /// <inheritdoc/>
        public override bool ValidateSettings(Dictionary<string, object> settings)
        {
            Logger.For<MistralAIProviderSettings>().Trace($"[MistralAI] ValidateSettings called. Settings null? {settings == null}");

            if (settings == null)
            {
                return false;
            }

            // Set to false if you don't want to show error dialogs
            var showErrorDialogs = true;

            // Extract values from settings dictionary
            string? apiKey = null;
            string? model = null;

            // Get API key if present
            if (settings.TryGetValue("ApiKey", out var apiKeyObj) && apiKeyObj != null)
            {
                apiKey = apiKeyObj.ToString();
                Logger.For<MistralAIProviderSettings>().Trace($"[MistralAI] API key extracted (length: {apiKey.Length})");

                // Skip API key validation since any value is valid
            }

            // Get model if present
            if (settings.TryGetValue("Model", out var modelObj) && modelObj != null)
            {
                model = modelObj.ToString();
                Logger.For<MistralAIProviderSettings>().Trace($"[MistralAI] Model extracted: {model}");

                // Skip model validation since any value is valid
            }

            if (!this.ValidateMaxTokens(settings, showErrorDialogs, "Max tokens must be 0 or greater."))
            {
                return false;
            }

            if (!this.ValidateTemperature(settings, showErrorDialogs, "Temperature for MistralAI models must be between 0.0 and 1.5.", max: 1.5))
            {
                return false;
            }

            if (settings.TryGetValue("ReasoningEffort", out var reasoningEffortObj) && reasoningEffortObj != null)
            {
                var reasoningEffort = reasoningEffortObj.ToString();

                if (string.IsNullOrWhiteSpace(reasoningEffort) || !new[] { "none", "low", "medium", "high" }.Contains(reasoningEffort, StringComparer.OrdinalIgnoreCase))
                {
                    if (showErrorDialogs)
                    {
                        ProviderSdkHost.Diagnostics.Report(this.GetType().Name, new SHRuntimeMessage(SHRuntimeMessageSeverity.Error, SHRuntimeMessageOrigin.Validation, SHMessageCode.InputInvalid, "Reasoning effort for MistralAI must be 'none', 'low', 'medium' or 'high'."));
                    }

                    return false;
                }
            }

            Logger.For<MistralAIProviderSettings>().Trace($"Validating MistralAI settings: API Key: {(apiKey == null ? "<null>" : "<set>")}, Model: {model}");

            return true;
        }
    }
}
