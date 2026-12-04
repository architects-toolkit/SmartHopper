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

namespace SmartHopper.Core.Tests.Batch
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Newtonsoft.Json.Linq;
    using SmartHopper.Core.ComponentBase.Batch;
    using Xunit;

    /// <summary>
    /// Unit tests for the versioned <see cref="BatchRunManifest"/> recovery contract.
    /// </summary>
    public class BatchRunManifestTests
    {
#if NET7_WINDOWS
        [Fact(DisplayName = "Manifest JSON round-trips identity, topology, inputs, and decode context [Windows]")]
#else
        [Fact(DisplayName = "Manifest JSON round-trips identity, topology, inputs, and decode context [Core]")]
#endif
        public void Manifest_RoundTrip_PreservesRecoveryContract()
        {
            var manifest = new BatchRunManifest
            {
                BatchId = "batch-1",
                ProviderName = "MistralAI",
                SubmittedAt = new DateTimeOffset(2026, 12, 3, 10, 30, 0, TimeSpan.Zero),
                ProviderSelection = "MistralAI",
                InputHashes = new Dictionary<string, int> { ["Input"] = 123, ["Run"] = 456 },
                InputBranchCounts = new Dictionary<string, int> { ["Input"] = 2 },
                RunInputExtensions = new Dictionary<string, string> { ["Selection"] = "fingerprint-1" },
                Items = new List<BatchRunManifestItem>
                {
                    new BatchRunManifestItem { CustomId = "a", Model = "model-a", Role = "main", UnitKey = "unit-a" },
                    new BatchRunManifestItem { CustomId = "b", Model = "model-b", Role = "tool:x", UnitKey = "unit-b" },
                },
                Outputs = new List<BatchRunManifestOutput>
                {
                    new BatchRunManifestOutput
                    {
                        ParamName = "Result",
                        Branches = new List<BatchRunManifestBranch>
                        {
                            new BatchRunManifestBranch
                            {
                                Path = new[] { 0, 1 },
                                Items = new List<string> { BatchSentinel.Wrap("a"), BatchSentinel.Wrap("b") },
                            },
                        },
                    },
                },
                DecodeContext = new JObject { ["fallback"] = true },
            };

            var restored = BatchRunManifest.FromJson(manifest.ToJson());

            Assert.Equal("batch-1", restored.BatchId);
            Assert.Equal("MistralAI", restored.ProviderName);
            Assert.Equal(manifest.SubmittedAt, restored.SubmittedAt);
            Assert.Equal(123, restored.InputHashes["Input"]);
            Assert.Equal(2, restored.InputBranchCounts["Input"]);
            Assert.Equal("fingerprint-1", restored.RunInputExtensions["Selection"]);
            Assert.Equal("model-b", restored.Items[1].Model);
            Assert.Equal("unit-a", restored.Items[0].UnitKey);
            Assert.Equal("Result", restored.PrimaryOutputName);
            Assert.True(restored.HasTopology);
            Assert.Equal(new[] { "a", "b" }, restored.GetTopologyCustomIds().ToArray());
            Assert.Equal(true, restored.DecodeContext["fallback"]?.Value<bool>());
        }

#if NET7_WINDOWS
        [Fact(DisplayName = "Manifest rejects unsupported schema versions [Windows]")]
#else
        [Fact(DisplayName = "Manifest rejects unsupported schema versions [Core]")]
#endif
        public void Manifest_UnsupportedSchema_FailsLoudly()
        {
            var json = "{\"schemaVersion\":999}";

            Assert.Throws<FormatException>(() => BatchRunManifest.FromJson(json));
        }
    }
}
