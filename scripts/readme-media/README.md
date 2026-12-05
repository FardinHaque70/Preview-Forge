# README media

How to record and encode the GIFs in `.github/readme-media/`.

## Tools

```bash
brew install ffmpeg gifski webp
```

Python 3 with Pillow (`pip3 install pillow`) is needed for captions.

## Shot list

| File | Preset | Length | Content | Caption idea |
|---|---|---|---|---|
| `hero-before-after.gif` | `hero` | 8–10 s + 1.5 s hold | Project window full of blue cubes → enable Preview Forge → thumbnails fill in across the grid → hold on the full grid. | "No more blue cubes" |
| `particle-inspector.gif` | `feature` | 6–8 s | Select a particle prefab, play, scrub the timeline, show stats. | "Play and scrub particles" |
| `model-visual-modes.gif` | `feature` | 8–10 s | Orbit a model, step through Normal → UV → Vertex Color → Matcap → Overdraw, then toggle lights/skybox. | "Inspect any model" |
| `vfx-ui-badges.gif` | `feature` | 6–8 s | Mixed folder of VFX Graph, UI and particle prefabs with type badges. | "Particles, VFX Graph and UI" |
| `zero-setup.gif` (optional) | `feature` | 6–8 s | Add the Git URL in Package Manager → thumbnails appear. | "Install and go" |

## Capture checklist

**Before recording**
- [ ] Demo assets are your own or licensed for use in marketing (check the publisher's terms for any paid pack).
- [ ] Clean project: only the windows the shot needs, dark theme, same layout for every clip.
- [ ] Project window in grid view at a large icon size; readable prefab names (`Fireball_Blue`, not `FX_v3_final2`).
- [ ] Hero folder has a varied mix of colours and shapes with strong contrast against the dark background.
- [ ] Thumbnail cache cleared before the hero take, so the fill-in happens on camera (Project Settings → Preview Forge → Prefab Thumbnails → Performance & Cache). For the "before" shot, switch the thumbnail system off first.
- [ ] Hide the macOS menu bar clock, notifications and anything personal on screen (Do Not Disturb on).
- [ ] Unity Console clear, no warnings or error icons visible.

**While recording**
- [ ] Fixed 16:9 region, the same for every take (for example 1600×900), at 60 fps. Use CleanShot X, OBS or ⌘⇧5; Unity Recorder can't capture editor windows.
- [ ] Start and end each take on a still frame of about 1 s, so the loop point is clean.
- [ ] Move the cursor slowly and in straight lines; pause about 0.5 s before each click; park it out of the way when not in use.
- [ ] One idea per take. Rehearse, then record 2–3 takes and keep the best.

**After recording**
- [ ] Check size, duration and fps with `--info`, then pick `--start`/`--end` and `--crop`.
- [ ] Encode with the preset for the shot, using `--webp` to compare.
- [ ] Watch the result at 100% size: text readable, no colour banding on glows, loop not jarring.
- [ ] Hero 8 MB or less, every other GIF 5 MB or less (the script exits with code 2 when over budget).

## Encoding

```bash
# Inspect a recording
python3 scripts/readme-media/make_gif.py ~/Desktop/hero.mov --info

# Hero: trim, crop, caption, hold the last frame, also write a WebP to compare
python3 scripts/readme-media/make_gif.py ~/Desktop/hero.mov \
  -o .github/readme-media/hero-before-after.gif \
  --preset hero --start 1.2 --end 10.5 --crop 1600:900:0:0 \
  --caption "No more blue cubes" --hold 1.5 --webp

# Feature clip with the caption at the bottom
python3 scripts/readme-media/make_gif.py ~/Desktop/modes.mov \
  -o .github/readme-media/model-visual-modes.gif \
  --preset feature --start 0.5 --duration 8 --caption "Inspect any model" --caption-pos bottom
```

| Option | Meaning |
|---|---|
| `--preset hero\|feature` | `hero`: 1100 px, 20 fps, 8 MB budget. `feature`: 800 px, 18 fps, 5 MB budget. |
| `--start`, `--end` / `--duration` | Trim, in seconds. |
| `--crop W:H:X:Y` | Crop in source pixels before scaling. |
| `--width`, `--fps`, `--quality`, `--max-mb` | Override the preset. |
| `--caption`, `--caption-pos top\|bottom` | Pill caption drawn on every frame. Keep it to 3–5 words. |
| `--hold N` | Freeze the last frame for N seconds. |
| `--webp`, `--webp-quality` | Also write an animated `.webp` next to the GIF. |

If a GIF is over budget, the script lowers gifski quality in steps of 10 down to 50. If it still doesn't fit, shorten the clip or lower `--width` or `--fps`.

GitHub renders animated WebP in `<img>` tags and it's usually several times smaller. Compare both in a browser before choosing one.
