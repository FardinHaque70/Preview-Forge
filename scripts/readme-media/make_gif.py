#!/usr/bin/env python3
"""Turn a raw screen recording into a README-ready GIF (and optionally WebP).

Pipeline: ffmpeg (trim, crop, fps, scale, caption overlay, end hold) -> PNG frames
-> gifski (high-quality GIF), retrying at lower quality until the size budget fits.
Optionally also writes an animated WebP with img2webp for comparison.

Requires: ffmpeg, gifski, img2webp (brew install ffmpeg gifski webp), Pillow.

Examples:
  # Inspect a recording (size, duration, fps) before picking a crop
  python3 scripts/readme-media/make_gif.py take.mov --info

  # Hero clip: 9 s from 2.5 s in, cropped, captioned, hold the last frame 1.5 s
  python3 scripts/readme-media/make_gif.py take.mov -o .github/readme-media/hero-before-after.gif \
      --preset hero --start 2.5 --duration 9 --crop 1600:900:160:90 \
      --caption "No more blue cubes" --hold 1.5 --webp

  # Feature clip with the default feature preset
  python3 scripts/readme-media/make_gif.py modes.mov -o .github/readme-media/model-visual-modes.gif \
      --preset feature --start 1 --end 9
"""

from __future__ import annotations

import argparse
import json
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

PRESETS = {
    # width px, fps, gifski quality, size budget MB
    "hero": {"width": 1100, "fps": 20, "quality": 90, "max_mb": 8.0},
    "feature": {"width": 800, "fps": 18, "quality": 90, "max_mb": 5.0},
}
MIN_QUALITY = 50
QUALITY_STEP = 10

CAPTION_FONTS = [
    ("/System/Library/Fonts/Helvetica.ttc", 1),  # Helvetica Bold
    ("/System/Library/Fonts/Supplemental/Arial Bold.ttf", 0),
]


def fail(msg: str) -> None:
    print(f"error: {msg}", file=sys.stderr)
    sys.exit(1)


def require_tools(names: list[str]) -> None:
    missing = [n for n in names if shutil.which(n) is None]
    if missing:
        fail(f"missing tools: {', '.join(missing)} (brew install ffmpeg gifski webp)")


def probe(path: Path) -> dict:
    out = subprocess.run(
        ["ffprobe", "-v", "error", "-select_streams", "v:0",
         "-show_entries", "stream=width,height,r_frame_rate:format=duration",
         "-of", "json", str(path)],
        check=True, capture_output=True, text=True,
    ).stdout
    data = json.loads(out)
    stream = data["streams"][0]
    num, den = stream["r_frame_rate"].split("/")
    return {
        "width": stream["width"],
        "height": stream["height"],
        "fps": round(int(num) / int(den), 2) if int(den) else 0,
        "duration": float(data["format"]["duration"]),
    }


def make_caption(text: str, width: int, path: Path) -> int:
    """Render a centered pill caption as a transparent PNG. Returns its height."""
    from PIL import Image, ImageDraw, ImageFont

    font_size = max(14, round(width * 0.026))
    font = None
    for font_path, index in CAPTION_FONTS:
        if Path(font_path).exists():
            font = ImageFont.truetype(font_path, font_size, index=index)
            break
    if font is None:
        font = ImageFont.load_default(font_size)

    probe_draw = ImageDraw.Draw(Image.new("RGBA", (1, 1)))
    left, top, right, bottom = probe_draw.textbbox((0, 0), text, font=font)
    text_w, text_h = right - left, bottom - top
    pad_x, pad_y = round(font_size * 0.9), round(font_size * 0.5)
    pill_w, pill_h = text_w + pad_x * 2, text_h + pad_y * 2
    if pill_w > width:
        fail(f"caption is too wide for a {width}px GIF; shorten it")

    img = Image.new("RGBA", (width, pill_h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    x0 = (width - pill_w) // 2
    draw.rounded_rectangle(
        (x0, 0, x0 + pill_w - 1, pill_h - 1),
        radius=pill_h // 2,
        fill=(13, 17, 23, 215),
        outline=(255, 255, 255, 40),
        width=1,
    )
    draw.text((x0 + pad_x - left, pad_y - top), text, font=font, fill=(255, 255, 255, 255))
    img.save(path)
    return pill_h


def extract_frames(args, frames_dir: Path, captions: list[tuple[float, Path]]) -> list[Path]:
    cmd = ["ffmpeg", "-hide_banner", "-loglevel", "error", "-y"]
    if args.start:
        cmd += ["-ss", str(args.start)]
    if args.duration:
        cmd += ["-t", str(args.duration)]
    elif args.end is not None:
        cmd += ["-t", str(args.end - (args.start or 0))]
    cmd += ["-i", str(args.input)]

    chain = []
    if args.crop:
        chain.append(f"crop={args.crop}")
    chain.append(f"fps={args.fps}")
    chain.append(f"scale={args.width}:-2:flags=lanczos")
    video = "[0:v]" + ",".join(chain)

    if captions:
        # Each caption shows from its start time until the next one starts.
        y = f"{args.caption_margin}" if args.caption_pos == "top" \
            else f"main_h-overlay_h-{args.caption_margin}"
        label = "base"
        video += f"[{label}]"
        for i, (start, png) in enumerate(captions):
            cmd += ["-i", str(png)]
            end = captions[i + 1][0] if i + 1 < len(captions) else None
            enable = f"gte(t,{start})" if end is None else f"between(t,{start},{end - 0.001})"
            nxt = f"c{i}"
            video += f";[{label}][{i + 1}:v]overlay=0:{y}:enable='{enable}'"
            if i + 1 < len(captions):
                video += f"[{nxt}]"
                label = nxt
    if args.hold > 0:
        video += f",tpad=stop_mode=clone:stop_duration={args.hold}"
    video += "[out]"

    cmd += ["-filter_complex", video, "-map", "[out]", str(frames_dir / "f%05d.png")]
    subprocess.run(cmd, check=True)
    frames = sorted(frames_dir.glob("f*.png"))
    if not frames:
        fail("ffmpeg produced no frames; check --start/--end against the clip length")
    return frames


def encode_gif(frames: list[Path], out: Path, fps: int, quality: int) -> float:
    subprocess.run(
        ["gifski", "--quiet", "--fps", str(fps), "--quality", str(quality),
         "-o", str(out), *map(str, frames)],
        check=True,
    )
    return out.stat().st_size / 1_000_000


def encode_webp(frames: list[Path], out: Path, fps: int, quality: int) -> float:
    delay = round(1000 / fps)
    subprocess.run(
        ["img2webp", "-loop", "0", "-lossy", "-q", str(quality), "-m", "6",
         "-d", str(delay), *map(str, frames), "-o", str(out)],
        check=True, capture_output=True,
    )
    return out.stat().st_size / 1_000_000


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("input", type=Path, help="source recording (.mov/.mp4)")
    p.add_argument("-o", "--output", type=Path, help="output .gif path")
    p.add_argument("--info", action="store_true", help="print source size/duration/fps and exit")
    p.add_argument("--preset", choices=PRESETS, default="feature")
    p.add_argument("--start", type=float, default=0, help="start time in seconds")
    p.add_argument("--end", type=float, help="end time in seconds")
    p.add_argument("--duration", type=float, help="clip length in seconds (instead of --end)")
    p.add_argument("--crop", help="crop in source pixels, ffmpeg style W:H:X:Y")
    p.add_argument("--width", type=int, help="output width (overrides preset)")
    p.add_argument("--fps", type=int, help="output fps (overrides preset)")
    p.add_argument("--quality", type=int, help="starting gifski quality 1-100 (overrides preset)")
    p.add_argument("--max-mb", type=float, help="size budget in MB (overrides preset)")
    p.add_argument("--caption", help="short caption drawn on every frame")
    p.add_argument("--caption2", help="second caption that replaces --caption at --caption2-at")
    p.add_argument("--caption2-at", type=float, default=0, help="output time in seconds to switch captions")
    p.add_argument("--caption-track", help='timed captions, e.g. "0:Lit|1.8:Normals|3.4:UV Checker"')
    p.add_argument("--caption-pos", choices=["top", "bottom"], default="top")
    p.add_argument("--caption-margin", type=int, default=16, help="caption distance from edge, px")
    p.add_argument("--hold", type=float, default=0, help="freeze the last frame for N seconds")
    p.add_argument("--webp", action="store_true", help="also write an animated .webp next to the GIF")
    p.add_argument("--webp-quality", type=int, default=75)
    args = p.parse_args()

    if not args.input.exists():
        fail(f"input not found: {args.input}")
    require_tools(["ffmpeg", "ffprobe"])

    if args.info:
        info = probe(args.input)
        print(f"{args.input.name}: {info['width']}x{info['height']} @ {info['fps']} fps, "
              f"{info['duration']:.2f} s")
        return

    if not args.output:
        fail("--output is required")
    if args.output.suffix.lower() != ".gif":
        fail("--output must end in .gif")
    if args.end is not None and args.duration:
        fail("use --end or --duration, not both")
    if args.end is not None and args.end <= args.start:
        fail("--end must be after --start")

    preset = PRESETS[args.preset]
    args.width = args.width or preset["width"]
    args.fps = args.fps or preset["fps"]
    quality = args.quality or preset["quality"]
    max_mb = args.max_mb or preset["max_mb"]
    require_tools(["gifski"] + (["img2webp"] if args.webp else []))

    args.output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="make_gif_") as tmp:
        tmp_dir = Path(tmp)
        track = []
        if args.caption:
            track.append((0.0, args.caption))
        if args.caption2:
            if not args.caption:
                fail("--caption2 needs --caption")
            track.append((args.caption2_at, args.caption2))
        if args.caption_track:
            if track:
                fail("use --caption-track or --caption/--caption2, not both")
            for item in args.caption_track.split("|"):
                at, _, text = item.partition(":")
                track.append((float(at), text))
        captions = []
        for i, (at, text) in enumerate(sorted(track)):
            png = tmp_dir / f"caption{i}.png"
            make_caption(text, args.width, png)
            captions.append((at, png))

        frames_dir = tmp_dir / "frames"
        frames_dir.mkdir()
        frames = extract_frames(args, frames_dir, captions)
        print(f"{len(frames)} frames at {args.width}px wide, {args.fps} fps "
              f"({len(frames) / args.fps:.1f} s)")

        size = 0.0
        while True:
            size = encode_gif(frames, args.output, args.fps, quality)
            print(f"  GIF quality {quality}: {size:.2f} MB")
            if size <= max_mb or quality - QUALITY_STEP < MIN_QUALITY:
                break
            quality -= QUALITY_STEP

        status = "OK" if size <= max_mb else "OVER BUDGET"
        print(f"{status}: {args.output} = {size:.2f} MB (budget {max_mb} MB, quality {quality})")
        if size > max_mb:
            print("  Try a shorter clip, a smaller --width, or a lower --fps.")

        if args.webp:
            webp_out = args.output.with_suffix(".webp")
            webp_size = encode_webp(frames, webp_out, args.fps, args.webp_quality)
            print(f"WebP: {webp_out} = {webp_size:.2f} MB (quality {args.webp_quality})")

    sys.exit(0 if size <= max_mb else 2)


if __name__ == "__main__":
    main()
