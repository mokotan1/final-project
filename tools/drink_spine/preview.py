"""Render the five prepare clips using Spine 4.3 region poses and a fixed camera."""

import json
import subprocess
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import cv2 as cv
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
MODELS = ROOT / "assets/art/drink-preparation/spine"
OUT = ROOT / "output/drink-preview"
SKILLS = Path.home() / ".codex/skills"
AUDIT = SKILLS / "spine-large-motion/scripts/audit_spine43.cjs"
sys.path.insert(0, str(SKILLS / "spine-rig-from-parts/scripts"))
from rig import core_path
from rigmotion import sample

DRINKS = ("Cocktail", "Beer", "Whisky", "Vodka", "Gin")
W, H = 1280, 720
FPS, HZ = 30, 60
STILLS = (0, 27, 48, 75, 102, 126, 153, 186)  # Exact 60 Hz samples.


def draw(frame, pages, surfaces):
    for s in surfaces:
        if s["mesh"]:
            raise ValueError(f"Expected a region attachment: {s['id']}")
        page = pages[s["page"]]
        xy = np.reshape(s["v"], (4, 2)) * [W / 1672, -H / 941] + [W / 2, H / 2]
        x, y = np.maximum(0, np.floor(xy.min(0))).astype(int)
        r, b = np.minimum([W, H], np.ceil(xy.max(0))).astype(int)
        if r <= x or b <= y:
            continue
        # Restrict reads to this atlas region, even for a rotated attachment.
        uv = np.reshape(s["uv"], (4, 2)) * [page.shape[1], page.shape[0]]
        u, v = np.rint(uv.min(0)).astype(int)
        ur, vb = np.rint(uv.max(0)).astype(int)
        src = (uv[:3] - [u + .5, v + .5]).astype("f")
        dst = (xy[:3] - [x + .5, y + .5]).astype("f")
        mat = cv.getAffineTransform(src, dst)
        layer = cv.warpAffine(page[v:vb, u:ur], mat, (r-x, b-y), flags=cv.INTER_NEAREST)
        red, green, blue, alpha = s["color"]
        rgb = cv.cvtColor(layer, cv.COLOR_BGRA2BGR)
        if (red, green, blue) != (1, 1, 1):
            rgb = cv.multiply(rgb, (blue, green, red, 1))
        target = frame[y:b, x:r]
        weight = layer[:, :, 3].astype("f") * (alpha / 255)
        cv.blendLinear(rgb, target, weight, 1 - weight, dst=target)


def export(name):
    model = MODELS / name / f"{name}.json"
    core = core_path()
    if not core:
        raise RuntimeError("Configure SPINE43_CORE or install the bundled Spine 4.3 core")
    OUT.mkdir(parents=True, exist_ok=True)
    # audit_spine43 creates its report exclusively. Publish only a completed run.
    with TemporaryDirectory(dir=OUT) as tmp:
        stage = Path(tmp)
        report = stage / f"{name}-audit.json"
        subprocess.run(["node", AUDIT, core, model, report, str(HZ), "prepare"], check=True)
        stats = json.loads(report.read_text(encoding="utf-8"))["clips"]["prepare"]
        head, *poses = sample(core, model, "prepare", HZ)
        if abs(head["duration"] - 3.2) > .0001 or len(poses) != 193:
            raise ValueError(f"{name}: expected a 3.2 second clip")
        pages = {}
        for pose in poses:
            for s in pose["surfaces"]:
                key = s["page"]
                if key not in pages:
                    page = cv.imread(str(model.parent / key), cv.IMREAD_UNCHANGED)
                    if page is None:
                        raise FileNotFoundError(model.parent / key)
                    if page.shape[2] == 3:
                        page = cv.cvtColor(page, cv.COLOR_BGR2BGRA)
                    pages[key] = page

        # Cache only the unchanged prefix of the runtime draw order.
        static = 0
        for group in zip(*(p["surfaces"] for p in poses)):
            if any(s != group[0] for s in group[1:]):
                break
            static += 1
        base = np.zeros((H, W, 3), np.uint8)
        draw(base, pages, poses[0]["surfaces"][:static])
        sheet = np.empty((450, 1600, 3), np.uint8)
        movie = stage / f"{name}.mp4"
        cmd = ["ffmpeg", "-nostdin", "-v", "error", "-f", "rawvideo", "-pix_fmt",
               "bgr24", "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-", "-an",
               "-c:v", "libx264", "-preset", "fast", "-crf", "15", "-pix_fmt",
               "yuv420p", "-movflags", "+faststart", str(movie)]
        with subprocess.Popen(cmd, stdin=subprocess.PIPE) as encoder:
            for i, pose in enumerate(poses[:-1]):
                video_tick = i % (HZ // FPS) == 0
                if not video_tick and i not in STILLS:
                    continue
                frame = base.copy()
                draw(frame, pages, pose["surfaces"][static:])
                if video_tick:
                    encoder.stdin.write(frame)
                if i in STILLS:
                    row, col = divmod(STILLS.index(i), 4)
                    tile = cv.resize(frame, (400, 225), interpolation=cv.INTER_AREA)
                    sheet[row*225:(row+1)*225, col*400:(col+1)*400] = tile
        if encoder.returncode:
            raise subprocess.CalledProcessError(encoder.returncode, cmd)
        still = stage / f"{DRINKS.index(name)+1:02d}_{name}.png"
        if not cv.imwrite(str(still), sheet):
            raise OSError(still)
        (MODELS / "progress").mkdir(exist_ok=True)
        still.replace(MODELS / "progress" / still.name)
        for path in (report, movie):
            path.replace(OUT / path.name)
    print(f"{name}: {stats['samples']} samples, {stats['peakFlipped']} flipped triangles", flush=True)


if __name__ == "__main__":
    for drink in sys.argv[1:] or DRINKS:
        if drink not in DRINKS:
            raise SystemExit(f"Unknown drink {drink}")
        export(drink)
