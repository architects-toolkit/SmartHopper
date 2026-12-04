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

namespace SmartHopper.Providers.OpenRouter
{
    /// <summary>
    /// Settings implementation for the OpenRouter provider.
    /// </summary>
    public class OpenRouterProviderSettings : AIProviderSettings
    {
        private readonly OpenRouterProvider provider;

        /// <summary>
        /// Initializes a new instance of the <see cref="OpenRouterProviderSettings"/> class.
        /// </summary>
        /// <param name="provider">The provider associated with these settings.</param>
        public OpenRouterProviderSettings(OpenRouterProvider provider)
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
                    Description = "Your OpenRouter API key. Get one at https://openrouter.ai/",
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
                    Description = "Controls randomness (0.0–2.0). Some underlying models may ignore this parameter.",
                },

                // Provider selection controls
                new SettingDescriptor
                {
                    Name = "Sort",
                    Type = typeof(string),
                    DefaultValue = "price",
                    DisplayName = "Sort Strategy",
                    Section = "Routing",
                    Description = "Provider selection sort: price, throughput, or latency.",
                    AllowedValues = new object[] { "price", "throughput", "latency" },
                },
                new SettingDescriptor
                {
                    Name = "DataCollection",
                    Type = typeof(string),
                    DefaultValue = "deny",
                    DisplayName = "Data Collection",
                    Section = "Routing",
                    Description = "Allow or deny provider data collection (allow|deny). Defaults to deny.",
                    AllowedValues = new object[] { "deny", "allow" },
                },
                new SettingDescriptor
                {
                    Name = "AllowFallbacks",
                    Type = typeof(bool),
                    DefaultValue = true,
                    DisplayName = "Allow Fallbacks",
                    Section = "Routing",
                    Description = "Allow OpenRouter to fall back to compatible models if the preferred model is unavailable.",
                },
                new SettingDescriptor
                {
                    Name = "ProviderOrder",
                    Type = typeof(string),
                    DefaultValue = string.Empty,
                    DisplayName = "Provider Order",
                    Section = "Routing",
                    Description = "Preferred upstream providers, comma-separated slugs tried in order (e.g., 'groq,cerebras'). Per-request 'provider_order' overrides this.",
                },
                new SettingDescriptor
                {
                    Name = "ProviderOnly",
                    Type = typeof(string),
                    DefaultValue = string.Empty,
                    DisplayName = "Providers Only",
                    Section = "Routing",
                    Description = "Restrict routing to these upstream providers, comma-separated slugs (e.g., 'google,anthropic'). Per-request 'provider_only' overrides this.",
                },
                new SettingDescriptor
                {
                    Name = "ProviderIgnore",
                    Type = typeof(string),
                    DefaultValue = string.Empty,
                    DisplayName = "Providers Ignore",
                    Section = "Routing",
                    Description = "Never route to these upstream providers, comma-separated slugs (e.g., 'deepinfra'). Per-request 'provider_ignore' overrides this.",
                },
            };
        }

        /// <inheritdoc/>
        public override bool ValidateSettings(Dictionary<string, object> settings)
        {
            Logger.For<OpenRouterProviderSettings>().Trace($"[OpenRouter] ValidateSettings called. Settings null? {settings == null}");
            if (settings == null)
            {
                return false;
            }

            var showErrorDialogs = true;

            string? apiKey = null;
            string? model = null;
            bool? allowFallbacks = null;
            string? sort = null;
            string? dataCollection = null;

            // API key (no strict validation here)
            if (settings.TryGetValue("ApiKey", out var apiKeyObj) && apiKeyObj != null)
            {
                apiKey = apiKeyObj.ToString();
                Logger.For<OpenRouterProviderSettings>().Trace($"[OpenRouter] API key extracted (length: {apiKey?.Length ?? 0})");
            }

            // Model (no strict validation here)
            if (settings.TryGetValue("Model", out var modelObj) && modelObj != null)
            {
                model = modelObj.ToString();
                Logger.For<OpenRouterProviderSettings>().Trace($"[OpenRouter] Model extracted: {model}");
            }

            if (!this.ValidateMaxTokens(settings, showErrorDialogs))
            {
                return false;
            }

            if (!this.ValidateTemperature(settings, showErrorDialogs))
            {
                return false;
            }

            // AllowFallbacks (bool) optional
            if (settings.TryGetValue("AllowFallbacks", out var allowFallbacksObj) && allowFallbacksObj != null)
            {
                if (bool.TryParse(allowFallbacksObj.ToString(), out bool parsedAllowFallbacks))
                {
                    allowFallbacks = parsedAllowFallbacks;
                }
            }

            // Sort (string) must be one of: price, throughput, latency
            if (settings.TryGetValue("Sort", out var sortObj) && sortObj != null)
            {
                sort = sortObj.ToString()?.Trim().ToLowerInvariant();
                var allowedSort = new[] { "price", "throughput", "latency" };
                if (!allowedSort.Contains(sort))
                {
                    if (showErrorDialogs)
                    {
                        ProviderSdkHost.Diagnostics.Report(this.GetType().Name, new SHRuntimeMessage(SHRuntimeMessageSeverity.Error, SHRuntimeMessageOrigin.Validation, SHMessageCode.InputInvalid, "Sort must be one of: price, throughput, latency."));
                    }

                    return false;
                }
            }

            // DataCollection (string) must be one of: deny, allow
            if (settings.TryGetValue("DataCollection", out var dataCollectionObj) && dataCollectionObj != null)
            {
                dataCollection = dataCollectionObj.ToString()?.Trim().ToLowerInvariant();
                var allowedDc = new[] { "deny", "allow" };
                if (!allowedDc.Contains(dataCollection))
                {
                    if (showErrorDialogs)
                    {
                        ProviderSdkHost.Diagnostics.Report(this.GetType().Name, new SHRuntimeMessage(SHRuntimeMessageSeverity.Error, SHRuntimeMessageOrigin.Validation, SHMessageCode.InputInvalid, "Data Collection must be either 'deny' or 'allow'."));
                    }

                    return false;
                }
            }

            Logger.For<OpenRouterProviderSettings>().Trace($"Validating OpenRouter settings: API Key: {(string.IsNullOrEmpty(apiKey) ? "<empty>" : "<provided>")}, Model: {model}");

            return true;
        }
    }
}
