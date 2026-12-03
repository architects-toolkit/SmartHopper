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
using System.Threading.Tasks;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using Newtonsoft.Json.Linq;
using SmartHopper.Core.ComponentBase.Batch;
using SmartHopper.Core.DataTree;
using SmartHopper.Core.Models;
using SmartHopper.Core.Types;
using SmartHopper.Infrastructure.AICall.Fallback;
using SmartHopper.Infrastructure.AICall.Validation;
using SmartHopper.ProviderSdk.AICall.Core;
using SmartHopper.ProviderSdk.AICall.Core.Base;
using SmartHopper.ProviderSdk.AICall.Core.Interactions;
using SmartHopper.ProviderSdk.AICall.Core.Returns;
using SmartHopper.ProviderSdk.AIModels;
using SmartHopper.ProviderSdk.Diagnostics;

using SmartHopper.ProviderSdk.Logging;
namespace SmartHopper.Core.ComponentBase
{
    /// <summary>
    /// Defines how to extract a single output from an AIReturn.
    /// </summary>
    public class OutputMapping
    {
        /// <summary>
        /// Gets or sets the Grasshopper parameter name for this output.
        /// </summary>
        public string ParamName { get; set; }

        /// <summary>
        /// Gets or sets the nickname for this output parameter.
        /// If null or empty, defaults to the first character of ParamName.
        /// </summary>
        public string NickName { get; set; }

        /// <summary>
        /// Gets or sets the description for this output parameter.
        /// If null or empty, defaults to "Output: {ParamName}".
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets the access mode for this output parameter.
        /// Defaults to GH_ParamAccess.tree.
        /// </summary>
        public GH_ParamAccess Access { get; set; } = GH_ParamAccess.tree;

        /// <summary>
        /// Gets or sets the Grasshopper parameter type for this output.
        /// Used to register the output with the correct type (e.g., Param_String, Param_Number).
        /// If null, defaults to generic parameter.
        /// </summary>
        public Type ParamType { get; set; }

        /// <summary>
        /// Gets or sets the function that extracts 0..N output items per branch from an AIReturn.
        /// Scalar mappings return a single-element enumerable (use <see cref="Single"/> helper).
        /// List mappings return their list. A null or empty enumerable contributes no items at the
        /// current branch.
        /// </summary>
        public Func<AIReturn, IEnumerable<IGH_Goo>> Extractor { get; set; }

        /// <summary>
        /// Convenience helper that wraps a scalar extractor (returns a single <see cref="IGH_Goo"/>)
        /// into the unified enumerable contract. <c>null</c> results are dropped to an empty enumerable.
        /// </summary>
        /// <param name="extractor">Scalar extractor returning a single item or <c>null</c>.</param>
        public static Func<AIReturn, IEnumerable<IGH_Goo>> Single(Func<AIReturn, IGH_Goo> extractor)
        {
            return r =>
            {
                var v = extractor?.Invoke(r);
                return v != null ? new[] { v } : Array.Empty<IGH_Goo>();
            };
        }
    }

    /// <summary>
    /// Base class for AI output adapter components that receive AIInputPayload inputs,
    /// perform AI processing via data tree branch-by-branch, and produce typed outputs.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Output adapters share a single mapping-decoding routine across both execution legs:
    /// - Non-batch: PrepareInputs → CallAIAsync → <c>DecodeAllMappings</c> → FinishResults
    /// - Batch: PrepareInputs → CallAIAsync (queued) → OnBatchCompleted → <c>ProcessMappingsBatchResults</c> →
    ///   <c>DecodeAllMappings</c> → FinishResults
    /// Both legs invoke <c>mapping.Extractor</c> via the same <c>DecodeAllMappings</c> helper, so list-shaped
    /// outputs work transparently in batch mode.
    /// </para>
    /// <para>
    /// Capability requirements are derived from <see cref="UsingAiTools"/> (tool capabilities are merged automatically).
    /// Subclasses must:
    /// 1. Override <see cref="UsingAiTools"/> to declare which AI tools this component uses (optional)
    /// 2. Override <see cref="GetInternalSystemPrompt"/> to define the task contract
    /// 3. Override <see cref="GetOutputMappings"/> to define output extraction logic
    /// 4. Override <see cref="RegisterAdditionalInputParams"/> and <see cref="RegisterAdditionalOutputParams"/> for custom parameters
    /// </para>
    /// <para>
    /// The base class automatically applies every <see cref="OutputMapping"/> at decode time and calls
    /// <see cref="FinishResults"/> with all outputs atomically. The legacy <c>SentinelTransformOutputs</c>
    /// hook is no longer invoked by the adapter base; expose every named output via
    /// <see cref="GetOutputMappings"/> instead.
    /// </para>
    /// </remarks>
    public abstract class AIOutputAdapterBase : AIStatefulAsyncComponentBase
    {
        private readonly GH_Exposure _exposure;

        /// <summary>
        /// Initializes a new instance of the <see cref="AIOutputAdapterBase"/> class.
        /// </summary>
        /// <param name="name">Component name.</param>
        /// <param name="nickname">Component nickname.</param>
        /// <param name="description">Component description.</param>
        /// <param name="exposure">Component exposure level.</param>
        /// <param name="subcategory">Ribbon subcategory. Defaults to "C. Output"; adapter test components pass their own testing subcategory.</param>
        protected AIOutputAdapterBase(string name, string nickname, string description, GH_Exposure exposure, string subcategory = "C. Output")
            : base(name, nickname, description, "SmartHopper", subcategory)
        {
            this._exposure = exposure;
        }

        /// <inheritdoc/>
        public override GH_Exposure Exposure => this._exposure;

        /// <summary>
        /// Gets the internal system prompt that defines this component's task contract.
        /// This is always placed first in the final system message.
        /// </summary>
        /// <returns>The internal system prompt string.</returns>
        protected abstract string GetInternalSystemPrompt();

        /// <inheritdoc/>
        protected override abstract Bitmap Icon { get; }

        /// <summary>
        /// Gets the output mappings that define how to extract results from an AIReturn.
        /// The first mapping is treated as the primary output for batch processing.
        /// </summary>
        /// <returns>A read-only list of output mappings. Must not be empty.</returns>
        protected abstract IReadOnlyList<OutputMapping> GetOutputMappings();

        /// <summary>
        /// Returns the conversion to run as a strict passthrough when the merged input
        /// consists solely of this component's direct-conversion modality — for example
        /// only audio items for an STT component, or only user text for a TTS component.
        /// A non-null result replaces the normal provider call entirely: the conversion is
        /// resolved through <see cref="ModalityFallbackResolver"/> (same provider/model
        /// rules and user settings as input fallbacks) and its raw items are emitted via
        /// <see cref="ConvertPassthroughItem"/>, preserving per-item structure.
        /// </summary>
        /// <param name="mergedBody">The merged payload body for the current branch, before the internal system prompt is applied.</param>
        /// <returns>The passthrough conversion, or null for normal assistant behavior.</returns>
        protected virtual IModalityFallback GetPassthroughConversion(AIBody mergedBody) => null;

        /// <summary>
        /// Converts one raw passthrough item into an output value for the component's
        /// primary output. Return null to drop the item.
        /// </summary>
        /// <param name="item">One converted item produced by the passthrough conversion.</param>
        /// <returns>The output goo, or null.</returns>
        protected virtual IGH_Goo ConvertPassthroughItem(IAIInteraction item) => null;

        /// <inheritdoc/>
        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddParameter(new AIInputPayloadParameter(), "Input >", ">", "One or more AI inputs from Input components (Text to AI, Image to AI, File to AI, AI Prompt, etc.). Multiple inputs in the same branch are combined into a single AI request.", GH_ParamAccess.tree);

            base.RegisterInputParams(pManager);
        }

        /// <inheritdoc/>
        protected override void RegisterAdditionalInputParams(GH_Component.GH_InputParamManager pManager)
        {
            // Define extra input parameters if needed
        }

        /// <summary>
        /// Gathers additional input parameters beyond "Input >" at gather-time.
        /// Tree-access parameters are normalized automatically and participate in data-tree processing.
        /// Override for custom item/list state and call the base implementation.
        /// Values stored here are injected into the <c>inputs</c> dictionary before <see cref="PrepareInputs"/> is called:
        /// <see cref="GH_Structure{IGH_Goo}"/> values are aligned per branch by <c>DataTreeProcessor</c>
        /// and injected as the current branch's first item; any other non-null value is injected verbatim.
        /// </summary>
        /// <param name="DA">Data access object for reading inputs.</param>
        /// <param name="additionalInputs">Dictionary to populate. Keys must match parameter names used in <see cref="PrepareInputs"/>.</param>
        protected virtual void GatherAdditionalInputs(IGH_DataAccess DA, Dictionary<string, object> additionalInputs)
        {
            foreach (var param in this.Params.Input.Where(param =>
                param.Access == GH_ParamAccess.tree
                && !string.Equals(param.Name, "Input >", StringComparison.Ordinal)))
            {
                var tree = ConvertToGooTree(param.VolatileData);
                if (tree.DataCount > 0)
                {
                    additionalInputs[param.Name] = tree;
                }
            }
        }

        /// <summary>
        /// Adds or replaces a provider request extra for the current processing unit.
        /// </summary>
        /// <param name="inputs">Current processing-unit inputs.</param>
        /// <param name="key">Provider request extra key.</param>
        /// <param name="value">Provider request extra value.</param>
        protected static void SetRequestParameterExtra(Dictionary<string, object> inputs, string key, JToken value)
        {
            if (!inputs.TryGetValue("_RequestParameterExtras", out var extrasObject)
                || !(extrasObject is Dictionary<string, JToken> extras))
            {
                extras = new Dictionary<string, JToken>(StringComparer.Ordinal);
                inputs["_RequestParameterExtras"] = extras;
            }

            extras[key] = value;
        }

        /// <summary>
        /// Copies an arbitrary Grasshopper structure into a heterogeneous goo tree.
        /// </summary>
        /// <param name="source">Source structure.</param>
        /// <returns>A tree preserving the source paths and goo instances.</returns>
        private static GH_Structure<IGH_Goo> ConvertToGooTree(IGH_Structure source)
        {
            var result = new GH_Structure<IGH_Goo>();
            if (source == null)
            {
                return result;
            }

            foreach (var path in source.Paths)
            {
                var branch = source.get_Branch(path);
                if (branch == null)
                {
                    continue;
                }

                foreach (var item in branch.OfType<IGH_Goo>())
                {
                    result.Append(item, path);
                }
            }

            return result;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Output adapters process each branch as a single conversation unit:
        /// all payloads within a branch are merged into one AIBody → one API call.
        /// BranchToBranch ensures <c>ProcessBranchAsync</c> receives the full payload list per branch.
        /// </remarks>
        protected override ProcessingOptions ComponentProcessingOptions => new ProcessingOptions
        {
            Topology = ProcessingTopology.BranchToBranch,
            OnlyMatchingPaths = false,
            GroupIdenticalBranches = false,
        };

        /// <inheritdoc/>
        protected override void RegisterAdditionalOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            // Preferible use GetOutputMappings() to define output parameters
        }

        /// <inheritdoc/>
        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            var mappings = this.GetOutputMappings();
            if (mappings != null)
            {
                foreach (var mapping in mappings)
                {
                    var nickname = !string.IsNullOrWhiteSpace(mapping.NickName)
                        ? mapping.NickName
                        : (mapping.ParamName.Length > 0 ? mapping.ParamName.Substring(0, 1) : "O");
                    var description = !string.IsNullOrWhiteSpace(mapping.Description)
                        ? mapping.Description
                        : $"Output: {mapping.ParamName}";

                    if (mapping.ParamType != null)
                    {
                        var param = (IGH_Param)Activator.CreateInstance(mapping.ParamType);
                        param.Name = mapping.ParamName;
                        param.NickName = nickname;
                        param.Description = description;
                        param.Access = mapping.Access;
                        pManager.AddParameter(param);
                    }
                    else
                    {
                        pManager.AddGenericParameter(mapping.ParamName, nickname, description, mapping.Access);
                    }
                }
            }

            base.RegisterOutputParams(pManager);
        }

        /// <summary>
        /// Internal wrapper for CombineIntoPersistedMetrics, accessible from nested worker class.
        /// </summary>
        internal void CombineIntoPersistedMetricsInternal(ProviderSdk.AICall.Metrics.AIMetrics metrics, string role = null)
        {
            this.CombineIntoPersistedMetrics(metrics, role);
        }

        /// <summary>
        /// Resolves the effective modality fallback mode from global settings
        /// and per-component Extras override.
        /// </summary>
        private Infrastructure.AICall.Fallback.ModalityFallbackMode ResolveEffectiveFallbackMode()
        {
            var settings = Infrastructure.Settings.SmartHopperSettings.Load();
            var globalMode = settings.ModalityFallback;

            // Check per-component override from Extras
            var extras = this.GetParameters()?.Extras;
            if (extras != null && extras.TryGetValue("modality_fallback", out var modeToken))
            {
                var modeStr = modeToken?.ToString();
                if (!string.IsNullOrWhiteSpace(modeStr))
                {
                    switch (modeStr.ToLowerInvariant())
                    {
                        case "disabled":
                            return Infrastructure.AICall.Fallback.ModalityFallbackMode.Disabled;
                        case "configured_provider":
                            return Infrastructure.AICall.Fallback.ModalityFallbackMode.ConfiguredProvider;
                        case "any_provider":
                            return Infrastructure.AICall.Fallback.ModalityFallbackMode.AnyProvider;
                    }
                }
            }

            return globalMode;
        }

        /// <inheritdoc/>
        protected override void PrepareInputs(Dictionary<string, object> inputs, ProcessingUnitContext context)
        {
            base.PrepareInputs(inputs, context);

            // Validate Simple vs Complex case: >1 UsingAiTools requires override
            var usingAiTools = this.UsingAiTools;
            if (usingAiTools != null && usingAiTools.Count > 1)
            {
                throw new InvalidOperationException(
                    "Components with >1 UsingAiTools must override PrepareInputs (Complex Case).");
            }

            // Resolve effective modality fallback mode (global setting + per-component Extras override).
            // Conversion itself is performed centrally during request preparation (see
            // RequestModalityPreparationService); this validation only decides whether the
            // run is permitted at all.
            var effectiveFallbackMode = ResolveEffectiveFallbackMode();

            // Block fallback in batch mode
            if (effectiveFallbackMode != Infrastructure.AICall.Fallback.ModalityFallbackMode.Disabled
                && this.IsBatchRequest())
            {
                throw new InvalidOperationException(
                    "Modality fallback is not supported in batch mode. Run without batch mode to use fallback.");
            }

            // Merge AIInputPayload inputs per-branch before validation: the merged body
            // drives both capability requirements and strict passthrough detection.
            AIBody mergedBody = null;

            // Validate capabilities before AI call (RequiredCapability automatically merges UsingAiTools).
            // The merged payload's interaction modalities add input requirements of their own
            // (e.g. an image interaction requires ImageInput on the resolved model).
            var requiredCapabilities = this.RequiredCapability;
            if (inputs.TryGetValue("Input >", out var payloadTreeObj) && payloadTreeObj is GH_Structure<GH_AIInputPayload> payloadTree)
            {
                requiredCapabilities |= AIInputPayloadMerger.GetRequiredInputCapabilities(payloadTree, context.Path);

                var mergedBodies = AIInputPayloadMerger.MergePayloadsPerBranch(payloadTree);
                mergedBodies.TryGetValue(context.Path, out mergedBody);
            }

            // Strict passthrough: a pure-conversion payload (e.g. only audio for STT, only
            // user text for TTS) skips the assistant call entirely — the conversion output
            // IS the component result. Provider/model resolution reuses the same pin and
            // fallback-mode rules as input fallbacks; capability validation is skipped
            // because the conversion request carries its own requirement.
            var passthrough = mergedBody != null ? this.GetPassthroughConversion(mergedBody) : null;
            if (passthrough != null)
            {
                var step = new ModalityFallbackResolver().ResolveStep(
                    passthrough,
                    this.GetActualAIProviderName(),
                    this.GetModel(),
                    effectiveFallbackMode);
                if (step == null)
                {
                    throw new InvalidOperationException(
                        $"[Capability] No configured provider/model can perform '{passthrough.Description}'. " +
                        "Check the modality fallback mode and provider pins in SmartHopper settings.");
                }

                inputs["_PassthroughStep"] = step;
                inputs["_MergedBody"] = mergedBody;
                return;
            }

            var validation = new ComponentCapabilityValidator(this.GetActualAIProviderName(), this.GetModel())
                .ValidateSync(requiredCapabilities, effectiveFallbackMode);

            if (!validation.IsValid)
            {
                var errorMsg = validation.Messages?.FirstOrDefault(m => m.Severity == SHRuntimeMessageSeverity.Error);
                throw new InvalidOperationException(
                    $"[Capability] {errorMsg?.Message ?? "Provider/model does not support required capability"}");
            }

            // Build the system prompt on top of the merged body
            if (mergedBody != null)
            {
                // Build final system prompt
                var builder = new SystemPromptBuilder()
                    .WithInternalPrompt(this.GetInternalSystemPrompt());

                // Extract context filter from merged body if present
                if (!string.IsNullOrWhiteSpace(mergedBody.ContextFilter) && mergedBody.ContextFilter != "-*")
                {
                    builder.WithContext(mergedBody.ContextFilter.Split(','));
                }

                // Extract user instructions from System agent interactions in merged body
                if (mergedBody.Interactions != null)
                {
                    var systemInteractions = mergedBody.Interactions
                        .Where(i => i.Agent == AIAgent.System)
                        .OfType<AIInteractionText>()
                        .ToList();

                    if (systemInteractions.Count > 0)
                    {
                        builder.WithUserInstructions(systemInteractions);
                    }
                }

                var systemPrompt = builder.Build();

                // Merge with the payload body (system prompt first, then interactions)
                var combinedBody = AIBodyBuilder.Create()
                    .AddText(AIAgent.System, systemPrompt);

                if (mergedBody.Interactions != null)
                {
                    foreach (var interaction in mergedBody.Interactions)
                    {
                        // Skip system text interactions: they were already incorporated into the composed system prompt.
                        // Non-text system interactions (images, tool calls, etc.) are preserved since they were not extracted above.
                        if (interaction?.Agent == AIAgent.System && interaction is AIInteractionText)
                        {
                            continue;
                        }

                        combinedBody.Add(interaction);
                    }
                }

                // Add tool filter for forced tool call
                var toolFilter = mergedBody.ToolFilter ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(toolFilter))
                {
                    combinedBody.WithToolFilter(toolFilter);
                }

                inputs["_MergedBody"] = combinedBody.Build();
            }
        }

        /// <summary>
        /// Single decoding routine used by both the non-batch and batch paths. For each mapping in
        /// <paramref name="mappings"/>, invokes <see cref="OutputMapping.Extractor"/> on
        /// <paramref name="aiReturn"/> and materialises the result into a list (null entries dropped).
        /// </summary>
        /// <param name="mappings">The output mappings declared by the component.</param>
        /// <param name="aiReturn">The decoded AI response for the current branch / item.</param>
        /// <returns>Dictionary keyed by <see cref="OutputMapping.ParamName"/> with the extracted items.</returns>
        private static IReadOnlyDictionary<string, IReadOnlyList<IGH_Goo>> DecodeAllMappings(
            IReadOnlyList<OutputMapping> mappings,
            AIReturn aiReturn)
        {
            var dict = new Dictionary<string, IReadOnlyList<IGH_Goo>>(mappings?.Count ?? 0);
            if (mappings == null) return dict;

            // Batch collection receives a transport placeholder rather than real
            // domain output. It must bypass validating/transforming extractors:
            // those extractors own real provider responses, but parsing the sentinel
            // as JSON/text/etc. can drop it and destroy the submission topology.
            // The placeholder is never published; it only preserves positions until
            // batch completion replaces it with decoded output.
            var sentinelText = aiReturn?.Body?.GetLastAssistantText();
            var isBatchSentinel = BatchSentinel.TryExtract(sentinelText, out _);
            foreach (var m in mappings)
            {
                if (isBatchSentinel)
                {
                    dict[m.ParamName] = new IGH_Goo[] { new GH_String(sentinelText) };
                    continue;
                }

                var items = aiReturn != null ? m.Extractor?.Invoke(aiReturn) : null;
                dict[m.ParamName] = items?.Where(i => i != null).ToList()
                    ?? (IReadOnlyList<IGH_Goo>)Array.Empty<IGH_Goo>();
            }

            return dict;
        }

        /// <inheritdoc/>
        protected override void OnBatchCompleted(
            IReadOnlyDictionary<string, JObject>? results,
            IReadOnlyList<SHRuntimeMessage>? messages = null)
        {
            var mappings = this.GetOutputMappings();
            if (mappings == null || mappings.Count == 0 || results == null)
                return;

            var primaryMapping = mappings[0];
            var sentinel = this.GetSentinelTree(primaryMapping.ParamName);
            if (sentinel == null)
                return;

            this.ProcessMappingsBatchResults(mappings, sentinel, results, messages);
        }

        /// <summary>
        /// Mapping-aware batch reconstruction. Walks the primary sentinel tree, decodes each branch's
        /// AI response once via <c>provider.Decode</c>, then runs <see cref="DecodeAllMappings"/> to
        /// produce per-mapping items. Items are appended at the sentinel's path so list-shaped outputs
        /// preserve cardinality. Aggregates metrics + interactions across the batch and surfaces
        /// item-level provider runtime messages, mirroring <c>ProcessBatchResults&lt;T&gt;</c>.
        /// </summary>
        private void ProcessMappingsBatchResults(
            IReadOnlyList<OutputMapping> mappings,
            GH_Structure<GH_String> primarySentinelTree,
            IReadOnlyDictionary<string, JObject> results,
            IReadOnlyList<SHRuntimeMessage> messages)
        {
            var primaryName = mappings[0].ParamName;

            // Decode with the provider that executed the batch — the live selection
            // may have changed while the batch was in flight.
            var providerName = this.GetSubmittedProviderName();
            var provider = SmartHopper.Infrastructure.AIProviders.ProviderManager.Instance.GetProvider(providerName);
            if (provider == null)
            {
                this.FinishResults(primaryName, new GH_Structure<IGH_Goo>());
                return;
            }

            // Per-mapping output trees, keyed by ParamName.
            var perMappingTrees = mappings.ToDictionary(m => m.ParamName, _ => new GH_Structure<IGH_Goo>());

            // customId -> branch path (for clearer error messages) plus every
            // seat a shared id occupies (a shared result is placed at each of
            // its sentinel seats, decoded once).
            var customIdToBranchPath = new Dictionary<string, GH_Path>();
            var customIdToSeats = new Dictionary<string, List<GH_Path>>();
            foreach (var path in primarySentinelTree.Paths)
            {
                foreach (var item in primarySentinelTree.get_Branch(path))
                {
                    var str = (item as GH_String)?.Value ?? string.Empty;
                    if (BatchSentinel.TryExtract(str, out var customId))
                    {
                        customIdToBranchPath[customId] = path;
                        if (!customIdToSeats.TryGetValue(customId, out var seats))
                        {
                            seats = new List<GH_Path>();
                            customIdToSeats[customId] = seats;
                        }

                        seats.Add(path);
                    }
                }
            }

            var allInteractions = new List<IAIInteraction>();
            var customIdToMetrics = new Dictionary<string, List<SmartHopper.ProviderSdk.AICall.Metrics.AIMetrics>>();

            // Decode-once / place-many: iterate unique customIds — a shared
            // result id would otherwise re-run Decode, RecordMetrics and
            // fragment resolution once per occurrence, double-appending decoded
            // items inside the fragment. Placement below covers every seat.
            foreach (var kvp in customIdToSeats)
            {
                var customId = kvp.Key;
                var seats = kvp.Value;
                if (!results.TryGetValue(customId, out var resultBody) || resultBody == null) continue;

                List<IAIInteraction> interactions;
                try
                {
                    interactions = provider.Decode(resultBody) ?? new List<IAIInteraction>();
                }
                catch (Exception ex)
                {
                    // Record the item as locally failed so CompleteBatchAndTransition
                    // counts it as unresolved instead of silently completing.
                    Logger.For<AIOutputAdapterBase>().Exception(ex, $"[AIOutputAdapter] Batch decode error for {customId}: {ex.Message}");
                    this.RecordBatchItemDecodeError(customId, ex);
                    continue;
                }

                allInteractions.AddRange(interactions);

                var aiReturn = new AIReturn
                {
                    SkipRequestValidation = true,
                    SkipMetricsValidation = true,
                };
                aiReturn.SetBody(interactions);

                // One combined metric per decoded call — AIReturn.Metrics folds
                // all interaction metrics exactly as the synchronous path does.
                // Collecting per-interaction metrics would emit phantom empty
                // entries for providers that split content and usage across
                // interactions (Gemini's metrics-only sidecar).
                var metricsList = new List<SmartHopper.ProviderSdk.AICall.Metrics.AIMetrics>();
                if (interactions.Count > 0)
                {
                    metricsList.Add(this.StampBatchMetrics(aiReturn.Metrics, customId, providerName));
                }

                this.ResultStore.RecordMetricsForSentinel(customId, metricsList);

                if (metricsList.Count > 0)
                {
                    customIdToMetrics[customId] = metricsList;
                }

                var decoded = DecodeAllMappings(mappings, aiReturn);

                // Resolve the sentinel inside the owning unit's stored fragment so
                // the cached entry is complete once every queued call is decoded.
                this.ResultStore.ResolveSentinel(
                    customId,
                    decoded.ToDictionary(
                        dm => dm.Key,
                        dm => dm.Value?.ToList() ?? new List<IGH_Goo>()));

                foreach (var m in mappings)
                {
                    if (decoded.TryGetValue(m.ParamName, out var items) && items.Count > 0)
                    {
                        foreach (var seat in seats)
                        {
                            perMappingTrees[m.ParamName].AppendRange(items, seat);
                        }
                    }
                }
            }

            // Canonical assembly: when placements exist, rebuild every mapped
            // output channel from stored fragments — covering reused units whose
            // values never became sentinels, and secondary channels that only
            // exist inside the fragment. Falls back to the sentinel walk for
            // legacy pending payloads restored without layout data.
            var rebuiltTrees = this.ResultStore.BuildRunTrees(this.ComponentProcessingOptions.Topology);
            if (rebuiltTrees != null)
            {
                var sentinelWalkTrees = perMappingTrees.ToDictionary(kvp => kvp.Key, kvp => kvp.Value, StringComparer.Ordinal);
                foreach (var m in mappings)
                {
                    if (rebuiltTrees.TryGetValue(m.ParamName, out var tree))
                    {
                        perMappingTrees[m.ParamName] = tree;
                        if (sentinelWalkTrees.TryGetValue(m.ParamName, out var sentinelWalkTree))
                        {
                            BatchTreeMerge.AppendMissingBranches(tree, sentinelWalkTree);
                        }
                    }
                }
            }

            // Surface any provider error messages from individual batch items.
            var errorInteractions = allInteractions
                .OfType<AIInteractionRuntimeMessage>()
                .Where(d => d.Severity == SHRuntimeMessageSeverity.Error)
                .ToList();
            if (errorInteractions.Count > 0 || (messages != null && messages.Count > 0))
            {
                var errorReturn = new AIReturn
                {
                    SkipRequestValidation = true,
                    SkipMetricsValidation = true,
                };
                foreach (var err in errorInteractions)
                {
                    errorReturn.AddRuntimeMessage(
                        SHRuntimeMessageSeverity.Error,
                        SHRuntimeMessageOrigin.Provider,
                        err.Content ?? "Provider returned an error");
                }

                if (messages != null)
                {
                    foreach (var msg in messages)
                    {
                        var messageContent = msg.Message;
                        foreach (var kvp in customIdToBranchPath)
                        {
                            messageContent = messageContent.Replace($"Batch item {kvp.Key}", $"Branch {kvp.Value}");
                        }

                        errorReturn.AddRuntimeMessage(msg.Severity, msg.Origin, messageContent);
                    }
                }

                this.SurfaceMessagesFromReturn(errorReturn, "batch_item");
            }

            // Aggregate metrics via AIMetricsList for multi-provider support.
            if (allInteractions.Count > 0)
            {
                var allMetrics = customIdToMetrics.Values.SelectMany(v => v).ToList();
                this.PersistedMetricsList = new SmartHopper.ProviderSdk.AICall.Metrics.AIMetricsList();
                foreach (var m in allMetrics)
                {
                    // Role was already resolved per custom ID by StampBatchMetrics
                    // ("main" or "tool:{name}") — preserve it rather than re-stamping.
                    this.PersistedMetricsList.Add(m, m.Role);
                }

                var firstEntry = this.PersistedMetricsList.Entries.Count > 0 ? this.PersistedMetricsList.Entries[0] : null;

                var batchReturn = new AIReturn();
                var batchRequest = new SmartHopper.ProviderSdk.AICall.Core.Requests.AIRequestCall();
                batchRequest.Initialize(
                    firstEntry?.Provider ?? providerName,
                    firstEntry?.Model ?? this.GetModel(),
                    new List<IAIInteraction>(),
                    origin: "batch_complete",
                    capability: AICapability.None,
                    toolFilter: null);
                batchReturn.CreateSuccess(allInteractions, request: batchRequest);
                this.SetAIReturnSnapshot(batchReturn);

                // Append metrics to the tree at each sentinel's branch path.
                foreach (var kvp in customIdToMetrics)
                {
                    var customId = kvp.Key;
                    if (!customIdToBranchPath.TryGetValue(customId, out var path))
                    {
                        continue;
                    }

                    foreach (var m in kvp.Value)
                    {
                        this.AppendMetricToTree(m, path);
                    }
                }
            }

            // Persist primary + extras atomically via FinishResults.
            var additionalOutputs = mappings
                .Skip(1)
                .Select(m => (m.ParamName, (object)perMappingTrees[m.ParamName]))
                .ToArray();

            this.FinishResults(primaryName, perMappingTrees[primaryName], additionalOutputs);
        }

        /// <summary>
        /// Provides the built-in worker that drives the output adapter pipeline.
        /// Subclasses must NOT override this; override <see cref="PrepareInputs"/> and
        /// <see cref="GetOutputMappings"/> instead.
        /// </summary>
        /// <param name="progressReporter">Progress reporter callback.</param>
        /// <returns>The built-in <see cref="AIOutputAdapterWorker"/>.</returns>
        protected sealed override AsyncWorkerBase CreateWorker(Action<string> progressReporter)
        {
            return new AIOutputAdapterWorker(this, this.AddRuntimeMessage, this.ComponentProcessingOptions);
        }

        /// <summary>
        /// Built-in worker that drives the AIOutputAdapterBase pipeline without requiring
        /// subclasses to implement their own worker. Reads the AIInputPayload tree and any
        /// additional inputs, then calls the AI for each branch and routes outputs via the
        /// output mappings.
        /// </summary>
        private sealed class AIOutputAdapterWorker : AsyncWorkerBase
        {
            private readonly AIOutputAdapterBase _parent;
            private readonly ProcessingOptions _processingOptions;
            private GH_Structure<GH_AIInputPayload> _payloadTree;
            private Dictionary<string, object> _additionalInputs;

            /// <inheritdoc/>
            public AIOutputAdapterWorker(
                AIOutputAdapterBase parent,
                Action<GH_RuntimeMessageLevel, string> addRuntimeMessage,
                ProcessingOptions processingOptions)
                : base(parent, addRuntimeMessage)
            {
                this._parent = parent;
                this._processingOptions = processingOptions;
            }

            /// <inheritdoc/>
            public override void GatherInput(IGH_DataAccess DA, out int dataCount)
            {
                this._payloadTree = new GH_Structure<GH_AIInputPayload>();
                DA.GetDataTree("Input >", out this._payloadTree);

                this._additionalInputs = new Dictionary<string, object>();
                this._parent.GatherAdditionalInputs(DA, this._additionalInputs);

                dataCount = 0;
            }

            /// <inheritdoc/>
            public override async Task DoWorkAsync(CancellationToken token)
            {
                try
                {
                    Logger.For<AIOutputAdapterWorker>().Trace($"[AIOutputAdapterWorker] DoWorkAsync start for {this._parent.GetType().Name}");

                    var mappings = this._parent.GetOutputMappings();
                    if (mappings == null || mappings.Count == 0)
                    {
                        Logger.For<AIOutputAdapterWorker>().Trace("[AIOutputAdapterWorker] No output mappings defined, aborting.");
                        return;
                    }

                    var primaryMapping = mappings[0];

                    var processingTrees = new Dictionary<string, GH_Structure<IGH_Goo>>
                    {
                        ["Input >"] = ConvertToGooTree(this._payloadTree),
                    };
                    foreach (var input in this._additionalInputs)
                    {
                        if (input.Value is GH_Structure<IGH_Goo> tree && tree.DataCount > 0)
                        {
                            processingTrees[input.Key] = tree;
                        }
                    }

                    var processingResult = await this._parent.RunProcessingAsync(
                        processingTrees,
                        async (branches) =>
                        {
                            return await this.ProcessBranchAsync(branches, token).ConfigureAwait(false);
                        },
                        this._processingOptions,
                        token).ConfigureAwait(false);

                    var resultTrees = processingResult.Outputs;

                    // Extract primary output tree
                    GH_Structure<IGH_Goo> primaryTree;
                    if (!resultTrees.TryGetValue(primaryMapping.ParamName, out primaryTree))
                    {
                        primaryTree = new GH_Structure<IGH_Goo>();
                    }

                    // Build additional outputs list (all non-primary mappings)
                    var additionalOutputs = new List<(string name, object value)>();
                    foreach (var mapping in mappings.Skip(1))
                    {
                        if (resultTrees.TryGetValue(mapping.ParamName, out var extraTree))
                        {
                            additionalOutputs.Add((name: mapping.ParamName, value: (object)extraTree));
                        }
                    }

                    // Batch submission is owned by the parent completion boundary:
                    // it derives topology for every output channel from the captured
                    // processing trees and submits after the worker finishes. Only
                    // finalize here when no deferred provider work was queued.
                    if (!this._parent.HasBatchQueue)
                    {
                        this._parent.FinishResults(primaryMapping.ParamName, primaryTree, additionalOutputs.ToArray());
                    }

                    Logger.For<AIOutputAdapterWorker>().Trace($"[AIOutputAdapterWorker] DoWorkAsync complete for {this._parent.GetType().Name}");
                }
                catch (Exception ex)
                {
                    Logger.For<AIOutputAdapterWorker>().Exception(ex, $"[AIOutputAdapterWorker] Error: {ex.Message}");
                    this._parent.SetPersistentRuntimeMessage("adapter_worker_error", GH_RuntimeMessageLevel.Error, ex.Message, false);
                }
            }

            /// <summary>
            /// Processes a single branch: merges ALL payload items into one AIBody (one conversation)
            /// and makes a single API call. Called by DataTreeProcessor with BranchToBranch topology.
            /// </summary>
            private async Task<Dictionary<string, List<IGH_Goo>>> ProcessBranchAsync(
                Dictionary<string, List<IGH_Goo>> branches,
                CancellationToken token)
            {
                var mappings = this._parent.GetOutputMappings();
                var outputs = new Dictionary<string, List<IGH_Goo>>();
                foreach (var m in mappings) outputs[m.ParamName] = new List<IGH_Goo>();

                var payloadBranch = branches.TryGetValue("Input >", out var pb)
                    ? pb.OfType<GH_AIInputPayload>().ToList()
                    : new List<GH_AIInputPayload>();
                if (payloadBranch.Count == 0) return outputs;

                // Merge the entire branch into one AIBody and build the system prompt.
                // Use a canonical path so PrepareInputs can look it up in MergePayloadsPerBranch.
                var canonicalPath = new GH_Path(0);
                var payloadTree = new GH_Structure<GH_AIInputPayload>();
                payloadTree.AppendRange(payloadBranch, canonicalPath);

                var inputs = new Dictionary<string, object> { ["Input >"] = payloadTree };
                foreach (var branch in branches.Where(branch => branch.Key != "Input >"))
                {
                    var item = branch.Value?.FirstOrDefault();
                    if (item != null)
                    {
                        inputs[branch.Key] = item;
                    }
                }

                // Inject gathered values that did not take part in tree alignment
                // (non-tree state or trees that produced no aligned branch item).
                foreach (var kvp in this._additionalInputs)
                {
                    if (!inputs.ContainsKey(kvp.Key) && kvp.Value != null)
                    {
                        inputs[kvp.Key] = kvp.Value;
                    }
                }

                var context = new ProcessingUnitContext { Path = canonicalPath };
                this._parent.PrepareInputs(inputs, context);

                AIReturn aiResult = null;
                var passthroughHandled = false;
                if (inputs.TryGetValue("_MergedBody", out var mergedBodyObj) && mergedBodyObj is AIBody mergedBody)
                {
                    if (inputs.TryGetValue("_PassthroughStep", out var stepObj) && stepObj is FallbackStep passthroughStep)
                    {
                        // Strict passthrough: run the conversion per input item and emit its
                        // raw items directly — no assistant call follows. Execution failover
                        // across the step's resolved candidates is shared with input fallbacks.
                        var conversion = await FallbackChain.ApplyStepAsync(
                            passthroughStep,
                            mergedBody,
                            token,
                            this.BuildRequestParameters(inputs)).ConfigureAwait(false);

                        foreach (var m in conversion.ExtraMetricsList)
                        {
                            this._parent.CombineIntoPersistedMetricsInternal(m, $"passthrough:{passthroughStep.Fallback.Name}");
                        }

                        var primaryName = mappings[0].ParamName;
                        foreach (var item in conversion.ConvertedItems)
                        {
                            var goo = this._parent.ConvertPassthroughItem(item);
                            if (goo != null)
                            {
                                outputs[primaryName].Add(goo);
                            }
                        }

                        foreach (var msg in conversion.Messages)
                        {
                            if (!msg.Surfaceable) continue;
                            this._parent.SetPersistentRuntimeMessage(
                                $"passthrough_{passthroughStep.Fallback.Name}_{msg.Origin}",
                                msg.Severity == SHRuntimeMessageSeverity.Error ? GH_RuntimeMessageLevel.Error
                                    : msg.Severity == SHRuntimeMessageSeverity.Warning ? GH_RuntimeMessageLevel.Warning
                                    : GH_RuntimeMessageLevel.Remark,
                                msg.Message,
                                false);
                        }

                        passthroughHandled = true;
                    }
                    else
                    {
                        // Modality adaptation runs centrally inside request preparation (Exec);
                        // helper metrics arrive on AIReturn.ExtraMetrics and are metered in
                        // ProcessAIResult — no component-local fallback execution remains.
                        var requestParameters = this.BuildRequestParameters(inputs);
                        aiResult = await this._parent.CallAIAsync(
                            mergedBody,
                            requestParameters,
                            cancellationToken: token).ConfigureAwait(false);
                    }
                }

                // Single decoding routine; identical to the batch path's per-customId decode.
                // Passthrough outputs were already populated item-by-item above.
                if (!passthroughHandled)
                {
                    var decoded = DecodeAllMappings(mappings, aiResult);
                    foreach (var mapping in mappings)
                    {
                        if (decoded.TryGetValue(mapping.ParamName, out var items))
                        {
                            outputs[mapping.ParamName].AddRange(items);
                        }
                    }
                }

                return outputs;
            }

            /// <summary>
            /// Merges processing-unit provider extras over the component request settings.
            /// </summary>
            /// <param name="inputs">Current processing-unit inputs.</param>
            /// <returns>Request parameters for the current provider call.</returns>
            private AIRequestParameters BuildRequestParameters(Dictionary<string, object> inputs)
            {
                var parameters = this._parent.GetParameters();
                if (!inputs.TryGetValue("_RequestParameterExtras", out var extrasObject)
                    || !(extrasObject is Dictionary<string, JToken> overrides)
                    || overrides.Count == 0)
                {
                    return parameters;
                }

                var extras = parameters?.Extras != null
                    ? new Dictionary<string, JToken>(parameters.Extras, StringComparer.Ordinal)
                    : new Dictionary<string, JToken>(StringComparer.Ordinal);
                foreach (var extra in overrides)
                {
                    extras[extra.Key] = extra.Value;
                }

                return (parameters ?? AIRequestParameters.Empty) with { Extras = extras };
            }

            /// <inheritdoc/>
            public override void SetOutput(IGH_DataAccess DA, out string message)
            {
                // Outputs are persisted by FinishResults; RestorePersistentOutputs replays them.
                message = string.Empty;
            }
        }
    }
}
