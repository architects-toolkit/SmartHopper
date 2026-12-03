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
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using Newtonsoft.Json.Linq;
using SmartHopper.Core.ComponentBase;
using SmartHopper.Core.ComponentBase.Batch;
using SmartHopper.Core.ComponentBase.Contracts;
using SmartHopper.Core.ComponentBase.State;
using SmartHopper.Infrastructure.AIProviders;
using SmartHopper.ProviderSdk.AICall.Batch;
using SmartHopper.ProviderSdk.AICall.Core;
using SmartHopper.ProviderSdk.AICall.Core.Base;
using SmartHopper.ProviderSdk.AICall.Core.Requests;
using SmartHopper.ProviderSdk.AICall.Core.Returns;
using SmartHopper.ProviderSdk.AICall.Validation;
using SmartHopper.ProviderSdk.AIProviders;
using SmartHopper.ProviderSdk.Diagnostics;
using SmartHopper.ProviderSdk.Logging;
namespace SmartHopper.Core.ComponentBase
{
    /// <summary>
    /// Persistence and serialization logic for AIStatefulAsyncComponentBase.
    /// Handles file I/O, batch state restoration, and menu items.
    /// </summary>
    public abstract partial class AIStatefulAsyncComponentBase
    {
        /// <summary>
        /// Sets the AI request parameters from the Settings input.
        /// </summary>
        /// <param name="parameters">The AI request parameters to use.</param>
        protected void SetParameters(AIRequestParameters parameters)
        {
            this._requestParameters = parameters ?? AIRequestParameters.Empty;
        }

        /// <summary>
        /// Gets the AI request parameters effective for the current context: the
        /// run-frozen snapshot while processing (or while a batch is in flight),
        /// otherwise the most recently parsed Settings input.
        /// </summary>
        /// <returns>The effective <see cref="AIRequestParameters"/>, never null.</returns>
        protected AIRequestParameters GetParameters()
        {
            if (this._runParameters != null &&
                (this._batchState.BatchInFlight || this.StateManager.CurrentState == ComponentState.Processing))
            {
                return this._runParameters;
            }

            return this._requestParameters ?? AIRequestParameters.Empty;
        }

        /// <summary>
        /// Gets the resolved model name for AI processing.
        /// If the parameters specify a model, it is returned as-is.
        /// Otherwise the provider's capability-aware default is used.
        /// </summary>
        /// <returns>The model name to use, or empty string for provider default.</returns>
        protected string GetModel()
        {
            var modelFromParams = this._requestParameters?.Model;
            var provider = this.GetActualAIProvider();
            if (provider == null)
            {
                return modelFromParams ?? string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(modelFromParams))
            {
                return modelFromParams;
            }

            var selected = provider.GetDefaultModel(this.RequiredCapability, useSettings: true);
            return selected ?? string.Empty;
        }

        /// <summary>
        /// Surfaces structured runtime messages contained in an <see cref="IAIReturn"/> as persistent
        /// Grasshopper runtime messages. Maps <see cref="SHRuntimeMessageSeverity"/> to
        /// <see cref="GH_RuntimeMessageLevel"/> and prefixes the text with the message <see cref="SHRuntimeMessage.Origin"/>.
        /// </summary>
        /// <param name="aiReturn">The AI return object containing messages.</param>
        /// <param name="keyPrefix">A key prefix to namespace the persistent message keys.</param>
        protected void SurfaceMessagesFromReturn(IAIReturn aiReturn, string keyPrefix)
        {
            if (aiReturn?.Messages == null || aiReturn.Messages.Count == 0)
            {
                return;
            }

            int idx = 0;
            foreach (var item in aiReturn.Messages)
            {
                idx++;

                // Only surface messages intended for end users
                if (item == null || !item.Surfaceable)
                {
                    continue;
                }

                // Provider-integrity warnings are session-scoped: surface at most once
                // per provider across components (ProviderSdk-layer deduplication).
                if (!ProviderTrustWarningDeduplicator.ShouldSurface(item))
                {
                    continue;
                }

                // Map structured severity to GH level
                GH_RuntimeMessageLevel level = item.Severity switch
                {
                    SHRuntimeMessageSeverity.Warning => GH_RuntimeMessageLevel.Warning,
                    SHRuntimeMessageSeverity.Error => GH_RuntimeMessageLevel.Error,
                    _ => GH_RuntimeMessageLevel.Remark,
                };

                // Include origin for context, then the message text
                var originTag = $"[{item.Origin}] ";
                var msg = item.Message ?? string.Empty;

                this.SetPersistentRuntimeMessage($"{keyPrefix}_msg_{idx}", level, originTag + msg, false);
            }
        }

        /// <inheritdoc/>
        public override bool Write(GH_IO.Serialization.GH_IWriter writer)
        {
            if (!base.Write(writer)) return false;

            try
            {
                // Persist the durable recovery manifest independently of whether the
                // provider batch is still active. It is the authoritative topology and
                // identity contract for manual result recovery after reopening.
                if (this._batchState.Manifest != null)
                {
                    writer.SetString(PersistenceKeys.BatchRunManifest, this._batchState.Manifest.ToCompactJson());
                }

                // Persist batch state so polling can resume after file close/reopen
                if (this._batchState.Submission != null)
                {
                    writer.SetString(PersistenceKeys.BatchId, this._batchState.Submission.BatchId);
                    writer.SetString(PersistenceKeys.BatchProvider, this._batchState.Submission.ProviderName);
                    writer.SetString(PersistenceKeys.BatchRequest, this._batchState.Submission.SerializedRequest ?? string.Empty);

                    // Persist the authoritative submission clock (StartTime when
                    // installed/restored), never the reconstructed submission's
                    // construction timestamp — writing SubmittedAt directly made
                    // every successive save/reopen lose the real elapsed time and
                    // re-extend the polling deadline from the previous reopen.
                    writer.SetString(PersistenceKeys.BatchSubmittedAt, this._batchState.SubmissionTimestamp?.ToString("O") ?? this._batchState.Submission.SubmittedAt.ToString("O"));

                    if (this._batchState.Submission.CustomIds != null && this._batchState.Submission.CustomIds.Count > 0)
                    {
                        writer.SetString(PersistenceKeys.BatchCustomIds, new JArray(this._batchState.Submission.CustomIds.ToArray()).ToString(Newtonsoft.Json.Formatting.None));
                    }

                    // Persist per-item metrics attribution so a saved-and-reopened
                    // in-flight batch stamps decoded metrics with the role recorded
                    // at queue time ("main" or "tool:{name}").
                    if (this._batchState.SubmittedRoles != null && this._batchState.SubmittedRoles.Count > 0)
                    {
                        writer.SetString(PersistenceKeys.BatchSubmittedRoles, JObject.FromObject(this._batchState.SubmittedRoles).ToString(Newtonsoft.Json.Formatting.None));
                    }

                    // Persist per-item model identity so a saved-and-reopened batch
                    // stamps decoded metrics with the model that actually ran, even
                    // when the live selection changed mid-flight.
                    if (this._batchState.SubmittedModels != null && this._batchState.SubmittedModels.Count > 0)
                    {
                        writer.SetString(PersistenceKeys.BatchSubmittedModels, JObject.FromObject(this._batchState.SubmittedModels).ToString(Newtonsoft.Json.Formatting.None));
                    }

                    // Persist component-specific decode context (e.g. the source
                    // items behind a list_filter index response, or the submitted
                    // Fallback value) so a saved-and-reopened in-flight batch
                    // decodes against the same data it was submitted with.
                    var decodeContext = this.CaptureBatchDecodeContext();
                    if (decodeContext != null)
                    {
                        writer.SetString(PersistenceKeys.BatchDecodeContext, decodeContext.ToString(Newtonsoft.Json.Formatting.None));
                    }

                    Logger.For<AIStatefulAsyncComponentBase>().Trace($"[AIStatefulAsync] Write: persisted batch state, batchId={this._batchState.Submission.BatchId}, items={this._batchState.Submission.CustomIds?.Count ?? 0}");
                }

                // Persist sentinel IDs so OnBatchCompleted can reconstruct trees after reload
                if (this._batchState.SentinelIds != null && this._batchState.SentinelIds.Count > 0)
                {
                    writer.SetString(PersistenceKeys.BatchSentinelIds, new JArray(this._batchState.SentinelIds.ToArray()).ToString(Newtonsoft.Json.Formatting.None));
                }

                // Persist sentinel trees (path layout + sentinel strings) so OnBatchCompleted
                // can reconstruct output trees correctly after file close/reopen.
                // Without this, GetSentinelTree() returns null on reload and no output is produced.
                if (this._batchState.SentinelTrees != null && this._batchState.SentinelTrees.Count > 0)
                {
                    var sentinelTreesJson = new JObject();
                    foreach (var kvp in this._batchState.SentinelTrees)
                    {
                        if (kvp.Value is GH_Structure<GH_String> tree)
                        {
                            var treeJson = new JArray();
                            foreach (var path in tree.Paths)
                            {
                                var pathIndices = new JArray(path.Indices.Cast<object>().ToArray());
                                var items = tree.get_Branch(path);
                                var itemsJson = new JArray();
                                foreach (GH_String item in items)
                                {
                                    itemsJson.Add(item?.Value ?? string.Empty);
                                }

                                treeJson.Add(new JObject
                                {
                                    ["path"] = pathIndices,
                                    ["items"] = itemsJson,
                                });
                            }

                            sentinelTreesJson[kvp.Key] = treeJson;
                        }
                    }

                    writer.SetString(PersistenceKeys.BatchSentinelTrees, sentinelTreesJson.ToString(Newtonsoft.Json.Formatting.None));
                    Logger.For<AIStatefulAsyncComponentBase>().Trace($"[AIStatefulAsync] Write: persisted {this._batchState.SentinelTrees.Count} sentinel tree(s)");
                }

                // Persist pending unit fragments (which still contain sentinels) and the
                // customId → unit-key map so decoded results can resolve cached fragments
                // after a save/reopen while the batch is in flight.
                if (this._batchState.Submission != null)
                {
                    var pendingJson = this.ResultStore.SerializePending();
                    if (pendingJson != null)
                    {
                        writer.SetString(PersistenceKeys.PendingResultCache, pendingJson.ToString(Newtonsoft.Json.Formatting.None));
                    }

                    var mapJson = this.ResultStore.SerializeCustomIdMap();
                    if (mapJson != null)
                    {
                        writer.SetString(PersistenceKeys.UnitCustomIdMap, mapJson.ToString(Newtonsoft.Json.Formatting.None));
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.For<AIStatefulAsyncComponentBase>().Exception(ex, $"[AIStatefulAsync] Write batch state error: {ex.Message}");
            }

            return true;
        }

        /// <inheritdoc/>
        public override bool Read(GH_IO.Serialization.GH_IReader reader)
        {
            if (!base.Read(reader)) return false;

            var restoredActiveSubmission = false;
            try
            {
                if (reader.ItemExists(PersistenceKeys.BatchRunManifest))
                {
                    try
                    {
                        this.InstallBatchManifest(BatchRunManifest.FromJson(reader.GetString(PersistenceKeys.BatchRunManifest)));
                    }
                    catch (Exception manifestEx)
                    {
                        Logger.For<AIStatefulAsyncComponentBase>().Error($"[AIStatefulAsync] Failed to restore batch manifest: {manifestEx.Message}");
                        this.SetPersistentRuntimeMessage("batch_manifest_read_error", GH_RuntimeMessageLevel.Warning, $"Error restoring batch manifest: {manifestEx.Message}", false);
                    }
                }

                if (reader.ItemExists(PersistenceKeys.BatchId))
                {
                    var batchId = reader.GetString(PersistenceKeys.BatchId);
                    var providerName = reader.ItemExists(PersistenceKeys.BatchProvider) ? reader.GetString(PersistenceKeys.BatchProvider) : string.Empty;
                    var serializedReq = reader.ItemExists(PersistenceKeys.BatchRequest) ? reader.GetString(PersistenceKeys.BatchRequest) : string.Empty;

                    // Restore the original submission clock so a resumed poll keeps the
                    // real elapsed-time deadline and completion-time metric instead of
                    // restarting from the reopen moment.
                    DateTimeOffset? submittedAt = null;
                    if (reader.ItemExists(PersistenceKeys.BatchSubmittedAt))
                    {
                        var submittedAtJson = reader.GetString(PersistenceKeys.BatchSubmittedAt);
                        if (!string.IsNullOrEmpty(submittedAtJson)
                            && DateTimeOffset.TryParse(submittedAtJson, null, System.Globalization.DateTimeStyles.RoundtripKind, out var parsedSubmittedAt))
                        {
                            submittedAt = parsedSubmittedAt;
                            this._batchState.StartTime = parsedSubmittedAt.UtcDateTime;
                            Logger.For<AIStatefulAsyncComponentBase>().Trace($"[AIStatefulAsync] Read: restored batch submission clock, submittedAt={parsedSubmittedAt:O}");
                        }
                    }

                    IReadOnlyList<string> customIds = null;
                    if (reader.ItemExists(PersistenceKeys.BatchCustomIds))
                    {
                        var idsJson = reader.GetString(PersistenceKeys.BatchCustomIds);
                        if (!string.IsNullOrEmpty(idsJson))
                        {
                            try
                            {
                                customIds = JArray.Parse(idsJson).Values<string>().ToList().AsReadOnly();
                            }
                            catch (Exception parseEx)
                            {
                                Logger.For<AIStatefulAsyncComponentBase>().Error($"[AIStatefulAsync] Failed to parse batch custom IDs: {parseEx.Message}");
                            }
                        }
                    }
                    else if (reader.ItemExists(PersistenceKeys.LegacyBatchCustomId))
                    {
                        // Legacy single-ID format
                        var singleId = reader.GetString(PersistenceKeys.LegacyBatchCustomId);
                        if (!string.IsNullOrEmpty(singleId))
                            customIds = new List<string> { singleId }.AsReadOnly();
                    }

                    if (!string.IsNullOrEmpty(batchId) && !string.IsNullOrEmpty(providerName))
                    {
                        this._batchState.Submission = new SmartHopper.ProviderSdk.AICall.Batch.AIBatchSubmission(batchId, providerName, serializedReq, customIds ?? new List<string>().AsReadOnly(), submittedAt);
                        restoredActiveSubmission = true;
                        Logger.For<AIStatefulAsyncComponentBase>().Trace($"[AIStatefulAsync] Read: restored batch state, batchId={batchId}, items={customIds?.Count ?? 0}");

                        // Restore component to Processing state so sentinel values aren't output
                        this.StateManager.ForceState(ComponentState.Processing);
                        Logger.For<AIStatefulAsyncComponentBase>().Trace($"[AIStatefulAsync] Read: restored state to Processing for active batch");
                    }
                }

                if (reader.ItemExists(PersistenceKeys.BatchSentinelIds))
                {
                    var sentinelJson = reader.GetString(PersistenceKeys.BatchSentinelIds);
                    if (!string.IsNullOrEmpty(sentinelJson))
                    {
                        try
                        {
                            this._batchState.SentinelIds = new HashSet<string>(JArray.Parse(sentinelJson).Values<string>());
                            Logger.For<AIStatefulAsyncComponentBase>().Trace($"[AIStatefulAsync] Read: restored {this._batchState.SentinelIds.Count} sentinel IDs");
                        }
                        catch (Exception parseEx)
                        {
                            Logger.For<AIStatefulAsyncComponentBase>().Error($"[AIStatefulAsync] Failed to parse batch sentinel IDs: {parseEx.Message}");
                        }
                    }
                }

                if (reader.ItemExists(PersistenceKeys.BatchSubmittedRoles))
                {
                    var rolesJson = reader.GetString(PersistenceKeys.BatchSubmittedRoles);
                    if (!string.IsNullOrEmpty(rolesJson))
                    {
                        try
                        {
                            this._batchState.SubmittedRoles = JObject.Parse(rolesJson).ToObject<Dictionary<string, string>>();
                            Logger.For<AIStatefulAsyncComponentBase>().Trace($"[AIStatefulAsync] Read: restored {this._batchState.SubmittedRoles?.Count ?? 0} submitted metrics role(s)");
                        }
                        catch (Exception parseEx)
                        {
                            Logger.For<AIStatefulAsyncComponentBase>().Error($"[AIStatefulAsync] Failed to parse batch submitted roles: {parseEx.Message}");
                        }
                    }
                }

                if (reader.ItemExists(PersistenceKeys.BatchSubmittedModels))
                {
                    var modelsJson = reader.GetString(PersistenceKeys.BatchSubmittedModels);
                    if (!string.IsNullOrEmpty(modelsJson))
                    {
                        try
                        {
                            this._batchState.SubmittedModels = JObject.Parse(modelsJson).ToObject<Dictionary<string, string>>();
                            Logger.For<AIStatefulAsyncComponentBase>().Trace($"[AIStatefulAsync] Read: restored {this._batchState.SubmittedModels?.Count ?? 0} submitted model name(s)");
                        }
                        catch (Exception parseEx)
                        {
                            Logger.For<AIStatefulAsyncComponentBase>().Error($"[AIStatefulAsync] Failed to parse batch submitted models: {parseEx.Message}");
                        }
                    }
                }

                // Restore component-specific decode context (source items, fallback
                // values) before resumed polling can deliver results for decode.
                if (reader.ItemExists(PersistenceKeys.BatchDecodeContext))
                {
                    try
                    {
                        this.RestoreBatchDecodeContext(JObject.Parse(reader.GetString(PersistenceKeys.BatchDecodeContext)));
                    }
                    catch (Exception parseEx)
                    {
                        Logger.For<AIStatefulAsyncComponentBase>().Error($"[AIStatefulAsync] Failed to restore batch decode context: {parseEx.Message}");
                    }
                }

                // Restore pending unit fragments and the customId → unit-key map so a
                // resumed batch can resolve decoded results inside cached fragments.
                if (reader.ItemExists(PersistenceKeys.PendingResultCache))
                {
                    try
                    {
                        this.ResultStore.RestorePending(JObject.Parse(reader.GetString(PersistenceKeys.PendingResultCache)));
                    }
                    catch (Exception parseEx)
                    {
                        Logger.For<AIStatefulAsyncComponentBase>().Error($"[AIStatefulAsync] Failed to parse pending result cache: {parseEx.Message}");
                    }
                }

                if (reader.ItemExists(PersistenceKeys.UnitCustomIdMap))
                {
                    try
                    {
                        this.ResultStore.RestoreCustomIdMap(JObject.Parse(reader.GetString(PersistenceKeys.UnitCustomIdMap)));
                    }
                    catch (Exception parseEx)
                    {
                        Logger.For<AIStatefulAsyncComponentBase>().Error($"[AIStatefulAsync] Failed to parse unit customId map: {parseEx.Message}");
                    }
                }

                if (reader.ItemExists(PersistenceKeys.BatchSentinelTrees))
                {
                    var treesJson = reader.GetString(PersistenceKeys.BatchSentinelTrees);
                    if (!string.IsNullOrEmpty(treesJson))
                    {
                        try
                        {
                            var treesObj = JObject.Parse(treesJson);
                            this._batchState.SentinelTrees = new Dictionary<string, object>();
                            foreach (var prop in treesObj.Properties())
                            {
                                var tree = new GH_Structure<GH_String>();
                                foreach (var branchToken in prop.Value as JArray ?? new JArray())
                                {
                                    var pathIndices = (branchToken["path"] as JArray)?.Values<int>().ToArray() ?? Array.Empty<int>();
                                    var ghPath = new Grasshopper.Kernel.Data.GH_Path(pathIndices);
                                    var items = (branchToken["items"] as JArray) ?? new JArray();
                                    foreach (var itemToken in items)
                                    {
                                        tree.Append(new GH_String(itemToken.ToString()), ghPath);
                                    }
                                }

                                this._batchState.SentinelTrees[prop.Name] = tree;
                            }

                            Logger.For<AIStatefulAsyncComponentBase>().Trace($"[AIStatefulAsync] Read: restored {this._batchState.SentinelTrees.Count} sentinel tree(s)");
                        }
                        catch (Exception parseEx)
                        {
                            Logger.For<AIStatefulAsyncComponentBase>().Error($"[AIStatefulAsync] Failed to parse batch sentinel trees: {parseEx.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.For<AIStatefulAsyncComponentBase>().Exception(ex, $"[AIStatefulAsync] Read batch state error: {ex.Message}");
                this.SetPersistentRuntimeMessage("batch_read_error", GH_RuntimeMessageLevel.Error, $"Error restoring batch state: {ex.Message}", false);
            }

            // Legacy migration: files written before the manifest contract carry the
            // same facts as scattered keys. Capture them once into the durable model;
            // new saves write the manifest as the canonical recovery representation.
            if (this._batchState.Manifest == null)
            {
                this._batchState.Manifest = this.CaptureBatchRunManifest();
            }

            this.MarkNeedsRunForOrphanedSentinels();

            // Restore-before-resume invariant: polling resumes only after ALL
            // reconstruction state above was installed (submission clock, decode
            // context, pending fragments, customId map, sentinel trees). A poll
            // completing early can now only see a fully restored run.
            if (restoredActiveSubmission)
            {
                Rhino.RhinoApp.InvokeOnUiThread(() =>
                {
                    if (this._batchState.Submission != null)
                    {
                        // Start timer with immediate first poll to check if batch already complete
                        this.StartBatchPollTimer(immediateFirstPoll: true);

                        // Expire solution to trigger recompute with Processing state
                        this.ExpireSolutionCooperative();
                    }
                });
            }

            return true;
        }

        /// <summary>
        /// Forces <see cref="ComponentState.NeedsRun"/> when restored persistent
        /// outputs still carry <c>##SH_BATCH:</c> sentinels that can no longer be
        /// resolved: no batch submission survived to resume, and the committed
        /// snapshot has no fragment for the sentinel's unit — meaning the run
        /// that queued them never finished. The next solve re-executes only
        /// those units while committed-hit units still reuse their results.
        /// Sentinels whose units DO have committed fragments are republished by
        /// <c>SetPersistentOutput</c>'s resolve-or-strip pass instead.
        /// </summary>
        private void MarkNeedsRunForOrphanedSentinels()
        {
            if (this._batchState.Submission != null)
            {
                return;
            }

            try
            {
                foreach (var output in this.PersistentOutputs)
                {
                    if (output.Value is not IGH_Structure tree || !BatchSentinel.TreeContainsSentinel(tree))
                    {
                        continue;
                    }

                    foreach (GH_Path path in tree.Paths)
                    {
                        if (tree.get_Branch(path) is not System.Collections.IList branch)
                        {
                            continue;
                        }

                        foreach (var item in branch)
                        {
                            if (item is GH_String sentinel
                                && BatchSentinel.TryExtract(sentinel?.Value, out var customId)
                                && !this.ResultStore.TryGetCommittedForSentinel(customId, output.Key, out _))
                            {
                                Logger.For<AIStatefulAsyncComponentBase>().Trace($"[AIStatefulAsync] Read: output '{output.Key}' carries orphaned sentinel '{customId}' with no resumable batch or committed result — forcing NeedsRun");
                                this.StateManager.ForceState(ComponentState.NeedsRun);
                                return;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.For<AIStatefulAsyncComponentBase>().Warning($"[AIStatefulAsync] Orphaned-sentinel scan failed, leaving restored state unchanged: {ex.Message}");
            }
        }

        /// <inheritdoc/>
        public override void AppendAdditionalMenuItems(ToolStripDropDown menu)
        {
            base.AppendAdditionalMenuItems(menu);

            // Add batch-related menu items
            Menu_AppendSeparator(menu);

            // Keep actions in execution order: inspect the active batch, preserve
            // its manifest, restore a missing manifest, then import result payloads.
            var checkBatchItem = Menu_AppendItem(menu, "Check batch status", (s, e) =>
            {
                this.CheckBatchStatus();
            });
            checkBatchItem.Enabled = this._batchState.Submission != null;

            var downloadManifestItem = Menu_AppendItem(menu, "Download batch manifest", (s, e) =>
            {
                this.DownloadBatchManifest();
            });
            downloadManifestItem.Enabled = this._batchState.Manifest != null;

            var loadManifestItem = Menu_AppendItem(menu, "Load batch manifest from file", (s, e) =>
            {
                this.LoadBatchManifestFromFile();
            });
            loadManifestItem.Enabled = this._batchState.Manifest == null;

            // Always available: Load results from file
            Menu_AppendItem(menu, "Load results from file", (s, e) =>
            {
                this.LoadResultsFromFile();
            });
        }

        /// <summary>
        /// Exports the durable batch manifest to a user-selected JSON file.
        /// </summary>
        private void DownloadBatchManifest()
        {
            var manifest = this._batchState.Manifest;
            if (manifest == null)
            {
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Filter = "SmartHopper batch manifest (*.json)|*.json|All files (*.*)|*.*",
                Title = "Download Batch Manifest",
                FileName = string.IsNullOrWhiteSpace(manifest.BatchId)
                    ? "batch-manifest.json"
                    : $"batch-manifest-{manifest.BatchId}.json",
                OverwritePrompt = true,
            };
            if (dialog.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            try
            {
                File.WriteAllText(dialog.FileName, manifest.ToJson());
            }
            catch (Exception ex)
            {
                this.SetPersistentRuntimeMessage(
                    "batch_manifest_write_error",
                    GH_RuntimeMessageLevel.Error,
                    $"Error writing batch manifest: {ex.Message}",
                    false);
            }
        }

        /// <summary>
        /// Imports a durable batch manifest exported from this or another compatible component.
        /// Loading is intentionally blocked while a local manifest exists; clearing cached
        /// outputs is the explicit destructive operation that also clears recovery metadata.
        /// </summary>
        private void LoadBatchManifestFromFile()
        {
            if (this._batchState.Manifest != null)
            {
                return;
            }

            using var dialog = new OpenFileDialog
            {
                Filter = "SmartHopper batch manifest (*.json)|*.json|All files (*.*)|*.*",
                Title = "Load Batch Manifest",
                CheckFileExists = true,
                Multiselect = false,
            };
            if (dialog.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            try
            {
                var manifest = BatchRunManifest.FromJson(File.ReadAllText(dialog.FileName));
                this.InstallBatchManifest(manifest);
                this.ClearOnePersistentRuntimeMessage("batch_manifest_read_error");
                this.SetPersistentRuntimeMessage(
                    "batch_manifest_loaded",
                    GH_RuntimeMessageLevel.Remark,
                    $"Batch manifest loaded ({manifest.GetSubmittedCustomIds().Count} submitted item(s), {manifest.GetTopologyCustomIds().Count} topology item(s)).",
                    false);
                this.ExpireSolutionCooperative();
            }
            catch (Exception ex)
            {
                this.SetPersistentRuntimeMessage(
                    "batch_manifest_read_error",
                    GH_RuntimeMessageLevel.Error,
                    $"Error loading batch manifest: {ex.Message}",
                    false);
            }
        }

        /// <summary>
        /// Loads batch results from one or more files and processes them through the
        /// same pipeline as API-completed batches. Supports multi-file selection; the
        /// selected provider parses each file and merges them internally with a
        /// first-wins policy on <c>custom_id</c>. This is the dialog/file-IO shell
        /// around <see cref="ImportBatchResultContents"/>, which owns the actual
        /// import so the <c>gh_batch_import_results</c> AI tool shares the exact
        /// same pipeline (no diverging logic paths).
        /// </summary>
        private void LoadResultsFromFile()
        {
            try
            {
                string[] fileNames;
                using (var dialog = new OpenFileDialog
                {
                    Filter = "Batch result files (*.json;*.jsonl)|*.json;*.jsonl|All files (*.*)|*.*",
                    Title = "Load Batch Results",
                    Multiselect = true,
                    CheckFileExists = true,
                })
                {
                    if (dialog.ShowDialog() != DialogResult.OK)
                    {
                        return;
                    }

                    fileNames = dialog.FileNames;
                }

                if (fileNames == null || fileNames.Length == 0)
                {
                    return;
                }

                // Read raw file contents in selection order. The provider handles
                // parsing and first-wins merging internally.
                var contents = new List<string>(fileNames.Length);
                var readErrors = new List<string>();
                foreach (var path in fileNames)
                {
                    try
                    {
                        contents.Add(File.ReadAllText(path));
                    }
                    catch (Exception ex)
                    {
                        readErrors.Add($"{Path.GetFileName(path)}: {ex.Message}");
                    }
                }

                this.ImportBatchResultContents(contents, readErrors);
            }
            catch (Exception ex)
            {
                this.SetPersistentRuntimeMessage(
                    "load_results_error",
                    GH_RuntimeMessageLevel.Error,
                    $"Error loading results files: {ex.Message}",
                    false);
            }
        }

        /// <summary>
        /// Shared batch-results import pipeline: parses raw provider result
        /// payloads, takes over completion ownership from any in-flight local
        /// poll, reconstructs topology from the durable batch manifest when one
        /// exists, and always materializes unmatched results in a final plain-list
        /// recovery branch. It never recollects live inputs or submits new paid work.
        /// </summary>
        /// <remarks>
        /// <b>Threading:</b> must be invoked on the Grasshopper UI thread —
        /// it performs state transitions and expiration directly. Callers off
        /// the UI thread must marshal via <c>RhinoApp.InvokeOnUiThread</c>
        /// (or <c>CanvasAccess.RunOnUiThread</c>).
        /// </remarks>
        /// <param name="contents">Raw result file contents, in user order.</param>
        /// <param name="readErrors">Optional file-read diagnostics surfaced as item messages.</param>
        /// <returns>A <see cref="BatchImportOutcome"/> describing what happened.</returns>
        public Cores.BatchImportOutcome ImportBatchResultContents(
            IReadOnlyList<string> contents,
            IReadOnlyList<string> readErrors = null)
        {
            var outcome = new Cores.BatchImportOutcome();
            try
            {
                if (contents == null || contents.Count == 0)
                {
                    outcome.Error = "No batch result file contents were provided.";
                    return outcome;
                }

                var manifest = this._batchState.Manifest;
                var providerName = manifest?.ProviderName
                    ?? this._batchState.Submission?.ProviderName
                    ?? this._batchState.SubmittedProviderName
                    ?? this.GetActualAIProviderName();
                outcome.ProviderName = providerName;

                var provider = ProviderManager.Instance.GetProvider(providerName);
                if (provider is not IAIBatchProvider batchProvider)
                {
                    outcome.Error = $"Provider '{providerName}' does not support batch results.";
                    this.SetPersistentRuntimeMessage("load_results_error", GH_RuntimeMessageLevel.Error, outcome.Error, false);
                    return outcome;
                }

                AIBatchStatus status;
                try
                {
                    status = batchProvider.ParseBatchResultsFiles(contents, manifest?.BatchId ?? this._batchState.Submission?.BatchId);
                }
                catch (Exception ex)
                {
                    outcome.Error = $"Provider '{providerName}' failed to parse loaded files: {ex.Message}";
                    this.SetPersistentRuntimeMessage("load_results_error", GH_RuntimeMessageLevel.Error, outcome.Error, false);
                    return outcome;
                }

                var messages = status.Messages?.ToList() ?? new List<SHRuntimeMessage>();
                if (readErrors != null)
                {
                    foreach (var err in readErrors)
                    {
                        messages.Add(new SHRuntimeMessage(
                            SHRuntimeMessageSeverity.Error,
                            SHRuntimeMessageOrigin.Worker,
                            SHMessageCode.ConversionFailed,
                            $"Failed to read file: {err}"));
                    }
                }

                var resultIds = status.Results?.Keys.ToList() ?? new List<string>();
                outcome.LoadedCount = resultIds.Count;
                if (resultIds.Count == 0)
                {
                    var detail = messages.Count > 0 ? $" ({messages[0].Message})" : string.Empty;
                    outcome.Error = $"No batch results could be parsed from the provided file(s).{detail}";
                    this.SetPersistentRuntimeMessage("load_results_error", GH_RuntimeMessageLevel.Error, outcome.Error, false);
                    return outcome;
                }

                // Recovery is topology reconstruction, never input recollection. The
                // durable manifest supplies submitted positions when available; every
                // unmatched artifact id is still materialized in a final plain-list branch.
                var recovery = this.BuildRecoveryTopology(resultIds);
                var originalIdSet = new HashSet<string>(recovery.OriginalTopologyIds, StringComparer.Ordinal);
                var matchedIds = resultIds.Where(originalIdSet.Contains).ToList();
                outcome.ExpectedCount = recovery.OriginalTopologyIds.Count;
                outcome.MatchedCount = matchedIds.Count;

                Logger.For<AIStatefulAsyncComponentBase>().Trace($"[AIStatefulAsync] ImportBatchResultContents: provider={providerName}, results={resultIds.Count}, topology={recovery.OriginalTopologyIds.Count}, matched={outcome.MatchedCount}, recoveryBranch={recovery.UnmatchedIds.Count}");

                if (!recovery.HadTopology)
                {
                    messages.Add(new SHRuntimeMessage(
                        SHRuntimeMessageSeverity.Warning,
                        SHRuntimeMessageOrigin.Worker,
                        SHMessageCode.ReturnInvalid,
                        $"No batch manifest topology is available; all {resultIds.Count} result(s) were placed in the final plain-list recovery branch."));
                }
                else if (recovery.UnmatchedIds.Count > 0)
                {
                    messages.Add(new SHRuntimeMessage(
                        SHRuntimeMessageSeverity.Warning,
                        SHRuntimeMessageOrigin.Worker,
                        SHMessageCode.ReturnInvalid,
                        $"{recovery.UnmatchedIds.Count} result(s) did not match the batch topology and were placed in the final plain-list recovery branch."));
                }

                var missingCount = recovery.OriginalTopologyIds.Count(id => !status.Results.ContainsKey(id));
                if (missingCount > 0)
                {
                    messages.Add(new SHRuntimeMessage(
                        SHRuntimeMessageSeverity.Warning,
                        SHRuntimeMessageOrigin.Worker,
                        SHMessageCode.ConversionFailed,
                        $"{missingCount} expected batch result(s) are missing from the loaded file(s); those branch(es) will remain empty. Missing work is not resubmitted automatically."));
                }

                // Single completion owner: the import supersedes local polling. The
                // remote provider batch is intentionally left untouched upstream.
                var priorSubmission = this._batchState.Submission;
                if (priorSubmission != null || this._batchState.PendingSubmissionEpoch >= 0)
                {
                    Logger.For<AIStatefulAsyncComponentBase>().Trace($"[AIStatefulAsync] Import detaching local poll for batch {priorSubmission?.BatchId ?? "(pending submission)"} — import takes over completion");
                    if (priorSubmission != null)
                    {
                        this._batchState.SubmittedProviderName = priorSubmission.ProviderName;
                        this._batchState.Submission = null;
                    }

                    this._batchState.InvalidateAsyncWork();
                    this.StopBatchPollTimer(priorSubmission);
                }

                // Decode with the provider that owns the artifact/manifest rather than
                // the live component selection. Provider selection changes therefore do
                // not block recovery or rewrite the metrics identity.
                this._batchState.SubmittedProviderName = providerName;
                this._batchState.SentinelTrees = recovery.SentinelTrees;
                this._batchState.SentinelIds = new HashSet<string>(
                    this.ExtractTopologyCustomIds(recovery.SentinelTrees),
                    StringComparer.Ordinal);
                this._batchState.CompletionTime = manifest?.SubmittedAt != null
                    ? Math.Max(0.0, (DateTimeOffset.UtcNow - manifest.SubmittedAt.Value).TotalSeconds)
                    : 0.0;

                if (manifest?.DecodeContext != null)
                {
                    this.RestoreBatchDecodeContext(manifest.DecodeContext.DeepClone() as JObject);
                }

                // A manual import is a fresh terminal completion boundary. Decode
                // diagnostics and metrics from any prior failed/completed recovery
                // must not leak into the assessment of this artifact.
                this._batchState.DecodeErrors = null;
                this._batchState.CompletionFailed = false;
                this.PersistedMetricsList = null;

                try
                {
                    this.ClearPersistentRuntimeMessages();
                    this.CompleteBatchAndTransition(status.Results, messages, null, forceState: true);

                    // Manual recovery is an explicit override: publish the artifact for
                    // the component as it exists now without recollecting or re-running
                    // live inputs. Acknowledge the current input revision so the next
                    // solve does not silently turn recovery into a paid rerun.
                    this.StateManager.CommitHashes();
                    this.CommitProviderChange();
                }
                catch (Exception ex)
                {
                    this.SetPersistentRuntimeMessage(
                        "load_results_error",
                        GH_RuntimeMessageLevel.Error,
                        $"Error processing loaded results: {ex.Message}",
                        false);
                    this.StateManager.ForceState(ComponentState.Error);
                    this.ExpireSolutionCooperative();
                    outcome.Error = ex.Message;
                    return outcome;
                }

                outcome.Success = true;
                outcome.Mode = recovery.HadTopology
                    ? Cores.BatchImportOutcome.ImportMode.Direct
                    : Cores.BatchImportOutcome.ImportMode.PlainList;
                return outcome;
            }
            catch (Exception ex)
            {
                outcome.Error = $"Error loading results files: {ex.Message}";
                this.SetPersistentRuntimeMessage("load_results_error", GH_RuntimeMessageLevel.Error, outcome.Error, false);
                return outcome;
            }
        }

        /// <summary>
        /// Manually checks the current batch status and updates the component state.
        /// Available only when a batch is in processing state.
        /// </summary>
        private void CheckBatchStatus()
        {
            if (this._batchState.Submission == null)
            {
                this.SetPersistentRuntimeMessage(
                    "check_batch_status",
                    GH_RuntimeMessageLevel.Warning,
                    "No active batch submission found.",
                    false);
                return;
            }

            // Trigger an immediate poll
            _ = this.PollBatchStatusAsync();
        }

    }
}
