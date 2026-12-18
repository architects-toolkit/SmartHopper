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

namespace SmartHopper.Providers.Tests.Providers
{
    using System.Reflection;
    using SmartHopper.Providers.Anthropic;
    using SmartHopper.Providers.DeepSeek;
    using SmartHopper.Providers.Gemini;
    using SmartHopper.Providers.LocalAI;
    using SmartHopper.Providers.MistralAI;
    using SmartHopper.Providers.Ollama;
    using SmartHopper.Providers.OpenAI;
    using SmartHopper.Providers.OpenRouter;
    using SmartHopper.ProviderSdk.Metadata;
    using Xunit;

    /// <summary>
    /// Verifies that first-party provider assemblies carry SDK compatibility metadata.
    /// </summary>
    public class ProviderCompatibilityMetadataTests
    {
        /// <summary>
        /// Gets the first-party provider assemblies expected to load in the host.
        /// </summary>
        public static TheoryData<Assembly> ProviderAssemblies => new TheoryData<Assembly>
        {
            typeof(AnthropicProvider).Assembly,
            typeof(DeepSeekProvider).Assembly,
            typeof(GeminiProvider).Assembly,
            typeof(LocalAIProvider).Assembly,
            typeof(MistralAIProvider).Assembly,
            typeof(OllamaProvider).Assembly,
            typeof(OpenAIProvider).Assembly,
            typeof(OpenRouterProvider).Assembly,
        };

        /// <summary>
        /// Provider assemblies must declare compatibility metadata accepted by the SDK contract check.
        /// </summary>
        /// <param name="assembly">The provider assembly to inspect.</param>
        [Theory(DisplayName = "First-party providers declare compatible SDK metadata")]
        [MemberData(nameof(ProviderAssemblies))]
        public void ProviderAssembly_DeclaresCompatibleSdkMetadata(Assembly assembly)
        {
            var result = SdkCompatibility.Check(assembly, out var diagnostic);

            Assert.Equal(SdkCompatibility.CompatibilityResult.Compatible, result);
            Assert.Equal(string.Empty, diagnostic);
        }
    }
}
