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

namespace SmartHopper.Core.ComponentBase.Batch
{
    /// <summary>Builds <see cref="BatchRecoveryPlan"/> values without Grasshopper types.</summary>
    internal static class BatchRecoveryPlanner
    {
        /// <summary>
        /// Builds the effective recovery topology for result artifact ids. Only the
        /// durable manifest may supply original positions. Runtime sentinel trees are
        /// intentionally outside this contract because topology-less recovery writes a
        /// synthetic plain-list branch there; treating that branch as original topology
        /// would suppress the plain-list warning and misreport later imports as matched.
        /// </summary>
        /// <param name="manifest">Durable batch manifest, when available.</param>
        /// <param name="resultIds">Artifact ids in file order.</param>
        /// <param name="componentOutputNames">Output names exposed by the current component.</param>
        /// <param name="fallbackPrimaryOutputName">Primary output to use when no topology exists.</param>
        /// <returns>The recovery topology and artifact matching facts.</returns>
        public static BatchRecoveryPlan Plan(
            BatchRunManifest? manifest,
            IReadOnlyList<string>? resultIds,
            IEnumerable<string>? componentOutputNames,
            string? fallbackPrimaryOutputName)
        {
            var sourceOutputs = manifest?.HasTopology == true
                ? manifest.Outputs
                : new List<BatchRunManifestOutput>();
            var outputs = CloneOutputs(sourceOutputs);

            // A manifest imported onto an incompatible component is not usable
            // positional topology: its channels do not exist here. Treat it as
            // absent rather than hiding results inside unpublished output trees.
            var validOutputNames = new HashSet<string>(
                componentOutputNames ?? Enumerable.Empty<string>(),
                StringComparer.Ordinal);
            if (!outputs.Any(o => o.Branches.Count > 0 && validOutputNames.Contains(o.ParamName)))
            {
                outputs = new List<BatchRunManifestOutput>();
            }

            var topologyIds = new List<string>();
            var seenTopologyIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var output in outputs)
            {
                foreach (var branch in output.Branches)
                {
                    foreach (var item in branch.Items)
                    {
                        if (BatchSentinel.TryExtract(item, out var id) && seenTopologyIds.Add(id))
                        {
                            topologyIds.Add(id);
                        }
                    }
                }
            }

            var topologyIdSet = new HashSet<string>(topologyIds, StringComparer.Ordinal);
            var unmatched = (resultIds ?? new List<string>())
                .Where(id => !string.IsNullOrEmpty(id) && !topologyIdSet.Contains(id))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            var primaryOutputName = outputs.FirstOrDefault(o => o.Branches.Count > 0)?.ParamName
                ?? fallbackPrimaryOutputName
                ?? "Result";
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

            return new BatchRecoveryPlan
            {
                Outputs = outputs,
                PrimaryOutputName = primaryOutputName,
                OriginalTopologyIds = topologyIds,
                UnmatchedIds = unmatched,
                HadTopology = topologyIds.Count > 0,
            };
        }

        private static List<BatchRunManifestOutput> CloneOutputs(List<BatchRunManifestOutput>? source)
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
    }
}
