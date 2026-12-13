# BatchRunManifest

`src/SmartHopper.Core/ComponentBase/Batch/BatchRunManifest.cs`

Versioned recovery contract for one submitted batch run. The manifest is captured when the batch submission boundary completes — after the provider accepts the batch and sentinel trees are installed — and is the durable source of truth for batch recovery.

---

## Metadata

| Property | Value |
| --- | --- |
| **Source Code** | `src/SmartHopper.Core/ComponentBase/Batch/BatchRunManifest.cs` |
| **Since Version** | 2.1.0 |
| **Last Updated** | 2026-12-13 |
| **Documentation Maintainer** | Marc Roca Musach |

---

## Why Read This?

Read this page when recovering a batch, exporting or importing a manifest, debugging batch-result placement, or changing the batch persistence and settlement contract.

**You should read this if you:**

- Need to recover provider batch results without paying for a duplicate submission
- Need to understand where the Download/Load manifest menu entries get their data
- Are changing batch serialization, manual recovery, sentinel topology, or run-input settlement
- Are reviewing why SmartHopper never silently resubmits missing or failed batch work

---

## End-User Guide

Batch manifests preserve recovery information for AI batch components. They let a batch survive save/reopen cycles and let you import provider result files without collecting inputs or submitting new paid work.

### Component menu actions

- **Download batch manifest** is visible on AI batch components and enabled only while a local manifest exists.
- **Load batch manifest from file** is visible too, but enabled only when no local manifest exists.
- **Clear cached outputs** also clears the manifest. This is the explicit destructive action required before loading a different manifest.

Loading a manifest restores topology, decode context, item attribution, and input provenance. It does not inspect live inputs and does not start provider polling by itself. When the manifest represents an active persisted batch, its input hash/branch-count snapshot, provider selection, and synthetic input extensions are rehydrated into the centralized run-input settlement lifecycle so terminal completion still acknowledges gather-time inputs exactly once. The explicit "omit mid-batch edits" user override amends that durable settlement snapshot as well, so acknowledged omissions do not reappear after save/reopen.

### Cost-safety rule

Batch completion and result-file import are terminal recovery boundaries, never hidden retry triggers. Partial, missing, mismatched, or decode-failed items surface warnings/errors, but SmartHopper does not resubmit them automatically. You must explicitly run the component again to purchase new provider work.

---

## Developer Reference

### Lifecycle

```text
batch accepted + sentinel trees installed
  → manifest captured
  → persisted inside the .gh file
  → optionally exported as JSON
  → used to decode/provider-result recovery
  → kept until cached outputs are cleared or a new batch supersedes it
```

Batch recovery must not recreate a processing run just to discover which results belong where. The manifest preserves the submission-time facts independently of current component inputs:

- provider, batch id, and submission timestamp;
- submitted custom ids in order, with model, metrics role, and unit key when known;
- sentinel output topology: output parameter → branches → sentinel items;
- input hash/branch-count snapshot, provider selection, and additional synthetic input dimensions such as selection fingerprints;
- component-specific decode context required to interpret results.

Polling, save/reopen, exported manifests, and manual provider-result imports all use this same conceptual artifact.

### Result-file recovery contract

Manual result import never recollects inputs and never submits new paid work.

| Case | Output behavior |
| --- | --- |
| Manifest topology matches artifact ids | Decoded results are placed at their original sentinel positions |
| Partial match | Matched ids use original positions; unmatched ids are appended in one final plain-list branch |
| Unknown ids | All unknown ids are appended in that final plain-list branch |
| No manifest/topology or zero matches | Every imported result is emitted in one plain-list branch |
| Missing expected ids | Their output positions remain unresolved; missing work is not resubmitted automatically |
| Provider selection changed | Recovery still uses the manifest/submission provider for parsing, decoding, and metrics identity |

The recovery branch is a normal branch in the primary output tree. Results are decoded through the same component batch pipeline as provider-polled completions whenever possible, so users receive usable typed outputs rather than an internal artifact they cannot access. The manifest is the only original-topology authority: a synthetic plain-list branch created by one recovery pass is runtime reconstruction state, not original topology, and is never promoted into manifest-matched positions on a later pass.

### Persistence and schema

Schema version `1` is stored as camel-case JSON. The same JSON representation is used for `.gh` persistence and user-exported manifest files.

The manifest is the single canonical batch-state contract. SmartHopper no longer writes or migrates the legacy scattered batch-id/provider/request/sentinel keys. Files saved before the manifest contract therefore do not resume polling automatically; users can explicitly run the component again or import the provider batch-results file through the cost-safe recovery path.

For save/reopen during an active batch, `.gh` persistence stores only:

- the compact manifest;
- a boolean `BatchActive` marker distinguishing an in-flight provider submission from a retained completed manifest;
- optional pending-result cache metadata used only for provenance repair.

On load, polling is reconstructed from the manifest only when `BatchActive` is true and the manifest has a valid batch id and provider. Completed manifests remain available for manual recovery without restarting provider polling. The full serialized provider request is never persisted or exported.

---

## Architecture & Design

The manifest is owned by the batch submission boundary, not by live component inputs. This separation lets recovery preserve the provider, model, topology, and run-input provenance that were true when the run was gathered, even if the user edits inputs or changes provider selection while the provider batch is still in flight.

Batch state is internal serialized state rather than normal output data, so submission and manual manifest/result recovery explicitly mark the owning `GH_Document` modified. This makes Grasshopper offer the close-time save instead of silently discarding the active recovery contract. Document close detaches local polling and invalidates callbacks that would mutate the closed canvas, but intentionally preserves the submission identity and manifest so the file can resume polling after it is saved and reopened. A restored active batch legitimately has no persistent outputs yet; the first post-open solve therefore keeps the restored `Processing` state instead of demoting it to `NeedsRun` before the first poll can download paid results.

The central invariant is cost safety: recovery reconstructs or completes existing paid work, but never creates replacement provider work implicitly. Missing expected ids remain unresolved, provider-failed items remain terminal, and only an explicit user run starts a new billable batch.
