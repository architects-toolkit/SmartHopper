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

using System.Collections.Generic;

namespace SmartHopper.Core.ComponentBase.Batch
{
    /// <summary>
    /// Grasshopper-free recovery topology plan. The durable batch manifest is the
    /// only authority for original positions; unmatched artifacts are appended to
    /// one final plain-list branch so paid results are never discarded.
    /// </summary>
    internal sealed class BatchRecoveryPlan
    {
        /// <summary>Gets or sets the effective output topology to materialize.</summary>
        public List<BatchRunManifestOutput> Outputs { get; set; } = new List<BatchRunManifestOutput>();

        /// <summary>Gets or sets the primary output used for the recovery branch.</summary>
        public string PrimaryOutputName { get; set; } = string.Empty;

        /// <summary>Gets or sets ids represented by durable topology.</summary>
        public List<string> OriginalTopologyIds { get; set; } = new List<string>();

        /// <summary>Gets or sets artifact ids appended to the recovery branch.</summary>
        public List<string> UnmatchedIds { get; set; } = new List<string>();

        /// <summary>Gets or sets a value indicating whether durable topology existed.</summary>
        public bool HadTopology { get; set; }
    }
}
