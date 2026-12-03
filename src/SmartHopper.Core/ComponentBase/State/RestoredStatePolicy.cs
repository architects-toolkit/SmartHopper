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

namespace SmartHopper.Core.ComponentBase.State
{
    /// <summary>
    /// Pure state-machine policy for deciding how persisted component state is
    /// interpreted on the first solve after file restoration. Kept independent
    /// of Grasshopper component types so the contract can be unit-tested without
    /// loading Rhino/Grasshopper assemblies.
    /// </summary>
    internal static class RestoredStatePolicy
    {
        /// <summary>
        /// Determines whether a restored <see cref="ComponentState.Processing"/> component must
        /// remain in Processing despite having no persistent outputs yet.
        /// </summary>
        /// <param name="persistentOutputCount">Number of restored persistent output channels.</param>
        /// <param name="state">Restored current state.</param>
        /// <param name="hasAsyncWorkInFlight">Whether asynchronous work was restored.</param>
        /// <returns><c>true</c> when the Processing state must be preserved.</returns>
        internal static bool ShouldPreserveProcessingWithoutOutputs(
            int persistentOutputCount,
            ComponentState state,
            bool hasAsyncWorkInFlight)
        {
            return persistentOutputCount == 0
                && state == ComponentState.Processing
                && hasAsyncWorkInFlight;
        }
    }
}
