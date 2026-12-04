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
using SmartHopper.Core.ComponentBase.Cores;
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
            if (this.runExecutionContextActive)
            {
                return this.runExecutionModelName ?? string.Empty;
            }

            return this.ResolveModelForProvider(this.GetExecutionProviderName());
        }

        private string ResolveModelForProvider(string providerName)
        {
            var modelFromParams = this._requestParameters?.Model;
            if (!string.IsNullOrWhiteSpace(modelFromParams))
            {
                return modelFromParams;
            }

            var provider = ProviderManager.Instance.GetProvider(providerName) as AIProvider;
            return provider?.GetDefaultModel(this.RequiredCapability, useSettings: true) ?? string.Empty;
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
                // The durable manifest is the single canonical batch recovery contract.
                // It intentionally replaces the legacy scattered batch-id/request/sentinel keys.
                if (this._batchState.Manifest != null)
                {
                    writer.SetString(PersistenceKeys.BatchRunManifest, this._batchState.Manifest.ToCompactJson());
                }

                if (this._batchState.Submission != null)
                {
                    // The manifest alone does not imply an active submission: completed batches
                    // retain it for manual recovery. This boolean is the only active-run marker.
                    writer.SetBoolean(PersistenceKeys.BatchActive, true);

                    // Runtime cache metadata is not manifest content; it exists only to repair
                    // result-reuse provenance if an active batch is reopened before completion.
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

                    this.LogTrace($"[AIStatefulAsync] Write: persisted active batch manifest, batchId={this._batchState.Submission.BatchId}, items={this._batchState.Submission.CustomIds?.Count ?? 0}");
                }
            }
            catch (Exception ex)
            {
                this.LogException(ex, $"[AIStatefulAsync] Write batch state error: {ex.Message}");
            }

            return true;
        }

        /// <inheritdoc/>
        public override bool Read(GH_IO.Serialization.GH_IReader reader)
        {
            if (!base.Read(reader)) return false;

            var restoredActiveSubmission = false;
            BatchRunManifest? restoredManifest = null;
            try
            {
                if (reader.ItemExists(PersistenceKeys.BatchRunManifest))
                {
                    try
                    {
                        restoredManifest = BatchRunManifest.FromJson(reader.GetString(PersistenceKeys.BatchRunManifest));
                        this.InstallBatchManifest(restoredManifest);
                        this.LogTrace($"[AIStatefulAsync] Read: restored batch manifest, batchId={restoredManifest.BatchId}, submitted={restoredManifest.GetSubmittedCustomIds().Count}, topology={restoredManifest.GetTopologyCustomIds().Count}");
                    }
                    catch (Exception manifestEx)
                    {
                        this.LogError($"[AIStatefulAsync] Failed to restore batch manifest: {manifestEx.Message}");
                        this.SetPersistentRuntimeMessage("batch_manifest_read_error", GH_RuntimeMessageLevel.Warning, $"Error restoring batch manifest: {manifestEx.Message}", false);
                    }
                }

                // Runtime cache metadata is optional provenance repair state, never a
                // precondition for materializing paid provider results.
                if (reader.ItemExists(PersistenceKeys.PendingResultCache))
                {
                    try
                    {
                        this.ResultStore.RestorePending(JObject.Parse(reader.GetString(PersistenceKeys.PendingResultCache)));
                    }
                    catch (Exception parseEx)
                    {
                        this.LogError($"[AIStatefulAsync] Failed to parse pending result cache: {parseEx.Message}");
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
                        this.LogError($"[AIStatefulAsync] Failed to parse unit customId map: {parseEx.Message}");
                    }
                }

                // A retained completed manifest is recovery metadata, not an active submission.
                // Only the explicit active marker reconstructs provider polling state.
                var isActiveSubmission = reader.ItemExists(PersistenceKeys.BatchActive) && reader.GetBoolean(PersistenceKeys.BatchActive);
                if (isActiveSubmission)
                {
                    var manifest = this._batchState.Manifest;
                    var customIds = manifest?.GetSubmittedCustomIds() ?? new List<string>().AsReadOnly();
                    if (manifest != null
                        && !string.IsNullOrWhiteSpace(manifest.BatchId)
                        && !string.IsNullOrWhiteSpace(manifest.ProviderName))
                    {
                        this._batchState.Submission = new SmartHopper.ProviderSdk.AICall.Batch.AIBatchSubmission(
                            manifest.BatchId,
                            manifest.ProviderName,
                            customIds,
                            manifest.SubmittedAt);
                        this._batchState.StartTime = (manifest.SubmittedAt ?? this._batchState.Submission.SubmittedAt).UtcDateTime;
                        restoredActiveSubmission = true;
                        this.LogTrace($"[AIStatefulAsync] Read: restored active batch from manifest, batchId={manifest.BatchId}, items={customIds.Count}");

                        // Rehydrate the gather-time run-input snapshot owned by this
                        // in-flight batch. Terminal settlement must use the submission-time
                        // provenance even when the process restarted; without this restore the
                        // first completion could not distinguish post-reopen edits from the
                        // inputs the provider job was built with.
                        if (manifest.InputHashes != null && manifest.InputHashes.Count > 0)
                        {
                            this.StateManager.RestoreRunSnapshot(manifest.InputHashes, manifest.InputBranchCounts);
                            this.RestoreRunProviderSelection(manifest.ProviderSelection, manifest.ProviderName);
                            this.RestoreRunInputSnapshotExtensions(manifest.RunInputExtensions);
                        }
                        else
                        {
                            // Every stateful component has at least the synthetic Run input, so an
                            // empty snapshot is legacy/corrupt provenance rather than a valid empty
                            // run. Treat it as absent instead of fabricating an acknowledged baseline
                            // or prompting for phantom mid-batch edits after reopening.
                            this.LogTrace($"[AIStatefulAsync] Read: active batch manifest has no usable input snapshot; settlement provenance unavailable, batchId={manifest.BatchId}");
                        }

                        this.StateManager.ForceState(ComponentState.Processing);
                        this.LogTrace("[AIStatefulAsync] Read: restored state to Processing for active batch");
                    }
                    else
                    {
                        this.SetPersistentRuntimeMessage(
                            "batch_manifest_incomplete",
                            GH_RuntimeMessageLevel.Warning,
                            "The persisted batch manifest is incomplete, so the batch cannot resume automatically. Load the provider results from file or run the component explicitly.",
                            false);
                    }
                }
                else if (restoredManifest != null)
                {
                    this.LogTrace($"[AIStatefulAsync] Read: batch manifest is recovery-only (no active marker), batchId={restoredManifest.BatchId}");
                }
            }
            catch (Exception ex)
            {
                this.LogException(ex, $"[AIStatefulAsync] Read batch state error: {ex.Message}");
                this.SetPersistentRuntimeMessage("batch_read_error", GH_RuntimeMessageLevel.Error, $"Error restoring batch state: {ex.Message}", false);
            }

            this.MarkNeedsRunForOrphanedSentinels();

            if (restoredActiveSubmission)
            {
                Rhino.RhinoApp.InvokeOnUiThread(() =>
                {
                    if (this._batchState.Submission != null)
                    {
                        this.StartBatchPollTimer(immediateFirstPoll: true);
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
                                this.LogTrace($"[AIStatefulAsync] Read: output '{output.Key}' carries orphaned sentinel '{customId}' with no resumable batch or committed result — forcing NeedsRun");
                                this.StateManager.ForceState(ComponentState.NeedsRun);
                                return;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                this.LogWarning($"[AIStatefulAsync] Orphaned-sentinel scan failed, leaving restored state unchanged: {ex.Message}");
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
                this.MarkDocumentModified();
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

                this.LogTrace($"[AIStatefulAsync] ImportBatchResultContents: provider={providerName}, results={resultIds.Count}, topology={recovery.OriginalTopologyIds.Count}, matched={outcome.MatchedCount}, recoveryBranch={recovery.UnmatchedIds.Count}");

                var missingCount = recovery.OriginalTopologyIds.Count(id => !status.Results.ContainsKey(id));
                if (missingCount > 0)
                {
                    messages.Add(new SHRuntimeMessage(
                        SHRuntimeMessageSeverity.Warning,
                        SHRuntimeMessageOrigin.Worker,
                        SHMessageCode.ConversionFailed,
                        $"{missingCount} expected batch result(s) are missing from the loaded file(s); their output position(s) will remain unresolved. Missing work is not resubmitted automatically."));
                }

                // Single completion owner: the import supersedes local polling. The
                // remote provider batch is intentionally left untouched upstream.
                var priorSubmission = this._batchState.Submission;
                if (priorSubmission != null || this._batchState.PendingSubmissionEpoch >= 0)
                {
                    this.LogTrace($"[AIStatefulAsync] Import detaching local poll for batch {priorSubmission?.BatchId ?? "(pending submission)"} — import takes over completion");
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

                    // Manual recovery is a terminal completion boundary for any run it
                    // superseded. Settlement is normally already handled by the Processing
                    // exit above; this exactly-once call also covers forced same-state
                    // recovery paths. Afterwards, acknowledge the current input revision
                    // because import is an explicit override that must not silently turn
                    // into a paid rerun on the next solve. Rebase + settle acknowledges
                    // current parameter hashes, provider selection, and selection together.
                    this.SettleRunInputs(RunInputSettlement.Commit);
                    this.RebaseRunInputsToPending();
                    this.SettleRunInputs(RunInputSettlement.Commit);
                }
                catch (Exception ex)
                {
                    this.SetPersistentRuntimeMessage(
                        "load_results_error",
                        GH_RuntimeMessageLevel.Error,
                        $"Error processing loaded results: {ex.Message}",
                        false);
                    this.SettleRunInputs(RunInputSettlement.Commit);
                    this.StateManager.ForceState(ComponentState.Error);
                    this.ExpireSolutionCooperative();
                    outcome.Error = ex.Message;
                    return outcome;
                }

                this.MarkDocumentModified();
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
