# Changelog

All notable changes to this package are documented in this file.

## [1.1.54] - 2026-12-05

- Particle thumbnails now frame what actually renders instead of particle positions and sizes. The renderer probes the chosen frame, re-aims at the visible pixels and moves in to the Fill Target, backing off if the effect touches the frame edge. Sprite padding, faint smoke and stray particles no longer leave the effect small or off-center. Thin or tiny effects are probed from closer when they don't register at the first distance.
- Particle thumbnails now choose their frame by rendering the strongest candidate moments and keeping the one that shows the most, instead of relying on live particle count alone.
- Particle thumbnails lift the renderer's Max Particle Size screen clamp on the temporary preview copy, so close framing no longer shrinks large particles. The prefab itself is not changed.
- VFX Graph and particle thumbnails share one pixel measurement and framing helper. Remove the unused particle thumbnail scoring code.
- Particle thumbnails and the particle Inspector preview now render distortion and soft-particle effects correctly, even when the project's URP asset has Opaque Texture or Depth Texture turned off. Only the hidden preview camera requests the textures; the pipeline asset and project settings are not changed. Previously these effects drew dark or grey squares. On the Built-in pipeline, the preview camera now renders a depth texture so soft particles fade correctly. HDRP already provides both textures.
- The preview grid now shows through distortion and refraction effects. On a solid background it draws at the end of the opaque render queue, so it is part of the scene color those effects sample. Previews with a skybox keep the grid in the transparent queue, because the skybox would otherwise draw over it.
- Effect-only prefabs with particle systems on child objects now get particle thumbnails and the particle Inspector preview. This covers an empty root grouping several particle children, like a combined muzzle flash. The prefab may contain only particle, trail and line renderers. Prefabs that also have meshes, sprites or UI (a torch with a fire child, a character with effects) keep their previous handling. The support index format is bumped so these prefabs are checked again. The particle preview's Sub Particle Systems count now includes every system when the root has none of its own.
- Selecting a model or prefab no longer flashes Unity's built-in preview for a frame before the Preview Forge preview appears. When the Inspector rebuilds its preview pane, Unity always picks its own importer or GameObject preview first, and Preview Forge used to switch it on the next editor update. The Preview Forge preview now takes the empty slot while Unity is still setting up the pane, so it is drawn from the first frame. Model files on tabs other than Model, and animation-only files, still get Unity's preview.
- Existing thumbnails re-render once to pick up the new framing and the distortion fix.
- Cache the Preview Forge settings assets in memory instead of loading them from the AssetDatabase on every read. Project-window drawing and preview repaints read settings many times per frame. The cache refreshes when a settings asset is imported, moved or deleted.
- Cache render pipeline detection until the active pipeline asset changes or is edited, instead of creating a `SerializedObject` on every check. URP 2D detection now uses the same cached result.
- Model previews now redraw turntable spin, camera smoothing and animation playback at the Preview FPS setting instead of on every editor update. Animated previews stay registered for updates instead of unregistering and re-registering every tick. Turntable and animation speed stay in real time at low FPS settings.
- Switching a model preview back from 2D to 3D now uses the Turntable default from Prefab Preview settings instead of always turning the turntable on.
- The thumbnail memory cache no longer evicts thumbnails that are on screen. A Project window showing more thumbnails than the memory cache limit used to evict and reload them on every repaint.
- Changing a thumbnail setting that does not affect how thumbnails look (for example memory cache size or render budget) no longer clears rendered thumbnails or prefab support results. Settings that change thumbnail appearance still re-render.
- A thumbnail that failed to render now shows Unity's default icon instead of a loading spinner that never finishes.
- Grid opacity in previews is now applied per draw call with a material property block instead of changing the shared grid material.
- Skip diagnostic message building and hierarchy scans in the model preview, model importer preview and preview auto-selector unless Log Diagnostics is on. Remove the unused particle trace logger.
- Particle preview Movement Speed and Shape Size fields now apply when you press Enter or leave the field, instead of restarting the motion on every keystroke.
- Add a Preview Forge landing page in Project Settings (previously blank) with on/off switches for Inspector previews and Project window thumbnails, links to each settings page, a Log Diagnostics toggle, reset buttons, and documentation links.
- Reorganize Prefab Preview settings into General, Lighting and Viewport tabs. Each default toolbar state now sits next to the feature it controls, each light gets a collapsible card with its toggle in the header and greyed-out fields when off, and light rotation uses Yaw and Pitch sliders.
- Reorganize Prefab Thumbnail settings into Display, Framing, and Performance & Cache tabs, with tooltips on every setting and a note on the tabs whose settings re-render cached thumbnails. Cache stats now show as a readable summary next to properly sized Clear Memory and Clear Disk Cache buttons, and Generate All Thumbnails has its own card.
- Ask for confirmation before clearing the thumbnail disk cache, add Reset to Defaults to the thumbnail settings, and remember the selected settings tab across script recompiles.
- Give both settings pages consistent margins, card layout and label widths, and grey out settings instead of hiding them when a system is switched off.
- License the GitHub and Git UPM version under the MIT License. The package now includes `LICENSE.md` and declares `"license": "MIT"` in `package.json`. Asset Store purchases remain under the Unity Asset Store EULA.

## [1.1.53] - 2026-12-05

- Add VFX Graph thumbnails. Prefabs whose `VisualEffect` components have a graph asset, and `.vfx` VFX Graph assets themselves, now get Project-window thumbnails. Prefabs show the Visual Effect component badge and graph assets show the VFX Graph asset badge, so the two are easy to tell apart. Graph assets play with their default property values, draw slightly smaller in grid view so Unity's expand arrow stays visible, and keep their thumbnail off the sub-assets shown when expanded (Unity 2022.1 and newer). The custom Inspector preview stays limited to Particle System prefabs.
- Render VFX Graph thumbnails by stepping the graph frame by frame across editor updates. The scan picks the most visible moment and frames the lit pixels instead of the authored culling bounds, which are often loose or "never cull". Bulk generation queues these thumbnails instead of rendering them in the modal pass.
- Give URP thumbnail cameras the scene color and depth textures, so VFX Graph distortion and soft-particle outputs render correctly.
- Bump the support index format so prefabs earlier recorded as unsupported are checked again.
- Add EditMode coverage for VFX detection, VFX Graph asset paths, renderer and badge resolution (including the separate graph-asset badge), pixel scoring, settle and edge checks, the render job's editor-update wait, and the support index format bump.

## [1.1.52] - 2026-07-07

- Add a fast-enter-play-mode coordinator that shuts down preview hooks, session caches, generated materials, and settings subscribers cleanly during Edit-to-Play transitions so Preview Forge behaves safely when domain reload is skipped.
- Keep prefab thumbnails available during Play mode through a read-only persistent-cache path, and make the persistent thumbnail cache mandatory so previously rendered previews can be restored without new editor rendering work.
- Add mirrored EditMode coverage for preview transition guards, static event cleanup, cache shutdown behavior, and Play-mode thumbnail restoration.

## [1.1.51] - 2026-07-07

- Re-author the bundled hidden model-preview shaders with explicit Built-in, URP, and HDRP SubShader coverage so Unity's SRP material validator no longer flags the shipped preview visual modes.
- Switch the default preview skybox material to Unity's built-in cubemap skybox shader and add generated fallback material creation when preview assets are missing.

## [1.1.50] - 2026-07-03

- Assign a unique GUID to the bundled `0Harmony.dll` metadata so Unity no longer ignores Preview Forge's immutable package asset when another package ships a conflicting GUID.

## [1.1.49] - 2026-06-25

- Harden prefab thumbnail support checks by skipping prefabs with unresolved script references before renderer selection, so broken assets do not enter the thumbnail pipeline.
- Tighten UI prefab thumbnail eligibility and framing so inactive or disabled graphics no longer get force-activated or included in preview bounds.
- Add mirrored EditMode coverage for missing-script prefab probing and inactive-graphic UI prefab rejection/framing behavior.

## [1.1.48] - 2026-06-25

- Add an explicit `UnityEngine.Object` alias in the mirrored particle thumbnail renderer so the particle thumbnail path keeps a stable object-reference target when editor namespaces introduce `Object` ambiguity.

## [1.1.47] - 2026-06-25

- Add a particle thumbnail render-timeout setting so heavy VFX thumbnail attempts can abort cleanly and log a bounded warning instead of hanging editor work indefinitely.
- Simplify prefab thumbnail bulk-generation flow by removing the old modal progress window path and limiting generation to the currently enabled Project window surfaces.
- Add mirrored EditMode coverage for root-owned particle detection, enabled-surface selection, exact bulk-generation progress/detail reporting, persistent-cache modal hits, and timeout-sensitive settings tokens.

## [1.1.46] - 2026-06-25

- Restrict particle prefab thumbnail detection back to prefabs whose root object owns the driving `ParticleSystem`, instead of treating child-only particle hierarchies as particle thumbnail targets.
- Add mirrored EditMode coverage for both the supported root-particle case and the unsupported child-only particle case.

## [1.1.45] - 2026-06-24

- Update the development project build settings to use `Assets/Noodle Hammer/Preview Forge/Demo/Demo.unity` after removing the accidentally committed root `Assets/Scenes` sample scene.

## [1.1.44] - 2026-06-24

- Add a tracked `scripts/sync_upm_package.sh` workflow and update the package readmes to clarify install layout, settings-asset ownership, and safe extension guidance.
- Align UPM mirror `.meta` GUIDs with the asset-side source files so the published package metadata matches the canonical development tree more reliably.
- Remove stale sample-root metadata that is no longer needed by the current package layout.

## [1.1.43] - 2026-06-24

- Rename the shared thumbnail system files, settings asset, and supporting types from `ParticleThumbnail*` to `PrefabThumbnail*` so the codebase matches the package's broader prefab-thumbnail scope.
- Split the particle-specific thumbnail renderer and scoring logic into dedicated seams while keeping the prefab-wide service, cache, progress window, and settings flow intact.
- Refresh tests and readmes to reflect the prefab-wide naming and current editor-integration guidance.

## [1.1.42] - 2026-06-24

- Rename the persistent thumbnail cache folder to `PrefabThumbnailCache` and keep both legacy particle-cache locations as migration sources for existing installs.
- Add EditMode coverage for the current cache directory and both legacy migration paths so cache upgrades stay deterministic.
- Refresh the readmes to better explain the current thumbnail scope, editor-internal integration costs, and preview conflict troubleshooting guidance.

## [1.1.41] - 2026-06-24

- Refresh the package readmes to document the current support matrix for particle, UI, sprite, model, and imported 3D asset workflows.
- Clarify the split between custom thumbnail support and custom Inspector preview support, including current UI-prefab and mixed-content limitations.
- Update the feature overview and usage guidance so the documentation matches the current thumbnail badges, sprite preview tools, and model/importer preview behavior.

## [1.1.40] - 2026-06-24

- Add optional grid-view badges so prefab thumbnails can show particle and UI type markers in the Project window without affecting list view.
- Add a `Show Grid View Badges` project setting and keep that purely visual toggle out of the persistent thumbnail cache token so cached renders stay reusable.
- Add EditMode coverage for badge resolution, badge draw gating, and badge-toggle cache-token stability.

## [1.1.39] - 2026-06-24

- Add custom Project-window thumbnail support for supported UI prefabs, including Canvas-based and loose `RectTransform`/TMP graphic layouts.
- Generalize the thumbnail pipeline into shared prefab renderer, cache, and settings infrastructure so particle and UI thumbnail renderers can coexist safely.
- Add EditMode coverage for prefab thumbnail renderer selection, cache key separation by asset kind, and UI framing bounds, plus demo UI prefabs in the sample scene.

## [1.1.38] - 2026-06-24

- Retry built-in preview fallback patch application after unsafe editor transitions so prefab custom preview support comes back cleanly on startup and settings changes.
- Draw a neutral Preview Forge background while prefab or model custom previews are unresolved instead of bouncing through Unity's base preview path.
- Route auto-selector diagnostics through the shared diagnostics logger and disable particle trace spam to keep preview debugging focused.

## [1.1.37] - 2026-06-24

- Retry prefab and model preview auto-selection when Unity activates the preview host late, while still yielding cleanly to competing custom preview providers.
- Expand auto-selector diagnostics around host activation, property editor probing, and selection attempts to make preview conflicts easier to trace.
- Remove the extra intro zoom from particle and model prefab previews and reduce sprite orbit sensitivity for steadier default framing and controls.

## [1.1.36] - 2026-06-19

- Add Unity 6.5 (`6000.5+`) compatibility for Unity object identity APIs while keeping Unity `2022.3+` package support.
- Gate particle preview trace output behind the diagnostics setting so normal prefab selection no longer writes scrub-map debug logs to the Console.
- Harden custom preview auto-selection to recover once from Unity's delayed default-preview takeover while still yielding to real competing preview providers.
- Improve editor responsiveness and safety for thumbnail generation, settings persistence, and inspector repaint fallback behavior.
- Update particle thumbnail asset menu branding under `Assets > Preview Forge`.

## [1.1.35] - 2026-06-13

- Skip forced inspector rebuild attempts when Unity is outside a valid IMGUI event and consume that transient redraw instead of falling back into Unity's native path.
- Improve compatibility with custom material editors and `ShaderGUI` inspectors that initialize GUI styles during normal IMGUI redraw timing.

## [1.1.34] - 2026-06-07

- Move the URP and HDRP preview bridge modules under `Editor/PreviewSystem` to keep the preview pipeline package layout consolidated.
- Remove the packaged editor test payload from the release trees so the Asset Store and Git UPM distributions stay aligned.
- Refresh the demo scene instructions to match the current thumbnail and custom preview workflow.
- Update the package readme title to `Preview Forge: Thumbnails and Custom Previews for Unity` for clearer storefront and Git documentation branding.

## [1.1.33] - 2026-06-07

- Harden URP and HDRP preview light-layer bridge behavior and expand light-layer support tests for safer SRP compatibility across editor variations.
- Add demo scene materials plus new 2D, 3D, local-motion, and travel-motion showcase prefabs for clearer thumbnail and preview examples.
- Retune the local and motion particle demo prefabs to better present playback and framing behavior in the included demo content.

## [1.1.32] - 2026-05-25

- Remove custom UI prefab preview support so `RectTransform`-based prefabs fall back to Unity's native preview path.
- Replace reflection-based SRP light-layer handling with pipeline bridge registration, including package-scoped URP and HDRP bridge implementations.
- Add preview light-layer support tests and normalize text-file line endings with repository `.editorconfig`/`.gitattributes` rules.

## [1.1.31] - 2026-05-22

- In SRP preview modes, use full rendering-layer coverage for preview lights and apply URP additional light rendering/shadow layer fields via guarded reflection.
- Keep built-in pipeline behavior on default rendering-layer masks while preserving safe fallback behavior when URP reflection bindings are unavailable.

## [1.1.30] - 2026-05-22

- Propagate preview light rendering layer masks from model and particle preview sessions into `PreviewLightingSystem` so preview lights target the same rendering layers as preview content.
- Add rendering-layer-aware light setup in preview lighting application to keep lit output consistent across SRP rendering layer configurations.

## [1.1.29] - 2026-05-20

- Skip custom inspector redraw intervention during unsafe editor transitions and fall back to Unity native redraw for safety.
- Harden inspector rebuild reflection calls to classify recoverable null-target exceptions and gracefully fall back instead of propagating failures.

## [1.1.28] - 2026-05-14

- Keep particle intensity-profile analysis renderers hidden throughout setup and simulation so analysis helper objects do not leak into visible preview output.
- Track and clear analysis renderer lists alongside particle analysis state for safer teardown between preview sessions.

## [1.1.27] - 2026-05-14

- Replace fixed-frame UI preview warm-up repaints with a time-based warm-up window (3 seconds) for more consistent first-load stabilization across editor frame rates.
- Stop editor update callbacks automatically once both warm-up and camera motion settle to reduce idle preview repaint churn.

## [1.1.26] - 2026-05-14

- Add short warm-up repaint scheduling for new UI prefab preview targets so first-frame UI card previews settle consistently after setup.
- Track last UI preview target identity and reset warm-up state on cleanup to avoid stale repaint carryover between selections.

## [1.1.25] - 2026-05-14

- Normalize UI prefab `RectTransform` local Z positions to the preview UI plane before layout/render so layered UI cards stay visually consistent in custom preview.
- Remove unused flat-wire bounds mesh resources from `PreviewBoundsVisualizer` to simplify preview bounds rendering internals.

## [1.1.24] - 2026-05-14

- Fix UPM `UiPreviewChecker.shader.meta` GUID alignment so the package uses the expected shader asset mapping in `upm/src`.

## [1.1.23] - 2026-05-14

- Add dedicated UI prefab preview routing for RectTransform-based prefabs (uGUI and TMP UGUI), including model-first precedence for mixed model+UI prefabs.
- Add `UiPrefabPreviewImplementation` and `UiPrefabPreviewSession` with Canvas auto-wrapping, forced layout rebuild before render, and focused 2D camera framing/pan/zoom behavior.
- Add project setting toggle `Draw UI Prefab Custom Preview` with persisted storage support and mirrored `Assets`/`upm` integration.
- Add EditMode coverage for UI target classification and UI preview helper behavior.

## [1.1.22] - 2026-05-12

- Sync UPM `Matcap_01/02/03.png` visual mode assets to the latest package state so Git UPM consumers receive the current matcap textures.

## [1.1.21] - 2026-05-12

- Persist package settings as project assets.
- Remove startup preview diagnostics.
- Defer particle preview intensity profiling.
- Harden inspector redraw preview patch behavior.
- Additional minor preview and thumbnail maintenance updates.

## [1.1.20] - 2026-05-12

- Suspend thumbnail rendering queue work and persistent-cache fetch paths during unsafe editor transition windows (compile/update/playmode switching) to reduce transition-time churn.
- Clear particle systems before assigning deterministic random seeds in particle preview and thumbnail rendering sessions for safer seed resets.

## [1.1.19] - 2026-05-08

- Document the current URP limitation where particle shaders that require the camera opaque texture may render pink in thumbnails and prefab previews.

## [1.1.18] - 2026-05-07

- Add `PreviewEditorTransitionGuard` and gate preview auto-select, inspector repaint, and Harmony preview suppression logic during unsafe compile/update/playmode transitions.
- Harden preview target suppression and property-editor inspection checks to avoid fallback mis-targeting and transition-time reflection failures.
- Add `PreviewHookSafetyTests` coverage for transition guard behavior and preview target-gate fallback rules.

## [1.1.17] - 2026-05-06

- Support clean single-root installs for both Asset Store and Git UPM distributions by resolving bundled preview assets from either `Assets/ParticleThumbnail&Preview` or `Packages/com.fardinhaque.particle-thumbnail-preview`.
- Remove install-time dependency on creating `Assets/ParticleThumbnail&Preview` for preview skybox resources and keep packaged default assets preauthored.
- Prevent preview settings reads from auto-writing project settings while keeping explicit Project Settings edits and resets persisted normally.
- Document the dual-channel distribution workflow and add install-layout coverage tests.

## [1.1.16] - 2026-05-05

- Expand multi-selection guarding in both prefab and model importer preview editors by checking `Selection.count` and editor `targets` count before resolving custom preview ownership.
- Improve preview resolve diagnostics by logging both selection and target counts when multi-selection fallback is applied.
- Update project-level preview/thumbnail settings in this repository to start disabled by default (`ParticlePreviewSettings.active/modelPreviewActive/modelImporterPreviewActive` and `ParticleThumbnailSettings.enabled`).

## [1.1.15] - 2026-05-05

- Guard prefab custom preview resolution against multi-selection states by early-cleaning active preview implementations when `Selection.count != 1`.
- Keep mirrored `Assets` and `upm` `PrefabPreviewEditor` behavior synchronized.

## [1.1.14] - 2026-05-05

- Remove forced hierarchy activation during model preview root instantiation to preserve prefab active-state intent inside preview sessions.
- Keep mirrored `Assets` and `upm` preview session logic synchronized.

## [1.1.13] - 2026-05-04

- Replace in-session collider overlay drawing with a dedicated `ModelColliderOverlayRenderer` for cleaner model preview overlay architecture.
- Improve thumbnail generation queue handling and cache flow behavior in `ParticleThumbnailService` to reduce redundant work and improve responsiveness.
- Tighten thumbnail render size limits in `ParticleThumbnailSettings` for better default performance and memory balance.
- Keep mirrored `Assets` and `upm` implementations synchronized.

## [1.1.11] - 2026-05-04

- Refine model importer preview toolbar behavior by removing the collider toggle in importer contexts and keeping model prefab contexts unchanged.
- Improve model preview toolbar wiring to use configuration-driven control indexing for safer toggle composition and reuse.
- Include mirrored preview pipeline updates across model/particle preview sessions, thumbnail rendering, and compatibility utilities in both `Assets` and `upm`.

## [1.1.10] - 2026-05-04

- Promote current Project Settings preview values to code defaults (`Orbit Smoothing`, `Pan Smoothing`, shared grid alpha, and shared grid fade start scale/padding) so new projects start with the same tuned baseline.
- Keep mirrored `Assets` and `upm` preview settings/code synchronized for consistent package behavior.

## [1.1.9] - 2026-05-04

- Add configurable shared-grid fade start controls (`Scale` and `Padding`) to particle preview settings.
- Route model preview adaptive grid sizing through the new shared-grid fade start settings instead of hardcoded constants.
- Keep mirrored `Assets`/`upm` preview settings and model preview session logic synchronized.

## [1.1.8] - 2026-05-04

- Add adaptive model preview grid sizing based on framed bounds so large prefabs keep useful grid coverage.
- Increase maximum shared grid half size from `50` to `200` to support broader model scales without clipping the preview grid.
- Keep mirrored `Assets` and `upm` preview session/settings changes synchronized.

## [1.1.7] - 2026-05-03

- Update all package/documentation Git URLs to the canonical repository location `Particle-Thumbnail-And-Preview` to avoid redirect-dependent UPM resolution.
- Keep Git UPM install path at `?path=upm/src` with the new canonical repository URL.

## [1.1.6] - 2026-05-03

- Move the UPM package root from `upm/com.fardinhaque.particle-thumbnail-preview` to `upm/src` to simplify Git URL installation paths.
- Update Git UPM install/documentation URLs to `?path=upm/src` for consistent package resolution across projects.
- Update package/documentation metadata and sync tooling to use the new `upm/src` package root.
- Add AGENTS policy requirements to keep UPM path, changelog, package version, and Assets/UPM sync checks aligned before push.

## [1.1.5] - 2026-05-03

- Add model importer preview support and selection flow improvements for model assets.
- Guard preview GUI style initialization so named styles are only bound during active IMGUI events.
- Consolidate preview API naming from particle-prefixed types to generic prefab preview types across mirrored `Assets` and `upm` code.
- Refine model importer auto-selection to respect active model-tab state in importer inspectors.

## [1.1.4] - 2026-05-03

- Harden preview hook safety by adding a bounded Harmony retry budget to prevent unbounded delayed retry scheduling in incompatible editor states.
- Reduce model importer auto-selection update churn so rearm monitoring only stays subscribed while pending work exists.
- Remove stale preview asset fallback roots and keep preview asset loading scoped to current package paths.
- Add actionable compatibility diagnostics to Harmony patch warnings so third-party preview/inspector integration issues are easier to resolve.
- Restore missing editor test assembly/files for preview mode, target classification, and SRP environment behavior checks.
- Document supported Unity baseline (`2021.3+`), SRP coverage, integration notes, and extension guidance.

## [1.1.3] - 2026-05-03

- Remove the `Buildbox` toolbar color preset from preview theme options.
- Add fallback handling for legacy stored toolbar preset values that are no longer defined.
- Sync preview default settings with current project settings for toolbar preset (`Cobalt`), model skybox default (`enabled`), and model ambient light color.

## [1.1.2] - 2026-05-03

- Sync preview default constants with current Project Settings values (toolbar height, shared grid alpha, ambient light, sun intensity, rim intensity).
- Keep mirrored `Assets` and `upm` preview settings/code paths synchronized for matching package behavior.
- Preserve existing particle preview camera pivot initialization behavior in mirrored preview session code.

## [1.1.1] - 2026-05-03

- Fix missing `.meta` for `PreviewAssets/VisualModes` in the UPM package to prevent immutable-folder asset ignore warnings.

## [1.1.0] - 2026-05-03

- Add unified prefab preview routing for particle prefabs and mesh/skinned model prefabs.
- Add model prefab preview with auto-framing, orbit/pan/zoom controls, and shared toolbar behavior.
- Add model preview mode controls with `Auto`, forced `2D`, and forced `3D`, plus project settings (`Enable Model Preview`, `Mode Override`).
- Add EditMode test coverage for preview target classification and preview mode resolution helpers.
- Improve model preview defaults for grid, lighting, and skybox handling across preview contexts.
- Refactor preview asset and toolbar icon loading to keep project and UPM package paths synchronized.
- Fix model preview grid pan anchoring and roll back the broader 2D prefab preview pipeline path to preserve stable behavior.

## [1.0.3] - 2026-05-02

- Stop preview auto-selection from re-running on `projectChanged` refreshes triggered by prefab save and import work.
- Remove the forced internal previewable rebuild path to keep prefab Inspector edits from briefly dropping selection and surfacing third-party shader parsing popups.

## [1.0.2] - 2026-05-02

- Fix prefab Inspector edits briefly clearing the selected prefab and flashing the save prompt when the custom particle preview auto-select refreshes.
- Keep preview auto-selection stable for the same prefab across transient inspector/project refreshes.

## [1.0.1] - 2026-04-26

- Improve README content and UPM install guidance, including updated showcase media.
- Add VFX Graph thumbnail limitation documentation.
- Document scoped Harmony preview hook compatibility.
- Fix UPM immutable package warnings by including missing meta files.
- Remove leftover legacy ImprovedAssetTools project settings from the package.
- Apply early Unity 2022 editor-flow performance tuning.

## [1.0.0] - 2026-04-26

- Initial release of Particle Thumbnail & Preview.
- Added particle prefab thumbnail rendering in Project grid/list views.
- Added memory and persistent cache flow with invalidation on prefab changes.
- Added custom particle prefab Inspector preview with playback controls and timeline scrubbing.
- Added project-scoped settings providers for thumbnail and preview systems.
- Added Git UPM package structure and sync workflow.
