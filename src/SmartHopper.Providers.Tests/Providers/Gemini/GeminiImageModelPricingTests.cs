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

namespace SmartHopper.Providers.Tests.Providers.Gemini
{
    using System;
    using System.Linq;
    using System.Threading.Tasks;
    using SmartHopper.Providers.Gemini;
    using SmartHopper.Providers.OpenRouter;
    using SmartHopper.ProviderSdk.AIModels;
    using Xunit;

    /// <summary>
    /// Verifies pricing metadata for Gemini image-generation models whose official
    /// documentation explicitly does not support context caching.
    /// </summary>
    [Collection("ProviderSdk")]
    public class GeminiImageModelPricingTests
    {
        private static readonly string[] GeminiModelIds =
        {
            "gemini-nano-banana-2.1",
            "gemini-3.1-flash-lite-image",
        };

        private static readonly string[] OpenRouterModelIds =
        {
            "google/gemini-nano-banana-2.1",
            "google/gemini-3.1-flash-lite-image",
        };


        private static readonly string[] GeminiUnsupportedCacheModelIds =
        {
            "gemini-3-pro-image",
            "gemini-2.5-flash-image",
            "gemini-3-pro-image-preview",
        };

        private static readonly string[] OpenRouterUnsupportedCacheModelIds =
        {
            "google/gemini-3-pro-image",
            "google/gemini-2.5-flash-image",
            "google/gemini-3-pro-image-preview",
        };

        /// <summary>
        /// Gemini direct-provider batch pricing must not invent cache rates for
        /// image models documented as not supporting context caching.
        /// </summary>
        [Fact]
        public async Task GeminiImageModels_DoNotDeclareUnsupportedBatchCacheRates()
        {
            var models = await GeminiProvider.Instance.Models.RetrieveModels().ConfigureAwait(false);

            foreach (var modelId in GeminiModelIds)
            {
                var model = models.FirstOrDefault(m => string.Equals(m.Model, modelId, StringComparison.OrdinalIgnoreCase));
                Assert.NotNull(model);
                Assert.NotNull(model.BatchPricing);
                Assert.DoesNotContain(model.BatchPricing.Entries, IsCacheEntry);
            }
        }

        /// <summary>
        /// OpenRouter Gemini batch pricing must mirror the same unsupported-cache
        /// boundary instead of importing generic aggregator cache rates.
        /// </summary>
        [Fact]
        public async Task OpenRouterGeminiImageModels_DoNotDeclareUnsupportedBatchCacheRates()
        {
            var models = await OpenRouterProvider.Instance.Models.RetrieveModels().ConfigureAwait(false);

            foreach (var modelId in OpenRouterModelIds)
            {
                var model = models.FirstOrDefault(m => string.Equals(m.Model, modelId, StringComparison.OrdinalIgnoreCase));
                Assert.NotNull(model);
                Assert.NotNull(model.BatchPricing);
                Assert.DoesNotContain(model.BatchPricing.Entries, IsCacheEntry);
            }
        }

        /// <summary>
        /// Gemini direct-provider standard pricing must not carry cache rates for
        /// image models documented as not supporting context caching, even when
        /// aggregator metadata exposes those fields.
        /// </summary>
        [Fact]
        public async Task GeminiImageModels_DoNotDeclareUnsupportedStandardCacheRates()
        {
            var models = await GeminiProvider.Instance.Models.RetrieveModels().ConfigureAwait(false);

            foreach (var modelId in GeminiUnsupportedCacheModelIds)
            {
                var model = models.FirstOrDefault(m => string.Equals(m.Model, modelId, StringComparison.OrdinalIgnoreCase));
                Assert.NotNull(model);
                Assert.NotNull(model.Pricing);
                Assert.DoesNotContain(model.Pricing.Entries, IsCacheEntry);
            }
        }

        /// <summary>
        /// OpenRouter Gemini standard pricing must mirror the same unsupported-cache
        /// boundary instead of importing contradictory aggregator cache fields.
        /// </summary>
        [Fact]
        public async Task OpenRouterGeminiImageModels_DoNotDeclareUnsupportedStandardCacheRates()
        {
            var models = await OpenRouterProvider.Instance.Models.RetrieveModels().ConfigureAwait(false);

            foreach (var modelId in OpenRouterUnsupportedCacheModelIds)
            {
                var model = models.FirstOrDefault(m => string.Equals(m.Model, modelId, StringComparison.OrdinalIgnoreCase));
                Assert.NotNull(model);
                Assert.NotNull(model.Pricing);
                Assert.DoesNotContain(model.Pricing.Entries, IsCacheEntry);
            }
        }

        private static bool IsCacheEntry(AIPriceEntry entry)
        {
            return entry.Kind == "cache_read" || entry.Kind == "cache_write" || entry.Kind == "audio_cache_read";
        }
    }
}
