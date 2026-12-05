<div align="center">

<h1>Preview Forge</h1>

**Real Project-window thumbnails and better Inspector previews for particle, VFX Graph, UI and 3D prefabs in Unity.**

[![Unity 2022.3+](https://img.shields.io/badge/Unity-2022.3%2B-black?style=flat-square&logo=unity)](#compatibility)
[![Pipelines](https://img.shields.io/badge/Pipelines-Built--in%20%7C%20URP%20%7C%20HDRP-6f42c1?style=flat-square)](#compatibility)
[![Editor only](https://img.shields.io/badge/Editor--only-no%20runtime%20cost-555?style=flat-square)](#how-it-works)
[![Git UPM](https://img.shields.io/badge/Install-Git%20UPM-2ea44f?style=flat-square)](#installation)
[![Asset Store](https://img.shields.io/badge/Unity-Asset%20Store-222c37?style=flat-square&logo=unity&logoColor=white)](https://assetstore.unity.com/packages/slug/370342)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue?style=flat-square)](#license)

<img src=".github/readme-media/hero-before-after.gif" alt="A Project window of effect prefabs showing Unity's blank default previews, then real Preview Forge thumbnails for every prefab" width="820" />

</div>

Unity shows most effect and UI prefabs as a blank square or the same blue cube, and its Inspector preview doesn't help much with particles or models. Preview Forge renders real thumbnails for those prefabs in the Project window and replaces the Inspector preview with one you can play, scrub, light and inspect.

## Installation

### Git URL (Unity Package Manager)

1. Open **Window → Package Manager**.
2. Click **+** and choose **Add package from git URL…**
3. Paste:

```text
https://github.com/FardinHaque70/Preview-Forge.git?path=upm/src#main
```

Or add it to `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.noodlehammer.preview-forge": "https://github.com/FardinHaque70/Preview-Forge.git?path=upm/src#main"
  }
}
```

> [!TIP]
> `#main` always installs the latest code. To keep every machine on the same version, replace `main` with a commit hash.

### Unity Asset Store

Get it from the [Asset Store](https://assetstore.unity.com/packages/slug/370342), then import it from **Package Manager → My Assets**. It installs to `Assets/Noodle Hammer/Preview Forge`.

> [!NOTE]
> Restart the Unity Editor once after the first install so the Inspector preview hooks start cleanly.

## Getting Started

1. **Browse the Project window.** Particle, VFX Graph and supported UI prefabs render their thumbnails the first time they appear. A small badge shows which kind each one is.
2. **Select a prefab or 3D model file.** The Inspector preview now has a toolbar: play and scrub particles, orbit, pan and zoom models, and switch on the grid, bounds, stats, skybox or a visual mode.
3. **Adjust settings** in **Edit → Project Settings → Preview Forge**. You can turn each system on or off, choose which asset types use the custom preview, tune lighting and the grid, and manage the thumbnail cache.

<p align="center">
  <img src=".github/readme-media/project-settings.png" alt="Preview Forge page in Unity Project Settings" width="760" />
</p>

## Features

### Project Window Thumbnails

<p align="center">
  <img src=".github/readme-media/thumbnail-library.webp" alt="Scrolling through a library of 109 effect prefabs as each row of thumbnails renders in, with particle and VFX Graph badges" width="760" />
</p>

- **Particle prefabs:** the scan picks a representative moment of the effect, and framing accounts for effects that move as they emit.
- **VFX Graph:** prefabs with a `VisualEffect` component and `.vfx` assets themselves.
- **UI prefabs:** `Canvas`-based and loose `RectTransform` prefabs built with Unity UI `Graphic` components or `TextMeshProUGUI`.
- **Type badges** so particle, VFX and UI thumbnails are easy to tell apart. These can be turned off.
- **Disk cache:** thumbnails survive editor restarts and still show in Play mode. You can also generate every thumbnail up front.

### Inspector Previews

<table width="100%">
  <tr>
    <td align="center" width="50%">
      <img src=".github/readme-media/particle-inspector.gif" alt="Particle prefabs playing in the Inspector preview with timeline and stats" width="100%" />
    </td>
    <td align="center" width="50%">
      <img src=".github/readme-media/model-visual-modes.gif" alt="Model prefab on a turntable in the Inspector preview, switching between Lit, Normals, UV Checker, Matcap and Overdraw" width="100%" />
    </td>
  </tr>
  <tr>
    <td align="center"><sub>Particle playback, timeline and stats</sub></td>
    <td align="center"><sub>Model turntable and visual modes</sub></td>
  </tr>
</table>

- **Particle prefabs:** play, pause and scrub the timeline, with motion-aware inspection.
- **Mesh and skinned mesh prefabs, plus FBX, Blend and other 3D model files:** sun, key, fill and rim lights, skybox, smooth orbit, pan and zoom, and auto-framing.
- **Sprite prefabs:** framing, bounds, collider and grid overlays.
- **Visual modes:** Normal, UV, Vertex Color, Matcap and Overdraw.
- **Stats:** triangle and material counts.

## Compatibility

| | |
|---|---|
| **Unity** | 2022.3 LTS and newer. Tested on 2022.3, Unity 6.3 and Unity 6.6. |
| **Render pipelines** | Built-in, URP and HDRP |
| **Platforms** | Editor only. Nothing is added to player builds. |
| **Other tools** | Designed to coexist with Odin Inspector and custom `CustomPreview` editors. |

## How It Works

Preview Forge stays editor-only and avoids per-frame work when nothing is visible, but it does rely on editor internals:

- Unity has no public API for replacing Project-window thumbnails, so Unity's default icon still draws underneath and Preview Forge draws its thumbnail on top.
- Unity has no public API for replacing a prefab's Inspector preview either, so Preview Forge takes it over with a narrowly scoped [Harmony](https://github.com/pardeike/Harmony) patch. Nothing is patched at runtime or in builds.

Because of this, a future Unity version that changes how thumbnails or previews work may need a Preview Forge update.

## FAQ

<details>
<summary><b>Another tool's preview disappeared, or Preview Forge's preview doesn't show.</b></summary>

Two tools are trying to own the same Inspector preview. To confirm, turn off **Inspector Previews** in **Project Settings → Preview Forge**, then reselect the prefab. Keep only one preview tool enabled for that asset type. You can switch off individual types under **Prefab Preview → General**. The Console also logs a message that names the tool that took over. If the problem persists with no other preview tool installed, please [open an issue](https://github.com/FardinHaque70/Preview-Forge/issues).
</details>

<details>
<summary><b>Where are thumbnails and settings stored?</b></summary>

- Thumbnails are cached in `Library/Noodle Hammer/Preview Forge/PrefabThumbnailCache`, which is per machine and safe to delete. Clear it from **Prefab Thumbnails → Performance & Cache**.
- Settings are saved in `Assets/Noodle Hammer/Preview Forge/Settings`. Commit them to share one setup with your team.
</details>

<details>
<summary><b>Does it slow down the editor?</b></summary>

Thumbnails render in small batches within a per-update time budget, and Inspector previews only redraw while they are visible. Both are adjustable in Project Settings. Large projects can generate every thumbnail once up front so browsing stays smooth.
</details>

<details>
<summary><b>How do I uninstall it?</b></summary>

Remove the package in the Package Manager, or delete `Assets/Noodle Hammer/Preview Forge` for an Asset Store install. Unity's default thumbnails and previews return right away.
</details>

## Known Limitations

- UI prefabs get thumbnails only. The Inspector keeps Unity's default preview for them.
- VFX Graph prefabs and `.vfx` assets get thumbnails only. VFX Graph only simulates while the Unity Editor is the focused app, so those thumbnails wait for focus, and each graph's first render takes a moment longer.
- UI prefabs that also contain `MeshRenderer`, `SkinnedMeshRenderer` or `SpriteRenderer` content don't use the UI thumbnail renderer.
- Particle previews are used for prefabs whose root object holds the main `ParticleSystem`.
- In URP, Particle System shaders that sample the camera opaque texture can render pink in thumbnails and previews.

## Support Development

The free GitHub version and the paid [Asset Store version](https://assetstore.unity.com/packages/slug/370342) contain exactly the same tools. If Preview Forge saves you time, buying it on the Asset Store is the best way to support ongoing development. Thank you!

- [Changelog](upm/src/CHANGELOG.md)
- [Report a bug or request a feature](https://github.com/FardinHaque70/Preview-Forge/issues)
- [Third-party notices](upm/src/THIRD_PARTY_NOTICES.md)

## License

The GitHub version of Preview Forge is released under the [MIT License](LICENSE). Asset Store purchases are covered by the [Unity Asset Store EULA](https://unity.com/legal/as-terms). Preview Forge includes [Harmony](https://github.com/pardeike/Harmony), also MIT licensed. See the [third-party notices](upm/src/THIRD_PARTY_NOTICES.md).

Forks are welcome. Please use your own name for them: the license doesn't grant use of the "Preview Forge" or "Noodle Hammer" names.
