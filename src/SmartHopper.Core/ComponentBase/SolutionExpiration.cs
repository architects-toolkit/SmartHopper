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

using System.Runtime.CompilerServices;
using Grasshopper.Kernel;

namespace SmartHopper.Core.ComponentBase
{
    /// <summary>
    /// Cooperative replacement for direct <c>ExpireSolution(true)</c> calls.
    /// <para>
    /// Expiring an object while a solution is running is illegal in Grasshopper and raises the
    /// "object expired during a solution" breakpoint. This helper tracks per-document solution
    /// state through the <see cref="GH_Document.SolutionStart"/>/<see cref="GH_Document.SolutionEnd"/>
    /// events and, whenever a solution might be active, defers the expiration through
    /// <see cref="GH_Document.ScheduleSolution(int, GH_Document.GH_ScheduleDelegate)"/> — which the
    /// Grasshopper API guarantees starts only after the current solution completes. When the document
    /// is known to be idle, the expiration is applied immediately, preserving the original behavior.
    /// </para>
    /// <para>
    /// Documents are pessimistically treated as busy until idleness is proven (a solution end or a
    /// schedule callback firing), because tracking may attach while the initial solution is already
    /// running and the matching start event can never be observed. The cost is at most one deferred
    /// expiration per document.
    /// </para>
    /// <para>
    /// Known limitation: per the Grasshopper API, a pending schedule is erased if another solution is
    /// triggered before it matures. In that rare case one expiration can be lost (the object simply
    /// stays unexpired until something else expires it). This is strictly safer than the previous
    /// behavior, which crashed with a solution breakpoint in the same circumstances.
    /// </para>
    /// <para>
    /// Must be called on the Rhino UI thread, same as the underlying Grasshopper APIs.
    /// </para>
    /// </summary>
    public static class SolutionExpiration
    {
        /// <summary>
        /// Delay in milliseconds for deferred expirations. Small enough to be imperceptible,
        /// large enough to stay clear of the recursive delay-zero scheduling path.
        /// </summary>
        private const int CooperativeDelayMs = 5;

        // ConditionalWeakTable so entries are collected with their documents; closed
        // documents must not be kept alive by this cache.
        private static readonly ConditionalWeakTable<GH_Document, DocumentState> States =
            new ConditionalWeakTable<GH_Document, DocumentState>();

        private sealed class DocumentState
        {
            /// <summary>
            /// Whether a solution is or might be running. Starts pessimistically busy until
            /// idleness is proven by an observed solution end or a fired schedule callback.
            /// </summary>
            public volatile bool Busy = true;
        }

        /// <summary>
        /// Expires the object and requests a new solution, deferring cooperatively through
        /// <see cref="GH_Document.ScheduleSolution(int, GH_Document.GH_ScheduleDelegate)"/>
        /// whenever a solution might currently be running.
        /// </summary>
        /// <param name="obj">The document object to expire. Nulls are ignored.</param>
        public static void ExpireSolutionCooperative(this IGH_DocumentObject obj)
        {
            if (obj == null)
            {
                return;
            }

            var doc = obj.OnPingDocument();
            if (doc == null)
            {
                // Not part of a document: no solution can be running on it.
                obj.ExpireSolution(true);
                return;
            }

            var state = States.GetValue(doc, Subscribe);
            if (!state.Busy)
            {
                obj.ExpireSolution(true);
                return;
            }

            doc.ScheduleSolution(CooperativeDelayMs, _ =>
            {
                // The callback fires outside any solution, immediately before the scheduled
                // solution starts. Expiring without a recompute request is enough: the imminent
                // scheduled solution picks the object up.
                state.Busy = false;
                obj.ExpireSolution(false);
            });
        }

        private static DocumentState Subscribe(GH_Document doc)
        {
            var state = new DocumentState();
            doc.SolutionStart += (sender, args) => state.Busy = true;
            doc.SolutionEnd += (sender, args) => state.Busy = false;
            return state;
        }
    }
}
