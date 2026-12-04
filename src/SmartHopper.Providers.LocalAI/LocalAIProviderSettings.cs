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

namespace SmartHopper.Providers.LocalAI
{
    /// <summary>
    /// Settings implementation for the LocalAI provider.
    /// Exposes a configurable Base URL pointing at a self-hosted LocalAI instance,
    /// plus an optional API key for installations that have authentication enabled.
    /// </summary>
    public class LocalAIProviderSettings : AIProviderSettings
    {
        private readonly IAIProvider provider;

        /// <summary>
        /// Initializes a new instance of the <see cref="LocalAIProviderSettings"/> class.
        /// </summary>
        /// <param name="provider">The provider associated with these settings.</param>
        public LocalAIProviderSettings(IAIProvider provider)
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
                    Name = "ServerUrl",
                    DisplayName = "Base URL",
                    Section = "API",
                    Description = "Base URL of your LocalAI server, including the API version prefix (e.g. http://localhost:8080/v1).",
                    Type = typeof(string),
                    DefaultValue = LocalAIProvider.FallbackServerUrl.ToString(),
                },
                new SettingDescriptor
                {
                    Name = "ApiKey",
                    DisplayName = "API Key",
                    Section = "API",
                    Description = "Optional API key for LocalAI installations that have authentication enabled. Leave empty for unauthenticated local instances.",
                    IsSecret = true,
                    Type = typeof(string),
                },
                new SettingDescriptor
                {
                    Name = "Model",
                    DisplayName = "Model",
                    Section = "Model Settings",
                    Description = "Model name as registered in your LocalAI instance (e.g. 'gpt-3.5-turbo', 'llama-3-8b-instruct').",
                    Type = typeof(string),
                }.Apply(d => d.SetLazyDefault(() => this.provider.GetDefaultModel())),
                new SettingDescriptor
                {
                    Name = "EnableStreaming",
                    Type = typeof(bool),
                    DefaultValue = true,
                    DisplayName = "Enable Streaming",
                    Section = "Model Settings",
                    Description = "Allow streaming responses for this provider. When enabled, you will receive the response as it is generated.",
                },
                new SettingDescriptor
                {
                    Name = "MaxTokens",
                    DisplayName = "Max Tokens",
                    Section = "Model Settings",
                    Description = "Maximum number of tokens to generate. Set to 0 for unlimited.",
                    Type = typeof(int),
                    DefaultValue = 2000,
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
                    Description = "Controls randomness (0.0-2.0). Higher values produce more diverse output; lower values are more focused and deterministic.",
                },
            };
        }

        /// <inheritdoc/>
        public override bool ValidateSettings(Dictionary<string, object> settings)
        {
            Logger.For<LocalAIProviderSettings>().Trace($"[LocalAI] ValidateSettings called. Settings null? {settings == null}");

            if (settings == null)
            {
                return false;
            }

            const bool showErrorDialogs = true;

            // Validate Base URL when supplied: must parse as an absolute HTTP(S) URI.
            if (settings.TryGetValue("ServerUrl", out var serverUrlObj) && serverUrlObj != null)
            {
                var serverUrl = serverUrlObj.ToString();
                if (!string.IsNullOrWhiteSpace(serverUrl))
                {
                    if (!Uri.TryCreate(serverUrl, UriKind.Absolute, out var parsed)
                        || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
                    {
                        if (showErrorDialogs)
                        {
                            ProviderSdkHost.Diagnostics.Report(this.GetType().Name, new SHRuntimeMessage(SHRuntimeMessageSeverity.Error, SHRuntimeMessageOrigin.Validation, SHMessageCode.InputInvalid, "Base URL must be an absolute HTTP or HTTPS URL (for example http://localhost:8080/v1)."));
                        }

                        return false;
                    }
                }
            }

            if (!this.ValidateMaxTokens(settings, showErrorDialogs, "Max tokens must be 0 or greater."))
            {
                return false;
            }

            if (!this.ValidateTemperature(settings, showErrorDialogs))
            {
                return false;
            }

            return true;
        }
    }
}
