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

using System.Linq;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;

namespace SmartHopper.Core.ComponentBase.Batch
{
    /// <summary>
    /// Tree-merge helpers used when provenance-built output trees and sentinel-built
    /// recovery trees describe overlapping but not identical topology.
    /// </summary>
    internal static class BatchTreeMerge
    {
        /// <summary>
        /// Appends branches present in <paramref name="source"/> but entirely absent
        /// from <paramref name="target"/>. Existing target branches always win; this
        /// merge is only for additive recovery topology such as the final plain-list
        /// branch, never for overwriting canonical fragment placements.
        /// </summary>
        /// <typeparam name="T">Goo item type.</typeparam>
        /// <param name="target">Canonical target tree.</param>
        /// <param name="source">Sentinel-walk source tree.</param>
        public static void AppendMissingBranches<T>(GH_Structure<T> target, GH_Structure<T> source)
            where T : IGH_Goo
        {
            if (target == null || source == null)
            {
                return;
            }

            foreach (var path in source.Paths)
            {
                var exists = target.Paths.Any(existing => existing.Indices.SequenceEqual(path.Indices));
                if (exists)
                {
                    continue;
                }

                foreach (var item in source.get_Branch(path).Cast<T>())
                {
                    target.Append(item, path);
                }
            }
        }
    }
}
