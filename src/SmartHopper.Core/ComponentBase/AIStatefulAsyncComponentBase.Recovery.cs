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
using SmartHopper.Core.ComponentBase.Batch;
using SmartHopper.Core.ComponentBase.Contracts;

namespace SmartHopper.Core.ComponentBase
{
    /// <summary>
    /// Recovery-topology construction for manual batch-result imports.
    /// </summary>
    public abstract partial class AIStatefulAsyncComponentBase
    {
        /// <summary>
        /// Builds the sentinel topology used to apply a result artifact. Durable manifest
        /// topology is authoritative when present; unmatched artifact ids are appended as
        /// one plain list in a final recovery branch. When no topology exists, every result
        /// is placed in that plain-list branch so recovery never depends on live inputs.
        /// </summary>
        /// <param name="resultIds">Artifact ids in file order.</param>
        /// <returns>Recovery topology and matching statistics.</returns>
        private BatchRecoveryTopology BuildRecoveryTopology(IReadOnlyList<string> resultIds)
        {
            var manifest = this._batchState.Manifest;
            var sourceOutputs = manifest?.HasTopology == true
                ? manifest.Outputs
                : CaptureManifestOutputs(this._batchState.SentinelTrees);
            var outputs = CloneManifestOutputs(sourceOutputs);

            // A manifest imported onto an incompatible component is not usable
            // positional topology: its primary channel does not exist here. Treat
            // it as absent rather than hiding every result inside an output tree
            // the component can never publish; the artifact still degrades to the
            // required plain-list recovery branch.
            var componentOutputNames = new HashSet<string>(
                this.Params?.Output?
                    .Where(p => p != null)
                    .Select(p => p.Name) ?? Enumerable.Empty<string>(),
                StringComparer.Ordinal);
            if (!outputs.Any(o => o.Branches.Count > 0 && componentOutputNames.Contains(o.ParamName)))
            {
                outputs = new List<BatchRunManifestOutput>();
            }

            var topologyIds = outputs
                .SelectMany(o => o.Branches)
                .SelectMany(b => b.Items)
                .Select(i => BatchSentinel.TryExtract(i, out var id) ? id : null)
                .Where(id => !string.IsNullOrEmpty(id))
                .Distinct(StringComparer.Ordinal)
                .ToList();
            var topologyIdSet = new HashSet<string>(topologyIds, StringComparer.Ordinal);
            var unmatched = (resultIds ?? new List<string>())
                .Where(id => !string.IsNullOrEmpty(id) && !topologyIdSet.Contains(id))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            var primaryOutputName = outputs.FirstOrDefault(o => o.Branches.Count > 0)?.ParamName
                ?? this.GetFallbackPrimaryOutputName();
            var primary = outputs.FirstOrDefault(o => string.Equals(o.ParamName, primaryOutputName, StringComparison.Ordinal));
            if (primary == null)
            {
                primary = new BatchRunManifestOutput { ParamName = primaryOutputName };
                outputs.Insert(0, primary);
            }

            if (unmatched.Count > 0)
            {
                var recoveryPath = GetRecoveryBranchPath(primary);
                var branch = primary.Branches.FirstOrDefault(b => (b.Path ?? Array.Empty<int>()).SequenceEqual(recoveryPath));
                if (branch == null)
                {
                    branch = new BatchRunManifestBranch { Path = recoveryPath };
                    primary.Branches.Add(branch);
                }

                foreach (var id in unmatched)
                {
                    branch.Items.Add(BatchSentinel.Wrap(id));
                }
            }

            var topologyManifest = new BatchRunManifest { Outputs = outputs };
            return new BatchRecoveryTopology
            {
                SentinelTrees = MaterializeManifestOutputs(topologyManifest),
                PrimaryOutputName = primaryOutputName,
                OriginalTopologyIds = topologyIds,
                UnmatchedIds = unmatched,
                HadTopology = topologyIds.Count > 0,
            };
        }

        /// <summary>Chooses the component's primary user output without relying on live input data.</summary>
        /// <returns>First non-metrics output name, or Result as a defensive fallback.</returns>
        private string GetFallbackPrimaryOutputName()
        {
            var output = this.Params?.Output?
                .FirstOrDefault(p => p != null && !string.Equals(p.Name, WellKnownInputs.Metrics, StringComparison.Ordinal));
            return output?.Name ?? "Result";
        }

        private static List<BatchRunManifestOutput> CloneManifestOutputs(List<BatchRunManifestOutput> source)
        {
            return (source ?? new List<BatchRunManifestOutput>()).Select(output => new BatchRunManifestOutput
            {
                ParamName = output.ParamName,
                Branches = (output.Branches ?? new List<BatchRunManifestBranch>()).Select(branch => new BatchRunManifestBranch
                {
                    Path = (branch.Path ?? Array.Empty<int>()).ToArray(),
                    Items = new List<string>(branch.Items ?? new List<string>()),
                }).ToList(),
            }).ToList();
        }

        private static int[] GetRecoveryBranchPath(BatchRunManifestOutput primary)
        {
            var maxRoot = -1;
            foreach (var branch in primary.Branches)
            {
                var indices = branch.Path ?? Array.Empty<int>();
                if (indices.Length > 0)
                {
                    maxRoot = Math.Max(maxRoot, indices[0]);
                }
            }

            return new[] { maxRoot + 1 };
        }

        /// <summary>Recovery topology plus artifact matching facts.</summary>
        private sealed class BatchRecoveryTopology
        {
            /// <summary>Gets or sets runtime sentinel trees.</summary>
            public Dictionary<string, object> SentinelTrees { get; set; }

            /// <summary>Gets or sets the primary output name.</summary>
            public string PrimaryOutputName { get; set; }

            /// <summary>Gets or sets ids already represented by durable topology.</summary>
            public List<string> OriginalTopologyIds { get; set; } = new List<string>();

            /// <summary>Gets or sets artifact ids appended to the recovery branch.</summary>
            public List<string> UnmatchedIds { get; set; } = new List<string>();

            /// <summary>Gets or sets a value indicating whether durable topology existed.</summary>
            public bool HadTopology { get; set; }
        }
    }
}
