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
using System.Windows.Forms;
using SmartHopper.Core.ComponentBase.Attributes;
using SmartHopper.Core.ComponentBase.Contracts;
using SmartHopper.Core.ComponentBase.Cores;
using SmartHopper.Infrastructure.AIProviders;
using SmartHopper.ProviderSdk.AIProviders;

namespace SmartHopper.Core.ComponentBase
{
    /// <summary>
    /// Base class for async components that need AI provider selection functionality.
    /// Delegates state, menu wiring and persistence of the provider choice to a
    /// <see cref="ProviderSelectionCore"/> instance so the same logic is shared with
    /// <see cref="ProviderComponentBase"/>.
    /// </summary>
    public abstract class AIProviderComponentBase : StatefulComponentBase, IProviderComponent
    {
        /// <summary>
        /// Special value used to indicate that the default provider from settings should be used.
        /// </summary>
        public const string DEFAULT_PROVIDER = ProviderSelectionCore.DEFAULT_PROVIDER;

        /// <summary>
        /// Instance helper that owns the provider selection state.
        /// </summary>
        private readonly ProviderSelectionCore providerCore;

        /// <summary>
        /// Provider selection captured when a run enters Processing. Completion,
        /// cancellation, and error paths acknowledge this snapshot — not the live
        /// selection — so a provider switch made mid-run stays pending and is
        /// reported as a change afterwards, mirroring the input-hash snapshot.
        /// </summary>
        private string runProviderSelection;

        /// <summary>
        /// Whether <see cref="runProviderSelection"/> belongs to a run that has not yet
        /// reached terminal settlement. This flag is what makes provider settlement
        /// exactly-once even though the selection string itself may legitimately be null.
        /// </summary>
        private bool runProviderSelectionActive;
        private string runExecutionProviderName;

        /// <summary>
        /// Initializes a new instance of the <see cref="AIProviderComponentBase"/> class.
        /// </summary>
        /// <param name="name">The name of the component.</param>
        /// <param name="nickname">The nickname of the component.</param>
        /// <param name="description">The description of the component.</param>
        /// <param name="category">The category of the component.</param>
        /// <param name="subcategory">The subcategory of the component.</param>
        protected AIProviderComponentBase(string name, string nickname, string description, string category, string subcategory)
            : base(name, nickname, description, category, subcategory)
        {
            this.providerCore = new ProviderSelectionCore(this);
        }

        /// <summary>
        /// Appends additional menu items to the component's context menu.
        /// </summary>
        /// <param name="menu">The menu to append to.</param>
        protected override void AppendAdditionalComponentMenuItems(ToolStripDropDown menu)
        {
            base.AppendAdditionalComponentMenuItems(menu);
            this.providerCore.AppendMenuItems(menu);
        }

        /// <inheritdoc/>
        public string GetActualAIProviderName() => this.providerCore.GetActualProviderName();

        /// <inheritdoc/>
        public AIProvider GetActualAIProvider() => this.providerCore.GetActualProvider();

        /// <summary>
        /// Creates the custom attributes for this component, which includes the provider logo badge.
        /// </summary>
        public override void CreateAttributes()
        {
            this.m_attributes = new AIProviderComponentAttributes(this);
        }

        /// <summary>
        /// Writes the component's persistent data to the Grasshopper file.
        /// </summary>
        /// <param name="writer">The writer to use for serialization.</param>
        /// <returns>True if the write operation succeeds, false if it fails or an exception occurs.</returns>
        public override bool Write(GH_IO.Serialization.GH_IWriter writer)
        {
            if (!base.Write(writer))
            {
                return false;
            }

            return this.providerCore.Write(writer);
        }

        /// <summary>
        /// Reads the component's persistent data from the Grasshopper file.
        /// </summary>
        /// <param name="reader">The reader to use for deserialization.</param>
        /// <returns>True if the read operation succeeds, false if it fails, required data is missing, or an exception occurs.</returns>
        public override bool Read(GH_IO.Serialization.GH_IReader reader)
        {
            if (!base.Read(reader))
            {
                return false;
            }

            return this.providerCore.Read(reader);
        }

        /// <inheritdoc/>
        public string SelectedProviderName => this.providerCore.CurrentProvider;

        /// <inheritdoc/>
        public void SetSelectedProviderName(string providerName)
        {
            this.providerCore.SetCurrentProvider(providerName);
        }

        /// <summary>
        /// Injects the synthetic <see cref="WellKnownInputs.AIProvider"/> entry when the
        /// user picked a new provider since the last solve. Idempotent: calling this
        /// method multiple times per solve returns the same result. The pending change
        /// is acknowledged by the centralized terminal run-input settlement path.
        /// </summary>
        protected override List<string> InputsChanged()
        {
            List<string> changedInputs = base.InputsChanged();

            if (this.providerCore.HasPendingChange)
            {
                changedInputs.Add(WellKnownInputs.AIProvider);
            }

            return changedInputs;
        }

        /// <summary>
        /// Captures the provider selection together with the parameter input snapshot
        /// owned by <see cref="StatefulComponentBase"/>. If a previous snapshot was never
        /// settled, replacing it here is its invalidation settlement: the old run was
        /// superseded and must not consume the new run's terminal acknowledgement.
        /// </summary>
        protected override void OnRunInputsCaptured()
        {
            base.OnRunInputsCaptured();
            this.runProviderSelection = this.providerCore.CurrentProvider;
            this.runExecutionProviderName = this.providerCore.GetActualProviderName();
            this.runProviderSelectionActive = true;
        }

        /// <summary>
        /// Settles the captured provider selection with the same exactly-once lifecycle
        /// as the parameter input snapshot. Commit acknowledges the selection the run was
        /// gathered with; discard leaves it unacknowledged so invalidated work can be
        /// requested again. Later provider switches remain pending either way.
        /// </summary>
        /// <param name="settlement">How the run input snapshot is settled.</param>
        protected override void OnRunInputsSettled(RunInputSettlement settlement)
        {
            base.OnRunInputsSettled(settlement);
            if (!this.runProviderSelectionActive)
            {
                return;
            }

            if (settlement == RunInputSettlement.Commit)
            {
                this.providerCore.CommitChange(this.runProviderSelection);
            }

            this.runProviderSelection = null;
            this.runExecutionProviderName = null;
            this.runProviderSelectionActive = false;
        }

        /// <summary>
        /// Gets the provider selection captured for the active run, or <c>null</c> when
        /// no unsettled run snapshot exists.
        /// </summary>
        /// <returns>The active run provider selection snapshot, if any.</returns>
        protected string GetRunProviderSelectionSnapshot()
        {
            return this.runProviderSelectionActive ? this.runProviderSelection : null;
        }

        /// <summary>
        /// Gets the concrete provider frozen for the active run, or resolves the live
        /// selection when no run is in flight. Execution paths must use this method so
        /// a mid-run provider switch cannot mix providers inside one run.
        /// </summary>
        /// <returns>The provider execution should use.</returns>
        protected string GetExecutionProviderName()
        {
            return this.runProviderSelectionActive && !string.IsNullOrWhiteSpace(this.runExecutionProviderName)
                ? this.runExecutionProviderName
                : this.GetActualAIProviderName();
        }

        /// <summary>
        /// Restores the provider-selection half of a persisted active run snapshot.
        /// Used when recoverable in-flight work (for example a batch) is rehydrated
        /// from durable state before terminal settlement.
        /// </summary>
        /// <param name="providerSelection">The persisted gather-time provider selection.</param>
        protected void RestoreRunProviderSelection(string providerSelection, string executionProviderName = null)
        {
            this.runProviderSelection = string.IsNullOrWhiteSpace(providerSelection)
                ? this.providerCore.CurrentProvider
                : providerSelection;
            this.runExecutionProviderName = !string.IsNullOrWhiteSpace(executionProviderName)
                ? executionProviderName
                : this.runProviderSelection == ProviderSelectionCore.DEFAULT_PROVIDER
                    ? ProviderManager.Instance.GetDefaultAIProvider()
                    : this.runProviderSelection;
            this.runProviderSelectionActive = true;
        }

        /// <summary>
        /// Commits the pending provider change for explicit user-override paths such
        /// as manual result recovery or omitted mid-batch edits. Normal terminal run
        /// outcomes do not call this method directly; they settle the gather-time
        /// provider snapshot through the centralized run-input settlement lifecycle.
        /// </summary>
        protected void CommitProviderChange()
        {
            this.providerCore.CommitChange();
        }

        /// <summary>
        /// Commits an explicit provider selection snapshot rather than the current
        /// selection. Batch submission uses this to acknowledge the selection the
        /// batch was built with, so a provider switch made while submission was in
        /// flight remains pending.
        /// </summary>
        /// <param name="providerSelection">The selection to record as committed.</param>
        protected void CommitProviderChange(string providerSelection)
        {
            this.providerCore.CommitChange(providerSelection);
        }
    }
}
