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
using System.Threading.Tasks;
using GhJSON.Core.SchemaModels;
using GhJSON.Grasshopper;
using GhJSON.Grasshopper.Serialization;
using Grasshopper;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Special;
using Newtonsoft.Json.Linq;
using Rhino;
using SmartHopper.Core.ComponentBase;
using SmartHopper.ProviderSdk.Logging;
namespace SmartHopper.Core.Grasshopper.Utils.Canvas
{
    /// <summary>
    /// Utilities for manipulating Grasshopper component preview state.
    /// </summary>
    public static class ComponentManipulation
    {
        /// <summary>
        /// Outcome of a canvas object manipulation attempt (<see cref="PulseObject"/>,
        /// <see cref="SetObjectValue"/>). Each method documents which values it can return.
        /// </summary>
        public enum ObjectManipulationResult
        {
            /// <summary>The operation was applied.</summary>
            Success,

            /// <summary>No document object exists for the supplied GUID.</summary>
            NotFound,

            /// <summary>The object does not support the requested operation.</summary>
            Unsupported,

            /// <summary>The object is locked, so the operation was skipped.</summary>
            Locked,

            /// <summary>A solution is currently in progress; the operation was not attempted.</summary>
            Busy,

            /// <summary>The mutation could not be applied safely.</summary>
            Failed,
        }

        /// <summary>
        /// Set preview state of a Grasshopper component by GUID.
        /// </summary>
        /// <param name="guid">GUID of the component.</param>
        /// <param name="previewOn">True to show preview, false to hide.</param>
        /// <param name="redraw">True to redraw canvas immediately.</param>
        public static void SetComponentPreview(Guid guid, bool previewOn, bool redraw = true)
        {
            Logger.Trace(typeof(ComponentManipulation).FullName, $"[ComponentManipulation] SetComponentPreview: guid={guid}, previewOn={previewOn}");
            var obj = CanvasAccess.FindInstance(guid);
            Logger.Trace(typeof(ComponentManipulation).FullName, obj != null
                ? $"[ComponentManipulation] Found object of type {obj.GetType().Name}"
                : "[ComponentManipulation] Found null object");
            if (obj is GH_Component component)
            {
                Logger.Trace(typeof(ComponentManipulation).FullName, $"[ComponentManipulation] Component.IsPreviewCapable={component.IsPreviewCapable}, Hidden={component.Hidden}");
                if (component.IsPreviewCapable)
                {
                    obj.RecordUndoEvent("[SH] Set Component Preview");
                    component.Hidden = !previewOn;
                    Logger.Trace(typeof(ComponentManipulation).FullName, $"[ComponentManipulation] New Hidden={component.Hidden}");
                    if (redraw)
                    {
                        Instances.RedrawCanvas();
                        Logger.Trace(typeof(ComponentManipulation).FullName, "[ComponentManipulation] Canvas redrawn");
                    }
                }
                else
                {
                    Logger.Trace(typeof(ComponentManipulation).FullName, "[ComponentManipulation] Component is not preview capable");
                }
            }
            else if (obj is IGH_Param param)
            {
                Logger.Trace(typeof(ComponentManipulation).FullName, $"[ComponentManipulation] IGH_Param found: {param.GetType().Name}");

                // Check if the parameter implements IGH_PreviewObject for preview capabilities
                if (param is IGH_PreviewObject paramPreview)
                {
                    Logger.Trace(typeof(ComponentManipulation).FullName, $"[ComponentManipulation] IGH_Param.Hidden={paramPreview.Hidden}, IsPreviewCapable={paramPreview.IsPreviewCapable}");
                    if (paramPreview.IsPreviewCapable)
                    {
                        obj.RecordUndoEvent("[SH] Set Parameter Preview");
                        paramPreview.Hidden = !previewOn;
                        Logger.Trace(typeof(ComponentManipulation).FullName, $"[ComponentManipulation] New Hidden={paramPreview.Hidden}");
                        if (redraw)
                        {
                            Instances.RedrawCanvas();
                            Logger.Trace(typeof(ComponentManipulation).FullName, "[ComponentManipulation] Canvas redrawn");
                        }
                    }
                    else
                    {
                        Logger.Trace(typeof(ComponentManipulation).FullName, "[ComponentManipulation] IGH_Param is not preview capable");
                    }
                }
                else
                {
                    Logger.Trace(typeof(ComponentManipulation).FullName, "[ComponentManipulation] IGH_Param does not implement IGH_PreviewObject");
                }
            }
            else
            {
                Logger.Trace(typeof(ComponentManipulation).FullName, "[ComponentManipulation] Object is not previewable (not a GH_DocumentObject)");
            }
        }

        /// <summary>
        /// Set lock state of a Grasshopper component by GUID.
        /// The mutation and canvas redraw are marshalled to the UI thread so the method is
        /// safe to call from AI-tool and MCP dispatcher threads.
        /// </summary>
        /// <param name="guid">GUID of the component.</param>
        /// <param name="locked">True to lock (disable), false to unlock (enable).</param>
        /// <param name="redraw">True to redraw canvas immediately.</param>
        public static void SetComponentLock(Guid guid, bool locked, bool redraw = true)
        {
            Logger.Trace(typeof(ComponentManipulation).FullName, $"[ComponentManipulation] SetComponentLock: guid={guid}, locked={locked}");
            UiThreadMarshal.RunAndWait(() =>
            {
                var obj = CanvasAccess.FindInstance(guid);
                Logger.Trace(typeof(ComponentManipulation).FullName, obj != null
                    ? $"[ComponentManipulation] Found object of type {obj.GetType().Name}"
                    : "[ComponentManipulation] Found null object");
                if (obj is GH_Component component)
                {
                    Logger.Trace(typeof(ComponentManipulation).FullName, $"[ComponentManipulation] Component.Locked={component.Locked}");
                    obj.RecordUndoEvent("[SH] Set Component Lock");
                    component.Locked = locked;
                    Logger.Trace(typeof(ComponentManipulation).FullName, $"[ComponentManipulation] New Locked={component.Locked}");
                    if (redraw)
                    {
                        Instances.RedrawCanvas();
                        Logger.Trace(typeof(ComponentManipulation).FullName, "[ComponentManipulation] Canvas redrawn");
                    }
                }
                else if (obj is IGH_Param param)
                {
                    Logger.Trace(typeof(ComponentManipulation).FullName, $"[ComponentManipulation] IGH_Param.Locked={param.Locked}");
                    obj.RecordUndoEvent("[SH] Set Component Lock");
                    param.Locked = locked;
                    Logger.Trace(typeof(ComponentManipulation).FullName, $"[ComponentManipulation] New Locked={param.Locked}");
                    if (redraw)
                    {
                        Instances.RedrawCanvas();
                        Logger.Trace(typeof(ComponentManipulation).FullName, "[ComponentManipulation] Canvas redrawn");
                    }
                }
                else
                {
                    Logger.Trace(typeof(ComponentManipulation).FullName, "[ComponentManipulation] Object is neither a GH_Component nor a GH_Param");
                }
            });
        }

        /// <summary>
        /// Set lock state of multiple canvas objects by GUID in one UI-thread pass: a single
        /// undo record and a single canvas redraw. Off-UI calls block until the UI thread
        /// applies every change, so a failure on one target cannot abort the batch.
        /// </summary>
        /// <param name="guids">GUIDs of the components or parameters to lock/unlock.</param>
        /// <param name="locked">True to lock (disable), false to unlock (enable).</param>
        /// <param name="redraw">True to redraw canvas once after all changes.</param>
        /// <returns>GUIDs whose lock state was applied.</returns>
        public static List<Guid> SetComponentLocks(IEnumerable<Guid> guids, bool locked, bool redraw = true)
        {
            var updated = new List<Guid>();
            UiThreadMarshal.RunAndWait(() =>
            {
                var doc = CanvasAccess.GetCurrentCanvas();
                if (doc == null)
                {
                    return;
                }

                var targets = new List<IGH_DocumentObject>();
                foreach (var guid in guids)
                {
                    var obj = CanvasAccess.FindInstance(guid);
                    if (obj is GH_Component || obj is IGH_Param)
                    {
                        targets.Add(obj);
                    }
                    else
                    {
                        Logger.Trace(typeof(ComponentManipulation).FullName,
                            $"[ComponentManipulation] SetComponentLocks: skipping {guid} ({(obj == null ? "not found" : $"unsupported type {obj.GetType().Name}")})");
                    }
                }

                if (targets.Count == 0)
                {
                    return;
                }

                var undo = doc.UndoUtil.CreateGenericObjectEvent(
                    locked ? "[SH] Lock Components" : "[SH] Unlock Components",
                    targets[0]);
                foreach (var obj in targets.Skip(1))
                {
                    obj.RecordUndoEvent(undo);
                }

                foreach (var obj in targets)
                {
                    if (obj is GH_Component component)
                    {
                        component.Locked = locked;
                    }
                    else if (obj is IGH_Param param)
                    {
                        param.Locked = locked;
                    }

                    updated.Add(obj.InstanceGuid);
                }

                doc.UndoUtil.RecordEvent(undo);

                if (redraw)
                {
                    Instances.RedrawCanvas();
                }
            });
            return updated;
        }

        /// <summary>
        /// Re-runs a canvas object through the normal lock transition: disables then
        /// re-enables it on the UI thread, letting Grasshopper expire and re-schedule
        /// the solution itself. No direct <c>ExpireSolution</c> call is made and the
        /// pulse is refused while a solution is in progress, avoiding
        /// "component expired while running" failures. Locked objects are skipped
        /// (locked components never compute). The pulse is a net-zero state change,
        /// so no undo record is produced.
        /// </summary>
        /// <param name="guid">GUID of the component or parameter to re-run.</param>
        /// <returns>The pulse outcome.</returns>
        public static ObjectManipulationResult PulseObject(Guid guid)
        {
            var result = ObjectManipulationResult.Unsupported;

            try
            {
                UiThreadMarshal.RunAndWait(() =>
                {
                    var obj = CanvasAccess.FindInstance(guid);
                    if (obj == null)
                    {
                        result = ObjectManipulationResult.NotFound;
                        return;
                    }

                    if (obj is not IGH_ActiveObject active)
                    {
                        result = ObjectManipulationResult.Unsupported;
                        return;
                    }

                    var doc = obj.OnPingDocument();
                    if (doc != null && doc.SolutionDepth > 0)
                    {
                        result = ObjectManipulationResult.Busy;
                        return;
                    }

                    if (active.Locked)
                    {
                        result = ObjectManipulationResult.Locked;
                        return;
                    }

                    // Disable→enable transition. Re-enabling is the standard UI path
                    // that expires the object and schedules a new solution.
                    active.Locked = true;
                    active.Locked = false;

                    doc?.NewSolution(false);
                    result = ObjectManipulationResult.Success;
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ComponentManipulation] PulseObject failed for {guid}: {ex.Message}");
                return ObjectManipulationResult.Unsupported;
            }

            return result;
        }

        /// <summary>
        /// Simulates a momentary button press on a Grasshopper Button component by setting its
        /// <c>ButtonDown</c> state to true, expiring the solution, waiting 100 ms, then setting it
        /// back to false. Records a single undo event for the operation.
        /// </summary>
        /// <param name="guid">GUID of the Button component to press.</param>
        /// <returns>True if the Button was found and pressed; otherwise false.</returns>
        public static bool ButtonClick(Guid guid)
        {
            bool found = false;
            bool clicked = false;

            UiThreadMarshal.RunAndWait(() =>
            {
                var obj = CanvasAccess.FindInstance(guid);
                if (obj == null)
                {
                    Logger.Trace(typeof(ComponentManipulation).FullName, $"[ComponentManipulation] ButtonClick: object not found {guid}");
                    return;
                }

                found = true;

                // Grasshopper Button components expose a ButtonDown property.
                if (obj is GH_ButtonObject button)
                {
                    clicked = PressAndRelease(
                        guid,
                        button,
                        press: () => button.ButtonDown = true,
                        release: () => button.ButtonDown = false);
                }
                else
                {
                    Logger.Trace(typeof(ComponentManipulation).FullName, $"[ComponentManipulation] ButtonClick: object {guid} is not a Grasshopper Button");
                }
            });

            return found && clicked;
        }

        private static bool PressAndRelease(Guid guid, IGH_ActiveObject obj, Action press, Action release)
        {
            obj.RecordUndoEvent("[SH] Button Click");

            try
            {
                var doc = GhJsonGrasshopper.GetActiveDocument();

                press();
                obj.ExpireSolutionCooperative();
                doc?.NewSolution(false);

                Task.Run(async () =>
                {
                    await Task.Delay(100).ConfigureAwait(false);

                    global::Rhino.RhinoApp.InvokeOnUiThread(() =>
                    {
                        release();
                        obj.ExpireSolutionCooperative();
                        doc?.NewSolution(false);
                    });
                });

                return true;
            }
            catch (Exception ex)
            {
                Logger.Exception(typeof(ComponentManipulation).FullName, ex, $"[ComponentManipulation] ButtonClick failed for {guid}: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Sets the value of a value-bearing canvas object on the Grasshopper UI thread.
        /// Supports panels and scribbles (text), boolean toggles, number sliders
        /// (range-clamped), value lists (selection by index, name, or item value) and
        /// persistent parameters (persistent data replaced by a single item at {0}).
        /// When <paramref name="paramName"/> is supplied and the target is a component,
        /// the matching input parameter's persistent data is set instead.
        /// The document is never touched while a solution is in progress.
        /// </summary>
        /// <param name="guid">GUID of the target object.</param>
        /// <param name="value">The value to apply; may be null when only switching panel mode.</param>
        /// <param name="paramName">Optional input parameter name, nickname, or zero-based index.</param>
        /// <param name="panelMode">Optional panel emission mode: "item" emits the whole text as one item, "list" emits each line as a separate item. Only meaningful for panels.</param>
        /// <returns>Result code plus a human-readable detail message.</returns>
        public static (ObjectManipulationResult result, string detail) SetObjectValue(Guid guid, JToken? value, string? paramName = null, string? panelMode = null)
        {
            var result = ObjectManipulationResult.Failed;
            var detail = "Unknown failure";

            try
            {
                UiThreadMarshal.RunAndWait(() =>
                {
                    (result, detail) = SetObjectValueOnUiThread(guid, value, paramName, panelMode, out var doc);

                    if (result == ObjectManipulationResult.Success)
                    {
                        // Defer the downstream solve to a scheduled solution instead
                        // of re-entering NewSolution inside a mutation turn (D12).
                        doc?.ScheduleSolution(5);
                        Instances.RedrawCanvas();
                    }
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ComponentManipulation] SetObjectValue failed for {guid}: {ex.Message}");
                return (ObjectManipulationResult.Failed, ex.Message);
            }

            return (result, detail);
        }

        /// <summary>
        /// UI-thread core of <see cref="SetObjectValue"/>: applies the value and expires
        /// the affected object but never requests a solution. Composite commits call
        /// this inside their own UI turn and schedule one solve for the whole set.
        /// </summary>
        /// <param name="guid">GUID of the target object.</param>
        /// <param name="value">The value to apply; may be null when only switching panel mode.</param>
        /// <param name="paramName">Optional input parameter name, nickname, or zero-based index.</param>
        /// <param name="panelMode">Optional panel emission mode.</param>
        /// <param name="doc">The owning document, when found.</param>
        /// <returns>Result code plus a human-readable detail message.</returns>
        internal static (ObjectManipulationResult result, string detail) SetObjectValueOnUiThread(
            Guid guid,
            JToken? value,
            string? paramName,
            string? panelMode,
            out GH_Document? doc)
        {
            var result = ObjectManipulationResult.Failed;
            var detail = "Unknown failure";
            doc = null;

            {
                var obj = CanvasAccess.FindInstance(guid);
                if (obj == null)
                {
                    return (ObjectManipulationResult.NotFound, $"No canvas object matches {guid}");
                }

                doc = obj.OnPingDocument();
                if (doc != null && doc.SolutionDepth > 0)
                {
                    return (ObjectManipulationResult.Busy, "A Grasshopper solution is in progress; the value was not applied.");
                }

                if (!string.IsNullOrEmpty(panelMode) && obj is not GH_Panel)
                {
                    return (ObjectManipulationResult.Unsupported, "The 'panelMode' argument only applies to panels.");
                }

                if (!string.IsNullOrEmpty(panelMode)
                    && !string.Equals(panelMode, "item", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(panelMode, "list", StringComparison.OrdinalIgnoreCase))
                {
                    return (ObjectManipulationResult.Failed, $"Invalid 'panelMode': '{panelMode}'. Expected 'item' or 'list'.");
                }

                // A named input parameter targets the component's persistent data.
                if (!string.IsNullOrWhiteSpace(paramName))
                {
                    if (obj is not IGH_Component comp)
                    {
                        return (ObjectManipulationResult.Unsupported, "The 'param' argument only applies to components.");
                    }

                    var target = ResolveInputParam(comp, paramName);
                    if (target == null)
                    {
                        return (ObjectManipulationResult.NotFound, $"Component '{comp.NickName}' has no input parameter matching '{paramName}'.");
                    }

                    result = ApplyValue(target, () => SetPersistentParamValue(target, value, out detail));
                }
                else if (!IsSupportedValueTarget(obj))
                {
                    return (ObjectManipulationResult.Unsupported, $"Object of type '{obj.GetType().Name}' does not accept a direct value.");
                }
                else
                {
                    // Undo must capture the pre-change state, so record before applying.
                    obj.RecordUndoEvent("[SH] Set Value");
                    if (!TryApplyObjectValue(obj, value, panelMode, out result, out detail))
                    {
                        return (result, detail);
                    }
                }

                if (result == ObjectManipulationResult.Success && obj is IGH_ActiveObject active)
                {
                    // Expire the affected object; the caller owns the actual solve
                    // (standalone: synchronous NewSolution; composite: one scheduled
                    // solve shared by the whole change set).
                    active.ExpireSolutionCooperative();
                }

                return (result, detail);
            }
        }

        /// <summary>
        /// Records the undo event then applies a mutation to the target object.
        /// </summary>
        private static ObjectManipulationResult ApplyValue(IGH_DocumentObject target, Func<bool> apply)
        {
            target.RecordUndoEvent("[SH] Set Value");
            return apply() ? ObjectManipulationResult.Success : ObjectManipulationResult.Failed;
        }

        /// <summary>
        /// Whether the object type can take a direct value assignment.
        /// </summary>
        private static bool IsSupportedValueTarget(IGH_DocumentObject obj)
        {
            return obj is GH_Panel or GH_Scribble or GH_BooleanToggle or GH_NumberSlider or GH_ValueList or IGH_Param;
        }

        /// <summary>
        /// Dispatches the value application to the concrete object type. Returns false
        /// when nothing was applied (result/detail are populated either way).
        /// </summary>
        private static bool TryApplyObjectValue(IGH_DocumentObject obj, JToken? value, string? panelMode, out ObjectManipulationResult result, out string detail)
        {
            switch (obj)
            {
                case GH_Panel panel:
                    var hasText = value != null && value.Type != JTokenType.Null;
                    if (!hasText && string.IsNullOrEmpty(panelMode))
                    {
                        result = ObjectManipulationResult.Failed;
                        detail = "Nothing to apply: supply 'value' and/or 'panelMode'.";
                        return false;
                    }

                    // GH semantics: Multiline=true emits the whole text as one item
                    // ("item"); unchecked emits each line as a separate item ("list").
                    if (!string.IsNullOrEmpty(panelMode))
                    {
                        panel.Properties.Multiline = string.Equals(panelMode, "item", StringComparison.OrdinalIgnoreCase);
                    }

                    if (hasText)
                    {
                        panel.UserText = value.ToString();
                    }

                    result = ObjectManipulationResult.Success;
                    detail = (hasText, !string.IsNullOrEmpty(panelMode)) switch
                    {
                        (true, true) => $"Set panel text and panelMode={panelMode} on '{panel.NickName}'",
                        (true, false) => $"Set panel text on '{panel.NickName}'",
                        _ => $"Set panelMode={panelMode} on '{panel.NickName}'",
                    };
                    return true;

                case GH_Scribble scribble:
                    scribble.Text = value?.ToString() ?? string.Empty;
                    result = ObjectManipulationResult.Success;
                    detail = $"Set scribble text on '{scribble.NickName}'";
                    return true;

                case GH_BooleanToggle toggle:
                    if (!TryGetBoolean(value, out var b))
                    {
                        result = ObjectManipulationResult.Failed;
                        detail = $"Value '{value}' is not a boolean.";
                        return false;
                    }

                    toggle.Value = b;
                    result = ObjectManipulationResult.Success;
                    detail = $"Set toggle '{toggle.NickName}' to {b}";
                    return true;

                case GH_NumberSlider slider:
                    if (!TryGetDecimal(value, out var d))
                    {
                        result = ObjectManipulationResult.Failed;
                        detail = $"Value '{value}' is not numeric.";
                        return false;
                    }

                    var min = slider.Slider.Minimum;
                    var max = slider.Slider.Maximum;
                    if (d < min)
                    {
                        d = min;
                    }

                    if (d > max)
                    {
                        d = max;
                    }

                    slider.SetSliderValue(d);
                    result = ObjectManipulationResult.Success;
                    detail = $"Set slider '{slider.NickName}' to {d} (clamped to [{min}, {max}])";
                    return true;

                case GH_ValueList valueList:
                    var index = FindValueListItem(valueList, value);
                    if (index < 0)
                    {
                        result = ObjectManipulationResult.NotFound;
                        detail = $"No value list item matches '{value}'.";
                        return false;
                    }

                    for (var i = 0; i < valueList.ListItems.Count; i++)
                    {
                        valueList.ListItems[i].Selected = i == index;
                    }

                    result = ObjectManipulationResult.Success;
                    detail = $"Selected item '{valueList.ListItems[index].Name}' in '{valueList.NickName}'";
                    return true;

                case IGH_Param param:
                    var applied = SetPersistentParamValue(param, value, out detail);
                    result = applied ? ObjectManipulationResult.Success : ObjectManipulationResult.Failed;
                    return applied;

                default:
                    result = ObjectManipulationResult.Unsupported;
                    detail = $"Object of type '{obj.GetType().Name}' does not accept a direct value.";
                    return false;
            }
        }

        /// <summary>
        /// Replaces a persistent parameter's data with a single item at path {0}
        /// through <see cref="GhJsonGrasshopper.ApplyParamData"/>, which owns the
        /// <c>GH_PersistentParam&lt;T&gt;</c>/<c>GH_Structure&lt;T&gt;</c> recipe.
        /// </summary>
        private static bool SetPersistentParamValue(IGH_Param param, JToken? value, out string detail)
        {
            var settings = new GhJsonParameterSettings
            {
                ParameterName = param.Name,
                InternalizedData = new Dictionary<string, Dictionary<string, string>>
                {
                    ["{0}"] = new Dictionary<string, string> { ["{0}(0)"] = ToSerializedDataValue(value) },
                },
            };

            if (!GhJsonGrasshopper.ApplyParamData(param, settings))
            {
                detail = $"Parameter '{param.NickName}' ({param.GetType().Name}) has no persistent data store or rejected the value.";
                return false;
            }

            var wired = param.Kind == GH_ParamKind.input && param.SourceCount > 0
                ? " (note: the input is wired, so persistent data may be overridden)"
                : string.Empty;
            detail = $"Set '{param.NickName}' to '{value}'{wired}";
            return true;
        }

        /// <summary>
        /// Converts a JSON scalar into the GhJSON data-tree value format, using the
        /// registered primitive serializers with a <c>text:</c> fallback — the same
        /// conversion the GhJSON deserializer applies on the way in.
        /// </summary>
        private static string ToSerializedDataValue(JToken? value)
        {
            object? primitive = value?.Type switch
            {
                JTokenType.Boolean => value.Value<bool>(),
                JTokenType.Integer => value.Value<int>(),
                JTokenType.Float => value.Value<double>(),
                JTokenType.String => value.Value<string>(),
                _ => null,
            };

            var serialized = primitive != null ? DataTypeRegistry.Serialize(primitive) : null;
            return string.IsNullOrEmpty(serialized) ? $"text:{value}" : serialized;
        }

        private static IGH_Param? ResolveInputParam(IGH_Component comp, string paramName)
        {
            if (int.TryParse(paramName, out var index)
                && index >= 0
                && index < comp.Params.Input.Count)
            {
                return comp.Params.Input[index];
            }

            return comp.Params.Input.FirstOrDefault(p =>
                string.Equals(p.NickName, paramName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(p.Name, paramName, StringComparison.OrdinalIgnoreCase));
        }

        private static int FindValueListItem(GH_ValueList valueList, JToken value)
        {
            if (value?.Type == JTokenType.Integer)
            {
                var index = value.Value<int>();
                return index >= 0 && index < valueList.ListItems.Count ? index : -1;
            }

            var text = value?.ToString();
            for (var i = 0; i < valueList.ListItems.Count; i++)
            {
                var item = valueList.ListItems[i];
                if (string.Equals(item.Name, text, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.Expression, text, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.Value?.ToString(), text, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool TryGetBoolean(JToken? value, out bool result)
        {
            switch (value?.Type)
            {
                case JTokenType.Boolean:
                    result = value.Value<bool>();
                    return true;
                case JTokenType.String:
                    return bool.TryParse(value.Value<string>(), out result);
                default:
                    result = false;
                    return false;
            }
        }

        private static bool TryGetDecimal(JToken? value, out decimal result)
        {
            try
            {
                switch (value?.Type)
                {
                    case JTokenType.Integer:
                        result = value.Value<decimal>();
                        return true;
                    case JTokenType.Float:
                        result = value.Value<decimal>();
                        return true;
                    case JTokenType.String:
                        return decimal.TryParse(value.Value<string>(), out result);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ComponentManipulation] Numeric conversion failed: {ex.Message}");
            }

            result = 0m;
            return false;
        }

        /// <summary>
        /// Gets the bounding rectangle of a Grasshopper component or parameter on the canvas.
        /// </summary>
        /// <param name="guid">GUID of the component or parameter.</param>
        /// <returns>The bounding rectangle, or RectangleF.Empty if not found.</returns>
        public static RectangleF GetComponentBounds(Guid guid)
        {
            var obj = CanvasAccess.FindInstance(guid);
            if (obj != null)
            {
                return obj.Attributes.Bounds;
            }

            return RectangleF.Empty;
        }

    }
}
