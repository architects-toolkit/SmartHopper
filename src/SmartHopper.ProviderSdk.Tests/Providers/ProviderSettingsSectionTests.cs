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

namespace SmartHopper.ProviderSdk.Tests.Providers
{
    using System.Collections.Generic;
    using System.Linq;
    using SmartHopper.Providers.Anthropic;
    using SmartHopper.Providers.DeepSeek;
    using SmartHopper.Providers.Gemini;
    using SmartHopper.Providers.LocalAI;
    using SmartHopper.Providers.MistralAI;
    using SmartHopper.Providers.Ollama;
    using SmartHopper.Providers.OpenRouter;
    using SmartHopper.ProviderSdk.AIProviders;
    using Xunit;

    /// <summary>
    /// Verifies that provider settings surfaces expose contiguous, user-facing sections.
    /// </summary>
    [Collection("ProviderSdk")]
    public sealed class ProviderSettingsSectionTests
    {
        /// <summary>Gets the standard provider settings instances and their expected section order.</summary>
        public static IEnumerable<object[]> StandardSettings()
        {
            yield return new object[]
            {
                "Anthropic",
                new AnthropicProviderSettings(AnthropicProvider.Instance),
                new[] { "API", "Model Settings" },
            };
            yield return new object[]
            {
                "DeepSeek",
                new DeepSeekProviderSettings(DeepSeekProvider.Instance),
                new[] { "API", "Model Settings" },
            };
            yield return new object[]
            {
                "Gemini",
                new GeminiProviderSettings(GeminiProvider.Instance),
                new[] { "API", "Model Settings" },
            };
            yield return new object[]
            {
                "LocalAI",
                new LocalAIProviderSettings(LocalAIProvider.Instance),
                new[] { "API", "Model Settings" },
            };
            yield return new object[]
            {
                "MistralAI",
                new MistralAIProviderSettings(MistralAIProvider.Instance),
                new[] { "API", "Model Settings" },
            };
            yield return new object[]
            {
                "Ollama",
                new OllamaProviderSettings(OllamaProvider.Instance),
                new[] { "API", "Model Settings" },
            };
            yield return new object[]
            {
                "OpenRouter",
                new OpenRouterProviderSettings(OpenRouterProvider.Instance),
                new[] { "API", "Model Settings", "Routing" },
            };
        }

        /// <summary>Visible provider settings must have contiguous sections so headings are not repeated.</summary>
        [Theory]
        [MemberData(nameof(StandardSettings))]
        public void VisibleSettings_HaveContiguousSections(
            string providerName,
            AIProviderSettings settings,
            string[] expectedSections)
        {
            var visible = settings.GetSettingDescriptors()
                .Where(descriptor => descriptor != null && !descriptor.IsHidden)
                .ToList();

            Assert.NotEmpty(visible);
            Assert.All(visible, descriptor => Assert.False(string.IsNullOrWhiteSpace(descriptor.Section), providerName + "." + descriptor.Name + " must declare a section"));

            var compressed = visible.Select(descriptor => descriptor.Section)
                .Aggregate(new List<string>(), (sections, section) =>
                {
                    if (sections.Count == 0 || sections[sections.Count - 1] != section)
                    {
                        sections.Add(section);
                    }

                    return sections;
                });

            Assert.Equal(expectedSections, compressed);
        }
    }
}
