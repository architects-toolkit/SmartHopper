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
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Parameters;
using Grasshopper.Kernel.Types;
using Newtonsoft.Json.Linq;
using SmartHopper.Components.Properties;
using SmartHopper.Core.ComponentBase;
using SmartHopper.Infrastructure.AIProviders;
using SmartHopper.ProviderSdk.AIProviders;
using SmartHopper.ProviderSdk.Logging;
namespace SmartHopper.Components.AI
{
    /// <summary>
    /// Stateless component that dynamically generates provider-specific extra input parameters
    /// based on the selected AI provider's registered <see cref="AIExtraDescriptor"/> set.
    /// Output is a JSON object string to connect to the Extras input of <see cref="AISettingsComponent"/>.
    /// </summary>
    public class AIExtraSettingsComponent : ProviderComponentBase, IGH_VariableParameterComponent
    {
        /// <summary>Provider name for which the current params were built.</summary>
        private string _builtForProvider;

        private bool _infrastructureReady = false;
        private bool _retryScheduled = false;
        private bool _rebuildScheduled = false;
        private System.Diagnostics.Stopwatch _retryStopwatch = new System.Diagnostics.Stopwatch();
        private CancellationTokenSource _cancellationTokenSource = new CancellationTokenSource();
        private const int MaxRetryDurationSeconds = 60;

        /// <inheritdoc/>
        public override Guid ComponentGuid => new Guid("8872AB8F-A76E-4FBB-96B8-1C3838D2C51B");

        /// <inheritdoc/>
        protected override Bitmap Icon => Resources.AIExtraSettings;

        /// <inheritdoc/>
        public override GH_Exposure Exposure => GH_Exposure.secondary;

        /// <inheritdoc/>
        public override IEnumerable<string> Keywords => new[] {
            "Extra Settings",
            "AI Extra Settings",
            "Advanced Settings",
            "Provider Settings",
            "Custom Settings",
        };

        /// <summary>Initializes a new instance of <see cref="AIExtraSettingsComponent"/>.</summary>
        public AIExtraSettingsComponent()
            : base(
                "Extra Settings",
                "Extras",
                "Configure provider-specific request options (such as reasoning effort, service tier, or safety settings) and output them as a JSON object for the AI Settings component.\nRight-click the component to select the target AI provider.",
                "SmartHopper",
                "A. AI")
        {
            this._retryStopwatch.Start();
        }

        /// <summary>
        /// Checks if the plugin infrastructure is ready for processing.
        /// Readiness means the provider infrastructure has completed initialization,
        /// regardless of whether any providers were successfully discovered.
        /// </summary>
        private bool IsInfrastructureReady()
        {
            try
            {
                var manager = ProviderManager.Instance;
                return manager != null && manager.IsInfrastructureReady;
            }
            catch (Exception ex)
            {
                Logger.For<AIExtraSettingsComponent>().Exception(ex, $"[AIExtraSettingsComponent] Infrastructure check failed: {ex.Message}");
                return false;
            }
        }

        /// <inheritdoc/>
        public override void RemovedFromDocument(GH_Document document)
        {
            // Cancel any pending retry operations
            this._cancellationTokenSource?.Cancel();
            this._cancellationTokenSource?.Dispose();
            base.RemovedFromDocument(document);
        }

        /// <inheritdoc/>
        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            // Dynamic inputs are added in RebuildInputParams; no static inputs.
        }

        /// <inheritdoc/>
        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddTextParameter("Extras", "X", "Provider-specific options serialized as a JSON object. Connect to the 'Extras' input on the AI Settings component.", GH_ParamAccess.item);
        }

        /// <inheritdoc/>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            // Check if infrastructure is ready
            this._infrastructureReady = this.IsInfrastructureReady();

            if (!this._infrastructureReady)
            {
                // Check if we've exceeded the retry duration
                if (this._retryStopwatch.Elapsed.TotalSeconds > MaxRetryDurationSeconds)
                {
                    // Max retry duration exceeded - show error and stop trying
                    this.AddRuntimeMessage(
                        GH_RuntimeMessageLevel.Error,
                        "Plugin infrastructure failed to initialize within 60 seconds. Please restart Rhino and try again.");
                    DA.SetData("Extras", "{}");
                    return;
                }

                // Schedule retry only if not already scheduled
                if (!this._retryScheduled)
                {
                    this._retryScheduled = true;
                    this.ScheduleRetry();
                }

                // Return empty extras while waiting
                DA.SetData("Extras", "{}");
                return;
            }

            var effectiveProvider = this.GetActualAIProviderName();

            // Rebuild inputs if provider changed
            if (effectiveProvider != this._builtForProvider)
            {
                var targetDescriptors = ProviderManager.Instance.GetExtraDescriptors(effectiveProvider).ToList();

                if (this.InputParamsMatchDescriptors(targetDescriptors))
                {
                    // Structure already matches the new provider: refresh metadata in
                    // place (no unregistration, so no wire isolation or downstream
                    // expiration) and continue this solve normally.
                    this.RefreshParamMetadata(targetDescriptors);
                    this._builtForProvider = effectiveProvider;
                }
                else
                {
                    // Parameter surgery mid-solution is illegal: unregistering inputs
                    // isolates wires and expires downstream objects inside the running
                    // solution. Defer the rebuild to just before the next solution starts.
                    this.ScheduleDeferredRebuild(effectiveProvider);
                    DA.SetData("Extras", "{}");
                    return;
                }
            }

            var descriptors = ProviderManager.Instance.GetExtraDescriptors(effectiveProvider).ToList();
            var extras = new JObject();

            // Build name-to-index map from actual params to handle provider switching
            // where param order may not match descriptor order
            var paramIndexByName = this.Params.Input
                .Select((p, idx) => new { p.Name, Index = idx })
                .ToDictionary(x => x.Name, x => x.Index);

            foreach (var d in descriptors)
            {
                // Skip if no param exists with this descriptor's key name
                if (!paramIndexByName.TryGetValue(d.Key, out int paramIndex))
                {
                    continue;
                }

                if (d.Type == typeof(bool))
                {
                    bool val = false;
                    if (DA.GetData(paramIndex, ref val))
                    {
                        extras[d.Key] = val;
                    }
                }
                else if (d.Type == typeof(int))
                {
                    int val = 0;
                    if (DA.GetData(paramIndex, ref val))
                    {
                        extras[d.Key] = val;
                    }
                }
                else if (d.Type == typeof(double))
                {
                    double val = double.NaN;
                    if (DA.GetData(paramIndex, ref val) && !double.IsNaN(val))
                    {
                        extras[d.Key] = val;
                    }
                }
                else
                {
                    string val = null;
                    if (DA.GetData(paramIndex, ref val) && !string.IsNullOrEmpty(val))
                    {
                        extras[d.Key] = val;
                    }
                }
            }

            DA.SetData("Extras", extras.Count > 0 ? extras.ToString(Newtonsoft.Json.Formatting.None) : "{}");
        }

        // ─── IGH_VariableParameterComponent ────────────────────────────────────────

        /// <inheritdoc/>
        public bool CanInsertParameter(GH_ParameterSide side, int index) => false;

        /// <inheritdoc/>
        public bool CanRemoveParameter(GH_ParameterSide side, int index) => false;

        /// <inheritdoc/>
        public IGH_Param CreateParameter(GH_ParameterSide side, int index) => null;

        /// <inheritdoc/>
        public bool DestroyParameter(GH_ParameterSide side, int index) => true;

        /// <inheritdoc/>
        public void VariableParameterMaintenance()
        {
            // Params are rebuilt in SolveInstance/RebuildInputParams
        }

        // ─── Provider selection ────────────────────────────────────────────────────

        /// <summary>
        /// Called when the provider selection changes.
        /// </summary>
        protected override void OnProviderChanged()
        {
            this.ScheduleDeferredRebuild(this.GetActualAIProviderName());
        }

        /// <summary>
        /// Determines whether the current input parameters already match the descriptor
        /// set structurally: same count, same keys in the same order, same value types.
        /// When true, no unregister/register surgery is needed.
        /// </summary>
        private bool InputParamsMatchDescriptors(IReadOnlyList<AIExtraDescriptor> descriptors)
        {
            var inputs = this.Params.Input.Where(x => x != null).ToList();
            if (inputs.Count != descriptors.Count)
            {
                return false;
            }

            for (int i = 0; i < descriptors.Count; i++)
            {
                if (inputs[i].Name != descriptors[i].Key)
                {
                    return false;
                }

                var expected = ExpectedParamType(descriptors[i].Type);
                if (inputs[i].GetType() != expected)
                {
                    return false;
                }
            }

            return true;
        }

        private static Type ExpectedParamType(Type descriptorType)
        {
            if (descriptorType == typeof(bool))
            {
                return typeof(Param_Boolean);
            }

            if (descriptorType == typeof(int))
            {
                return typeof(Param_Integer);
            }

            if (descriptorType == typeof(double))
            {
                return typeof(Param_Number);
            }

            return typeof(Param_String);
        }

        /// <summary>
        /// Updates descriptions and nicknames on existing parameters in place. Unlike
        /// unregistration, plain property mutation does not isolate wires or expire
        /// downstream objects, so it is safe inside a running solution.
        /// </summary>
        private void RefreshParamMetadata(IReadOnlyList<AIExtraDescriptor> descriptors)
        {
            var inputs = this.Params.Input.Where(x => x != null).ToList();
            for (int i = 0; i < descriptors.Count && i < inputs.Count; i++)
            {
                var d = descriptors[i];
                if (inputs[i].Name != d.Key)
                {
                    continue;
                }

                var fresh = this.CreateParamFromDescriptor(d);
                if (fresh == null)
                {
                    continue;
                }

                inputs[i].Description = fresh.Description;
                inputs[i].NickName = fresh.NickName;
            }
        }

        /// <summary>
        /// Schedules a parameter rebuild so it executes outside any running solution.
        /// Grasshopper invokes <see cref="GH_Document.ScheduleSolution"/> callbacks just
        /// before the scheduled solution starts, never during one, which makes them a
        /// safe point for parameter surgery.
        /// </summary>
        private void ScheduleDeferredRebuild(string providerName)
        {
            if (this._rebuildScheduled)
            {
                return;
            }

            var doc = this.OnPingDocument();
            if (doc == null)
            {
                // Not part of a document: no solution can be running, rebuild directly.
                this.RebuildInputParams(providerName);
                return;
            }

            this._rebuildScheduled = true;
            doc.ScheduleSolution(5, _ =>
            {
                this._rebuildScheduled = false;
                this.RebuildInputParams(providerName);
            });
        }

        internal void RebuildInputParams(string providerName)
        {
            // Guard: don't attempt to rebuild if infrastructure isn't ready
            if (!this.IsInfrastructureReady())
            {
                Logger.For<AIExtraSettingsComponent>().Warning("[AIExtraSettingsComponent] Skipping RebuildInputParams - infrastructure not ready");
                return;
            }

            var descriptors = ProviderManager.Instance.GetExtraDescriptors(providerName).ToList();

            if (this.InputParamsMatchDescriptors(descriptors))
            {
                // Nothing structural to do: refresh metadata without touching wires and
                // avoid the unregistration cascade entirely.
                this.RefreshParamMetadata(descriptors);
                this._builtForProvider = providerName;
                return;
            }

            // Params are always recreated so descriptions, allowed values and value
            // types never go stale when the provider's descriptor set differs from the
            // previous one (e.g. same key on two providers with different metadata).
            // Wires, display flags and persistent data are migrated by name so user
            // wiring and entered values survive the rebuild.
            var previous = this.Params.Input.Where(p => p != null).ToList();
            var sourcesByName = previous.ToDictionary(p => p.Name, p => p.Sources.ToList());
            var previousByName = previous.GroupBy(p => p.Name).ToDictionary(g => g.Key, g => g.First());

            foreach (var p in previous)
            {
                this.Params.UnregisterInputParameter(p, true);
            }

            for (int i = 0; i < descriptors.Count; i++)
            {
                var d = descriptors[i];
                var param = this.CreateParamFromDescriptor(d);
                if (param == null)
                {
                    continue;
                }

                if (previousByName.TryGetValue(d.Key, out var oldParam))
                {
                    MigrateParamState(oldParam, param, sourcesByName[d.Key]);
                }

                this.Params.RegisterInputParam(param, i);
            }

            this._builtForProvider = providerName;
            this.Params.OnParametersChanged();
        }

        /// <summary>
        /// Migrates wiring, display flags and persistent data from a discarded input
        /// parameter to its freshly created replacement.
        /// </summary>
        /// <param name="oldParam">The param being replaced.</param>
        /// <param name="newParam">The newly created param.</param>
        /// <param name="sources">Sources wired to the old param, captured before it was unregistered.</param>
        private static void MigrateParamState(IGH_Param oldParam, IGH_Param newParam, List<IGH_Param> sources)
        {
            foreach (var source in sources)
            {
                newParam.AddSource(source);
            }

            newParam.DataMapping = oldParam.DataMapping;
            newParam.Simplify = oldParam.Simplify;
            newParam.Reverse = oldParam.Reverse;
            newParam.WireDisplay = oldParam.WireDisplay;

            // Persistent data only migrates when the concrete param type is unchanged;
            // carrying data across a changed value type would seed invalid values.
            switch (oldParam)
            {
                case Param_Boolean oldBool when newParam is Param_Boolean newBool:
                    CopyPersistentData(oldBool, newBool);
                    break;
                case Param_Integer oldInt when newParam is Param_Integer newInt:
                    CopyPersistentData(oldInt, newInt);
                    break;
                case Param_Number oldNumber when newParam is Param_Number newNumber:
                    CopyPersistentData(oldNumber, newNumber);
                    break;
                case Param_String oldString when newParam is Param_String newString:
                    CopyPersistentData(oldString, newString);
                    break;
            }
        }

        /// <summary>
        /// Copies all persistent data branches from one param to another of the same type.
        /// </summary>
        private static void CopyPersistentData<T>(GH_PersistentParam<T> from, GH_PersistentParam<T> to)
            where T : class, IGH_Goo
        {
            to.PersistentData.MergeStructure(from.PersistentData);
        }

        /// <summary>
        /// Schedules a retry by delaying 2 seconds and then expiring the solution.
        /// </summary>
        private void ScheduleRetry()
        {
            // Use Task.Delay with cancellation support and explicit scheduler
            System.Threading.Tasks.Task.Delay(2000, this._cancellationTokenSource.Token)
                .ContinueWith(_ =>
                {
                    if (this._cancellationTokenSource.Token.IsCancellationRequested)
                    {
                        return;
                    }

                    try
                    {
                        Rhino.RhinoApp.InvokeOnUiThread(() =>
                        {
                            try
                            {
                                // Only expire if the component is still in the document
                                if (this.OnPingDocument() != null && !this.Locked)
                                {
                                    this._retryScheduled = false;
                                    this.ExpireSolutionCooperative();
                                }
                            }
                            catch (Exception ex)
                            {
                                Logger.For<AIExtraSettingsComponent>().Exception(ex, $"[AIExtraSettingsComponent] Error during solution expiration: {ex.Message}");
                                this._retryScheduled = false;
                            }
                        });
                    }
                    catch (Exception ex)
                    {
                        Logger.For<AIExtraSettingsComponent>().Exception(ex, $"[AIExtraSettingsComponent] Error during retry scheduling: {ex.Message}");
                        this._retryScheduled = false;
                    }
                }, System.Threading.Tasks.TaskScheduler.Default);
        }

        private IGH_Param CreateParamFromDescriptor(AIExtraDescriptor d)
        {
            IGH_Param param = null;

            // Descriptor defaults are documented in the tooltip only. Seeding them as
            // persistent data would make DA.GetData() return values the user never set,
            // force-sending provider defaults (e.g. reasoning_effort) when no extra was configured.
            var description = d.DefaultValue != null
                ? $"{d.Description}\nDefault: {d.DefaultValue}"
                : d.Description;

            if (d.Type == typeof(bool))
            {
                param = new Param_Boolean { Name = d.Key, NickName = d.Key, Description = description, Access = GH_ParamAccess.item, Optional = true };
            }
            else if (d.Type == typeof(int))
            {
                param = new Param_Integer { Name = d.Key, NickName = d.Key, Description = description, Access = GH_ParamAccess.item, Optional = true };
            }
            else if (d.Type == typeof(double))
            {
                param = new Param_Number { Name = d.Key, NickName = d.Key, Description = description, Access = GH_ParamAccess.item, Optional = true };
            }
            else
            {
                var p = new Param_String { Name = d.Key, NickName = d.Key, Description = description, Access = GH_ParamAccess.item, Optional = true };
                if (d.AllowedValues != null && d.AllowedValues.Length > 0)
                {
                    p.Description += $"\nAllowed values: {string.Join(", ", d.AllowedValues)}";
                }

                param = p;
            }

            return param;
        }
    }
}
