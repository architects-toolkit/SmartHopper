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
 * Portions of this code adapted from:
 * https://github.com/specklesystems/GrasshopperAsyncComponent
 * Apache License 2.0
 * Copyright (c) 2021 Speckle Systems
 */

/*
 * V2 implementation of StatefulAsyncComponentBase using ComponentStateManager.
 * This class delegates state management to ComponentStateManager for cleaner
 * state transitions, proper file restoration handling, and generation-based
 * debounce to prevent stale callbacks.
 */

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using GH_IO.Serialization;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Grasshopper.Kernel.Types;
using Newtonsoft.Json.Linq;
using SmartHopper.Core.ComponentBase;
using SmartHopper.Core.ComponentBase.Contracts;
using SmartHopper.Core.ComponentBase.Cores;
using SmartHopper.Core.ComponentBase.State;
using SmartHopper.Core.DataTree;
using SmartHopper.Core.Diagnostics;
using SmartHopper.Core.IO;
using SmartHopper.Infrastructure.Settings;
using SmartHopper.ProviderSdk.Diagnostics;
using SmartHopper.ProviderSdk.Logging;
using SmartHopper.ProviderSdk.Settings;

namespace SmartHopper.Core.ComponentBase
{
    /// <summary>
    /// V2 implementation of stateful async component base using ComponentStateManager.
    /// Provides integrated state management, parallel processing, messaging, and persistence.
    /// </summary>
    public abstract class StatefulComponentBase : AsyncComponentBase
    {
        #region Fields

        /// <summary>
        /// The centralized state manager handling all state transitions, debouncing, and hash tracking.
        /// </summary>
        protected readonly ComponentStateManager StateManager;

        /// <summary>
        /// Storage for persistent output values that survive state transitions.
        /// Access from derived classes through <see cref="GetPersistentOutput{T}"/>
        /// and <see cref="HasPersistentOutput"/>.
        /// </summary>
        private readonly Dictionary<string, object> persistentOutputs;

        /// <summary>
        /// Per-component store mapping processing-unit keys to produced output
        /// fragments for incremental reuse across runs.
        /// </summary>
        private readonly UnitResultStore unitResultStore = new UnitResultStore();

        /// <summary>
        /// Gets the unit key of the processing unit currently executing, or null
        /// outside unit execution. Batch queueing uses it to associate customIds
        /// with the owning unit.
        /// </summary>
        protected string CurrentUnitKey { get; private set; }

        /// <summary>
        /// Unit key of the processing unit currently executing (or just completed),
        /// consumed by <see cref="OnProcessingUnitComplete"/> to record placement.
        /// </summary>
        private string _pendingUnitKey;

        /// <summary>Whether the pending unit was served from the result store.</summary>
        private bool _pendingUnitReused;

        /// <summary>Whether the last completed unit was a cache hit (provenance replayable).</summary>
        private bool _lastUnitWasReused;

        /// <summary>Input path of the pending unit.</summary>
        private GH_Path _pendingUnitPath;

        /// <summary>Item index of the pending unit (item-level topologies).</summary>
        private int? _pendingUnitItemIndex;

        /// <summary>
        /// Gets the component's processing-unit result store.
        /// </summary>
        protected UnitResultStore ResultStore => this.unitResultStore;

        /// <summary>
        /// Read-only view of the restored persistent outputs, keyed by output
        /// parameter name. Derived classes use it during persistence restore to
        /// inspect the last published trees (e.g. detect orphaned batch
        /// sentinels before the first solve replays them).
        /// </summary>
        protected IReadOnlyDictionary<string, object> PersistentOutputs => this.persistentOutputs;

        /// <summary>
        /// Storage for persistent output type information.
        /// </summary>
        private readonly Dictionary<string, Type> persistentDataTypes;

        /// <summary>
        /// Runtime messages that persist across state transitions.
        /// </summary>
        private readonly Dictionary<string, (GH_RuntimeMessageLevel Level, string Message)> runtimeMessages;

        /// <summary>
        /// The last data access object, used for state transitions.
        /// </summary>
        private IGH_DataAccess lastDA;

        /// <summary>
        /// The current Run parameter value.
        /// </summary>
        private bool run;

        private bool hasPreviousRun;

        private bool previousRun;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the progress information for tracking processing operations.
        /// </summary>
        protected ProgressInfo ProgressInfo { get; private set; } = new ProgressInfo();

        /// <summary>
        /// Gets a value indicating whether the base class should automatically restore persistent outputs
        /// during Completed/Waiting states. Default is true for backward compatibility.
        /// </summary>
        protected virtual bool AutoRestorePersistentOutputs => true;

        /// <summary>
        /// Gets a value indicating whether restoration revived asynchronous work that is still
        /// in flight even though it has not produced persistent outputs yet. Batch components
        /// override this so the first post-open solve does not demote a restored remote run
        /// merely because completion data is still upstream.
        /// </summary>
        protected virtual bool HasRestoredAsyncWorkInFlight => false;

        /// <summary>
        /// Gets the default processing options used for data tree processing.
        /// </summary>
        protected virtual ProcessingOptions ComponentProcessingOptions => new ProcessingOptions
        {
            Topology = ProcessingTopology.ItemToItem,
            OnlyMatchingPaths = false,
            GroupIdenticalBranches = true,
        };

        /// <summary>
        /// Gets a value indicating whether the component is requested to run for the current solve.
        /// </summary>
        public bool Run => this.run;

        /// <summary>
        /// Gets the current state of the component.
        /// </summary>
        public ComponentState CurrentState => this.StateManager.CurrentState;

        #endregion

        /// <summary>Short stable component instance identifier used to correlate multi-instance logs.</summary>
        protected string ComponentLogTag => $"{this.GetType().Name}#{this.InstanceGuid.ToString("N").Substring(0, 8)}";

        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="StatefulComponentBase"/> class.
        /// </summary>
        /// <param name="name">The component's display name.</param>
        /// <param name="nickname">The component's nickname.</param>
        /// <param name="description">Description of the component's functionality.</param>
        /// <param name="category">Category in the Grasshopper toolbar.</param>
        /// <param name="subCategory">Subcategory in the Grasshopper toolbar.</param>
        protected StatefulComponentBase(
            string name,
            string nickname,
            string description,
            string category,
            string subCategory)
            : base(name, nickname, description, category, subCategory)
        {
            this.persistentOutputs = new Dictionary<string, object>();
            this.persistentDataTypes = new Dictionary<string, Type>();
            this.runtimeMessages = new Dictionary<string, (GH_RuntimeMessageLevel Level, string Message)>();

            // Initialize the centralized state manager
            this.StateManager = new ComponentStateManager(this.ComponentLogTag);

            // Subscribe to state manager events. StateChanged is the single source of
            // truth for component-level reactions (message + per-state hooks);
            // StateEntered is intentionally not used to avoid duplicate Message writes.
            this.StateManager.StateChanged += this.OnStateManagerStateChanged;
            this.StateManager.StateTransitioned += this.OnStateManagerStateTransitioned;
        }

        #endregion

        #region State Manager Event Handlers

        /// <summary>
        /// Handles reasoned state transitions from the ComponentStateManager.
        /// </summary>
        /// <param name="oldState">The previous state.</param>
        /// <param name="newState">The new state.</param>
        /// <param name="reason">The reason recorded for the transition.</param>
        private void OnStateManagerStateTransitioned(ComponentState oldState, ComponentState newState, TransitionReason reason)
        {
            if (oldState == ComponentState.Processing
                && newState != ComponentState.Processing
                && RunInputSettlementPolicy.IsTerminalRunSettlementReason(reason))
            {
                this.SettleRunInputs(RunInputSettlement.Commit);
            }
        }

        /// <summary>
        /// Handles state changes from the ComponentStateManager.
        /// </summary>
        /// <param name="oldState">The previous state.</param>
        /// <param name="newState">The new state.</param>
        private void OnStateManagerStateChanged(ComponentState oldState, ComponentState newState)
        {
            Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] StateManager: {oldState} -> {newState}");

            // Update component message
            this.Message = this.GetStateMessage();

            // Clear persisted runtime messages whenever a new solve/run begins. Entering
            // NeedsRun (inputs changed) or Processing (a new run is starting, including
            // NeedsRun -> Processing when Run flips to true) drops diagnostics stored by
            // the previous run so stale errors/warnings do not linger on the component.
            // Messages produced during the upcoming run are stored and applied again.
            if (newState == ComponentState.NeedsRun || newState == ComponentState.Processing)
            {
                this.ClearPersistentRuntimeMessages();
            }

            // Handle specific state transitions. Each branch invokes the matching
            // virtual hook so derived classes can react symmetrically to every
            // state, not just NeedsRun/Processing.
            switch (newState)
            {
                case ComponentState.Completed:
                    this.OnEnteringCompleted();
                    break;

                case ComponentState.Waiting:
                    this.OnEnteringWaiting();
                    break;

                case ComponentState.Processing:
                    if (oldState != ComponentState.Processing)
                    {
                        Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] Resetting async state for fresh Processing transition");
                        this.ResetAsyncState();
                        this.ResetProgress();

                        // Safety net for boolean toggle scenarios
                        this.ScheduleProcessingSafetyCheck();
                    }

                    this.OnEnteringProcessing();
                    break;

                case ComponentState.NeedsRun:
                    this.OnEnteringNeedsRun();
                    Rhino.RhinoApp.InvokeOnUiThread(() =>
                    {
                        this.OnDisplayExpired(true);
                    });
                    break;

                case ComponentState.Cancelled:
                    this.OnEnteringCancelled();
                    Rhino.RhinoApp.InvokeOnUiThread(() =>
                    {
                        this.OnDisplayExpired(true);
                    });
                    break;

                case ComponentState.Error:
                    this.OnEnteringError();
                    break;
            }

            // Expire solution to trigger a new solve cycle
            if (newState != oldState)
            {
                Rhino.RhinoApp.InvokeOnUiThread(() =>
                {
                    this.ExpireSolutionCooperative();
                });
            }
        }

        /// <summary>
        /// Schedules a safety check for Processing state to handle boolean toggle edge cases.
        /// </summary>
        private void ScheduleProcessingSafetyCheck()
        {
            _ = Task.Run(async () =>
            {
                await Task.Delay(this.GetDebounceTime()).ConfigureAwait(false);

                if (this.StateManager.CurrentState == ComponentState.Processing && this.Workers.Count == 0)
                {
                    Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] Processing state without workers after delay, forcing ExpireSolution");
                    Rhino.RhinoApp.InvokeOnUiThread(() =>
                    {
                        this.ExpireSolutionCooperative();
                    });
                }
            });
        }

        #endregion

        #region Parameter Registration

        /// <summary>
        /// Registers input parameters for the component.
        /// </summary>
        /// <param name="pManager">The input parameter manager.</param>
        protected override void RegisterInputParams(GH_Component.GH_InputParamManager pManager)
        {
            this.RegisterAdditionalInputParams(pManager);
            pManager.AddBooleanParameter(WellKnownInputs.Run, "R", "Set to true (or connect a Button) to run the component.", GH_ParamAccess.item, false);
        }

        /// <summary>
        /// Register component-specific input parameters.
        /// </summary>
        /// <param name="pManager">The input parameter manager.</param>
        protected abstract void RegisterAdditionalInputParams(GH_Component.GH_InputParamManager pManager);

        /// <summary>
        /// Registers output parameters for the component.
        /// </summary>
        /// <param name="pManager">The output parameter manager.</param>
        protected override void RegisterOutputParams(GH_Component.GH_OutputParamManager pManager)
        {
            this.RegisterAdditionalOutputParams(pManager);
        }

        /// <summary>
        /// Register component-specific output parameters.
        /// </summary>
        /// <param name="pManager">The output parameter manager.</param>
        protected abstract void RegisterAdditionalOutputParams(GH_Component.GH_OutputParamManager pManager);

        #endregion

        #region Lifecycle

        /// <summary>
        /// Performs pre-solve initialization and guards against unintended resets during processing.
        /// </summary>
        protected override void BeforeSolveInstance()
        {
            if (this.StateManager.CurrentState == ComponentState.Processing)
            {
                Logger.For<StatefulComponentBase>().Trace("[StatefulComponentBase] Processing state... jumping to SolveInstance");
                return;
            }

            base.BeforeSolveInstance();
        }

        /// <summary>
        /// Main solving method for the component.
        /// </summary>
        /// <param name="DA">The data access object.</param>
        protected override void SolveInstance(IGH_DataAccess DA)
        {
            this.lastDA = DA;

            // Read Run parameter before any early return: every path must observe
            // it so the first solve after restoration does not mistake a restored
            // Run=true value for a fresh rising edge.
            bool runInput = false;
            DA.GetData(WellKnownInputs.Run, ref runInput);
            this.run = runInput;

            // Unwired Run? input means the component can never start on its own —
            // surface a remark so users see why it sits idle (F14).
            this.UpdateRunInputHint();

            // Handle first solve after restoration - clear suppression
            if (this.StateManager.IsSuppressingInputChanges)
            {
                Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] First solve after restoration, clearing suppression");
                this.StateManager.ClearSuppressionAfterFirstSolve();

                // Adopt the restored Run value as the edge baseline — a persisted
                // Run=true is resume state, not a new trigger.
                this.hasPreviousRun = true;
                this.previousRun = this.run;

                // If we have persistent outputs, stay in the restored state — unless
                // restoration itself demoted the component to NeedsRun (e.g. orphaned
                // batch sentinels with no resumable batch or committed result): then
                // fall through so the normal NeedsRun handler starts work when Run is on.
                if (this.persistentOutputs.Count > 0)
                {
                    if (this.StateManager.CurrentState != ComponentState.NeedsRun)
                    {
                        this.OnStateCompleted(DA);
                        return;
                    }
                }
                else if (!RestoredStatePolicy.ShouldPreserveProcessingWithoutOutputs(
                    this.persistentOutputs.Count,
                    this.StateManager.CurrentState,
                    this.HasRestoredAsyncWorkInFlight))
                {
                    // No outputs restored and no resumable async work: transition to NeedsRun.
                    // A restored in-flight batch is the exception — its outputs only exist
                    // upstream until the resumed poll downloads them.
                    this.StateManager.RequestTransition(ComponentState.NeedsRun, TransitionReason.FileRestoration);
                    return;
                }
            }

            // Note: GH_Button drives volatile data and may not affect PersistentData hashes.
            // Track the last observed Run value to detect button pulses reliably.
            bool runValueChanged = !this.hasPreviousRun || this.previousRun != this.run;

            Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] SolveInstance - State: {this.StateManager.CurrentState}, InPreSolve: {this.InPreSolve}, Run: {this.run}");

            // Calculate current input hashes
            this.UpdatePendingInputHashes();

            // Execute state handler
            switch (this.StateManager.CurrentState)
            {
                case ComponentState.Completed:
                    this.OnStateCompleted(DA);
                    break;
                case ComponentState.Waiting:
                    this.OnStateWaiting(DA);
                    break;
                case ComponentState.NeedsRun:
                    this.OnStateNeedsRun(DA);
                    break;
                case ComponentState.Processing:
                    this.OnStateProcessing(DA);
                    break;
                case ComponentState.Cancelled:
                    this.OnStateCancelled(DA);
                    break;
                case ComponentState.Error:
                    this.OnStateError(DA);
                    break;
            }

            // Handle input change detection after state handlers
            this.HandleInputChangeDetection(DA, runValueChanged);

            this.hasPreviousRun = true;
            this.previousRun = this.run;
        }

        /// <summary>
        /// Updates the pending input hashes in the StateManager.
        /// </summary>
        private void UpdatePendingInputHashes()
        {
            var hashes = new Dictionary<string, int>();
            var branchCounts = new Dictionary<string, int>();

            for (int i = 0; i < this.Params.Input.Count; i++)
            {
                var param = this.Params.Input[i];
                int branchCount;
                int hash = CalculatePersistentDataHash(param, out branchCount);
                hashes[param.Name] = hash;
                branchCounts[param.Name] = branchCount;
            }

            this.StateManager.UpdatePendingHashes(hashes);
            this.StateManager.UpdatePendingBranchCounts(branchCounts);
        }

        /// <summary>
        /// Handles input change detection and debounce logic.
        /// </summary>
        /// <param name="DA">The data access object.</param>
        private void HandleInputChangeDetection(IGH_DataAccess DA, bool runValueChanged)
        {
            var currentState = this.StateManager.CurrentState;

            // Only check for input changes in idle states
            if (currentState != ComponentState.Completed &&
                currentState != ComponentState.Waiting &&
                currentState != ComponentState.Cancelled &&
                currentState != ComponentState.Error)
            {
                return;
            }

            // Get changed inputs using virtual method to allow subclasses to inject virtual inputs
            var changedInputs = this.InputsChanged();

            // A Run=false→true edge is an explicit trigger: it starts processing
            // even when no persistent input changed (e.g. GH_Button volatile data
            // that never reaches the input hashes). Result reuse decides whether
            // the run replays cached units or executes — the trigger only starts it.
            if (runValueChanged && this.run)
            {
                Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] Run value changed to true (volatile-aware), transitioning to Processing");
                this.StateManager.RequestTransition(ComponentState.Processing, TransitionReason.RunEnabled);
                return;
            }

            // If only Run parameter changed to false, stay in current state
            if (changedInputs.Count == 1 && changedInputs[0] == WellKnownInputs.Run && !this.run)
            {
                Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] Only Run changed to false, staying in current state");
                return;
            }

            // If only Run parameter changed to true
            if (changedInputs.Count == 1 && changedInputs[0] == WellKnownInputs.Run && this.run)
            {
                Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] Only Run changed to true");
                this.StateManager.RequestTransition(ComponentState.Processing, TransitionReason.RunEnabled);
                return;
            }

            // If other inputs changed
            if (changedInputs.Count > 0)
            {
                // Special case: AI provider changed - always force to NeedsRun
                // regardless of Run parameter value, so user explicitly triggers recalculation
                if (changedInputs.Contains(WellKnownInputs.AIProvider))
                {
                    Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] AI Provider changed, forcing transition to NeedsRun");
                    this.StateManager.CancelDebounce(); // Cancel any pending timer
                    this.StateManager.RequestTransition(ComponentState.NeedsRun, TransitionReason.InputChanged);
                    return;
                }

                if (!this.run)
                {
                    Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] Inputs changed, starting debounce to NeedsRun");
                    this.StateManager.StartDebounce(ComponentState.NeedsRun, this.GetDebounceTime());
                }
                else
                {
                    Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] Inputs changed with Run=true, starting debounce to Processing");
                    this.StateManager.StartDebounce(ComponentState.Processing, this.GetDebounceTime());
                }
            }
        }

        /// <summary>
        /// Finalizes processing by committing hashes and transitioning to Completed or Error.
        /// </summary>
        protected override void OnWorkerCompleted()
        {
            // Commit produced unit results (unresolved sentinel fragments are dropped).
            // While caching is disabled nothing was stored this run; skipping the
            // commit also preserves the previously committed snapshot instead of
            // replacing it with an empty one.
            if (!this.DisableResultCaching)
            {
                this.unitResultStore.CommitRun();
            }

            // Cancel any pending debounce
            this.StateManager.CancelDebounce();

            // Promote volatile messages into the persistent keyed dictionary so they
            // survive the SolveInstance cycles triggered by the final state: worker
            // collections flushed to the UI, plus runtime messages that bypassed the
            // collected pipeline (legacy workers calling AddRuntimeMessage directly in
            // DoWork/SetOutput), which Grasshopper clears on the re-solve. Texts are
            // deduplicated so a message promoted through the worker path is not stored
            // twice.
            var promotedTexts = new HashSet<string>(
                this.runtimeMessages.Values.Select(v => v.Message),
                StringComparer.Ordinal);
            int idx = 0;
            foreach (var worker in this.Workers)
            {
                worker.PromoteCollectedToPersistent((level, msg) =>
                {
                    this.StorePersistentRuntimeMessage($"worker_msg_{idx++}", level, msg);
                    promotedTexts.Add(msg);
                });
            }

            var runtimeLevels = new[]
            {
                GH_RuntimeMessageLevel.Error,
                GH_RuntimeMessageLevel.Warning,
                GH_RuntimeMessageLevel.Remark,
                GH_RuntimeMessageLevel.Blank,
            };
            foreach (var level in runtimeLevels)
            {
                foreach (var msg in this.RuntimeMessages(level))
                {
                    if (promotedTexts.Add(msg))
                    {
                        this.StorePersistentRuntimeMessage($"runtime_msg_{idx++}", level, msg);
                    }
                }
            }

            // If any errors were recorded during execution, transition to Error instead of Completed
            if (this.RuntimeMessageLevel == GH_RuntimeMessageLevel.Error)
            {
                this.StateManager.RequestTransition(ComponentState.Error, TransitionReason.Error);
            }
            else
            {
                this.StateManager.RequestTransition(ComponentState.Completed, TransitionReason.ProcessingComplete);
            }

            base.OnWorkerCompleted();
            Logger.For<StatefulComponentBase>().Trace("[StatefulComponentBase] Worker completed, expiring solution");
            this.ExpireSolutionCooperative();
        }

        /// <summary>
        /// Ensures the state machine does not remain stuck in Processing when the underlying tasks are canceled.
        /// </summary>
        protected override void OnTasksCancelDetected()
        {
            if (this.StateManager.CurrentState == ComponentState.Processing)
            {
                this.StateManager.RequestTransition(ComponentState.Cancelled, TransitionReason.Cancelled);
            }
        }

        #endregion

        #region State Handlers

        /// <summary>
        /// Handles the Completed state.
        /// </summary>
        /// <param name="DA">The data access object.</param>
        protected virtual void OnStateCompleted(IGH_DataAccess DA)
        {
            Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] OnStateCompleted");

            this.Message = ComponentState.Completed.ToMessageString();
            this.ApplyPersistentRuntimeMessages();

            if (this.AutoRestorePersistentOutputs)
            {
                this.RestorePersistentOutputs(DA);
            }
        }

        /// <summary>
        /// Handles the Waiting state.
        /// </summary>
        /// <param name="DA">The data access object.</param>
        protected virtual void OnStateWaiting(IGH_DataAccess DA)
        {
            Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] OnStateWaiting");

            this.ApplyPersistentRuntimeMessages();

            if (this.AutoRestorePersistentOutputs)
            {
                this.RestorePersistentOutputs(DA);
            }
        }

        /// <summary>
        /// Handles the NeedsRun state.
        /// </summary>
        /// <param name="DA">The data access object.</param>
        protected virtual void OnStateNeedsRun(IGH_DataAccess DA)
        {
            Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] OnStateNeedsRun");

            bool runInput = false;
            DA.GetData(WellKnownInputs.Run, ref runInput);

            if (runInput)
            {
                this.ClearOnePersistentRuntimeMessage("needs_run");
                this.StateManager.RequestTransition(ComponentState.Processing, TransitionReason.RunEnabled);
            }
            else
            {
                this.SetPersistentRuntimeMessage("needs_run", GH_RuntimeMessageLevel.Warning, "The component needs to recalculate. Set Run to true!", false);
                this.ClearDataOnly();
            }
        }

        /// <summary>
        /// Handles the Processing state.
        /// </summary>
        /// <param name="DA">The data access object.</param>
        protected virtual void OnStateProcessing(IGH_DataAccess DA)
        {
            Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] OnStateProcessing");

            // Delegate to AsyncComponentBase
            base.SolveInstance(DA);
        }

        /// <summary>
        /// Called when the component transitions into <see cref="ComponentState.Completed"/>.
        /// Override to react to successful run completion (e.g. emit a "done" badge).
        /// </summary>
        protected virtual void OnEnteringCompleted()
        {
        }

        /// <summary>
        /// Called when the component transitions into <see cref="ComponentState.Waiting"/>.
        /// Override to refresh idle visuals.
        /// </summary>
        protected virtual void OnEnteringWaiting()
        {
        }

        /// <summary>
        /// Called when the component transitions into <see cref="ComponentState.NeedsRun"/>.
        /// Use this to clear stale data from a previous run so it does not persist into the next run.
        /// </summary>
        protected virtual void OnEnteringNeedsRun()
        {
        }

        /// <summary>
        /// Called when the component transitions into <see cref="ComponentState.Processing"/>.
        /// Runs after async-state reset and progress reset; override to seed
        /// processing-specific UI or instrumentation.
        /// </summary>
        protected virtual void OnEnteringProcessing()
        {
            if (this.ShouldCaptureRunInputsOnEnteringProcessing)
            {
                this.CaptureRunInputs();
            }

            this.ResetRunResults();
        }

        /// <summary>
        /// Gets whether entering <see cref="ComponentState.Processing"/> starts a new run-input
        /// ownership boundary. Restored asynchronous continuations override this to preserve the
        /// gather-time snapshot rehydrated from durable state instead of replacing it with the
        /// first post-restore pending revision.
        /// </summary>
        protected virtual bool ShouldCaptureRunInputsOnEnteringProcessing => true;

        /// <summary>
        /// Captures the input revision owned by the run that is starting. Implementations
        /// that add synthetic input dimensions (for example provider selection) participate
        /// through <see cref="OnRunInputsCaptured"/> so the whole run input snapshot has one
        /// lifecycle owner.
        /// </summary>
        protected void CaptureRunInputs()
        {
            // A still-active snapshot at a new run boundary belongs to a superseded run.
            // Settle every dimension as discarded before ownership moves to the replacement
            // run. When no prior snapshot exists this exactly-once settlement is a no-op.
            this.SettleRunInputs(RunInputSettlement.Discard);
            this.StateManager.CaptureRunSnapshot();
            this.OnRunInputsCaptured();
        }

        /// <summary>
        /// Settles the active run input snapshot exactly once. Terminal component states
        /// call this with <see cref="RunInputSettlement.Commit"/>; explicit invalidation
        /// paths call it with <see cref="RunInputSettlement.Discard"/>. Derived classes receive
        /// the same settlement through <see cref="OnRunInputsSettled"/> even when they own
        /// additional synthetic input dimensions.
        /// </summary>
        /// <param name="settlement">How the run input snapshot is settled.</param>
        /// <returns><c>true</c> when the state manager had an active input snapshot to settle.</returns>
        protected bool SettleRunInputs(RunInputSettlement settlement)
        {
            var settled = this.StateManager.SettleRunSnapshot(settlement);
            this.OnRunInputsSettled(settlement);
            return settled;
        }

        /// <summary>
        /// Replaces the active run input snapshot with the currently pending revision without
        /// settling it. Reserved for explicit user overrides such as omitting mid-batch edits.
        /// </summary>
        protected void RebaseRunInputsToPending()
        {
            this.StateManager.RebaseRunSnapshotToPending();
            this.OnRunInputsCaptured();
        }

        /// <summary>
        /// Called when a run input snapshot is captured or explicitly rebased. Override to
        /// capture synthetic input dimensions owned by a derived base class.
        /// </summary>
        protected virtual void OnRunInputsCaptured()
        {
        }

        /// <summary>
        /// Called when the active run input snapshot is settled. Override to settle synthetic
        /// input dimensions with the same exactly-once semantics as parameter hashes.
        /// </summary>
        /// <param name="settlement">How the run input snapshot is settled.</param>
        protected virtual void OnRunInputsSettled(RunInputSettlement settlement)
        {
        }

        /// <summary>
        /// Gets a value indicating whether this component supports incremental
        /// per-unit result reuse across runs. Components whose work has side
        /// effects (file writes, canvas mutations, external fetches) must not
        /// enable reuse.
        /// </summary>
        protected virtual bool SupportsResultReuse => false;

        /// <summary>
        /// Gets a value indicating whether identical processing units inside a run
        /// share a single produced result. Only consulted when
        /// <see cref="SupportsResultReuse"/> is true.
        /// </summary>
        protected virtual bool ShareIdenticalResults => true;

        /// <summary>
        /// Provides the reuse context mixed into every processing-unit key.
        /// Defaults to the component type name; overrides add execution-shaping
        /// settings (e.g. provider, model, request parameters).
        /// </summary>
        /// <returns>An opaque context string.</returns>
        protected virtual string GetResultReuseContext() => this.GetType().FullName;

        /// <summary>
        /// Gets a value indicating whether the current run bypasses the
        /// committed result snapshot so every unit re-executes its function.
        /// Within-run sharing between identical units is unaffected.
        /// </summary>
        protected virtual bool BypassCommittedResultReuse => false;

        /// <summary>
        /// Gets or sets a value indicating whether this component instance
        /// disables processing-unit result caching. Persisted per instance;
        /// toggled via the "Cache outputs" context-menu item. Unlike
        /// <see cref="ClearResultCache"/>, which discards stored results once,
        /// this option keeps the store fully unused for as long as it is set:
        /// every processing cycle re-executes every unit instead of replaying
        /// previously produced results.
        /// </summary>
        public bool DisableResultCaching { get; set; }

        /// <summary>
        /// Resets run-scoped result state when a new processing cycle starts.
        /// Overrides may skip the reset while resuming persisted in-flight work
        /// (e.g. a restored batch submission).
        /// </summary>
        protected virtual void ResetRunResults()
        {
            this.unitResultStore.BeginRun();
        }

        /// <summary>
        /// Called by <see cref="ClearResultCache"/> so subclasses can release
        /// additional cached state (e.g. in-flight batch submissions).
        /// </summary>
        protected virtual void OnClearResultCache()
        {
        }

        /// <summary>
        /// Called when the component transitions into <see cref="ComponentState.Cancelled"/>.
        /// Override to release transient resources held while running.
        /// </summary>
        protected virtual void OnEnteringCancelled()
        {
        }

        /// <summary>
        /// Called when the component transitions into <see cref="ComponentState.Error"/>.
        /// Override to react to fatal errors (e.g. write a structured log entry).
        /// </summary>
        protected virtual void OnEnteringError()
        {
        }

        /// <summary>
        /// Handles the Cancelled state.
        /// </summary>
        /// <param name="DA">The data access object.</param>
        protected virtual void OnStateCancelled(IGH_DataAccess DA)
        {
            Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] OnStateCancelled");

            this.ApplyPersistentRuntimeMessages();
            this.SetPersistentRuntimeMessage("cancelled", GH_RuntimeMessageLevel.Error, "The execution was manually cancelled", false);

            bool runInput = false;
            DA.GetData(WellKnownInputs.Run, ref runInput);

            // Use the virtual InputsChanged() so derived classes (e.g. AIProviderComponentBase)
            // that inject synthetic entries like "AIProvider" are also honoured while in the
            // Cancelled state. Reading StateManager.GetChangedInputs() directly here would
            // silently drop those injections and is the bug this method previously exhibited.
            var changedInputs = this.InputsChanged();

            // If a provider change arrived while cancelled, force a re-run request regardless of Run.
            if (changedInputs.Contains(WellKnownInputs.AIProvider))
            {
                Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] OnStateCancelled: AI Provider changed, transitioning to NeedsRun");
                this.StateManager.CancelDebounce();
                this.StateManager.RequestTransition(ComponentState.NeedsRun, TransitionReason.InputChanged);
                return;
            }

            // If Run changed to true and no other inputs changed, transition to Processing
            if (changedInputs.Count == 1 && changedInputs[0] == WellKnownInputs.Run && runInput)
            {
                this.StateManager.RequestTransition(ComponentState.Processing, TransitionReason.RunEnabled);
            }
        }

        /// <summary>
        /// Handles the Error state.
        /// </summary>
        /// <param name="DA">The data access object.</param>
        protected virtual void OnStateError(IGH_DataAccess DA)
        {
            Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] OnStateError");
            this.ApplyPersistentRuntimeMessages();
        }

        #endregion

        #region Debounce

        /// <summary>
        /// Minimum debounce time in milliseconds.
        /// </summary>
        private const int MINDEBOUNCETIME = 1000;

        /// <summary>
        /// Gets the debounce time from settings.
        /// </summary>
        /// <returns>The debounce time in milliseconds.</returns>
        protected virtual int GetDebounceTime()
        {
            var settingsDebounceTime = SmartHopperSettings.Load().DebounceTime;
            return Math.Max(settingsDebounceTime, MINDEBOUNCETIME);
        }

        /// <summary>
        /// Restarts the debounce timer with the default target state.
        /// </summary>
        protected void RestartDebounceTimer()
        {
            this.StateManager.StartDebounce(ComponentState.NeedsRun, this.GetDebounceTime());
        }

        /// <summary>
        /// Restarts the debounce timer with a specific target state.
        /// </summary>
        /// <param name="targetState">The state to transition to after debounce.</param>
        protected void RestartDebounceTimer(ComponentState targetState)
        {
            this.StateManager.StartDebounce(targetState, this.GetDebounceTime());
        }

        #endregion

        #region Runtime Messages

        /// <summary>
        /// Shows a remark when the <c>Run?</c> input has no wires, so the component does
        /// not sit silently idle; clears it once the input is wired. The input keeps its
        /// default <c>false</c> — the remark only explains how to run, never auto-runs.
        /// </summary>
        private void UpdateRunInputHint()
        {
            const string RunHintKey = "run_input_unwired";
            var runParam = this.Params.Input.FirstOrDefault(
                p => string.Equals(p.Name, WellKnownInputs.Run, StringComparison.Ordinal));
            if (runParam != null && runParam.SourceCount == 0)
            {
                this.SetPersistentRuntimeMessage(
                    RunHintKey,
                    GH_RuntimeMessageLevel.Remark,
                    "Connect a toggle or button to 'Run?' to run this component.",
                    false);
            }
            else
            {
                this.ClearOnePersistentRuntimeMessage(RunHintKey);
            }
        }

        /// <summary>
        /// Adds or updates a runtime message and optionally transitions to Error state.
        /// </summary>
        /// <param name="key">Unique identifier for the message.</param>
        /// <param name="level">The message severity level.</param>
        /// <param name="message">The message content.</param>
        /// <param name="transitionToError">If true and level is Error, transitions to Error state.</param>
        protected void SetPersistentRuntimeMessage(string key, GH_RuntimeMessageLevel level, string message, bool transitionToError = true)
        {
            Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] [PersistentMessage] key='{key}', level={level}, message='{message}'");
            this.runtimeMessages[key] = (level, message);

            if (transitionToError && level == GH_RuntimeMessageLevel.Error)
            {
                this.StateManager.RequestTransition(ComponentState.Error, TransitionReason.Error);
            }
            else
            {
                this.ApplyPersistentRuntimeMessages();
            }
        }

        /// <summary>
        /// Clears a specific runtime message by its key.
        /// </summary>
        /// <param name="key">The unique identifier of the message to clear.</param>
        /// <returns>True if the message was found and cleared.</returns>
        protected bool ClearOnePersistentRuntimeMessage(string key)
        {
            var removed = this.runtimeMessages.Remove(key);
            if (removed)
            {
                this.ClearRuntimeMessages();
                this.ApplyPersistentRuntimeMessages();
            }

            return removed;
        }

        /// <summary>
        /// Clears all runtime messages.
        /// </summary>
        protected void ClearPersistentRuntimeMessages()
        {
            this.runtimeMessages.Clear();
            this.ClearRuntimeMessages();
        }

        /// <summary>
        /// Stores a message in the persistent dictionary without re-applying it — for
        /// messages already live on the component this solve (worker collections
        /// flushed to the UI, or legacy direct <see cref="GH_Component.AddRuntimeMessage"/>
        /// calls), so they survive the next state transition without being duplicated
        /// in the current one.
        /// </summary>
        /// <param name="key">Unique identifier for the message.</param>
        /// <param name="level">The message severity level.</param>
        /// <param name="message">The message content.</param>
        protected void StorePersistentRuntimeMessage(string key, GH_RuntimeMessageLevel level, string message)
        {
            this.runtimeMessages[key] = (level, message);
        }

        /// <summary>
        /// Applies stored runtime messages to the component.
        /// </summary>
        protected void ApplyPersistentRuntimeMessages()
        {
            Logger.For<StatefulComponentBase>().Trace($"[{this.ComponentLogTag}] Applying {this.runtimeMessages.Count} runtime messages");
            foreach (var (level, message) in this.runtimeMessages.Values)
            {
                this.AddRuntimeMessage(level, message);
            }
        }

        #endregion

        #region Progress Tracking

        /// <summary>
        /// Initializes progress tracking with the specified total count.
        /// </summary>
        /// <param name="total">The total number of items to process.</param>
        protected virtual void InitializeProgress(int total)
        {
            this.ProgressInfo.Total = total;
            this.ProgressInfo.Current = 1;
        }

        /// <summary>
        /// Updates the current progress and triggers a UI refresh.
        /// </summary>
        /// <param name="current">The current item being processed.</param>
        protected virtual void UpdateProgress(int current)
        {
            this.ProgressInfo.UpdateCurrent(current);
            this.Message = this.GetStateMessage();

            Rhino.RhinoApp.InvokeOnUiThread(() =>
            {
                this.OnDisplayExpired(false);
            });
        }

        /// <summary>
        /// Resets progress tracking.
        /// </summary>
        protected virtual void ResetProgress()
        {
            this.ProgressInfo.Reset();
        }

        /// <summary>
        /// Gets the current state message with progress information.
        /// </summary>
        /// <returns>A formatted state message string.</returns>
        public virtual string GetStateMessage()
        {
            return this.StateManager.CurrentState.ToMessageString(this.ProgressInfo);
        }

        /// <summary>
        /// Runs data-tree processing using the unified runner.
        /// </summary>
        protected async Task<Dictionary<string, GH_Structure<U>>> RunProcessingAsync<T, U>(
            Dictionary<string, GH_Structure<T>> trees,
            Func<Dictionary<string, List<T>>, Task<Dictionary<string, List<U>>>> function,
            DataTree.ProcessingOptions options,
            CancellationToken token = default)
            where T : IGH_Goo
            where U : IGH_Goo
        {
            var effectiveOptions = this.EffectiveProcessingOptions(options);
            var (dataCount, iterationCount) = DataTree.DataTreeProcessor.CalculateProcessingMetrics(trees, effectiveOptions);

            this.SetDataCount(dataCount);
            this.InitializeProgress(iterationCount);

            var result = await DataTree.DataTreeProcessor.RunAsync(
                trees,
                this.ApplyResultReuse(function),
                effectiveOptions,
                progressCallback: (current, total) =>
                {
                    this.UpdateProgress(current);
                },
                onUnitStart: (path, itemIndex) => this.OnProcessingUnitStart(path, itemIndex),
                onUnitComplete: (path, targets) => this.OnProcessingUnitComplete(path, targets),
                token).ConfigureAwait(false);

            this.ReportResultReuse();

            // Surface any tree matching messages as persistent runtime messages
            foreach (var message in result.Messages)
            {
                if (!message.Surfaceable)
                {
                    continue;
                }

                this.SetPersistentRuntimeMessage(
                    $"tree_processing_{message.Code}_{message.Message.GetHashCode()}",
                    message.ToGrasshopperLevel(),
                    message.Message,
                    transitionToError: message.Severity == SHRuntimeMessageSeverity.Error);
            }

            this.OnProcessingOutputsReady(result.Outputs);
            return result.Outputs;
        }

        /// <summary>
        /// Heterogeneous-output overload: runs data-tree processing where different output
        /// channels can carry items of different concrete <see cref="IGH_Goo"/> types.
        /// Use <see cref="DataTree.DataTreeProcessor.ExtractTypedTree{U}"/> on the returned
        /// dictionary to obtain strongly-typed <see cref="GH_Structure{T}"/> trees.
        /// </summary>
        protected async Task<Dictionary<string, GH_Structure<IGH_Goo>>> RunProcessingAsync<T>(
            Dictionary<string, GH_Structure<T>> trees,
            Func<Dictionary<string, List<T>>, Task<Dictionary<string, List<IGH_Goo>>>> function,
            DataTree.ProcessingOptions options,
            CancellationToken token = default)
            where T : IGH_Goo
        {
            var effectiveOptions = this.EffectiveProcessingOptions(options);
            var (dataCount, iterationCount) = DataTree.DataTreeProcessor.CalculateProcessingMetrics(trees, effectiveOptions);

            this.SetDataCount(dataCount);
            this.InitializeProgress(iterationCount);

            var result = await DataTree.DataTreeProcessor.RunAsync(
                trees,
                this.ApplyResultReuse(function),
                effectiveOptions,
                progressCallback: (current, total) =>
                {
                    this.UpdateProgress(current);
                },
                onUnitStart: (path, itemIndex) => this.OnProcessingUnitStart(path, itemIndex),
                onUnitComplete: (path, targets) => this.OnProcessingUnitComplete(path, targets),
                token).ConfigureAwait(false);

            this.ReportResultReuse();

            // Surface any tree matching messages as persistent runtime messages
            foreach (var message in result.Messages)
            {
                if (!message.Surfaceable)
                {
                    continue;
                }

                this.SetPersistentRuntimeMessage(
                    $"tree_processing_{message.Code}_{message.Message.GetHashCode()}",
                    message.ToGrasshopperLevel(),
                    message.Message,
                    transitionToError: message.Severity == SHRuntimeMessageSeverity.Error);
            }

            this.OnProcessingOutputsReady(result.Outputs);
            return result.Outputs;
        }

        /// <summary>
        /// Heterogeneous overload for IGH_Goo input and output.
        /// Returns the full ProcessingResult so workers can access both Outputs and Messages.
        /// </summary>
        protected async Task<DataTreeProcessor.ProcessingResult<IGH_Goo>> RunProcessingAsync(
            Dictionary<string, GH_Structure<IGH_Goo>> trees,
            Func<Dictionary<string, List<IGH_Goo>>, Task<Dictionary<string, List<IGH_Goo>>>> function,
            DataTree.ProcessingOptions options,
            CancellationToken token = default)
        {
            var effectiveOptions = this.EffectiveProcessingOptions(options);
            var (dataCount, iterationCount) = DataTree.DataTreeProcessor.CalculateProcessingMetrics(trees, effectiveOptions);

            this.SetDataCount(dataCount);
            this.InitializeProgress(iterationCount);

            var result = await DataTree.DataTreeProcessor.RunAsync(
                trees,
                this.ApplyResultReuse(function),
                effectiveOptions,
                progressCallback: (current, total) =>
                {
                    this.UpdateProgress(current);
                },
                onUnitStart: (path, itemIndex) => this.OnProcessingUnitStart(path, itemIndex),
                onUnitComplete: (path, targets) => this.OnProcessingUnitComplete(path, targets),
                token).ConfigureAwait(false);

            this.ReportResultReuse();

            // Surface any tree matching messages as persistent runtime messages
            foreach (var message in result.Messages)
            {
                if (!message.Surfaceable)
                {
                    continue;
                }

                this.SetPersistentRuntimeMessage(
                    $"tree_processing_{message.Code}_{message.Message.GetHashCode()}",
                    message.ToGrasshopperLevel(),
                    message.Message,
                    transitionToError: message.Severity == SHRuntimeMessageSeverity.Error);
            }

            this.OnProcessingOutputsReady(result.Outputs);
            return result;
        }

        /// <summary>
        /// Called once per <c>RunProcessingAsync</c> run with the produced output
        /// trees, keyed by output parameter name. The base implementation is a
        /// no-op; <see cref="AIStatefulAsyncComponentBase"/> overrides it to capture
        /// the trees so the parent-owned batch submission handoff can map queued
        /// sentinels to output parameters without workers passing them explicitly.
        /// </summary>
        /// <param name="outputs">Produced output trees keyed by parameter name.</param>
        /// <typeparam name="U">Output goo type.</typeparam>
        protected virtual void OnProcessingOutputsReady<U>(IReadOnlyDictionary<string, GH_Structure<U>> outputs)
            where U : IGH_Goo
        {
        }

        /// <summary>
        /// Derives the effective processing options for a run. When identical-result
        /// sharing is disabled via Settings, planner-level identical-branch grouping
        /// must also be off — otherwise branches are collapsed before the result
        /// store ever sees them and the Share=false contract is silently broken.
        /// </summary>
        /// <param name="options">The component-declared processing options.</param>
        /// <returns>The effective options to use for metrics and scheduling.</returns>
        private DataTree.ProcessingOptions EffectiveProcessingOptions(DataTree.ProcessingOptions options)
        {
            if (options == null
                || !this.SupportsResultReuse
                || this.ShareIdenticalResults
                || !options.GroupIdenticalBranches)
            {
                return options;
            }

            return new DataTree.ProcessingOptions
            {
                Topology = options.Topology,
                OnlyMatchingPaths = options.OnlyMatchingPaths,
                GroupIdenticalBranches = false,
            };
        }

        /// <summary>
        /// Wraps a processing-unit function with incremental result reuse when the
        /// component opts in via <see cref="SupportsResultReuse"/>.
        /// </summary>
        /// <typeparam name="T">Input goo type.</typeparam>
        /// <typeparam name="U">Output goo type.</typeparam>
        /// <param name="function">The unit function to wrap.</param>
        /// <returns>The wrapped (or original) function.</returns>
        private Func<Dictionary<string, List<T>>, Task<Dictionary<string, List<U>>>> ApplyResultReuse<T, U>(
            Func<Dictionary<string, List<T>>, Task<Dictionary<string, List<U>>>> function)
            where T : IGH_Goo
            where U : IGH_Goo
        {
            if (!this.SupportsResultReuse)
            {
                return function;
            }

            this.unitResultStore.ConfigureRun(this.GetResultReuseContext(), this.ShareIdenticalResults);

            // Caching disabled still needs the full run-scoped bookkeeping —
            // unit keys, stored fragments and sentinel resolution are how batch
            // completion counts resolved work. Only the committed lookup is
            // bypassed, and CommitRun is skipped at completion, so nothing new
            // is persisted for future runs.
            var bypassCommitted = this.BypassCommittedResultReuse || this.DisableResultCaching;

            return async inputs =>
            {
                var unitKey = this.unitResultStore.ComputeUnitKey(inputs);
                this.CurrentUnitKey = unitKey;
                this._pendingUnitKey = unitKey;
                this._pendingUnitReused = false;
                try
                {
                    if (this.unitResultStore.TryGetFragment(unitKey, includeCommitted: !bypassCommitted, out var cached))
                    {
                        if (TryCastFragment<U>(cached, out var typed))
                        {
                            this._pendingUnitReused = true;
                            return typed;
                        }

                        // Stored fragment no longer matches expected output types — drop it.
                        this.unitResultStore.Evict(unitKey);
                    }

                    var produced = await function(inputs).ConfigureAwait(false);
                    this.unitResultStore.StoreFragment(
                        unitKey,
                        produced?.ToDictionary(
                            kvp => kvp.Key,
                            kvp => kvp.Value?.Cast<IGH_Goo>().ToList()));
                    return produced;
                }
                finally
                {
                    this.CurrentUnitKey = null;
                }
            };
        }

        /// <summary>
        /// Attempts to cast a stored fragment back to the expected output type.
        /// Returns false when any item cannot be cast — the entry is then evicted
        /// and the unit re-executes instead of returning malformed output.
        /// </summary>
        private static bool TryCastFragment<U>(
            Dictionary<string, List<IGH_Goo>> fragment,
            out Dictionary<string, List<U>> typed)
            where U : IGH_Goo
        {
            typed = null;
            if (fragment == null)
            {
                return false;
            }

            var converted = new Dictionary<string, List<U>>(StringComparer.Ordinal);
            foreach (var kvp in fragment)
            {
                var items = new List<U>();
                if (kvp.Value != null)
                {
                    foreach (var item in kvp.Value)
                    {
                        if (item == null)
                        {
                            items.Add(default);
                        }
                        else if (item is U u)
                        {
                            items.Add(u);
                        }
                        else
                        {
                            return false;
                        }
                    }
                }

                converted[kvp.Key] = items;
            }

            typed = converted;
            return true;
        }

        /// <summary>
        /// Emits a persistent remark when the current run reused cached unit results.
        /// </summary>
        private void ReportResultReuse()
        {
            if (this.unitResultStore.RunReusedCount > 0)
            {
                this.SetPersistentRuntimeMessage(
                    "result_reuse",
                    GH_RuntimeMessageLevel.Remark,
                    $"Reused {this.unitResultStore.RunReusedCount} of {this.unitResultStore.RunUnitCount} result(s) — no new execution for them.",
                    false);
            }
        }

        /// <summary>
        /// Called at the start of each processing unit (item or branch) during
        /// <see cref="RunProcessingAsync"/>. Override to track per-unit context
        /// such as the current branch path.
        /// </summary>
        /// <param name="path">The input path of the current processing unit. Null for BranchFlatten.</param>
        /// <param name="itemIndex">The item index within the current branch for item-level topologies; null otherwise.</param>
        protected virtual void OnProcessingUnitStart(GH_Path path, int? itemIndex = null)
        {
            this._pendingUnitPath = path;
            this._pendingUnitItemIndex = itemIndex;
        }

        /// <summary>
        /// Called after each processing unit (item or branch) finishes during
        /// <see cref="RunProcessingAsync"/>. Override to perform per-unit cleanup
        /// or to replicate results to grouped target paths.
        /// </summary>
        /// <param name="inputPath">The input path of the unit that was processed. Null for BranchFlatten.</param>
        /// <param name="targetPaths">All paths that received the unit's output.</param>
        protected virtual void OnProcessingUnitComplete(GH_Path inputPath, List<GH_Path> targetPaths)
        {
            this._lastUnitWasReused = this._pendingUnitReused;
            this.LastCompletedUnitKey = this._pendingUnitKey;
            this._pendingUnitReused = false;

            if (this._pendingUnitKey != null)
            {
                this.unitResultStore.RecordPlacement(
                    this._pendingUnitKey,
                    inputPath ?? this._pendingUnitPath,
                    this._pendingUnitItemIndex,
                    targetPaths,
                    this._lastUnitWasReused);
                this._pendingUnitKey = null;
            }
        }

        /// <summary>
        /// Whether the unit that just completed was served from the result store
        /// (true) or freshly executed (false). Consumed by overrides to replay
        /// stored execution provenance for cache hits.
        /// </summary>
        protected bool LastUnitWasReused => this._lastUnitWasReused;

        /// <summary>The unit key of the last completed unit, if reuse tracking is active.</summary>
        protected string LastCompletedUnitKey { get; private set; }

        #endregion

        #region Persistence

        /// <summary>
        /// Writes the component's persistent data to the Grasshopper file.
        /// </summary>
        /// <param name="writer">The writer to use for serialization.</param>
        /// <returns>True if successful.</returns>
        public override bool Write(GH_IWriter writer)
        {
            if (!base.Write(writer))
            {
                return false;
            }

            try
            {
                // Store input hashes from StateManager
                var hashes = this.StateManager.GetCommittedHashes();
                foreach (var kvp in hashes)
                {
                    writer.SetInt32($"{PersistenceKeys.InputHashPrefix}{kvp.Key}", kvp.Value);
                }

                var branchCounts = this.StateManager.GetCommittedBranchCounts();
                foreach (var kvp in branchCounts)
                {
                    writer.SetInt32($"{PersistenceKeys.InputBranchCountPrefix}{kvp.Key}", kvp.Value);
                }

                // Build GUID-keyed structure dictionary for v2 persistence
                var outputsByGuid = new Dictionary<Guid, GH_Structure<IGH_Goo>>();
                foreach (var p in this.Params.Output)
                {
                    if (!this.persistentOutputs.TryGetValue(p.Name, out var value))
                    {
                        continue;
                    }

                    if (value is IGH_Structure structure)
                    {
                        var tree = ConvertToGooTree(structure);
                        outputsByGuid[p.InstanceGuid] = tree;
                    }
                    else if (p.Access == GH_ParamAccess.list && value is System.Collections.IEnumerable enumerable && value is not string)
                    {
                        var tree = new GH_Structure<IGH_Goo>();
                        var path = new GH_Path(0, 0);
                        foreach (var item in enumerable)
                        {
                            if (item == null)
                            {
                                continue;
                            }

                            var goo = item as IGH_Goo ?? GH_Convert.ToGoo(item) ?? new GH_String(item.ToString());
                            tree.Append(goo, path);
                        }

                        outputsByGuid[p.InstanceGuid] = tree;
                    }
                    else
                    {
                        var tree = new GH_Structure<IGH_Goo>();
                        var path = new GH_Path(0, 0);
                        var goo = value as IGH_Goo ?? GH_Convert.ToGoo(value) ?? new GH_String(value?.ToString() ?? string.Empty);
                        tree.Append(goo, path);
                        outputsByGuid[p.InstanceGuid] = tree;
                    }
                }

                var persistence = new GHPersistenceService();
                persistence.WriteOutputsV2(writer, this, outputsByGuid);

                // Persist the committed processing-unit result cache
                var cacheJson = this.unitResultStore.SerializeCommitted();
                if (cacheJson != null)
                {
                    writer.SetString(PersistenceKeys.ResultCache, cacheJson.ToString(Newtonsoft.Json.Formatting.None));
                }

                if (this.DisableResultCaching)
                {
                    writer.SetBoolean(PersistenceKeys.DisableResultCaching, true);
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Reads the component's persistent data from the Grasshopper file.
        /// </summary>
        /// <param name="reader">The reader to use for deserialization.</param>
        /// <returns>True if successful.</returns>
        public override bool Read(GH_IReader reader)
        {
            if (!base.Read(reader))
            {
                return false;
            }

            // Begin restoration - suppresses input change detection
            this.StateManager.BeginRestoration();

            try
            {
                // Restore input hashes
                var hashes = new Dictionary<string, int>();
                var branchCounts = new Dictionary<string, int>();

                foreach (var item in reader.Items)
                {
                    var key = item.Name;
                    if (key.StartsWith(PersistenceKeys.InputHashPrefix))
                    {
                        string paramName = key.Substring(PersistenceKeys.InputHashPrefix.Length);
                        hashes[paramName] = reader.GetInt32(key);
                    }
                    else if (key.StartsWith(PersistenceKeys.InputBranchCountPrefix))
                    {
                        string paramName = key.Substring(PersistenceKeys.InputBranchCountPrefix.Length);
                        branchCounts[paramName] = reader.GetInt32(key);
                    }
                }

                // Restore hashes to StateManager
                this.StateManager.RestoreCommittedHashes(hashes, branchCounts);

                // Clear previous outputs
                this.persistentOutputs.Clear();

                // Try safe V2 restore
                var persistence = new GHPersistenceService();
                var v2Outputs = persistence.ReadOutputsV2(reader, this);
                if (v2Outputs != null && v2Outputs.Count > 0)
                {
                    foreach (var p in this.Params.Output)
                    {
                        if (v2Outputs.TryGetValue(p.InstanceGuid, out var tree))
                        {
                            this.persistentOutputs[p.Name] = tree;
                            Logger.For<StatefulComponentBase>().Trace($"[StatefulComponentBase] [Read] Restored output '{p.Name}' paths={tree.PathCount}");
                        }
                    }
                }
                // Restore the committed processing-unit result cache
                if (reader.ItemExists(PersistenceKeys.ResultCache))
                {
                    try
                    {
                        this.unitResultStore.RestoreCommitted(
                            JObject.Parse(reader.GetString(PersistenceKeys.ResultCache)));
                    }
                    catch (Exception ex)
                    {
                        Logger.For<StatefulComponentBase>().Warning($"[StatefulComponentBase] [Read] Result cache restore failed, ignoring: {ex.Message}");
                    }
                }

                if (reader.ItemExists(PersistenceKeys.DisableResultCaching))
                {
                    this.DisableResultCaching = reader.GetBoolean(PersistenceKeys.DisableResultCaching);
                }

                // Legacy (pre-V2) restore was retired in the ComponentBase deep refactor.
                // Files saved with the V2 schema (i.e. anything from the public release line)
                // restore through ReadOutputsV2 above. Pre-V2 alpha files lose persistent
                // outputs on first open; users must re-run those components once.

                Logger.For<StatefulComponentBase>().Trace($"[StatefulComponentBase] [Read] Restored with {this.persistentOutputs.Count} outputs");

                return true;
            }
            finally
            {
                // End restoration - suppression stays active for first solve
                this.StateManager.EndRestoration();
            }
        }

        /// <summary>
        /// Restores all persistent outputs to their respective parameters.
        /// </summary>
        /// <param name="DA">The data access object.</param>
        protected virtual void RestorePersistentOutputs(IGH_DataAccess DA)
        {
            Logger.For<StatefulComponentBase>().Trace("[StatefulComponentBase] Restoring persistent outputs");

            for (int i = 0; i < this.Params.Output.Count; i++)
            {
                var param = this.Params.Output[i];
                var savedValue = this.GetPersistentOutput<object>(param.Name);
                if (savedValue == null)
                {
                    continue;
                }

                try
                {
                    this.RestoreOutputParameter(param, savedValue, DA, i);
                }
                catch (Exception ex)
                {
                    Logger.For<StatefulComponentBase>().Exception(ex, $"[StatefulComponentBase] Failed to restore '{param.Name}': {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Restores a single output parameter value.
        /// </summary>
        private void RestoreOutputParameter(IGH_Param param, object savedValue, IGH_DataAccess DA, int paramIndex)
        {
            if (savedValue is IGH_Structure structure)
            {
                if (param.Access == GH_ParamAccess.tree)
                {
                    this.SetPersistentOutput(param.Name, structure, DA);
                }
                else if (param.Access == GH_ParamAccess.list)
                {
                    this.SetPersistentOutput(param.Name, structure, DA);
                }
                else
                {
                    IGH_Goo first = null;
                    foreach (var path in structure.Paths)
                    {
                        var branch = structure.get_Branch(path);
                        if (branch != null && branch.Count > 0)
                        {
                            first = branch[0] as IGH_Goo ?? GH_Convert.ToGoo(branch[0]);
                            break;
                        }
                    }

                    if (first != null)
                    {
                        this.SetPersistentOutput(param.Name, first, DA);
                    }
                }
            }
            else if (param.Access == GH_ParamAccess.list && savedValue is System.Collections.IEnumerable enumerable && savedValue is not string)
            {
                this.SetPersistentOutput(param.Name, enumerable, DA);
            }
            else
            {
                IGH_Goo gooValue;
                if (savedValue is IGH_Goo existingGoo)
                {
                    gooValue = existingGoo;
                }
                else
                {
                    var gooType = param.Type;
                    gooValue = GH_Convert.ToGoo(savedValue);
                    if (gooValue == null)
                    {
                        gooValue = (IGH_Goo)Activator.CreateInstance(gooType);
                        gooValue.CastFrom(savedValue);
                    }
                }

                this.SetPersistentOutput(param.Name, gooValue, DA);
            }
        }

        /// <summary>
        /// Stores a value in persistent storage and sets the output.
        /// </summary>
        /// <param name="paramName">Name of the parameter.</param>
        /// <param name="value">Value to store.</param>
        /// <param name="DA">The data access object.</param>
        protected virtual void SetPersistentOutput(string paramName, object value, IGH_DataAccess DA)
        {
            try
            {
                var param = this.Params.Output.FirstOrDefault(p => p.Name == paramName);
                var paramIndex = this.Params.Output.IndexOf(param);
                if (param == null)
                {
                    return;
                }

                // Extract inner value if wrapped
                value = ExtractGHObjectWrapperValue(value);

                // Store in persistent storage
                this.persistentOutputs[paramName] = value;

                if (value != null)
                {
                    this.persistentDataTypes[paramName] = value.GetType();
                }
                else
                {
                    this.persistentDataTypes.Remove(paramName);
                }

                // Set the data through DA
                if (DA != null)
                {
                    this.SetOutputData(param, paramIndex, value, DA);
                }
            }
            catch (Exception ex)
            {
                Logger.For<StatefulComponentBase>().Exception(ex, $"[StatefulComponentBase] Failed to set output '{paramName}': {ex.Message}");
            }
        }

        /// <summary>
        /// Sets output data based on parameter access type.
        /// </summary>
        private void SetOutputData(IGH_Param param, int paramIndex, object value, IGH_DataAccess DA)
        {
            if (param.Access == GH_ParamAccess.tree)
            {
                if (value is IGH_Structure tree)
                {
                    bool hasItems = tree.PathCount > 0 && tree.Paths.Any(p =>
                    {
                        var branch = tree.get_Branch(p);
                        return branch != null && branch.Count > 0;
                    });

                    if (hasItems)
                    {
                        DA.SetDataTree(paramIndex, tree);
                    }
                }
                else
                {
                    var newTree = new GH_Structure<IGH_Goo>();
                    if (!(value is IGH_Goo))
                    {
                        value = GH_Convert.ToGoo(value);
                    }

                    if (value is IGH_Goo goo)
                    {
                        newTree.Append(goo, new GH_Path(0));
                        DA.SetDataTree(paramIndex, newTree);
                    }
                }
            }
            else if (param.Access == GH_ParamAccess.list)
            {
                if (value is IGH_Structure structValue)
                {
                    var list = new List<IGH_Goo>();
                    foreach (var path in structValue.Paths)
                    {
                        var branch = structValue.get_Branch(path);
                        if (branch == null)
                        {
                            continue;
                        }

                        foreach (var item in branch)
                        {
                            if (item == null)
                            {
                                continue;
                            }

                            var gooItem = item as IGH_Goo ?? GH_Convert.ToGoo(item);
                            if (gooItem != null)
                            {
                                list.Add(gooItem);
                            }
                        }
                    }

                    DA.SetDataList(paramIndex, list);
                }
                else if (value is System.Collections.IEnumerable enumerable && !(value is string))
                {
                    var list = new List<IGH_Goo>();
                    foreach (var item in enumerable)
                    {
                        if (item == null)
                        {
                            continue;
                        }

                        var gooItem = item as IGH_Goo ?? GH_Convert.ToGoo(item);
                        if (gooItem != null)
                        {
                            list.Add(gooItem);
                        }
                    }

                    DA.SetDataList(paramIndex, list);
                }
                else
                {
                    var single = value as IGH_Goo ?? GH_Convert.ToGoo(value);
                    if (single != null)
                    {
                        DA.SetDataList(paramIndex, new List<IGH_Goo> { single });
                    }
                }
            }
            else
            {
                if (!(value is IGH_Goo))
                {
                    value = GH_Convert.ToGoo(value);
                }

                DA.SetData(paramIndex, value);
            }
        }

        /// <summary>
        /// Retrieves a value from persistent storage.
        /// </summary>
        protected T GetPersistentOutput<T>(string paramName, T defaultValue = default)
        {
            if (this.persistentOutputs.TryGetValue(paramName, out object value) && value is T typedValue)
            {
                return typedValue;
            }

            return defaultValue;
        }

        /// <summary>
        /// Returns whether persistent storage currently holds a value for
        /// <paramref name="paramName"/>.
        /// </summary>
        /// <param name="paramName">The persistent output name.</param>
        /// <returns><c>true</c> if a value is stored under that name.</returns>
        protected bool HasPersistentOutput(string paramName)
        {
            return this.persistentOutputs.ContainsKey(paramName);
        }

        /// <summary>
        /// Extracts inner value from GH_ObjectWrapper.
        /// </summary>
        private static object ExtractGHObjectWrapperValue(object value)
        {
            if (value?.GetType()?.FullName == "Grasshopper.Kernel.Types.GH_ObjectWrapper")
            {
                var valueProperty = value.GetType().GetProperty("Value");
                if (valueProperty != null)
                {
                    return valueProperty.GetValue(value);
                }
            }

            return value;
        }

        /// <summary>
        /// Converts an IGH_Structure to GH_Structure of IGH_Goo.
        /// </summary>
        private static GH_Structure<IGH_Goo> ConvertToGooTree(IGH_Structure src)
        {
            var dst = new GH_Structure<IGH_Goo>();
            if (src == null)
            {
                return dst;
            }

            foreach (var path in src.Paths)
            {
                var branch = src.get_Branch(path);
                if (branch == null)
                {
                    dst.EnsurePath(path);
                    continue;
                }

                foreach (var item in branch)
                {
                    IGH_Goo goo = item as IGH_Goo;
                    if (goo == null)
                    {
                        goo = GH_Convert.ToGoo(item);
                        if (goo == null)
                        {
                            goo = new GH_String(item?.ToString() ?? string.Empty);
                        }
                    }

                    dst.Append(goo, path);
                }
            }

            return dst;
        }

        #endregion

        #region Hash Calculation

        /// <summary>
        /// Calculates the hash for a single input parameter's data.
        /// </summary>
        private static int CalculatePersistentDataHash(IGH_Param param, out int branchCount)
        {
            var data = param.VolatileData;
            int currentHash = 0;
            branchCount = data.PathCount;

            foreach (var branch in data.Paths)
            {
                int branchHash = StableStringHash(branch.ToString());
                foreach (var item in data.get_Branch(branch))
                {
                    branchHash = CombineHashCodes(branchHash, StableVolatileItemHash(item));
                }

                currentHash = CombineHashCodes(currentHash, branchHash);
            }

            return currentHash;
        }

        /// <summary>
        /// Combines two hash codes.
        /// </summary>
        private static int CombineHashCodes(int h1, int h2)
        {
            unchecked
            {
                return ((h1 << 5) + h1) ^ h2;
            }
        }

        /// <summary>
        /// Computes a deterministic 32-bit hash for a string (FNV-1a), suitable for persisted change tracking.
        /// </summary>
        private static int StableStringHash(string value)
        {
            if (value == null)
            {
                return 0;
            }

            unchecked
            {
                const int offsetBasis = unchecked((int)2166136261);
                const int prime = 16777619;

                int hash = offsetBasis;
                for (int i = 0; i < value.Length; i++)
                {
                    hash ^= value[i];
                    hash *= prime;
                }

                return hash;
            }
        }

        /// <summary>
        /// Computes a deterministic hash for a single volatile data item via the central
        /// semantic fingerprint. Settings/parameters are fingerprinted by content so
        /// changes inside Extras or other structured values are detected.
        /// </summary>
        private static int StableVolatileItemHash(object item)
        {
            return StableStringHash(SemanticFingerprint.Of(item, strict: false));
        }

        /// <summary>
        /// Determines which inputs have changed since the last successful run.
        /// Maintained for API compatibility - delegates to StateManager.
        /// </summary>
        protected virtual List<string> InputsChanged()
        {
            return this.StateManager.GetChangedInputs().ToList();
        }

        /// <summary>
        /// Checks if a specific input has changed.
        /// </summary>
        protected bool InputsChanged(string inputName, bool exclusively = true)
        {
            var changedInputs = this.InputsChanged();

            return exclusively
                ? (changedInputs.Count == 1 && changedInputs.Contains(inputName))
                : changedInputs.Contains(inputName);
        }

        /// <summary>
        /// Checks if any of the specified inputs have changed.
        /// </summary>
        protected bool InputsChanged(IEnumerable<string> inputNames, bool exclusively = true)
        {
            var changedInputs = this.InputsChanged();
            var inputNamesList = inputNames.ToList();

            return exclusively
                ? (changedInputs.Count > 0 && !changedInputs.Except(inputNamesList).Any())
                : changedInputs.Any(changed => inputNamesList.Contains(changed));
        }

        #endregion

        #region Utilities

        /// <summary>
        /// Clears persistent storage and output parameters.
        /// </summary>
        protected override void ClearDataOnly()
        {
            this.persistentOutputs.Clear();
            base.ClearDataOnly();
        }

        /// <summary>
        /// Expires downstream objects when appropriate.
        /// </summary>
        protected override void ExpireDownStreamObjects()
        {
            var currentState = this.StateManager.CurrentState;
            bool allowDuringProcessing = currentState == ComponentState.Processing
                                         && !this.InPreSolve
                                         && (this.SetData == 1 || (this.persistentOutputs != null && this.persistentOutputs.Count > 0));

            if (currentState == ComponentState.Completed || allowDuringProcessing)
            {
                base.ExpireDownStreamObjects();
            }
        }

        /// <summary>
        /// Requests cancellation and transitions to Cancelled state.
        /// </summary>
        public override void RequestTaskCancellation()
        {
            base.RequestTaskCancellation();
            this.StateManager.RequestTransition(ComponentState.Cancelled, TransitionReason.Cancelled);
        }

        /// <summary>
        /// Clears all cached/persisted outputs and processing-unit results, cancels
        /// any in-flight work, and marks the component for re-execution. When Run
        /// remains true the component starts processing again on the next solve.
        /// </summary>
        public void ClearResultCache()
        {
            // Clearing cached results invalidates the active run rather than accounting
            // for it: its gather-time inputs must stay unacknowledged so the requested
            // re-execution is not suppressed. Terminal Processing-exit settlement then
            // observes no active snapshot and remains a no-op.
            this.SettleRunInputs(RunInputSettlement.Discard);
            this.RequestTaskCancellation();
            this.unitResultStore.ClearAll();
            this.persistentOutputs.Clear();
            this.OnClearResultCache();
            this.StateManager.ForceState(ComponentState.NeedsRun);
            this.ExpireSolutionCooperative();
        }

        /// <summary>
        /// Appends component menu items, including result-cache actions.
        /// </summary>
        /// <param name="menu">The menu to append to.</param>
        public override void AppendAdditionalMenuItems(ToolStripDropDown menu)
        {
            base.AppendAdditionalMenuItems(menu);
            Menu_AppendSeparator(menu);
            Menu_AppendItem(menu, "Clear output cache", (s, e) => this.ClearResultCache());

            if (this.SupportsResultReuse)
            {
                var cacheItem = new ToolStripMenuItem("Cache outputs")
                {
                    Checked = !this.DisableResultCaching,
                    CheckOnClick = true,
                    ToolTipText = "Re-use previously produced results for unchanged inputs. Uncheck to always execute fresh.",
                };
                cacheItem.Click += (s, e) =>
                {
                    this.DisableResultCaching = !cacheItem.Checked;
                };
                menu.Items.Add(cacheItem);
            }
#if DEBUG
            Menu_AppendSeparator(menu);
            Menu_AppendItem(menu, $"Debug: State = {this.StateManager.CurrentState}", null);
            Menu_AppendItem(menu, "Debug: Force Completed", (s, e) =>
            {
                this.StateManager.ForceState(ComponentState.Completed);
                this.ExpireSolutionCooperative();
            });
            Menu_AppendItem(menu, "Debug: Force NeedsRun", (s, e) =>
            {
                this.StateManager.ForceState(ComponentState.NeedsRun);
                this.ExpireSolutionCooperative();
            });
            Menu_AppendItem(menu, "Debug: Reset StateManager", (s, e) =>
            {
                this.StateManager.Reset();
                this.ExpireSolutionCooperative();
            });
#endif
        }

        #endregion
    }
}
