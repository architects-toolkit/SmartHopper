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
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace SmartHopper.Core.ComponentBase.Batch
{
    /// <summary>
    /// Durable, versioned description of one submitted batch run. The manifest is the
    /// recovery contract shared by save/reopen, polling, manifest export/import, and
    /// provider-result-file import: it records submitted item identities, output topology,
    /// decode context, and input revision independently of the live inputs.
    /// </summary>
    public sealed class BatchRunManifest
    {
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy() },
            NullValueHandling = NullValueHandling.Include,
        };

        /// <summary>Current manifest schema version.</summary>
        public const int CurrentSchemaVersion = 1;

        /// <summary>Gets or sets the manifest schema version.</summary>
        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        /// <summary>Gets or sets the provider-assigned batch identifier, when known.</summary>
        public string BatchId { get; set; }

        /// <summary>Gets or sets the provider that submitted the batch.</summary>
        public string ProviderName { get; set; }

        /// <summary>Gets or sets the original submission timestamp.</summary>
        public DateTimeOffset? SubmittedAt { get; set; }

        /// <summary>Gets or sets the provider selection captured for the submitted run.</summary>
        public string ProviderSelection { get; set; }

        /// <summary>Gets or sets input hashes captured for the submitted run.</summary>
        public Dictionary<string, int> InputHashes { get; set; } = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Gets or sets input branch counts captured for the submitted run.</summary>
        public Dictionary<string, int> InputBranchCounts { get; set; } = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>
        /// Gets or sets additional synthetic run-input snapshots keyed by input dimension
        /// (for example <c>Selection</c>). Values are opaque fingerprints owned by the
        /// component base that contributes the dimension. Missing entries mean the dimension
        /// is absent or comes from a legacy manifest.
        /// </summary>
        public Dictionary<string, string> RunInputExtensions { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Gets or sets the submitted batch items in submission order.</summary>
        public List<BatchRunManifestItem> Items { get; set; } = new List<BatchRunManifestItem>();

        /// <summary>Gets or sets output sentinel topologies in output-parameter order.</summary>
        public List<BatchRunManifestOutput> Outputs { get; set; } = new List<BatchRunManifestOutput>();

        /// <summary>Gets or sets component-specific decode context captured at submission time.</summary>
        public JObject DecodeContext { get; set; }

        /// <summary>Gets a value indicating whether any durable output topology exists.</summary>
        [JsonIgnore]
        public bool HasTopology => this.Outputs.Any(o => o?.Branches?.Count > 0);

        /// <summary>Gets the first topology output name, normally the primary component output.</summary>
        [JsonIgnore]
        public string PrimaryOutputName => this.Outputs.FirstOrDefault(o => o?.Branches?.Count > 0)?.ParamName;

        /// <summary>Returns every custom id present in the durable topology in first-seen order.</summary>
        /// <returns>Topology custom ids.</returns>
        public IReadOnlyList<string> GetTopologyCustomIds()
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var result = new List<string>();
            foreach (var output in this.Outputs)
            {
                foreach (var branch in output?.Branches ?? new List<BatchRunManifestBranch>())
                {
                    foreach (var item in branch?.Items ?? new List<string>())
                    {
                        if (BatchSentinel.TryExtract(item, out var customId) && seen.Add(customId))
                        {
                            result.Add(customId);
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>Returns every submitted custom id in submission order.</summary>
        /// <returns>Submitted custom ids.</returns>
        public IReadOnlyList<string> GetSubmittedCustomIds()
            => this.Items.Where(i => !string.IsNullOrEmpty(i?.CustomId)).Select(i => i.CustomId).ToList();

        /// <summary>Serializes the manifest to formatted JSON.</summary>
        /// <returns>Manifest JSON.</returns>
        public string ToJson() => JsonConvert.SerializeObject(this, Formatting.Indented, JsonSettings);

        /// <summary>Serializes the manifest as a compact JSON string for Grasshopper persistence.</summary>
        /// <returns>Compact manifest JSON.</returns>
        public string ToCompactJson() => JsonConvert.SerializeObject(this, Formatting.None, JsonSettings);

        /// <summary>Parses a manifest JSON payload.</summary>
        /// <param name="json">Manifest JSON.</param>
        /// <returns>The parsed and normalized manifest.</returns>
        /// <exception cref="FormatException">Thrown when the payload is malformed or unsupported.</exception>
        public static BatchRunManifest FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new FormatException("The manifest file is empty.");
            }

            try
            {
                var manifest = JsonConvert.DeserializeObject<BatchRunManifest>(json, JsonSettings);
                if (manifest == null)
                {
                    throw new FormatException("The manifest payload is missing.");
                }

                if (manifest.SchemaVersion != CurrentSchemaVersion)
                {
                    throw new FormatException($"Unsupported batch manifest schema version {manifest.SchemaVersion}; expected {CurrentSchemaVersion}.");
                }

                manifest.Normalize();
                return manifest;
            }
            catch (JsonException ex)
            {
                throw new FormatException($"The manifest file is not valid JSON: {ex.Message}", ex);
            }
        }

        private void Normalize()
        {
            this.InputHashes = this.InputHashes == null
                ? new Dictionary<string, int>(StringComparer.Ordinal)
                : new Dictionary<string, int>(this.InputHashes, StringComparer.Ordinal);
            this.InputBranchCounts = this.InputBranchCounts == null
                ? new Dictionary<string, int>(StringComparer.Ordinal)
                : new Dictionary<string, int>(this.InputBranchCounts, StringComparer.Ordinal);
            this.RunInputExtensions = this.RunInputExtensions == null
                ? new Dictionary<string, string>(StringComparer.Ordinal)
                : new Dictionary<string, string>(this.RunInputExtensions, StringComparer.Ordinal);
            this.Items = (this.Items ?? new List<BatchRunManifestItem>()).Where(i => i != null).ToList();
            this.Outputs = (this.Outputs ?? new List<BatchRunManifestOutput>())
                .Where(o => o != null && !string.IsNullOrEmpty(o.ParamName))
                .ToList();
            foreach (var output in this.Outputs)
            {
                output.Branches = (output.Branches ?? new List<BatchRunManifestBranch>()).Where(b => b != null).ToList();
                foreach (var branch in output.Branches)
                {
                    branch.Path = branch.Path ?? Array.Empty<int>();
                    branch.Items = branch.Items ?? new List<string>();
                }
            }
        }
    }

    /// <summary>One submitted item in a <see cref="BatchRunManifest"/>.</summary>
    public sealed class BatchRunManifestItem
    {
        /// <summary>Gets or sets the provider-level custom id.</summary>
        public string CustomId { get; set; }

        /// <summary>Gets or sets the model requested for this item.</summary>
        public string Model { get; set; }

        /// <summary>Gets or sets the metrics role recorded for this item.</summary>
        public string Role { get; set; }

        /// <summary>Gets or sets the processing-unit key associated with this item, when known.</summary>
        public string UnitKey { get; set; }
    }

    /// <summary>Sentinel topology for one output parameter.</summary>
    public sealed class BatchRunManifestOutput
    {
        /// <summary>Gets or sets the output parameter name.</summary>
        public string ParamName { get; set; }

        /// <summary>Gets or sets branches preserving Grasshopper path order.</summary>
        public List<BatchRunManifestBranch> Branches { get; set; } = new List<BatchRunManifestBranch>();
    }

    /// <summary>One output branch in a persisted sentinel topology.</summary>
    public sealed class BatchRunManifestBranch
    {
        /// <summary>Gets or sets the Grasshopper path indices.</summary>
        public int[] Path { get; set; } = Array.Empty<int>();

        /// <summary>Gets or sets the branch items, normally sentinel strings.</summary>
        public List<string> Items { get; set; } = new List<string>();
    }
}
