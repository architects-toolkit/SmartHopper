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
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using Newtonsoft.Json.Linq;
using SmartHopper.Core.ComponentBase.Batch;

namespace SmartHopper.Core.ComponentBase
{
    /// <summary>
    /// Batch manifest capture, materialization, and installation for
    /// <see cref="AIStatefulAsyncComponentBase"/>.
    /// </summary>
    public abstract partial class AIStatefulAsyncComponentBase
    {
        /// <summary>
        /// Normalizes synthetic run-input extension snapshots for durable serialization.
        /// Null keys and values are omitted; empty strings are meaningful fingerprints and
        /// are preserved.
        /// </summary>
        /// <param name="extensions">Captured extension snapshots, if any.</param>
        /// <returns>A normalized ordinal dictionary of extension snapshots.</returns>
        private static Dictionary<string, string> NormalizeRunInputExtensions(IReadOnlyDictionary<string, string> extensions)
        {
            var normalized = new Dictionary<string, string>(StringComparer.Ordinal);
            if (extensions == null)
            {
                return normalized;
            }

            foreach (var pair in extensions)
            {
                if (!string.IsNullOrEmpty(pair.Key) && pair.Value != null)
                {
                    normalized[pair.Key] = pair.Value;
                }
            }

            return normalized;
        }

        /// <summary>
        /// Captures the durable recovery manifest for the current submission boundary.
        /// The manifest intentionally uses submission-time data only; live inputs are not consulted.
        /// </summary>
        /// <returns>A manifest, or <c>null</c> when no meaningful batch metadata exists.</returns>
        private BatchRunManifest CaptureBatchRunManifest()
        {
            var submission = this._batchState.Submission;
            var topologyIds = this._batchState.SentinelTrees == null
                ? new List<string>()
                : this.ExtractTopologyCustomIds(this._batchState.SentinelTrees);
            var submittedIds = submission?.CustomIds?.ToList()
                ?? this._batchState.SentinelIds?.ToList()
                ?? topologyIds;
            if ((submittedIds == null || submittedIds.Count == 0) && topologyIds.Count == 0)
            {
                return null;
            }

            var unitMap = this.ResultStore.GetCustomIdMapSnapshot();
            var items = (submittedIds ?? new List<string>()).Select(id => new BatchRunManifestItem
            {
                CustomId = id,
                Model = this._batchState.SubmittedModels != null && this._batchState.SubmittedModels.TryGetValue(id, out var model) ? model : null,
                Role = this._batchState.SubmittedRoles != null && this._batchState.SubmittedRoles.TryGetValue(id, out var role) ? role : null,
                UnitKey = unitMap != null && unitMap.TryGetValue(id, out var unitKey) ? unitKey : null,
            }).ToList();

            var runInputHashes = this.StateManager.GetRunSnapshotHashes();
            var runBranchCounts = this.StateManager.GetRunSnapshotBranchCounts();

            return new BatchRunManifest
            {
                BatchId = submission?.BatchId,
                ProviderName = submission?.ProviderName ?? this._batchState.SubmittedProviderName,
                SubmittedAt = this._batchState.SubmissionTimestamp ?? submission?.SubmittedAt,
                ProviderSelection = this.GetRunProviderSelectionSnapshot() ?? this.SelectedProviderName,
                InputHashes = runInputHashes != null
                    ? new Dictionary<string, int>(runInputHashes, StringComparer.Ordinal)
                    : new Dictionary<string, int>(StringComparer.Ordinal),
                InputBranchCounts = runBranchCounts != null
                    ? new Dictionary<string, int>(runBranchCounts, StringComparer.Ordinal)
                    : new Dictionary<string, int>(StringComparer.Ordinal),
                RunInputExtensions = NormalizeRunInputExtensions(this.CaptureRunInputSnapshotExtensions()),
                Items = items,
                Outputs = CaptureManifestOutputs(this._batchState.SentinelTrees),
                DecodeContext = this.CaptureBatchDecodeContext()?.DeepClone() as JObject,
            };
        }

        /// <summary>
        /// Updates only the settlement-provenance fields of the durable manifest after an
        /// explicit user override rebases the active run input snapshot. Submission-time
        /// topology, item identity, timestamps, and decode context intentionally remain
        /// immutable because they describe the provider work already in flight.
        /// </summary>
        private void UpdateBatchManifestRunInputSnapshot()
        {
            var manifest = this._batchState.Manifest;
            if (manifest == null)
            {
                return;
            }

            var runInputHashes = this.StateManager.GetRunSnapshotHashes();
            var runBranchCounts = this.StateManager.GetRunSnapshotBranchCounts();

            manifest.ProviderSelection = this.GetRunProviderSelectionSnapshot() ?? this.SelectedProviderName;
            manifest.InputHashes = runInputHashes != null
                ? new Dictionary<string, int>(runInputHashes, StringComparer.Ordinal)
                : new Dictionary<string, int>(StringComparer.Ordinal);
            manifest.InputBranchCounts = runBranchCounts != null
                ? new Dictionary<string, int>(runBranchCounts, StringComparer.Ordinal)
                : new Dictionary<string, int>(StringComparer.Ordinal);
            manifest.RunInputExtensions = NormalizeRunInputExtensions(this.CaptureRunInputSnapshotExtensions());
            this.MarkDocumentModified();
        }

        /// <summary>Converts runtime sentinel trees into manifest topology DTOs.</summary>
        /// <param name="sentinelTrees">Runtime sentinel trees keyed by output parameter.</param>
        /// <returns>Manifest output topology.</returns>
        private static List<BatchRunManifestOutput> CaptureManifestOutputs(Dictionary<string, object> sentinelTrees)
        {
            var outputs = new List<BatchRunManifestOutput>();
            if (sentinelTrees == null)
            {
                return outputs;
            }

            foreach (var kvp in sentinelTrees)
            {
                var tree = kvp.Value switch
                {
                    GH_Structure<GH_String> stringTree => stringTree,
                    GH_Structure<IGH_Goo> gooTree => ToSentinelStringTree(gooTree),
                    IGH_Structure structure => ToSentinelStringTree(structure),
                    _ => null,
                };
                if (tree == null)
                {
                    continue;
                }

                var output = new BatchRunManifestOutput { ParamName = kvp.Key };
                foreach (var path in tree.Paths)
                {
                    var items = new List<string>();
                    foreach (var item in tree.get_Branch(path))
                    {
                        items.Add((item as GH_String)?.Value ?? item?.ToString() ?? string.Empty);
                    }

                    output.Branches.Add(new BatchRunManifestBranch
                    {
                        Path = path.Indices.ToArray(),
                        Items = items,
                    });
                }

                outputs.Add(output);
            }

            return outputs;
        }

        /// <summary>Materializes manifest output topology as runtime sentinel trees.</summary>
        /// <param name="manifest">Manifest to materialize.</param>
        /// <returns>Runtime sentinel trees keyed by output parameter.</returns>
        private static Dictionary<string, object> MaterializeManifestOutputs(BatchRunManifest manifest)
        {
            var trees = new Dictionary<string, object>(StringComparer.Ordinal);
            if (manifest == null)
            {
                return trees;
            }

            foreach (var output in manifest.Outputs)
            {
                var tree = new GH_Structure<GH_String>();
                foreach (var branch in output.Branches)
                {
                    var path = new GH_Path(branch.Path ?? Array.Empty<int>());
                    foreach (var item in branch.Items)
                    {
                        tree.Append(new GH_String(item ?? string.Empty), path);
                    }
                }

                trees[output.ParamName] = tree;
            }

            return trees;
        }

        /// <summary>Extracts custom ids directly from runtime sentinel trees.</summary>
        /// <param name="sentinelTrees">Runtime sentinel trees.</param>
        /// <returns>Custom ids in first-seen order.</returns>
        private List<string> ExtractTopologyCustomIds(Dictionary<string, object> sentinelTrees)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var result = new List<string>();
            foreach (var output in CaptureManifestOutputs(sentinelTrees))
            {
                foreach (var branch in output.Branches)
                {
                    foreach (var item in branch.Items)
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

        /// <summary>
        /// Installs a recovery manifest as the local durable batch metadata. This restores
        /// topology, decode context, per-item attribution, and submission-time input provenance
        /// without starting provider polling or inspecting live inputs.
        /// </summary>
        /// <param name="manifest">Manifest to install.</param>
        private void InstallBatchManifest(BatchRunManifest manifest)
        {
            if (manifest == null)
            {
                return;
            }

            this._batchState.Manifest = manifest;
            this._batchState.SentinelTrees = MaterializeManifestOutputs(manifest);
            this._batchState.SentinelIds = new HashSet<string>(manifest.GetTopologyCustomIds(), StringComparer.Ordinal);
            if (this._batchState.SentinelIds.Count == 0)
            {
                this._batchState.SentinelIds = new HashSet<string>(manifest.GetSubmittedCustomIds(), StringComparer.Ordinal);
            }

            this._batchState.SubmittedProviderName = manifest.ProviderName ?? this._batchState.SubmittedProviderName;
            this._batchState.SubmittedModels = manifest.Items
                .Where(i => !string.IsNullOrEmpty(i.CustomId) && !string.IsNullOrEmpty(i.Model))
                .GroupBy(i => i.CustomId, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First().Model, StringComparer.Ordinal);
            this._batchState.SubmittedRoles = manifest.Items
                .Where(i => !string.IsNullOrEmpty(i.CustomId) && !string.IsNullOrEmpty(i.Role))
                .GroupBy(i => i.CustomId, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First().Role, StringComparer.Ordinal);
            if (manifest.DecodeContext != null)
            {
                this.RestoreBatchDecodeContext(manifest.DecodeContext.DeepClone() as JObject);
            }
        }
    }
}
