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
            var componentOutputNames = this.Params?.Output?
                .Where(p => p != null)
                .Select(p => p.Name) ?? Enumerable.Empty<string>();
            var plan = BatchRecoveryPlanner.Plan(
                this._batchState.Manifest,
                resultIds,
                componentOutputNames,
                this.GetFallbackPrimaryOutputName());
            var topologyManifest = new BatchRunManifest { Outputs = plan.Outputs };

            return new BatchRecoveryTopology
            {
                SentinelTrees = MaterializeManifestOutputs(topologyManifest),
                PrimaryOutputName = plan.PrimaryOutputName,
                OriginalTopologyIds = plan.OriginalTopologyIds,
                UnmatchedIds = plan.UnmatchedIds,
                HadTopology = plan.HadTopology,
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

        /// <summary>Recovery topology plus artifact matching facts.</summary>
        private sealed class BatchRecoveryTopology
        {
            /// <summary>Gets or sets runtime sentinel trees.</summary>
            public Dictionary<string, object> SentinelTrees { get; set; } = new Dictionary<string, object>(StringComparer.Ordinal);

            /// <summary>Gets or sets the primary output name.</summary>
            public string PrimaryOutputName { get; set; } = string.Empty;

            /// <summary>Gets or sets ids already represented by durable topology.</summary>
            public List<string> OriginalTopologyIds { get; set; } = new List<string>();

            /// <summary>Gets or sets artifact ids appended to the recovery branch.</summary>
            public List<string> UnmatchedIds { get; set; } = new List<string>();

            /// <summary>Gets or sets a value indicating whether durable topology existed.</summary>
            public bool HadTopology { get; set; }
        }
    }
}
