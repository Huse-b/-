#!/usr/bin/env python3
"""Rebuild the Whale Girl PNG skin for kuroni/bongocat-osu custom mode.

Requires Pillow: python -m pip install Pillow
Run from any directory: python integrations/bongocat-osu/build_bongocat_skin.py
"""
from __future__ import annotations

import json
import zipfile
from pathlib import Path

from PIL import Image

SCRIPT_DIR = Path(__file__).resolve().parent
WORKSPACE = SCRIPT_DIR.parents[1]
SOURCE = WORKSPACE / "skins" / "deepseek-chan"
PACKAGE = SCRIPT_DIR / "skin-package"
ASSETS = PACKAGE / "img" / "whale-girl"
ZIP_PATH = SCRIPT_DIR / "skin.zip"
SOURCE_SIZE = (640, 640)
RUNTIME_SIZE = (612, 352)  # upstream include/header.hpp compile-time window size
ART_SIZE = 352
ART_LEFT = (RUNTIME_SIZE[0] - ART_SIZE) // 2

# Back to front. The body image already has transparent eye/mouth positions;
# the independent face PNG is drawn above it by a custom keyContainer.
BACKGROUND_LAYERS = ("tail.png", "body.png", "keyboard.png")
OVERLAY_LAYERS = (
    "face.png",
    "blink.png",  # retained as source art; mode 5 has no timed blink state
    "happy.png",
    "left-up.png",
    "left-down.png",
    "right-up.png",
    "right-down.png",
)


def load_rgba(name: str) -> Image.Image:
    path = SOURCE / name
    if not path.is_file():
        raise FileNotFoundError(f"Required source PNG is missing: {path}")
    image = Image.open(path).convert("RGBA")
    if image.size != SOURCE_SIZE:
        raise ValueError(f"{path.name}: expected {SOURCE_SIZE}, got {image.size}")
    return image


def fit_runtime_canvas(image: Image.Image) -> Image.Image:
    """Fit the square 640px artwork in upstream's fixed 612x352 window."""
    fitted = image.resize((ART_SIZE, ART_SIZE), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", RUNTIME_SIZE, (0, 0, 0, 0))
    canvas.alpha_composite(fitted, (ART_LEFT, 0))
    return canvas


def compose_background() -> Image.Image:
    canvas = Image.new("RGBA", SOURCE_SIZE, (0, 0, 0, 0))
    for name in BACKGROUND_LAYERS:
        canvas = Image.alpha_composite(canvas, load_rgba(name))
    return fit_runtime_canvas(canvas)


def write_config() -> None:
    config = {
        "mode": 5,
        "resolution": {
            "letterboxing": False,
            "width": RUNTIME_SIZE[0],
            "height": RUNTIME_SIZE[1],
            "horizontalPosition": 0,
            "verticalPosition": 0,
        },
        "decoration": {
            "leftHanded": False,
            "rgb": [0, 0, 0, 0],
            "offsetX": [0, 11],
            "offsetY": [0, -65],
            "scalar": [1.0, 1.0],
        },
        "osu": {
            "mouse": True,
            "toggleSmoke": False,
            "paw": [255, 255, 255],
            "pawEdge": [0, 0, 0],
            "key1": [90],
            "key2": [88],
            "smoke": [67],
            "wave": [],
        },
        "taiko": {
            "leftCentre": [88],
            "rightCentre": [67],
            "leftRim": [90],
            "rightRim": [86],
        },
        "catch": {"left": [37], "right": [39], "dash": [16]},
        "mania": {
            "4K": True,
            "key4K": [68, 70, 74, 75],
            "key7K": [83, 68, 70, 32, 74, 75, 76],
        },
        "custom": {
            "background": "img/whale-girl/background.png",
            "mouse": False,
            "mouseImage": "img/whale-girl/mouse.png",
            "mouseOnTop": True,
            "offsetX": 0,
            "offsetY": 0,
            "scalar": 1.0,
            "paw": [255, 255, 255],
            "pawEdge": [0, 0, 0],
            "keyContainers": [
                {
                    "defaultImage": "img/whale-girl/face.png",
                    "keys": [
                        {
                            "keyCodes": [13],
                            "image": "img/whale-girl/happy.png",
                        }
                    ],
                },
                {
                    "defaultImage": "img/whale-girl/left-up.png",
                    "keys": [
                        {
                            "keyCodes": [81, 87, 69, 82, 84, 65, 83, 68, 70, 71, 90, 88, 67, 86, 66, 49, 50, 51, 52, 53, 13, 32],
                            "image": "img/whale-girl/left-down.png",
                        }
                    ],
                },
                {
                    "defaultImage": "img/whale-girl/right-up.png",
                    "keys": [
                        {
                            "keyCodes": [89, 85, 73, 79, 80, 72, 74, 75, 76, 78, 77, 54, 55, 56, 57, 48, 13, 32],
                            "image": "img/whale-girl/right-down.png",
                        }
                    ],
                },
            ],
        },
        "mousePaw": {
            "mousePawComment": "coordinates start in the top left of the window",
            "pawStartingPoint": [211, 159],
            "pawEndingPoint": [258, 228],
        },
    }
    (PACKAGE / "config.json").write_text(
        json.dumps(config, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )


def main() -> None:
    if not SOURCE.is_dir():
        raise FileNotFoundError(f"Expected source skin folder: {SOURCE}")
    ASSETS.mkdir(parents=True, exist_ok=True)
    compose_background().save(ASSETS / "background.png", optimize=True)
    for name in OVERLAY_LAYERS:
        fit_runtime_canvas(load_rgba(name)).save(ASSETS / name, optimize=True)
    write_config()

    (PACKAGE / "README.zh-CN.md").write_text(
        (SCRIPT_DIR / "README.zh-CN.md").read_text(encoding="utf-8"), encoding="utf-8"
    )
    (PACKAGE / "UPSTREAM-MIT-LICENSE.txt").write_text(
        (SCRIPT_DIR / "UPSTREAM-MIT-LICENSE.txt").read_text(encoding="utf-8"), encoding="utf-8"
    )
    (PACKAGE / "LICENSE.txt").write_text(
        (WORKSPACE / "LICENSE").read_text(encoding="utf-8"), encoding="utf-8"
    )
    (PACKAGE / "ARTWORK.txt").write_text(
        (SOURCE / "ARTWORK.txt").read_text(encoding="utf-8"), encoding="utf-8"
    )

    with zipfile.ZipFile(ZIP_PATH, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
        for path in sorted(PACKAGE.rglob("*")):
            if path.is_file():
                archive.write(path, path.relative_to(PACKAGE).as_posix())
    print(f"Built {ZIP_PATH}")
    print(f"Package root: {PACKAGE}")


if __name__ == "__main__":
    main()
