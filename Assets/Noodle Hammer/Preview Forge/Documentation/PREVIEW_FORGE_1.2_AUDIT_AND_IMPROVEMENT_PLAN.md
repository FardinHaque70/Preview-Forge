# Preview Forge 1.2 Audit and Improvement Plan

## Purpose

This document is the implementation plan for the 1.2 branch. The goal is a professional editor extension that is quiet on a user's machine, responsive in large projects, compatible across the supported Unity versions and render pipelines, and safe to use alongside other editor tooling.

The plan preserves the current product experience: previews appear in Unity's normal Inspector preview area, and unsupported objects remain blank. A separate preview window is not part of this plan.

## Current architecture

The package has four interacting layers:

1. `PrefabPreviewEditor` and `ModelImporterPreviewEditor` implement Unity's `ObjectPreview` entry points.
2. `CustomPreviewAutoSelector`, `PrefabPreviewTargetGate`, and `PreviewHarmonyPatcher` arbitrate which preview Unity displays.
3. Particle, model, and sprite sessions own preview scenes, cameras, materials, simulation, overlays, and interaction.
4. `PrefabThumbnailService` owns Project-window hooks, support detection, queues, memory caching, disk caching, and bulk generation.

The package is editor-only and has a useful assembly split for core, URP, HDRP, and tests. The Asset Store tree and `upm/src` tree are mirrored and must remain identical for package code and package documentation.

## Findings and risks

### Preview ownership and compatibility

- Unity's public `ObjectPreview` API is the correct extension point for the desired Inspector experience.
- Unity does not expose a stable public API to force one preview provider to win when several providers are available.
- The Harmony patch suppresses `GameObjectInspector.HasPreviewGUI` for supported targets. Removing it without another ownership strategy would risk returning to Unity's blank/default preview selection behavior.
- The auto-selector accesses private `PropertyEditor` state and selection methods through reflection. This is the most version-sensitive part of the package.
- Compatibility logic is spread across selector, gate, editor hosts, and render compatibility helpers rather than being represented by one explicit capability model.

### Lifecycle and editor safety

- There are many static event subscriptions, delayed calls, update callbacks, generated materials, preview roots, render textures, and cached editors.
- The fast-enter-play-mode coordinator is a strong foundation, but every subsystem must remain idempotent when initialized, shut down, and initialized again without a domain reload.
- A swallowed exception in a preview or cache path can leave the Project window blank or leave a resource alive without explaining the recovery path.
- User-facing warnings must represent actionable, expected states only. Unsupported assets, cache misses, and unavailable optional integrations should remain silent.

### Performance

- Project-window callbacks can run for many visible assets. Support checks and asset loads must remain bounded and should never perform expensive rendering synchronously from `projectWindowItemOnGUI`.
- Thumbnail generation is already budgeted, but queue ownership, cache lookup, invalidation, and repaint scheduling are coupled in `PrefabThumbnailService`.
- Preview sessions perform substantial hierarchy scans and renderer/material setup. Repeated target changes and repaint events need explicit reuse boundaries.
- Persistent cache IO is useful for play mode and restart recovery, but corruption, permission failures, and migration failures currently have limited observability.

### Maintainability

- `ModelPrefabPreviewSession` (~2,000 lines), `ParticlePrefabPreviewSession` (~1,500 lines), `PrefabThumbnailService` (~1,600 lines), and `CustomPreviewAutoSelector` (~1,100 lines) each contain multiple responsibilities.
- Large classes make lifecycle ownership unclear and make behavior-preserving changes harder to review.
- Current tests are primarily EditMode logic tests. They do not fully prove actual Inspector preview selection, SRP rendering, or resource cleanup after repeated UI transitions.

### Configuration and release

- Persistent thumbnail caching is intentionally mandatory. The obsolete cache toggle should be removed from the serialized settings, settings UI, settings token, migration code, and documentation.
- Package metadata currently states Unity 2022.3 while the 1.2 support decision still needs to be made explicitly for Unity 2021.x.
- Package version, changelog, Asset Store mirror, UPM mirror, install links, and synchronization checks must be updated as one release unit.

## Design decisions for 1.2

1. Keep the normal Unity Inspector preview area and blank behavior for unsupported targets.
2. Keep Harmony in the default integration path unless a tested replacement can provide equivalent preview ownership. It is a compatibility mechanism, not a user-facing option.
3. Encapsulate all private Unity API access behind a versioned `PreviewHostCompatibility` adapter.
4. Treat warnings and errors as product behavior: log only actionable failures, throttle repeated messages, and recover to blank/default preview where possible.
5. Keep rendering and simulation off the Project-window GUI callback; use bounded deferred work.
6. Prefer incremental extraction with unchanged public behavior over a rewrite.
7. Maintain both source mirrors from one canonical tree and verify them automatically.

## Implementation phases

### Phase 0: baseline and safety inventory

- Record supported Unity versions and Built-in, URP, and HDRP expectations.
- Inventory every static event, update callback, delayed call, generated Unity object, reflection lookup, Harmony patch, and persistent file operation.
- Add a small internal diagnostics state model without increasing normal Console noise.
- Do not change behavior in this phase.

**Gate:** clean static checks, no working-tree drift outside the audit changes, and a written lifecycle inventory.

### Phase 1: compatibility boundary

- Create one adapter for previewable discovery, inspected-object access, preview list access, selected-preview read/write, and host repaint.
- Cache capability results per editor session and expose a structured unavailable reason.
- Keep Harmony patch application and unpatching behind the same boundary.
- Keep the existing selector retry policy initially; move it behind the adapter before simplifying it.

**Gate:** adapter capability tests and verified fallback behavior on the current Unity editor.

### Phase 2: mandatory cache cleanup

- Remove `enablePersistentCache` from settings storage and UI.
- Make persistent cache use unconditional in the thumbnail service.
- Preserve existing cache migration and invalidate behavior.
- Add corruption-safe replacement and throttled actionable diagnostics for disk failures.

**Gate:** settings migration check, cache key stability check, and no stale serialized field references in source or YAML.

### Phase 3: lifecycle and logging hardening

- Give each subsystem one idempotent initialize/shutdown owner.
- Centralize callback registration and deregistration with ownership tokens.
- Ensure cleanup covers preview roots, render textures, temporary meshes, materials, cached editors, and delayed calls.
- Classify logs into silent expected state, one-time actionable warning, and error requiring recovery.

**Gate:** repeated selection changes, Inspector close/reopen, assembly reload, play-mode transition with domain reload disabled, and settings toggle without leaked callbacks.

### Phase 4: responsibility extraction

- Extract model camera/input, lighting, visual modes, overlays, animation, and session persistence from `ModelPrefabPreviewSession`.
- Extract particle simulation, analysis/framing, camera, and toolbar state from `ParticlePrefabPreviewSession`.
- Split thumbnail support indexing, cache storage, scheduler, and Project-window drawing from `PrefabThumbnailService`.
- Keep existing types as facades where necessary to limit serialized/API risk.

**Gate:** behavior comparison against the pre-extraction branch and focused EditMode tests for each extracted service.

### Phase 5: bounded performance improvements

- Measure support lookup, render, persistent load, and repaint costs separately.
- Keep per-update budgets configurable internally with safe clamps.
- Batch postprocessor invalidation and coalesce Project-window repaints.
- Reuse preview scene resources when the target and rendering configuration have not changed.
- Avoid synchronous asset/hierarchy work inside GUI callbacks whenever a deferred path is possible.

**Gate:** large-project profiling run with no sustained update-loop work when idle and no noticeable repaint storm during imports.

### Phase 6: release contract

- Set the actual Unity minimum in `package.json`, README files, changelog, and compatibility guards.
- Synchronize `Assets/Noodle Hammer/Preview Forge` and `upm/src/Noodle Hammer/Preview Forge`.
- Add a CI or local release script that fails on mirror differences, version mismatch, stale install URLs, or missing package files.
- Update the 1.2 changelog with user-visible behavior and known limitations.

**Gate:** mirror check, `git diff --check`, package metadata inspection, and Unity import/compile validation.

## Validation strategy

Validation should be staged and cheap:

- Static: `rg` audits, mirror comparison, stale-field search, `git diff --check`, and assembly/package inspection.
- EditMode: classification, cache, compatibility adapter, lifecycle idempotence, and settings migration tests.
- Unity editor smoke checks: particle preview selection, unsupported blank preview, model/sprite previews, thumbnail generation, import invalidation, and play-mode cache restoration.
- Manual compatibility matrix: agreed Unity versions across Built-in, URP, and HDRP. Record Console output and editor responsiveness separately from functional results.

No phase is complete if it introduces avoidable Console errors or warnings, leaves callbacks/resources registered after shutdown, or requires users to open a separate preview window for the normal workflow.

## Explicit non-goals

- No replacement custom preview window.
- No runtime/player build dependency.
- No automatic activation of unsupported or inactive prefab content merely to obtain a thumbnail.
- No broad rewrite before the compatibility and lifecycle boundaries are understood.

