#!/usr/bin/env python3
"""Generate Tacita's icon assets. Standard library only, no third-party artwork.

The mark is drawn with signed distance functions, supersampled once at 1024 px and
written as multi-size PNG previews plus assets/tacita.ico (32-bit BMP frames, which
both the .NET SDK and the Windows shell accept).

Usage (from the repository root):
    python3 tools/make_icons.py          # build the default variant (d)
    python3 tools/make_icons.py b        # build another candidate as the real icon

The candidates stay in assets/candidates; assets/preview.html shows all of them at
256, 128, 48, 32 and 16 px on light and dark backgrounds.
"""

import base64
import math
import os
import struct
import sys
import zlib

MASTER = 1024
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT = os.path.join(ROOT, "assets")

INK = (13, 23, 20)
MINT = (61, 220, 151)
WHITE = (255, 255, 255)

CORAL = (255, 90, 95)

# name -> (tile colour, [(layer colour, mask key), ...])
VARIANTS = {
    "a": (INK, [(MINT, "mic")]),
    "b": (MINT, [(WHITE, "mic")]),
    "c": (INK, [(MINT, "pause")]),
    # d: large mic with a coral "silenced" slash, cut out of the mic by an ink gap
    "d": (INK, [(MINT, "mic_big"), (INK, "slash_gap"), (CORAL, "slash")]),
}

PREVIEW_SIZES = [16, 32, 48, 128, 256]
ICO_SIZES = [16, 24, 32, 48, 64, 128, 256]


def clamp01(value):
    return 0.0 if value < 0.0 else (1.0 if value > 1.0 else value)


def coverage(distance):
    return clamp01(0.5 - distance)


def sd_round_rect(px, py, cx, cy, hw, hh, radius):
    qx = abs(px - cx) - (hw - radius)
    qy = abs(py - cy) - (hh - radius)
    ax = qx if qx > 0 else 0.0
    ay = qy if qy > 0 else 0.0
    return math.hypot(ax, ay) + min(max(qx, qy), 0.0) - radius


def sd_segment(px, py, ax, ay, bx, by):
    pax, pay = px - ax, py - ay
    bax, bay = bx - ax, by - ay
    denom = bax * bax + bay * bay
    h = 0.0 if denom == 0 else clamp01((pax * bax + pay * bay) / denom)
    return math.hypot(pax - bax * h, pay - bay * h)


def sd_polyline(px, py, points, half):
    best = 1e9
    for index in range(len(points) - 1):
        ax, ay = points[index]
        bx, by = points[index + 1]
        best = min(best, sd_segment(px, py, ax, ay, bx, by))
    return best - half


def arc_points(cx, cy, radius, start_deg, end_deg, steps=48):
    return [
        (
            cx + radius * math.cos(math.radians(start_deg + (end_deg - start_deg) * i / steps)),
            cy + radius * math.sin(math.radians(start_deg + (end_deg - start_deg) * i / steps)),
        )
        for i in range(steps + 1)
    ]


def mask_from(fn):
    """Alpha mask of a signed distance field, evaluated once at MASTER resolution."""
    mask = bytearray(MASTER * MASTER)
    for y in range(MASTER):
        row = y * MASTER
        py = y + 0.5
        for x in range(MASTER):
            mask[row + x] = int(coverage(fn(x + 0.5, py)) * 255 + 0.5)
    return mask


def compose(tile_color, tile_mask, layers):
    """Premultiplied RGBA. layers = [(colour, mask), ...] painted over the tile, clipped to it."""
    out = bytearray(MASTER * MASTER * 4)
    for index in range(MASTER * MASTER):
        tile = tile_mask[index] / 255.0
        red, green, blue = (c * tile for c in tile_color)
        for color, mask in layers:
            cover = mask[index] / 255.0 * tile
            red = color[0] * cover + red * (1.0 - cover)
            green = color[1] * cover + green * (1.0 - cover)
            blue = color[2] * cover + blue * (1.0 - cover)
        offset = index * 4
        out[offset] = int(red + 0.5)
        out[offset + 1] = int(green + 0.5)
        out[offset + 2] = int(blue + 0.5)
        out[offset + 3] = int(tile * 255.0 + 0.5)
    return out


def downscale(premultiplied, size):
    """Box filter from MASTER to size, keeping straight (non-premultiplied) RGBA."""
    scale = MASTER / size
    out = bytearray(size * size * 4)

    for dy in range(size):
        y0, y1 = dy * scale, (dy + 1) * scale
        for dx in range(size):
            x0, x1 = dx * scale, (dx + 1) * scale
            red = green = blue = alpha = total = 0.0
            for sy in range(int(y0), int(math.ceil(y1))):
                wy = min(y1, sy + 1.0) - max(y0, float(sy))
                if wy <= 0.0:
                    continue
                for sx in range(int(x0), int(math.ceil(x1))):
                    wx = min(x1, sx + 1.0) - max(x0, float(sx))
                    if wx <= 0.0:
                        continue
                    weight = wx * wy
                    offset = (sy * MASTER + sx) * 4
                    red += premultiplied[offset] * weight
                    green += premultiplied[offset + 1] * weight
                    blue += premultiplied[offset + 2] * weight
                    alpha += premultiplied[offset + 3] * weight
                    total += weight

            offset = (dy * size + dx) * 4
            if total > 0.0 and alpha > 0.0:
                out[offset] = min(255, int(red * 255.0 / alpha + 0.5))
                out[offset + 1] = min(255, int(green * 255.0 / alpha + 0.5))
                out[offset + 2] = min(255, int(blue * 255.0 / alpha + 0.5))
                out[offset + 3] = min(255, int(alpha / total + 0.5))
    return out


def png_chunk(tag, data):
    return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)


def png_bytes(size, rgba):
    stride = size * 4
    raw = bytearray()
    for y in range(size):
        raw.append(0)
        raw.extend(rgba[y * stride:(y + 1) * stride])
    header = struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0)
    return (
        b"\x89PNG\r\n\x1a\n"
        + png_chunk(b"IHDR", header)
        + png_chunk(b"IDAT", zlib.compress(bytes(raw), 9))
        + png_chunk(b"IEND", b"")
    )


def write_png(path, size, rgba):
    with open(path, "wb") as handle:
        handle.write(png_bytes(size, rgba))


def write_ico(path, frames):
    """frames: list of (size, straight RGBA). 32-bit BMP frames, except a PNG frame at 256 px."""
    images = []
    for size, rgba in frames:
        if size >= 256:
            # PNG-compressed 256 px frame (supported since Windows Vista): 6 KB instead of 270 KB.
            images.append((size, png_bytes(size, rgba)))
            continue
        header = struct.pack(
            "<IiiHHIIiiII", 40, size, size * 2, 1, 32, 0, size * size * 4, 0, 0, 0, 0
        )
        pixels = bytearray()
        stride = size * 4
        for y in range(size - 1, -1, -1):
            row = y * stride
            for x in range(size):
                offset = row + x * 4
                pixels += bytes(
                    (rgba[offset + 2], rgba[offset + 1], rgba[offset], rgba[offset + 3])
                )
        mask_row = ((size + 31) // 32) * 4
        mask = bytes(mask_row * size)
        images.append((size, header + bytes(pixels) + mask))

    offset = 6 + 16 * len(images)
    directory = bytearray()
    for size, image in images:
        directory += struct.pack(
            "<BBBBHHII",
            size if size < 256 else 0,
            size if size < 256 else 0,
            0,
            0,
            1,
            32,
            len(image),
            offset,
        )
        offset += len(image)

    with open(path, "wb") as handle:
        handle.write(struct.pack("<HHH", 0, 1, len(images)))
        handle.write(bytes(directory))
        for _, image in images:
            handle.write(image)


def write_preview(previews):
    cells = []
    for name in sorted(previews):
        encoded = {
            size: base64.b64encode(png_bytes(size, previews[name][size])).decode()
            for size in PREVIEW_SIZES
        }
        row = "".join(
            f'<img src="data:image/png;base64,{encoded[size]}" width="{size}" height="{size}"'
            f' alt="{name} {size}" />'
            for size in sorted(PREVIEW_SIZES, reverse=True)
        )
        cells.append(
            f'<section><h2>Variant {name.upper()}</h2>'
            f'<div class="light">{row}</div><div class="dark">{row}</div></section>'
        )

    html = """<!doctype html>
<html lang="en"><head><meta charset="utf-8"><title>Tacita icon candidates</title>
<style>
body{font:14px system-ui,sans-serif;margin:24px;color:#111}
section{margin-bottom:32px}
div{display:flex;align-items:center;gap:24px;padding:16px;border-radius:8px}
.light{background:#f4f5f7}.dark{background:#111417}
h1{margin:0 0 24px}h2{font-size:13px;text-transform:uppercase;letter-spacing:.08em;color:#555}
code{background:#eef;padding:2px 6px;border-radius:4px}
</style></head><body>
<h1>Tacita icon candidates</h1>
<p>Sizes 256 / 128 / 48 / 32 / 16 px, light and dark background.
Rebuild the real icon with <code>python3 tools/make_icons.py &lt;variant&gt;</code>.</p>
""" + "".join(cells) + "</body></html>"

    with open(os.path.join(OUT, "preview.html"), "w", encoding="utf-8") as handle:
        handle.write(html)


def build_masks():
    tile = mask_from(lambda x, y: sd_round_rect(x, y, 512, 512, 448, 448, 224))
    masks = {
        "mic": mask_from(
            lambda x, y: min(
                sd_round_rect(x, y, 512, 408, 100, 152, 100),
                sd_polyline(x, y, arc_points(512, 464, 200, 20, 160), 18),
                sd_segment(x, y, 512, 656, 512, 736) - 18,
                sd_segment(x, y, 424, 760, 600, 760) - 18,
            )
        ),
        "pause": mask_from(
            lambda x, y: min(
                sd_round_rect(x, y, 400, 512, 48, 208, 48),
                sd_round_rect(x, y, 624, 512, 48, 208, 48),
            )
        ),
        "mic_big": mask_from(
            lambda x, y: min(
                sd_round_rect(x, y, 512, 400, 120, 190, 120),
                sd_polyline(x, y, arc_points(512, 470, 230, 20, 160), 28),
                sd_segment(x, y, 512, 700, 512, 780) - 28,
                sd_segment(x, y, 400, 790, 624, 790) - 28,
            )
        ),
        "slash": mask_from(lambda x, y: sd_segment(x, y, 270, 250, 760, 800) - 34),
        "slash_gap": mask_from(lambda x, y: sd_segment(x, y, 270, 250, 760, 800) - 70),
    }
    return tile, masks


def build(variant):
    if variant not in VARIANTS:
        raise SystemExit(f"unknown variant '{variant}', choose one of {', '.join(sorted(VARIANTS))}")

    os.makedirs(OUT, exist_ok=True)
    os.makedirs(os.path.join(OUT, "candidates"), exist_ok=True)

    tile, masks = build_masks()
    previews = {}
    masters = {}

    for name, (tile_color, layers) in VARIANTS.items():
        master = compose(tile_color, tile, [(color, masks[key]) for color, key in layers])
        masters[name] = master
        sizes = {size: downscale(master, size) for size in PREVIEW_SIZES}
        previews[name] = sizes
        write_png(os.path.join(OUT, "candidates", f"{name}-256.png"), 256, sizes[256])

    chosen = masters[variant]
    write_png(os.path.join(OUT, "tacita-256.png"), 256, downscale(chosen, 256))
    write_ico(
        os.path.join(OUT, "tacita.ico"),
        [(size, downscale(chosen, size)) for size in ICO_SIZES],
    )
    write_preview(previews)
    print(f"variant '{variant}' -> assets/tacita.ico, assets/tacita-256.png, assets/preview.html")


if __name__ == "__main__":
    build(sys.argv[1] if len(sys.argv) > 1 else "d")
