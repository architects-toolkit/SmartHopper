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
using System.Linq;
using System.Threading;
using SmartHopper.Core.ComponentBase.State;

using SmartHopper.ProviderSdk.Logging;
namespace SmartHopper.Core.ComponentBase.Cores
{
    /// <summary>
    /// Specifies the reason for a state transition.
    /// Used for debugging and logging purposes.
    /// </summary>
    public enum TransitionReason
    {
        /// <summary>
        /// Initial state or unknown reason.
        /// </summary>
        Initial,

        /// <summary>
        /// Input values have changed.
        /// </summary>
        InputChanged,

        /// <summary>
        /// The Run parameter was enabled.
        /// </summary>
        RunEnabled,

        /// <summary>
        /// The Run parameter was disabled.
        /// </summary>
        RunDisabled,

        /// <summary>
        /// Debounce timer completed.
        /// </summary>
        DebounceComplete,

        /// <summary>
        /// Processing has completed successfully.
        /// </summary>
        ProcessingComplete,

        /// <summary>
        /// Processing was cancelled by user.
        /// </summary>
        Cancelled,

        /// <summary>
        /// An error occurred during processing.
        /// </summary>
        Error,

        /// <summary>
        /// File restoration triggered transition.
        /// </summary>
        FileRestoration,

        /// <summary>
        /// A run finished with retryable units unresolved (e.g. a batch delivered
        /// partial results) — the component demotes to NeedsRun so only the
        /// missing work re-executes on the next run.
        /// </summary>
        ResultsIncomplete,
    }

    /// <summary>
    /// Specifies how a run-scoped input snapshot is settled when its run reaches
    /// a terminal outcome.
    /// </summary>
    public enum RunInputSettlement
    {
        /// <summary>
        /// Acknowledge the gather-time snapshot as the committed baseline. Used for
        /// terminal outcomes that account for the run (success, failure, cancellation,
        /// or partial completion) while preserving later edits as pending changes.
        /// </summary>
        Commit,

        /// <summary>
        /// Discard the gather-time snapshot without acknowledging it. Used when the
        /// run is invalidated or superseded before it can account for those inputs.
        /// </summary>
        Discard,
    }

    /// <summary>
    /// Transition reasons that represent terminal accounting for a run input snapshot.
    /// Other Processing exits are ambiguous/non-terminal and must not infer settlement
    /// from the target state alone.
    /// </summary>
    internal static class RunInputSettlementPolicy
    {
        /// <summary>
        /// Returns whether a transition reason represents terminal accounting for a run.
        /// </summary>
        /// <param name="reason">The transition reason.</param>
        /// <returns><c>true</c> for terminal run-accounting reasons.</returns>
        internal static bool IsTerminalRunSettlementReason(TransitionReason reason)
        {
            return reason == TransitionReason.ProcessingComplete
                || reason == TransitionReason.Error
                || reason == TransitionReason.Cancelled
                || reason == TransitionReason.ResultsIncomplete;
        }
    }

    /// <summary>
    /// Represents a request to transition to a new state.
    /// </summary>
    public sealed class StateTransitionRequest
    {
        /// <summary>
        /// Gets the target state for this transition.
        /// </summary>
        public ComponentState TargetState { get; }

        /// <summary>
        /// Gets the reason for this transition.
        /// </summary>
        public TransitionReason Reason { get; }

        /// <summary>
        /// Gets the timestamp when this request was created.
        /// </summary>
        public DateTime Timestamp { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="StateTransitionRequest"/> class.
        /// </summary>
        /// <param name="targetState">The target state.</param>
        /// <param name="reason">The reason for transition.</param>
        public StateTransitionRequest(ComponentState targetState, TransitionReason reason)
        {
            this.TargetState = targetState;
            this.Reason = reason;
            this.Timestamp = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Centralized state manager for stateful async components.
    /// Handles state transitions, debouncing, and persistence coordination.
    /// Thread-safe and designed for UI thread execution.
    /// </summary>
    public sealed class ComponentStateManager : IDisposable
    {
        #region Fields

        private readonly object stateLock = new object();
        private readonly object hashLock = new object();
        private readonly Queue<StateTransitionRequest> pendingTransitions = new Queue<StateTransitionRequest>();

        private ComponentState currentState = ComponentState.Completed;
        private bool isTransitioning;
        private bool isDisposed;

        // Restoration state
        private bool isRestoringFromFile;
        private bool suppressInputChangeDetection;

        // Debounce state
        private Timer debounceTimer;
        private int debounceGeneration;
        private ComponentState debounceTargetState;
        private int debounceTimeMs;

        // Hash tracking
        private Dictionary<string, int> committedInputHashes = new Dictionary<string, int>();
        private Dictionary<string, int> pendingInputHashes = new Dictionary<string, int>();
        private Dictionary<string, int> committedBranchCounts = new Dictionary<string, int>();
        private Dictionary<string, int> pendingBranchCounts = new Dictionary<string, int>();

        // Input revision captured when a run enters Processing. Completion commits
        // this snapshot — not the live pending values — so edits made while work
        // was in flight stay pending and surface as input changes afterwards.
        private Dictionary<string, int> runInputHashes;
        private Dictionary<string, int> runBranchCounts;
        private bool runSnapshotActive;

        // Component name for logging
        private readonly string componentName;

        #endregion

        #region Events

        /// <summary>
        /// Occurs when the state changes from one state to another.
        /// Parameters: (oldState, newState).
        /// </summary>
        public event Action<ComponentState, ComponentState> StateChanged;

        /// <summary>
        /// Occurs when the state changes from one state to another, including the
        /// transition reason. Consumers that make lifecycle decisions must use this
        /// reason-aware event rather than inferring intent from the target state alone.
        /// Parameters: (oldState, newState, reason).
        /// </summary>
        public event Action<ComponentState, ComponentState, TransitionReason> StateTransitioned;

        /// <summary>
        /// Occurs when entering a new state.
        /// Parameter: newState.
        /// </summary>
        public event Action<ComponentState> StateEntered;

        /// <summary>
        /// Occurs when exiting a state.
        /// Parameter: oldState.
        /// </summary>
        public event Action<ComponentState> StateExited;

        /// <summary>
        /// Occurs when a debounce timer starts.
        /// Parameters: (targetState, milliseconds).
        /// </summary>
        public event Action<ComponentState, int> DebounceStarted;

        /// <summary>
        /// Occurs when a debounce timer is cancelled.
        /// </summary>
        public event Action DebounceCancelled;

        /// <summary>
        /// Occurs when a state transition request is rejected.
        /// Parameters: (currentState, requestedState, reason).
        /// </summary>
        public event Action<ComponentState, ComponentState, string> TransitionRejected;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the current component state.
        /// </summary>
        public ComponentState CurrentState
        {
            get
            {
                lock (this.stateLock)
                {
                    return this.currentState;
                }
            }
        }

        /// <summary>
        /// Gets a value indicating whether a state transition is currently in progress.
        /// </summary>
        public bool IsTransitioning
        {
            get
            {
                lock (this.stateLock)
                {
                    return this.isTransitioning;
                }
            }
        }

        /// <summary>
        /// Gets a value indicating whether file restoration is in progress.
        /// </summary>
        public bool IsRestoringFromFile
        {
            get
            {
                lock (this.stateLock)
                {
                    return this.isRestoringFromFile;
                }
            }
        }

        /// <summary>
        /// Gets a value indicating whether input change detection is currently suppressed.
        /// </summary>
        public bool IsSuppressingInputChanges
        {
            get
            {
                lock (this.stateLock)
                {
                    return this.suppressInputChangeDetection;
                }
            }
        }

        /// <summary>
        /// Gets a value indicating whether a debounce timer is currently active.
        /// </summary>
        public bool IsDebouncing
        {
            get
            {
                lock (this.stateLock)
                {
                    return this.debounceGeneration > 0 && this.debounceTimeMs > 0;
                }
            }
        }

        /// <summary>
        /// Gets the number of pending transitions in the queue.
        /// </summary>
        public int PendingTransitionCount
        {
            get
            {
                lock (this.stateLock)
                {
                    return this.pendingTransitions.Count;
                }
            }
        }

        #endregion

        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ComponentStateManager"/> class.
        /// </summary>
        /// <param name="componentName">Optional name for logging purposes.</param>
        public ComponentStateManager(string componentName = null)
        {
            this.componentName = componentName ?? "Component";
        }

        #endregion

        #region State Transitions

        /// <summary>
        /// Requests a state transition. Transitions are queued and processed in order.
        /// </summary>
        /// <param name="newState">The target state.</param>
        /// <param name="reason">The reason for the transition.</param>
        /// <returns>True if the transition was queued or processed; false if rejected.</returns>
        public bool RequestTransition(ComponentState newState, TransitionReason reason)
        {
            this.ThrowIfDisposed();

            ComponentState rejectedFromState = default;
            string rejectionMessage = null;

            lock (this.stateLock)
            {
                // Validate the transition
                if (!this.IsValidTransition(this.currentState, newState))
                {
                    rejectionMessage = $"Invalid transition from {this.currentState} to {newState}";
                    rejectedFromState = this.currentState;
                    Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] {rejectionMessage}");
                }
                else
                {
                    // Queue the transition
                    var request = new StateTransitionRequest(newState, reason);
                    this.pendingTransitions.Enqueue(request);
                    Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] Queued transition to {newState} (reason: {reason})");

                    // Process queue if not already transitioning
                    if (!this.isTransitioning)
                    {
                        this.ProcessTransitionQueue();
                    }
                }
            }

            // Fire rejection event outside the lock to prevent re-entrant deadlocks
            if (rejectionMessage != null)
            {
                this.TransitionRejected?.Invoke(rejectedFromState, newState, rejectionMessage);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Processes the transition queue, executing each transition in order.
        /// Events are collected inside the lock and fired outside to prevent re-entrant deadlocks.
        /// </summary>
        private void ProcessTransitionQueue()
        {
            // Already holding stateLock from caller
            if (this.isTransitioning)
            {
                return;
            }

            this.isTransitioning = true;

            // Collect all transition results inside the lock in one pass
            var pendingEvents = new List<(ComponentState oldState, ComponentState newState, TransitionReason reason, bool isRejection, string rejectionMessage)>();

            try
            {
                while (this.pendingTransitions.Count > 0)
                {
                    var request = this.pendingTransitions.Dequeue();
                    var result = this.ExecuteTransitionCore(request);
                    if (result.HasValue)
                    {
                        pendingEvents.Add(result.Value);
                    }
                }

                // Fire all events TRULY outside the lock by temporarily releasing stateLock.
                // This method is called from within lock(stateLock) in RequestTransition(),
                // so we must explicitly exit/re-enter the monitor to prevent re-entrant
                // deadlocks when event handlers call back into RequestTransition().
                if (pendingEvents.Count > 0)
                {
                    System.Threading.Monitor.Exit(this.stateLock);
                    try
                    {
                        foreach (var evt in pendingEvents)
                        {
                            if (evt.isRejection)
                            {
                                this.TransitionRejected?.Invoke(evt.oldState, evt.newState, evt.rejectionMessage);
                            }
                            else
                            {
                                this.FireTransitionEvents(evt.oldState, evt.newState, evt.reason);
                            }
                        }
                    }
                    finally
                    {
                        System.Threading.Monitor.Enter(this.stateLock);
                    }
                }
            }
            finally
            {
                // Clear transitioning flag AFTER event processing to prevent race conditions
                // where another thread could start processing while we're firing events
                this.isTransitioning = false;
            }
        }

        /// <summary>
        /// Executes a single state transition without firing events.
        /// Returns transition info for deferred event firing, or null if no transition occurred.
        /// </summary>
        /// <param name="request">The transition request to execute.</param>
        /// <returns>Transition info tuple, or null if skipped/rejected.</returns>
        private (ComponentState oldState, ComponentState newState, TransitionReason reason, bool isRejection, string rejectionMessage)? ExecuteTransitionCore(StateTransitionRequest request)
        {
            // Already holding stateLock from caller
            var oldState = this.currentState;
            var newState = request.TargetState;

            // Skip if already in target state
            if (oldState == newState)
            {
                Logger.For<ComponentStateManager>().Warning($"[{this.componentName}] Already in state {newState}, skipping transition");
                return null;
            }

            // Re-validate (state may have changed since queuing)
            if (!this.IsValidTransition(oldState, newState))
            {
                var message = $"Transition from {oldState} to {newState} no longer valid";
                Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] {message}");
                return (oldState, newState, request.Reason, isRejection: true, rejectionMessage: message);
            }

            Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] Transitioning: {oldState} -> {newState} (reason: {request.Reason})");

            // Update state (events fired by caller outside the lock)
            this.currentState = newState;

            return (oldState, newState, request.Reason, isRejection: false, rejectionMessage: null);
        }

        /// <summary>
        /// Fires state transition events outside the lock.
        /// </summary>
        /// <param name="oldState">The previous state.</param>
        /// <param name="newState">The new state.</param>
        /// <param name="reason">The reason recorded for the transition.</param>
        private void FireTransitionEvents(ComponentState oldState, ComponentState newState, TransitionReason reason)
        {
            this.StateExited?.Invoke(oldState);
            this.StateEntered?.Invoke(newState);
            this.StateChanged?.Invoke(oldState, newState);
            this.StateTransitioned?.Invoke(oldState, newState, reason);
        }

        /// <summary>
        /// Checks if a transition from one state to another is valid.
        /// </summary>
        /// <param name="from">The source state.</param>
        /// <param name="to">The target state.</param>
        /// <returns>True if the transition is valid; otherwise false.</returns>
        /// <remarks>
        /// Transitions are looked up in <see cref="AllowedTransitions"/> — a single
        /// declarative table that captures the full state graph. Keeping the graph
        /// as data (rather than a <c>switch</c>) makes it trivially auditable and
        /// ensures every newly added <see cref="ComponentState"/> value has to
        /// declare its successors explicitly.
        /// </remarks>
        public bool IsValidTransition(ComponentState from, ComponentState to)
        {
            // Same state is not a transition
            if (from == to)
            {
                return false;
            }

            return AllowedTransitions.TryGetValue(from, out var successors) && successors.Contains(to);
        }

        /// <summary>
        /// Declarative state graph used by <see cref="IsValidTransition"/>.
        /// Each entry lists the set of states reachable in a single step from the
        /// key state. States not listed as a key have no outgoing edges.
        /// </summary>
        /// <remarks>
        /// The graph intentionally allows <c>Error</c> as a destination from every
        /// non-terminal state, and allows recovery back into any running state from
        /// both <c>Cancelled</c> and <c>Error</c>. <c>NeedsRun</c> is purely a
        /// waiting-for-Run marker and cannot self-bypass into <c>Completed</c>;
        /// the <c>Processing → NeedsRun</c> edge exists solely for the partial-
        /// results demotion (batch completed with retryable units unresolved).
        /// </remarks>
        private static readonly IReadOnlyDictionary<ComponentState, ICollection<ComponentState>> AllowedTransitions =
            new Dictionary<ComponentState, ICollection<ComponentState>>
            {
                [ComponentState.Completed] = new HashSet<ComponentState>
                {
                    ComponentState.Waiting,
                    ComponentState.NeedsRun,
                    ComponentState.Processing,
                    ComponentState.Error,
                },
                [ComponentState.Waiting] = new HashSet<ComponentState>
                {
                    ComponentState.NeedsRun,
                    ComponentState.Processing,
                    ComponentState.Error,
                },
                [ComponentState.NeedsRun] = new HashSet<ComponentState>
                {
                    ComponentState.Processing,
                    ComponentState.Error,
                },
                [ComponentState.Processing] = new HashSet<ComponentState>
                {
                    ComponentState.Completed,
                    ComponentState.Cancelled,
                    ComponentState.NeedsRun,
                    ComponentState.Error,
                },
                [ComponentState.Cancelled] = new HashSet<ComponentState>
                {
                    ComponentState.Waiting,
                    ComponentState.NeedsRun,
                    ComponentState.Processing,
                    ComponentState.Error,
                },
                [ComponentState.Error] = new HashSet<ComponentState>
                {
                    ComponentState.Waiting,
                    ComponentState.NeedsRun,
                    ComponentState.Processing,
                    ComponentState.Error,
                },
            };

        /// <summary>
        /// Forces an immediate state change without validation or queueing.
        /// Use with caution - primarily for initialization and testing.
        /// </summary>
        /// <param name="newState">The new state to set.</param>
        public void ForceState(ComponentState newState)
        {
            this.ThrowIfDisposed();

            ComponentState oldState;

            lock (this.stateLock)
            {
                oldState = this.currentState;
                if (oldState == newState)
                {
                    return;
                }

                Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] Force state: {oldState} -> {newState}");
                this.currentState = newState;
            }

            // Fire events outside the lock to prevent re-entrant deadlocks
            this.FireTransitionEvents(oldState, newState, TransitionReason.Initial);
        }

        /// <summary>
        /// Clears any pending transitions from the queue.
        /// </summary>
        public void ClearPendingTransitions()
        {
            lock (this.stateLock)
            {
                var count = this.pendingTransitions.Count;
                this.pendingTransitions.Clear();
                if (count > 0)
                {
                    Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] Cleared {count} pending transitions");
                }
            }
        }

        #endregion

        #region File Restoration

        /// <summary>
        /// Marks the beginning of file restoration. Suppresses input change detection.
        /// Call this at the start of Read() method.
        /// </summary>
        public void BeginRestoration()
        {
            this.ThrowIfDisposed();

            lock (this.stateLock)
            {
                Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] Begin restoration");
                this.isRestoringFromFile = true;
                this.suppressInputChangeDetection = true;

                // Clear pending hashes during restoration
                lock (this.hashLock)
                {
                    this.pendingInputHashes.Clear();
                    this.pendingBranchCounts.Clear();
                }
            }
        }

        /// <summary>
        /// Marks the end of file restoration. The first solve after this will
        /// skip input change detection, then normal detection resumes.
        /// Call this at the end of Read() method.
        /// </summary>
        public void EndRestoration()
        {
            this.ThrowIfDisposed();

            lock (this.stateLock)
            {
                Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] End restoration (suppression still active for first solve)");
                this.isRestoringFromFile = false;

                // Note: suppressInputChangeDetection stays true until ClearSuppressionAfterFirstSolve() is called
            }
        }

        /// <summary>
        /// Clears the input change detection suppression.
        /// Call this after the first successful solve following file restoration.
        /// </summary>
        public void ClearSuppressionAfterFirstSolve()
        {
            lock (this.stateLock)
            {
                if (this.suppressInputChangeDetection)
                {
                    Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] Clearing input change suppression after first solve");
                    this.suppressInputChangeDetection = false;
                }
            }
        }

        /// <summary>
        /// Temporarily suppresses input change detection for the next solve cycle.
        /// This is useful when manually loading results or performing actions that
        /// should not trigger "inputs changed" detection.
        /// The suppression is automatically cleared after the first solve.
        /// </summary>
        public void SuppressInputChangesForNextSolve()
        {
            lock (this.stateLock)
            {
                Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] Suppressing input change detection for next solve");
                this.suppressInputChangeDetection = true;
            }
        }

        #endregion

        #region Hash Management

        /// <summary>
        /// Updates pending input hashes without triggering state changes.
        /// These hashes represent the current input state.
        /// </summary>
        /// <param name="hashes">Dictionary of input name to hash value.</param>
        public void UpdatePendingHashes(Dictionary<string, int> hashes)
        {
            this.ThrowIfDisposed();

            if (hashes == null)
            {
                return;
            }

            lock (this.hashLock)
            {
                this.pendingInputHashes = new Dictionary<string, int>(hashes);
            }
        }

        /// <summary>
        /// Updates pending branch counts without triggering state changes.
        /// </summary>
        /// <param name="branchCounts">Dictionary of input name to branch count.</param>
        public void UpdatePendingBranchCounts(Dictionary<string, int> branchCounts)
        {
            this.ThrowIfDisposed();

            if (branchCounts == null)
            {
                return;
            }

            lock (this.hashLock)
            {
                this.pendingBranchCounts = new Dictionary<string, int>(branchCounts);
            }
        }

        /// <summary>
        /// Commits pending hashes as the new baseline.
        /// Call this after successful processing to update what "unchanged" means.
        /// </summary>
        public void CommitHashes()
        {
            this.ThrowIfDisposed();

            lock (this.hashLock)
            {
                Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] Committing {this.pendingInputHashes.Count} hashes");
                this.committedInputHashes = new Dictionary<string, int>(this.pendingInputHashes);
                this.committedBranchCounts = new Dictionary<string, int>(this.pendingBranchCounts);
            }
        }

        /// <summary>
        /// Commits an explicit input snapshot as the new baseline, leaving the
        /// pending values untouched. Used when the inputs acknowledged must be the
        /// ones captured at gather time (e.g. batch submission): changes observed
        /// while processing was in flight stay pending and surface as input
        /// changes afterwards.
        /// </summary>
        /// <param name="hashes">The input hash snapshot to commit.</param>
        /// <param name="branchCounts">The branch-count snapshot to commit.</param>
        public void CommitHashes(Dictionary<string, int> hashes, Dictionary<string, int> branchCounts)
        {
            this.ThrowIfDisposed();

            lock (this.hashLock)
            {
                Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] Committing {hashes?.Count ?? 0} hashes (snapshot)");
                this.committedInputHashes = hashes != null
                    ? new Dictionary<string, int>(hashes)
                    : new Dictionary<string, int>();
                this.committedBranchCounts = branchCounts != null
                    ? new Dictionary<string, int>(branchCounts)
                    : new Dictionary<string, int>();
            }
        }

        /// <summary>
        /// Captures the current pending input revision as the run snapshot. Call
        /// when a run starts processing so terminal settlement can acknowledge exactly
        /// the inputs that were gathered — even if the user edits inputs mid-run.
        /// Capturing a new snapshot while one is still active invalidates the older
        /// snapshot without committing it; the older run has been superseded.
        /// </summary>
        public void CaptureRunSnapshot()
        {
            this.ThrowIfDisposed();

            lock (this.hashLock)
            {
                if (this.runSnapshotActive)
                {
                    Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] Discarding superseded run input snapshot");
                }

                this.runInputHashes = new Dictionary<string, int>(this.pendingInputHashes);
                this.runBranchCounts = new Dictionary<string, int>(this.pendingBranchCounts);
                this.runSnapshotActive = true;
            }
        }

        /// <summary>
        /// Replaces the active run snapshot with the current pending input revision
        /// without settling it. This is an explicit user-override path (for example,
        /// omitting mid-batch edits); normal terminal outcomes must use
        /// <see cref="SettleRunSnapshot"/> instead.
        /// </summary>
        public void RebaseRunSnapshotToPending()
        {
            this.ThrowIfDisposed();

            lock (this.hashLock)
            {
                this.runInputHashes = new Dictionary<string, int>(this.pendingInputHashes);
                this.runBranchCounts = new Dictionary<string, int>(this.pendingBranchCounts);
                this.runSnapshotActive = true;
            }
        }

        /// <summary>
        /// Restores a run snapshot persisted with recoverable in-flight work. The
        /// restored snapshot is active and must still be settled exactly once when
        /// that work reaches a terminal outcome.
        /// </summary>
        /// <param name="hashes">The gather-time input hash snapshot.</param>
        /// <param name="branchCounts">The gather-time branch-count snapshot.</param>
        public void RestoreRunSnapshot(Dictionary<string, int> hashes, Dictionary<string, int> branchCounts)
        {
            this.ThrowIfDisposed();

            lock (this.hashLock)
            {
                this.runInputHashes = hashes != null
                    ? new Dictionary<string, int>(hashes)
                    : new Dictionary<string, int>();
                this.runBranchCounts = branchCounts != null
                    ? new Dictionary<string, int>(branchCounts)
                    : new Dictionary<string, int>();
                this.runSnapshotActive = true;
            }
        }

        /// <summary>
        /// Gets a value indicating whether an unsettled run input snapshot exists.
        /// </summary>
        public bool HasActiveRunSnapshot
        {
            get
            {
                lock (this.hashLock)
                {
                    return this.runSnapshotActive;
                }
            }
        }

        /// <summary>
        /// Settles the active run snapshot exactly once. The first call either commits
        /// the gather-time snapshot or discards it, clears the active snapshot, and
        /// returns <c>true</c>; subsequent calls are no-ops and return <c>false</c>.
        /// No pending-value fallback exists here: restored runs must rehydrate their
        /// snapshot through <see cref="RestoreRunSnapshot"/> so terminal settlement
        /// always uses gather-time provenance.
        /// </summary>
        /// <param name="settlement">How the snapshot is settled.</param>
        /// <returns><c>true</c> when this call settled the active snapshot.</returns>
        public bool SettleRunSnapshot(RunInputSettlement settlement)
        {
            this.ThrowIfDisposed();

            lock (this.hashLock)
            {
                if (!this.runSnapshotActive)
                {
                    return false;
                }

                if (settlement == RunInputSettlement.Commit)
                {
                    Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] Committing {this.runInputHashes?.Count ?? 0} run snapshot hashes");
                    this.committedInputHashes = this.runInputHashes != null
                        ? new Dictionary<string, int>(this.runInputHashes)
                        : new Dictionary<string, int>();
                    this.committedBranchCounts = this.runBranchCounts != null
                        ? new Dictionary<string, int>(this.runBranchCounts)
                        : new Dictionary<string, int>();
                }
                else
                {
                    Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] Discarding invalidated run input snapshot");
                }

                this.runInputHashes = null;
                this.runBranchCounts = null;
                this.runSnapshotActive = false;
                return true;
            }
        }

        /// <summary>
        /// Commits the captured run snapshot as the acknowledged baseline. Edits
        /// that arrived after the snapshot stay pending and are reported by
        /// <see cref="GetChangedInputs"/>. This is a convenience wrapper around
        /// <see cref="SettleRunSnapshot"/> and is a no-op when no active snapshot exists.
        /// </summary>
        public void CommitRunSnapshot()
        {
            this.SettleRunSnapshot(RunInputSettlement.Commit);
        }

        /// <summary>
        /// Gets the input revision captured by <see cref="CaptureRunSnapshot"/>,
        /// or null when no run snapshot exists.
        /// </summary>
        /// <returns>Copy of the run snapshot hashes, or null.</returns>
        public Dictionary<string, int> GetRunSnapshotHashes()
        {
            lock (this.hashLock)
            {
                return this.runInputHashes != null
                    ? new Dictionary<string, int>(this.runInputHashes)
                    : null;
            }
        }

        /// <summary>
        /// Gets the branch counts captured by <see cref="CaptureRunSnapshot"/>.
        /// </summary>
        /// <returns>Copy of the run snapshot branch counts, or null.</returns>
        public Dictionary<string, int> GetRunSnapshotBranchCounts()
        {
            lock (this.hashLock)
            {
                return this.runBranchCounts != null
                    ? new Dictionary<string, int>(this.runBranchCounts)
                    : null;
            }
        }

        /// <summary>
        /// Restores committed hashes from persisted data.
        /// Used during file restoration to set the baseline.
        /// </summary>
        /// <param name="hashes">The hash values to restore.</param>
        /// <param name="branchCounts">The branch counts to restore.</param>
        public void RestoreCommittedHashes(Dictionary<string, int> hashes, Dictionary<string, int> branchCounts)
        {
            this.ThrowIfDisposed();

            lock (this.hashLock)
            {
                Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] Restoring {hashes?.Count ?? 0} committed hashes");
                this.committedInputHashes = hashes != null
                    ? new Dictionary<string, int>(hashes)
                    : new Dictionary<string, int>();
                this.committedBranchCounts = branchCounts != null
                    ? new Dictionary<string, int>(branchCounts)
                    : new Dictionary<string, int>();

                // Also set pending to match committed during restoration
                this.pendingInputHashes = new Dictionary<string, int>(this.committedInputHashes);
                this.pendingBranchCounts = new Dictionary<string, int>(this.committedBranchCounts);
            }
        }

        /// <summary>
        /// Gets the list of input names that have changed since the last commit.
        /// Returns empty list during restoration or when suppression is active.
        /// </summary>
        /// <returns>List of changed input names.</returns>
        public IReadOnlyList<string> GetChangedInputs()
        {
            lock (this.stateLock)
            {
                if (this.suppressInputChangeDetection)
                {
                    Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] GetChangedInputs: suppressed, returning empty");
                    return Array.Empty<string>();
                }
            }

            lock (this.hashLock)
            {
                var changed = new List<string>();

                // Check for changed or new inputs
                foreach (var kvp in this.pendingInputHashes)
                {
                    if (!this.committedInputHashes.TryGetValue(kvp.Key, out var committedHash) ||
                        committedHash != kvp.Value)
                    {
                        changed.Add(kvp.Key);
                    }
                }

                // Check for removed inputs
                foreach (var key in this.committedInputHashes.Keys)
                {
                    if (!this.pendingInputHashes.ContainsKey(key))
                    {
                        changed.Add(key);
                    }
                }

                if (changed.Count > 0)
                {
                    Logger.For<ComponentStateManager>().Trace($"[{this.componentName}] GetChangedInputs: {string.Join(", ", changed)}");
                }

                return changed;
            }
        }

        /// <summary>
        /// Gets the committed input hashes.
        /// Used for persistence (saving to file).
        /// </summary>
        /// <returns>Copy of the committed hashes dictionary.</returns>
        public Dictionary<string, int> GetCommittedHashes()
        {
            lock (this.hashLock)
            {
                return new Dictionary<string, int>(this.committedInputHashes);
            }
        }

        /// <summary>
        /// Gets the pending input hashes — the most recently observed input state,
        /// updated on every solve.
        /// </summary>
        /// <returns>Copy of the pending hashes dictionary.</returns>
        public Dictionary<string, int> GetPendingHashes()
        {
            lock (this.hashLock)
            {
                return new Dictionary<string, int>(this.pendingInputHashes);
            }
        }

        /// <summary>
        /// Gets the pending branch counts — the most recently observed input state,
        /// updated on every solve.
        /// </summary>
        /// <returns>Copy of the pending branch-counts dictionary.</returns>
        public Dictionary<string, int> GetPendingBranchCounts()
        {
            lock (this.hashLock)
            {
                return new Dictionary<string, int>(this.pendingBranchCounts);
            }
        }

        /// <summary>
        /// Gets the committed branch counts.
        /// Used for persistence (saving to file).
        /// </summary>
        /// <returns>Copy of the committed branch counts dictionary.</returns>
        public Dictionary<string, int> GetCommittedBranchCounts()
        {
            lock (this.hashLock)
            {
                return new Dictionary<string, int>(this.committedBranchCounts);
            }
        }

        /// <summary>
        /// Clears all hash tracking data.
        /// </summary>
        public void ClearHashes()
        {
            lock (this.hashLock)
            {
                this.committedInputHashes.Clear();
                this.pendingInputHashes.Clear();
                this.committedBranchCounts.Clear();
                this.pendingBranchCounts.Clear();
                this.runInputHashes = null;
                this.runBranchCounts = null;
                this.runSnapshotActive = false;
            }
        }

        #endregion

        #region Debounce

        /// <summary>
        /// Immutable state captured when a debounce timer is scheduled. It is passed
        /// back to the timer callback so the callback can detect whether the timer
        /// was cancelled or restarted before it fired.
        /// </summary>
        private sealed class DebounceTimerState
        {
            public DebounceTimerState(ComponentStateManager manager, int generation, ComponentState targetState)
            {
                this.Manager = manager;
                this.Generation = generation;
                this.TargetState = targetState;
            }

            public ComponentStateManager Manager { get; }

            public int Generation { get; }

            public ComponentState TargetState { get; }
        }

        /// <summary>
        /// Static entry point for debounce timer callbacks. The timer fires with the
        /// <see cref="DebounceTimerState"/> captured at scheduling time, which lets
        /// us ignore callbacks that were invalidated by a later Start/Cancel.
        /// </summary>
        private static void DebounceTimerCallback(object state)
        {
            var timerState = (DebounceTimerState)state;
            timerState.Manager.OnDebounceElapsed(timerState.Generation, timerState.TargetState);
        }

        /// <summary>
        /// Starts or restarts the debounce timer.
        /// When the timer elapses, a transition to the target state will be requested.
        /// </summary>
        /// <param name="targetState">The state to transition to after debounce.</param>
        /// <param name="milliseconds">Debounce duration in milliseconds.</param>
        public void StartDebounce(ComponentState targetState, int milliseconds)
        {
            this.ThrowIfDisposed();

            if (milliseconds <= 0)
            {
                // No debounce, transition immediately
                this.RequestTransition(targetState, TransitionReason.InputChanged);
                return;
            }

            Timer oldTimer = null;
            int currentGeneration;

            lock (this.stateLock)
            {
                // Increment generation and capture the values used for this timer.
                // Each StartDebounce gets its own Timer instance so stale callbacks
                // can be rejected by comparing the captured generation.
                currentGeneration = ++this.debounceGeneration;
                this.debounceTargetState = targetState;
                this.debounceTimeMs = milliseconds;

                Logger.For<DebounceTimerState>().Trace($"[{this.componentName}] Starting debounce: {milliseconds}ms -> {targetState} (gen: {currentGeneration})");

                // Replace any pending timer. Dispose the old one outside the lock
                // so its callback cannot block this method and vice versa.
                oldTimer = this.debounceTimer;
                this.debounceTimer = new Timer(
                    DebounceTimerCallback,
                    new DebounceTimerState(this, currentGeneration, targetState),
                    milliseconds,
                    Timeout.Infinite);
            }

            oldTimer?.Dispose();

            // Fire event outside the lock to prevent re-entrant deadlocks
            this.DebounceStarted?.Invoke(targetState, milliseconds);
        }

        /// <summary>
        /// Cancels any pending debounce timer.
        /// </summary>
        public void CancelDebounce()
        {
            bool wasCancelled = false;
            Timer oldTimer = null;

            lock (this.stateLock)
            {
                if (this.debounceTimeMs > 0)
                {
                    Logger.For<DebounceTimerState>().Trace($"[{this.componentName}] Cancelling debounce");
                    oldTimer = this.debounceTimer;
                    this.debounceTimer = null;
                    this.debounceTimeMs = 0;
                    this.debounceGeneration++; // Invalidate any pending callbacks
                    wasCancelled = true;
                }
            }

            oldTimer?.Dispose();

            // Fire event outside the lock to prevent re-entrant deadlocks
            if (wasCancelled)
            {
                this.DebounceCancelled?.Invoke();
            }
        }

        /// <summary>
        /// Called when a debounce timer elapses.
        /// </summary>
        /// <param name="generation">The generation captured when the timer was scheduled.</param>
        /// <param name="targetState">The state requested by the timer that fired.</param>
        private void OnDebounceElapsed(int generation, ComponentState targetState)
        {
            // If the manager was disposed while the callback was queued, nothing to do.
            if (this.isDisposed)
            {
                return;
            }

            // Single lock acquisition to capture all required data and validate
            lock (this.stateLock)
            {
                // If the manager has been disposed, or the debounce has already
                // elapsed/cancelled, or a newer Start/Cancel changed the generation,
                // this callback is stale and must be ignored.
                if (this.isDisposed || this.debounceTimeMs == 0 || generation != this.debounceGeneration)
                {
                    Logger.For<DebounceTimerState>().Trace($"[{this.componentName}] Debounce callback: stale (gen {generation} vs current {this.debounceGeneration}) or already cancelled");
                    return;
                }

                // Validate target state is still compatible with current state
                if (!this.IsValidTransition(this.currentState, targetState))
                {
                    Logger.For<DebounceTimerState>().Trace($"[{this.componentName}] Debounce target {targetState} no longer valid from {this.currentState}");
                    this.debounceTimeMs = 0;
                    return;
                }

                // Mark as elapsed to prevent race conditions
                this.debounceTimeMs = 0;
            }

            Logger.For<DebounceTimerState>().Trace($"[{this.componentName}] Debounce elapsed, requesting transition to {targetState}");
            this.RequestTransition(targetState, TransitionReason.DebounceComplete);
        }

        #endregion

        #region Utilities

        /// <summary>
        /// Resets the state manager to initial state.
        /// Clears all hashes, pending transitions, and cancels debounce.
        /// </summary>
        public void Reset()
        {
            lock (this.stateLock)
            {
                this.CancelDebounce();
                this.ClearPendingTransitions();
                this.isRestoringFromFile = false;
                this.suppressInputChangeDetection = false;
                this.currentState = ComponentState.Completed;
            }

            this.ClearHashes();

            Logger.For<DebounceTimerState>().Trace($"[{this.componentName}] State manager reset");
        }

        /// <summary>
        /// Throws if the manager has been disposed.
        /// </summary>
        private void ThrowIfDisposed()
        {
            if (this.isDisposed)
            {
                throw new ObjectDisposedException(nameof(ComponentStateManager));
            }
        }

        #endregion

        #region IDisposable

        /// <summary>
        /// Disposes the state manager, releasing the debounce timer.
        /// </summary>
        public void Dispose()
        {
            if (this.isDisposed)
            {
                return;
            }

            lock (this.stateLock)
            {
                this.isDisposed = true;
                this.debounceTimer?.Dispose();
                this.debounceTimer = null;
                this.pendingTransitions.Clear();
            }
        }

        #endregion
    }
}
