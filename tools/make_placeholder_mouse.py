#!/usr/bin/env python3
"""Draw the player's placeholder mouse: still frames for frame-by-frame animation.

    python3 tools/make_placeholder_mouse.py            # writes the frames and SpriteFrames
    python3 tools/make_placeholder_mouse.py --sheet    # also writes build/mouse_sheet.png (all frames)

Writes game/features/player/placeholder/:
  - <animation>_<n>.png        the frames, side view, facing right, feet on the bottom edge's ground line
  - <animation>_<n>_flash.png  the same frame as a white silhouette (the hit flash)
  - mouse_frames.tres          SpriteFrames with every animation
  - mouse_flash_frames.tres    the same animations with the silhouettes

Each pose is a few numbers (body lift, tilt, stretch, leg angles, tail swing, a prop) in POSES below, so a frame is
tweaked by editing numbers and running the script again. Python standard library only. Placeholder art: the real
art comes with #92.
"""

import argparse
import math
import struct
import zlib
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent
OUT = REPO / "game" / "features" / "player" / "placeholder"
RES_DIR = "res://features/player/placeholder"

W, H = 160, 112          # frame size (px)
SS = 3                   # supersampling per axis
GROUND = 104             # ground line (px from the top)

FUR = (0.64, 0.57, 0.52)
FUR_DARK = (0.50, 0.44, 0.40)
BELLY = (0.86, 0.80, 0.74)
PINK = (0.93, 0.64, 0.68)
PINK_DARK = (0.80, 0.50, 0.55)
EYE = (0.08, 0.06, 0.06)
OUTLINE = (0.17, 0.11, 0.09)
NEEDLE = (0.82, 0.85, 0.90)
CHEESE = (0.98, 0.82, 0.30)
CHEESE_HOLE = (0.85, 0.65, 0.18)

# A pose: lift (px up), tilt (deg, nose up), stretch (body length), squash (body height), front/hind leg angle
# (deg from straight down, + = forward) and reach (leg length factor), tail (deg), prop.
def pose(lift=0.0, tilt=0.0, stretch=1.0, squash=1.0, front=0.0, front_reach=1.0, hind=0.0, hind_reach=1.0,
         tail=0.0, prop=None, head=0.0, ear=0.0):
    return dict(lift=lift, tilt=tilt, stretch=stretch, squash=squash, front=front, front_reach=front_reach,
                hind=hind, hind_reach=hind_reach, tail=tail, prop=prop, head=head, ear=ear)


# Animations: name -> (frames per second, loop, poses). The run is one bound in eight frames; looping it shows
# leap after leap. The game scales the run's speed with the player's speed.
ANIMATIONS = {
    "idle": (2.5, True, [
        pose(tail=4, ear=0),
        pose(squash=0.97, tail=-4, ear=6, head=2),
    ]),
    "run": (16.0, True, [
        # 0 gather: back arched, hind feet planted forward under the belly, front feet back
        pose(lift=0, tilt=0, stretch=0.82, squash=1.10, front=-28, front_reach=0.85, hind=42, hind_reach=0.80, tail=8),
        # 1 push off: hind legs drive back, front reaching
        pose(lift=5, tilt=10, stretch=0.95, squash=1.02, front=35, front_reach=0.95, hind=-10, hind_reach=1.00, tail=2),
        # 2 launch: hind legs fully extended behind, rising
        pose(lift=16, tilt=12, stretch=1.10, squash=0.92, front=55, front_reach=1.00, hind=-45, hind_reach=1.05, tail=-6),
        # 3 full stretch, highest
        pose(lift=26, tilt=4, stretch=1.20, squash=0.86, front=70, front_reach=1.05, hind=-62, hind_reach=1.05, tail=-12),
        # 4 descend: front legs come down to meet the ground
        pose(lift=18, tilt=-6, stretch=1.12, squash=0.90, front=30, front_reach=1.00, hind=-50, hind_reach=1.00, tail=-8),
        # 5 front feet land
        pose(lift=6, tilt=-12, stretch=1.00, squash=0.98, front=5, front_reach=0.92, hind=-20, hind_reach=0.95, tail=0),
        # 6 hind feet swing forward past the front feet
        pose(lift=4, tilt=-5, stretch=0.88, squash=1.05, front=-18, front_reach=0.88, hind=25, hind_reach=0.85, tail=6),
        # 7 collect, about to gather again
        pose(lift=1, tilt=-1, stretch=0.84, squash=1.08, front=-25, front_reach=0.86, hind=38, hind_reach=0.82, tail=10),
    ]),
    "attack": (12.0, False, [
        pose(tilt=-6, stretch=0.92, squash=1.04, front=-35, hind=20, tail=12, prop="needle_back", head=-3),
        pose(lift=1, tilt=4, stretch=1.15, squash=0.94, front=80, front_reach=1.15, hind=-30, tail=-10, prop="needle_thrust"),
        pose(tilt=0, stretch=1.0, front=30, hind=0, tail=0, prop="needle_rest"),
    ]),
    "dodge": (12.0, True, [
        pose(lift=14, tilt=-30, stretch=0.70, squash=1.15, front=-60, front_reach=0.6, hind=60, hind_reach=0.6, tail=40),
        pose(lift=14, tilt=-120, stretch=0.70, squash=1.15, front=-60, front_reach=0.6, hind=60, hind_reach=0.6, tail=40),
    ]),
    "heal": (4.0, True, [
        pose(tilt=18, stretch=0.85, squash=1.05, front=60, front_reach=0.75, hind=25, hind_reach=0.8, tail=10, prop="cheese"),
        pose(tilt=22, stretch=0.85, squash=1.02, front=70, front_reach=0.70, hind=25, hind_reach=0.8, tail=4, prop="cheese_bite", head=4),
    ]),
    "down": (1.0, False, [
        pose(tilt=0, stretch=1.05, squash=0.85, front=95, front_reach=0.9, hind=100, hind_reach=0.9, tail=-30, prop="down", head=-8),
    ]),
}


# --- drawing --------------------------------------------------------------------------------------------------

class Canvas:
    """RGBA float canvas at SS times the frame size; shapes are painted in order with hard edges."""

    def __init__(self):
        self.w, self.h = W * SS, H * SS
        self.px = [[None] * self.w for _ in range(self.h)]

    def _fill(self, inside, bbox, color):
        x0, y0, x1, y1 = bbox
        x0 = max(0, int(math.floor(x0 * SS)))
        y0 = max(0, int(math.floor(y0 * SS)))
        x1 = min(self.w - 1, int(math.ceil(x1 * SS)))
        y1 = min(self.h - 1, int(math.ceil(y1 * SS)))
        for j in range(y0, y1 + 1):
            row = self.px[j]
            y = (j + 0.5) / SS
            for i in range(x0, x1 + 1):
                if inside((i + 0.5) / SS, y):
                    row[i] = color

    def ellipse(self, cx, cy, rx, ry, angle, color):
        c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
        r = max(rx, ry)

        def inside(x, y):
            dx, dy = x - cx, y - cy
            u = dx * c + dy * s
            v = -dx * s + dy * c
            return (u / rx) ** 2 + (v / ry) ** 2 <= 1.0

        self._fill(inside, (cx - r, cy - r, cx + r, cy + r), color)

    def circle(self, cx, cy, r, color):
        self.ellipse(cx, cy, r, r, 0, color)

    def capsule(self, x0, y0, x1, y1, r, color):
        dx, dy = x1 - x0, y1 - y0
        length2 = dx * dx + dy * dy or 1e-9

        def inside(x, y):
            t = max(0.0, min(1.0, ((x - x0) * dx + (y - y0) * dy) / length2))
            px, py = x0 + t * dx - x, y0 + t * dy - y
            return px * px + py * py <= r * r

        self._fill(inside, (min(x0, x1) - r, min(y0, y1) - r, max(x0, x1) + r, max(y0, y1) + r), color)

    def polygon(self, points, color):
        def inside(x, y):
            result = False
            n = len(points)
            for k in range(n):
                xa, ya = points[k]
                xb, yb = points[(k + 1) % n]
                if (ya > y) != (yb > y) and x < (xb - xa) * (y - ya) / (yb - ya) + xa:
                    result = not result
            return result

        xs = [p[0] for p in points]
        ys = [p[1] for p in points]
        self._fill(inside, (min(xs), min(ys), max(xs), max(ys)), color)

    def resolve(self, flash=False):
        """Downsamples to W x H RGBA bytes, with a one-pixel dark outline around the shape."""
        alpha = [[0.0] * W for _ in range(H)]
        rgb = [[(0.0, 0.0, 0.0)] * W for _ in range(H)]
        n = SS * SS
        for y in range(H):
            for x in range(W):
                r = g = b = 0.0
                count = 0
                for j in range(SS):
                    row = self.px[y * SS + j]
                    for i in range(SS):
                        c = row[x * SS + i]
                        if c is not None:
                            r += c[0]
                            g += c[1]
                            b += c[2]
                            count += 1
                if count:
                    alpha[y][x] = count / n
                    rgb[y][x] = (r / count, g / count, b / count)

        out = bytearray()
        for y in range(H):
            out.append(0)  # PNG filter: none
            for x in range(W):
                a = alpha[y][x]
                near = 0.0
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        yy, xx = y + dy, x + dx
                        if 0 <= yy < H and 0 <= xx < W:
                            near = max(near, alpha[yy][xx])
                outline = OUTLINE if not flash else (1.0, 1.0, 1.0)
                fill = rgb[y][x] if not flash else (1.0, 1.0, 1.0)
                # The shape over its outline ring (the ring is the dilated shape).
                total = a + near * (1.0 - a)
                if total <= 0.0:
                    out += b"\x00\x00\x00\x00"
                    continue
                color = [(fill[k] * a + outline[k] * near * (1.0 - a)) / total for k in range(3)]
                out += bytes(int(round(max(0.0, min(1.0, v)) * 255)) for v in color)
                out.append(int(round(total * 255)))
        return bytes(out)


def rotate(x, y, angle):
    c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
    return x * c - y * s, x * s + y * c


def draw_mouse(p):
    cv = Canvas()
    tilt = -p["tilt"]  # screen y grows down: nose up is a negative rotation
    rx, ry = 30 * p["stretch"], 15 * p["squash"]
    leg = 17.0
    # Body centre: legs below it, feet near the ground when lift is 0.
    cx, cy = 74.0, GROUND - leg * 0.95 - ry * 0.55 - p["lift"]
    if p["prop"] == "down":
        cy = GROUND - ry - 2

    def at(u, v):
        x, y = rotate(u, v, tilt)
        return cx + x, cy + y

    def legs(hip_u, hip_v, angle, reach, thick, near, color, foot_color):
        hx, hy = at(hip_u, hip_v)
        offset = 0 if near else 6  # the far leg trails a little
        a = math.radians(angle - offset)
        length = leg * reach
        # Straight down is +y; + angle swings the foot forward (+x). Legs follow the body's tilt only partly.
        fx = hx + math.sin(a) * length
        fy = hy + math.cos(a) * length
        cv.capsule(hx, hy, fx, fy, thick, color)
        cv.ellipse(fx + 2.5, fy, 4.5, 2.6, 0, foot_color)

    # Tail: a curve of short segments from the rump.
    tail_x, tail_y = at(-rx * 0.95, -ry * 0.15)
    # Starts up and back from the rump, then curls down: + tail swings it up.
    direction = 180 - 30 - p["tail"] + p["tilt"] * 0.5
    points = [(tail_x, tail_y)]
    for _ in range(8):
        direction += 9
        step = 5.0
        nx = points[-1][0] + math.cos(math.radians(direction)) * step
        ny = points[-1][1] + math.sin(math.radians(direction)) * step
        points.append((nx, ny))
    for k in range(len(points) - 1):
        thickness = 2.6 - k * 0.2
        cv.capsule(points[k][0], points[k][1], points[k + 1][0], points[k + 1][1], max(1.0, thickness), PINK_DARK)

    # Far legs (darker), body, near legs.
    legs(-rx * 0.55, ry * 0.45, p["hind"], p["hind_reach"], 4.0, False, FUR_DARK, PINK_DARK)
    legs(rx * 0.55, ry * 0.55, p["front"], p["front_reach"], 3.0, False, FUR_DARK, PINK_DARK)
    bx, by = at(0, 0)
    cv.ellipse(bx, by, rx, ry, tilt, FUR)
    belly_x, belly_y = at(rx * 0.1, ry * 0.45)
    cv.ellipse(belly_x, belly_y, rx * 0.7, ry * 0.45, tilt, BELLY)
    hip_x, hip_y = at(-rx * 0.5, ry * 0.1)
    cv.ellipse(hip_x, hip_y, 10, 11 * p["squash"], tilt, FUR)

    # Head: at the front of the body, snout pointing forward.
    head_tilt = tilt - p["head"]
    hx, hy = at(rx * 0.92, -ry * 0.35)

    def head_at(u, v):
        x, y = rotate(u, v, head_tilt)
        return hx + x, hy + y

    ear_x, ear_y = head_at(-5, -12 - p["ear"] * 0.3)
    cv.circle(ear_x, ear_y, 9.5, FUR)
    inner_x, inner_y = head_at(-4.5, -12 - p["ear"] * 0.3)
    cv.circle(inner_x, inner_y, 6.0, PINK)
    cv.circle(hx, hy, 12, FUR)
    snout = [head_at(4, -9), head_at(22, -1), head_at(4, 8)]
    cv.polygon(snout, FUR)
    cv.circle(*head_at(21, -1), 3.0, PINK)
    if p["prop"] == "down":
        e1, e2 = head_at(4, -6), head_at(9, -1)
        cv.capsule(*e1, *e2, 0.9, EYE)
        e1, e2 = head_at(9, -6), head_at(4, -1)
        cv.capsule(*e1, *e2, 0.9, EYE)
    else:
        cv.circle(*head_at(6.5, -3.5), 2.3, EYE)
        cv.circle(*head_at(7.2, -4.3), 0.7, (1.0, 1.0, 1.0))

    # Near legs.
    legs(-rx * 0.45, ry * 0.5, p["hind"], p["hind_reach"], 4.5, True, FUR, PINK)
    legs(rx * 0.62, ry * 0.6, p["front"], p["front_reach"], 3.2, True, FUR, PINK)

    prop = p["prop"]
    if prop and prop.startswith("needle"):
        paw_angle = {"needle_back": -35, "needle_thrust": 80, "needle_rest": 30}[prop]
        sx, sy = at(rx * 0.62, ry * 0.6)
        a = math.radians(paw_angle)
        px, py = sx + math.sin(a) * leg * p["front_reach"], sy + math.cos(a) * leg * p["front_reach"]
        blade = {"needle_back": -150, "needle_thrust": 0, "needle_rest": -20}[prop]
        length = 40 if prop == "needle_thrust" else 30
        ex = px + math.cos(math.radians(blade)) * length
        ey = py + math.sin(math.radians(blade)) * length
        cv.capsule(px, py, ex, ey, 1.4, NEEDLE)
        cv.capsule(px - 2, py - 4, px + 2, py + 4, 1.6, (0.55, 0.35, 0.2))
    elif prop and prop.startswith("cheese"):
        sx, sy = head_at(16, 9)
        bite = prop == "cheese_bite"
        tip_x = sx + (2 if bite else 8)
        cv.polygon([(sx - 8, sy - 4), (tip_x + 8, sy - 7), (sx + 4, sy + 9)], CHEESE)
        cv.circle(sx - 1, sy + 1, 1.8, CHEESE_HOLE)
        cv.circle(sx + 4, sy - 3, 1.3, CHEESE_HOLE)
    return cv


# --- files ----------------------------------------------------------------------------------------------------

def write_png(path, rgba):
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

    header = struct.pack(">IIBBBBB", W, H, 8, 6, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(rgba, 9)) + chunk(b"IEND", b"")
    path.write_bytes(png)


def write_sprite_frames(path, files_by_animation):
    lines = []
    ids = {}
    for name, files in files_by_animation.items():
        for f in files:
            ids[f] = str(len(ids) + 1)
    lines.append(f'[gd_resource type="SpriteFrames" format=3]\n')
    for f, i in ids.items():
        lines.append(f'[ext_resource type="Texture2D" path="{RES_DIR}/{f}" id="{i}"]')
    lines.append("")
    lines.append("[resource]")
    entries = []
    for name, files in files_by_animation.items():
        fps, loop, _ = ANIMATIONS[name]
        frames = ", ".join(f'{{\n"duration": 1.0,\n"texture": ExtResource("{ids[f]}")\n}}' for f in files)
        entries.append(f'{{\n"frames": [{frames}],\n"loop": {"true" if loop else "false"},\n"name": &"{name}",\n"speed": {fps}\n}}')
    lines.append("animations = [" + ", ".join(entries) + "]")
    path.write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--sheet", action="store_true", help="also write build/mouse_sheet.png with every frame")
    args = parser.parse_args()

    OUT.mkdir(parents=True, exist_ok=True)
    normal, flash = {}, {}
    sheet_rows = []
    for name, (_, _, poses) in ANIMATIONS.items():
        normal[name], flash[name] = [], []
        row = []
        for index, p in enumerate(poses):
            cv = draw_mouse(p)
            image = cv.resolve()
            base = f"{name}_{index}"
            write_png(OUT / f"{base}.png", image)
            write_png(OUT / f"{base}_flash.png", cv.resolve(flash=True))
            normal[name].append(f"{base}.png")
            flash[name].append(f"{base}_flash.png")
            row.append(image)
        sheet_rows.append(row)
        print(f"{name}: {len(poses)} frames")

    write_sprite_frames(OUT / "mouse_frames.tres", normal)
    write_sprite_frames(OUT / "mouse_flash_frames.tres", flash)

    if args.sheet:
        columns = max(len(r) for r in sheet_rows)
        sheet_w, sheet_h = W * columns, H * len(sheet_rows)
        raw = bytearray()
        for row in sheet_rows:
            for y in range(H):
                raw.append(0)
                for c in range(columns):
                    if c < len(row):
                        start = y * (W * 4 + 1) + 1
                        line = row[c][start:start + W * 4]
                        # Grey backdrop where transparent, so the sheet is easy to look at.
                        for k in range(0, len(line), 4):
                            a = line[k + 3] / 255
                            raw += bytes(int(line[k + m] * a + 120 * (1 - a)) for m in range(3)) + b"\xff"
                    else:
                        raw += b"\x78\x78\x78\xff" * W
        build = REPO / "build"
        build.mkdir(exist_ok=True)
        global_w, global_h = sheet_w, sheet_h

        def chunk(kind, data):
            return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xFFFFFFFF)

        header = struct.pack(">IIBBBBB", global_w, global_h, 8, 6, 0, 0, 0)
        (build / "mouse_sheet.png").write_bytes(
            b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(bytes(raw), 9)) + chunk(b"IEND", b""))
        print(f"sheet: {build / 'mouse_sheet.png'}")


if __name__ == "__main__":
    main()
