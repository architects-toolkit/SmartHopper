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

namespace SmartHopper.Core.Tests.ComponentBase
{
    using SmartHopper.Core.ComponentBase.State;
    using Xunit;

    /// <summary>
    /// Unit tests for restored component-state preservation rules.
    /// </summary>
    public class StatefulRestorationTests
    {
#if NET7_WINDOWS
        [Fact(DisplayName = "Stateful restoration preserves Processing for outputless async work [Windows]")]
#else
        [Fact(DisplayName = "Stateful restoration preserves Processing for outputless async work [Core]")]
#endif
        public void ShouldPreserveRestoredProcessingWithoutOutputs_ReturnsTrueForActiveAsyncWork()
        {
            var preserve = RestoredStatePolicy.ShouldPreserveProcessingWithoutOutputs(
                persistentOutputCount: 0,
                ComponentState.Processing,
                hasAsyncWorkInFlight: true);

            Assert.True(preserve);
        }

#if NET7_WINDOWS
        [Theory(DisplayName = "Stateful restoration rejects inactive or output-bearing restoration [Windows]")]
#else
        [Theory(DisplayName = "Stateful restoration rejects inactive or output-bearing restoration [Core]")]
#endif
        [InlineData(0, ComponentState.Processing, false)]
        [InlineData(0, ComponentState.NeedsRun, true)]
        [InlineData(0, ComponentState.Completed, true)]
        [InlineData(1, ComponentState.Processing, true)]
        public void ShouldPreserveRestoredProcessingWithoutOutputs_ReturnsFalseOtherwise(
            int persistentOutputCount,
            ComponentState state,
            bool hasAsyncWorkInFlight)
        {
            var preserve = RestoredStatePolicy.ShouldPreserveProcessingWithoutOutputs(
                persistentOutputCount,
                state,
                hasAsyncWorkInFlight);

            Assert.False(preserve);
        }
    }
}
