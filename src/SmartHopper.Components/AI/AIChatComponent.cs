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

/*
 * AI Chat Component for Grasshopper.
 * This component provides a WebView-based chat interface for interacting with AI providers.
 */

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Threading;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using SmartHopper.Core.ComponentBase;
using SmartHopper.Core.UI.Chat;
using SmartHopper.ProviderSdk.AICall.Core.Base;
using SmartHopper.ProviderSdk.AICall.Core.Returns;
using SmartHopper.ProviderSdk.AIModels;
using SmartHopper.ProviderSdk.Logging;
namespace SmartHopper.Components.AI
{
    /// <summary>
    /// Component that provides an interactive AI chat interface using WebView for HTML rendering.
    /// </summary>
    public class AIChatComponent : AIStatefulAsyncComponentBase
    {
        private string _systemPrompt;

        // Removed duplicated last-return storage; use base AIReturn snapshot instead
        protected override AICapability RequiredCapability => AICapability.ToolChat;

        private readonly string _defaultSystemPrompt = """
            Act as a general-purpose Grasshopper assistant. Follow the user's requested goal and be concise and technical.
            """;

        /// <summary>
        /// Initializes a new instance of the <see cref="AIChatComponent"/> class.
        /// </summary>
        public AIChatComponent()
            : base(
                "AI Chat",
                "AiChat",
                "Open an interactive AI chat window bound to this component, with full access to SmartHopper's canvas and knowledge tools. The conversation is saved inside the Grasshopper file.",
                "SmartHopper",
                "A. AI")
        {
        }

        /// <inheritdoc/>
        public override IEnumerable<string> Keywords => new[] {
            "Chat",
            "AI Chat",
            "Chat AI",
            "Conversation",
            "AI Conversation",
            "Talk",
            "Ask AI",
        };

        /// <summary>
        /// Called when the component is removed from the canvas.
        /// </summary>
        /// <param name="document">The Grasshopper document.</param>
        public override void RemovedFromDocument(GH_Document document)
        {
            // Ensure we detach ChatUpdated handlers for this component's dialog
            try { WebChatUtils.Unsubscribe(this.InstanceGuid); } catch { /* ignore */ }

            base.RemovedFromDocument(document);
        }

        /// <summary>
        /// Registers additional input parameters for the component.
        /// </summary>
        /// <param name="pManager">The parameter manager.</param>
        /// <inheritdoc/>
        protected override void RegisterAdditionalInputParams(GH_InputParamManager pManager)
        {
            pManager.AddTextParameter(
                "Instructions",
                "I",
                "Optional custom instructions that specialize the assistant's role or behavior for this chat session.",
                GH_ParamAccess.item,
                this._defaultSystemPrompt);
        }

        /// <summary>
        /// Registers additional output parameters for the component.
        /// </summary>
        /// <param name="pManager">The parameter manager.</param>
        /// <inheritdoc/>
        protected override void RegisterAdditionalOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddTextParameter(
                "Chat History",
                "H",
                "Conversation transcript with timestamps and per-message usage metrics.",
                GH_ParamAccess.list);
        }

        /// <summary>
        /// Gets the system prompt from the component.
        /// </summary>
        /// <inheritdoc/>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            string systemPrompt = null;
            DA.GetData("Instructions", ref systemPrompt);
            this.SetSystemPrompt(systemPrompt);

            // Run base state machine/async logic first
            base.SolveInstance(DA);

            // Always reflect the latest AIReturn snapshot in the Chat History output,
            // even when no workers are currently running (e.g., incremental UI updates).
            var historyItems = new List<GH_String>();
            try
            {
                var ret = this.GetSnapshot();
                var interactions = ret?.Body?.Interactions;

                if (interactions != null && interactions.Count > 0)
                {
                    foreach (var interaction in interactions)
                    {
                        if (interaction == null) continue;

                        Logger.For<AIChatComponent>().Trace($"[AIChatComponent] Interaction from {interaction.Agent}: {interaction}");

                        var ts = interaction.Time.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
                        var role = interaction.Agent.ToDescription();
                        var content = interaction.ToString() ?? string.Empty;

                        // Inline, single-item per interaction
                        content = content.Replace("\r\n", " ").Replace("\n", " ").Replace("\r", " ").Trim();
                        var line = $"[{ts}] {role}: {content}".Trim();
                        historyItems.Add(new GH_String(line));
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.For<AIChatComponent>().Exception(ex, $"[AIChatComponent] SolveInstance history build error: {ex.Message}");
            }

            // Persistently set (or clear) the chat history so downstream updates occur
            this.SetPersistentOutput("Chat History", historyItems, DA);

            // Set metrics synchronously with chat history to ensure consistent downstream updates
            this.SetMetricsOutput(DA);
        }

        /// <summary>
        /// Sets the system prompt for the AI chat.
        /// </summary>
        /// <param name="systemPrompt">The system prompt to use.</param>
        private void SetSystemPrompt(string systemPrompt)
        {
            this._systemPrompt = string.IsNullOrWhiteSpace(systemPrompt) ? this._defaultSystemPrompt : systemPrompt;
            this.SystemPrompt = this._systemPrompt;
        }

        /// <summary>
        /// Gets the current system prompt.
        /// </summary>
        protected string SystemPrompt { get; private set; }

        /// <summary>
        /// Creates a worker for the component.
        /// </summary>
        /// <param name="progressReporter">Action to report progress.</param>
        /// <returns>An asynchronous worker.</returns>
        protected override AsyncWorkerBase CreateWorker(Action<string> progressReporter)
        {
            return new AIChatWorker(this, progressReporter);
        }

        /// <summary>
        /// Gets the component's exposure level in the Grasshopper UI.
        /// </summary>
        public override GH_Exposure Exposure => GH_Exposure.primary;

        /// <summary>
        /// Gets the component's icon.
        /// </summary>
        protected override Bitmap Icon => Properties.Resources.AIChat;

        /// <summary>
        /// Gets the unique ID for this component type.
        /// </summary>
        /// <summary>
        /// This component's work has side effects or consumes external state
        /// (canvas mutations, chat history, file/web fetches) so per-unit results
        /// are not reusable across runs.
        /// </summary>
        protected override bool SupportsResultReuse => false;

        public override Guid ComponentGuid => new ("7D3F8B2A-E5C1-4F9D-B7A6-9C8D2E3F1A5B");

        /// <summary>
        /// Disable automatic restoration of persistent outputs from the base class.
        /// The AIChat component manages its outputs explicitly each solve using the
        /// latest AIReturn snapshot pushed by the WebChat dialog (partial updates only).
        /// </summary>
        protected override bool AutoRestorePersistentOutputs => false;

        // No local getters/setters for last return; rely on SetAIReturnSnapshot/GetAIReturnSnapshot from base

        /// <summary>
        /// Exposes the current AIReturn snapshot from the base class to internal helpers (e.g., nested worker).
        /// </summary>
        internal AIReturn GetSnapshot()
        {
            return this.CurrentAIReturnSnapshot;
        }

        /// <summary>
        /// Worker class for the AI Chat component.
        /// </summary>
        private sealed class AIChatWorker : AsyncWorkerBase
        {
            private readonly AIChatComponent component;
            private readonly Action<string> progressReporter;

            // No local copy: rely solely on component's AIReturn snapshot

            /// <summary>
            /// Initializes a new instance of the <see cref="AIChatWorker"/> class.
            /// </summary>
            /// <param name="component">The parent component.</param>
            /// <param name="progressReporter">Action to report progress.</param>
            public AIChatWorker(AIChatComponent component, Action<string> progressReporter)
                : base(component, (level, message) => component.AddRuntimeMessage(level, message))
            {
                this.component = component;
                this.progressReporter = progressReporter;
            }

            /// <summary>
            /// Gathers input data from the component.
            /// </summary>
            /// <param name="DA">The data access object.</param>
            public override void GatherInput(IGH_DataAccess DA, out int dataCount)
            {
                // Base inputs (Model and Run) are handled by the base class
                dataCount = 0;
            }

            /// <summary>
            /// Performs the asynchronous work.
            /// </summary>
            /// <param name="token">Cancellation token.</param>
            public override async System.Threading.Tasks.Task DoWorkAsync(CancellationToken token)
            {
                try
                {
                    Logger.For<AIChatWorker>().Trace("[AIChatWorker] Ensuring web chat dialog is open");
                    this.progressReporter?.Invoke("Starting web chat interface...");

                    // Get the actual provider name to use
                    string actualProvider = this.component.GetActualAIProviderName();
                    Logger.For<AIChatWorker>().Trace($"[AIChatWorker] Using Provider: {actualProvider} (Selected: {this.component.GetActualAIProviderName()})");

                    // Ensure dialog is open (non-blocking) and wire incremental updates
                    WebChatUtils.EnsureDialogOpen(
                        providerName: actualProvider,
                        modelName: this.component.GetModel(),
                        origin: "ai-chat",
                        systemPrompt: this.component.SystemPrompt,
                        toolFilter: "Canvas,GhJSON,Knowledge,AgentPlanning,Scripting,AIProviders",
                        componentId: this.component.InstanceGuid,
                        progressReporter: this.progressReporter,
                        onUpdate: snapshot =>
                        {
                            try
                            {
                                // Store full AIReturn in the base snapshot so metrics and other
                                // downstream outputs can be derived from a single source of truth
                                this.component.SetAIReturnSnapshot(snapshot);

                                // Force downstream recompute so UI and dependents update promptly
                                Rhino.RhinoApp.InvokeOnUiThread(() =>
                                {
                                    this.component.ExpireSolutionCooperative();
                                });

                                // Nudge GH to keep UI responsive
                                this.progressReporter?.Invoke("Chatting...");
                            }
                            catch (Exception cbEx)
                            {
                                Logger.For<AIChatWorker>().Error($"[AIChatWorker] onUpdate callback error: {cbEx.Message}");
                            }
                        });

                    // Immediately refresh local snapshot if dialog already had content
                    var current = WebChatUtils.TryGetLastReturn(this.component.InstanceGuid);
                    if (current != null)
                    {
                        // Keep base snapshot synchronized for metrics output
                        this.component.SetAIReturnSnapshot(current);
                    }

                    // This worker is intentionally short-lived; incremental updates will retrigger recomputes
                    await System.Threading.Tasks.Task.CompletedTask.ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    Logger.For<AIChatWorker>().Exception(ex, $"[AIChatWorker] Error: {ex.Message}");
                    this.progressReporter?.Invoke($"Error: {ex.Message}");
                    throw;
                }
            }

            /// <summary>
            /// Sets the output data for the component.
            /// </summary>
            /// <param name="DA">The data access object.</param>
            /// <param name="message">Output message.</param>
            public override void SetOutput(IGH_DataAccess DA, out string message)
            {
                // Output is set exclusively in AIChatComponent.SolveInstance to avoid duplication/nested branches.
                // Worker only reports status here.
                message = "Output data";
            }
        }
    }
}
