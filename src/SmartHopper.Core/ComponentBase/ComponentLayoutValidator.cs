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
using System.Collections.Concurrent;
using System.Linq;
using Grasshopper.Kernel;
using SmartHopper.ProviderSdk.Logging;

namespace SmartHopper.Core.ComponentBase
{
    /// <summary>
    /// Validates that a component instance's parameter layout matches the layout
    /// its current code version registers. Documents saved by older builds keep
    /// their original parameter layout; when the component code later gains,
    /// renames, or reorders parameters, the stale instance no longer matches and
    /// name-based input lookups fail at runtime.
    /// </summary>
    public static class ComponentLayoutValidator
    {
        private sealed class ExpectedLayout
        {
            public string[] Inputs = Array.Empty<string>();
            public string[] Outputs = Array.Empty<string>();
            public bool ProbeFailed;
        }

        private static readonly ConcurrentDictionary<Type, ExpectedLayout> LayoutCache =
            new ConcurrentDictionary<Type, ExpectedLayout>();

        /// <summary>
        /// Compares the instance's input and output parameter names (in order) with a
        /// freshly constructed probe of the same component type.
        /// </summary>
        /// <param name="component">The component instance to validate.</param>
        /// <returns>
        /// A human-readable description of the mismatch, or <c>null</c> when the layout
        /// matches or cannot be determined (variable-parameter components, probe failure).
        /// </returns>
        public static string ValidateLayout(GH_Component component)
        {
            if (component == null)
            {
                return null;
            }

            // Variable-parameter components legitimately deviate from the registered layout.
            if (component is IGH_VariableParameterComponent)
            {
                return null;
            }

            var type = component.GetType();
            var expected = LayoutCache.GetOrAdd(type, ProbeLayout);
            if (expected.ProbeFailed)
            {
                return null;
            }

            var actualInputs = component.Params.Input.Select(p => p.Name).ToArray();
            var actualOutputs = component.Params.Output.Select(p => p.Name).ToArray();

            var inputMismatch = !expected.Inputs.SequenceEqual(actualInputs);
            var outputMismatch = !expected.Outputs.SequenceEqual(actualOutputs);
            if (!inputMismatch && !outputMismatch)
            {
                return null;
            }

            if (inputMismatch)
            {
                return $"inputs [{string.Join(", ", actualInputs)}] vs expected [{string.Join(", ", expected.Inputs)}]";
            }

            return $"outputs [{string.Join(", ", actualOutputs)}] vs expected [{string.Join(", ", expected.Outputs)}]";
        }

        /// <summary>
        /// The standard warning text for a stale component instance.
        /// </summary>
        public static string StaleLayoutWarning(GH_Component component, string mismatch)
        {
            var name = component?.Name ?? "component";
            return $"This '{name}' instance was placed by an older version and its parameter layout is outdated ({mismatch}). Delete it and place a new one from the component panel; recomputing cannot fix this.";
        }

        /// <summary>
        /// Checks whether a named input parameter exists on the component instance.
        /// Use before name-based <c>DA.GetData</c> calls so stale instances degrade
        /// gracefully instead of throwing <see cref="IndexOutOfRangeException"/>.
        /// </summary>
        public static bool HasInputParameter(GH_Component component, string name)
        {
            return component != null && component.Params.IndexOfInputParam(name) >= 0;
        }

        private static ExpectedLayout ProbeLayout(Type type)
        {
            var layout = new ExpectedLayout();
            try
            {
                if (Activator.CreateInstance(type) is GH_Component probe)
                {
                    layout.Inputs = probe.Params.Input.Select(p => p.Name).ToArray();
                    layout.Outputs = probe.Params.Output.Select(p => p.Name).ToArray();
                }
                else
                {
                    layout.ProbeFailed = true;
                }
            }
            catch (Exception ex)
            {
                Logger.Trace("ComponentLayoutValidator", $"[ComponentLayoutValidator] Probe construction failed for {type.Name}: {ex.Message}");
                layout.ProbeFailed = true;
            }

            return layout;
        }
    }
}
