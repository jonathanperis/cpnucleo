#!/usr/bin/env python3
"""Generate deterministic Cpnucleo paper-and-ink social preview and icon assets."""
from __future__ import annotations

import hashlib
from pathlib import Path
from typing import Iterable, Sequence, Tuple

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
PUBLIC = ROOT / "docs" / "public"
FAVICON = PUBLIC / "favicon.ico"
OUT_SOCIAL = PUBLIC / "social-preview.png"
OUT_THUMB = PUBLIC / "thumbnail.png"
OUT_FAVICON_PNG = PUBLIC / "favicon.png"
OUT_FAVICON_32 = PUBLIC / "favicon-32x32.png"
OUT_APPLE = PUBLIC / "apple-touch-icon.png"

# DESIGN.md warm paper, near-black ink, and vermilion signal palette.
PAPER = (250, 246, 238, 255)        # #FAF6EE
PAPER_SUNKEN = (242, 236, 225, 255)  # #F2ECE1
SHEET = (253, 251, 247, 255)        # #FDFBF7
INK = (23, 22, 20, 255)             # #171614
INK_BODY = (79, 71, 62, 255)        # #4F473E
INK_MUTED = (109, 100, 91, 255)     # #6D645B
RULE = (221, 213, 199, 255)         # #DDD5C7
RULE_STRONG = (176, 164, 149, 255)  # #B0A495
SIGNAL = (200, 62, 43, 255)         # #C83E2B

FONTSOURCE_MONO = (
    ROOT / "docs" / "node_modules" / "@fontsource" / "ibm-plex-mono" / "files",
    ROOT / "src" / "WebClient" / "node_modules" / "@fontsource" / "ibm-plex-mono" / "files",
)

DISPLAY_SERIF_CANDIDATES = (
    Path("/System/Library/Fonts/Supplemental/Georgia.ttf"),
    Path("/System/Library/Fonts/Supplemental/Times New Roman.ttf"),
    Path("/usr/share/fonts/truetype/liberation/LiberationSerif-Regular.ttf"),
    Path("/usr/share/fonts/truetype/dejavu/DejaVuSerif.ttf"),
)
DISPLAY_ITALIC_CANDIDATES = (
    Path("/System/Library/Fonts/Supplemental/Georgia Italic.ttf"),
    Path("/System/Library/Fonts/Supplemental/Times New Roman Italic.ttf"),
    Path("/usr/share/fonts/truetype/liberation/LiberationSerif-Italic.ttf"),
    Path("/usr/share/fonts/truetype/dejavu/DejaVuSerif-Italic.ttf"),
)
UI_SANS_CANDIDATES = (
    Path("/System/Library/Fonts/SFNS.ttf"),
    Path("/System/Library/Fonts/Supplemental/Arial.ttf"),
    Path("/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf"),
    Path("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"),
)
UI_SANS_BOLD_CANDIDATES = (
    Path("/System/Library/Fonts/Supplemental/Arial Bold.ttf"),
    Path("/System/Library/Fonts/SFNS.ttf"),
    Path("/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf"),
    Path("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"),
)
MONO_FALLBACK_CANDIDATES = (
    Path("/System/Library/Fonts/Menlo.ttc"),
    Path("/System/Library/Fonts/Supplemental/Courier New.ttf"),
    Path("/usr/share/fonts/truetype/liberation/LiberationMono-Regular.ttf"),
    Path("/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf"),
)


def pick_font(candidates: Sequence[Path], size: int) -> ImageFont.FreeTypeFont:
    """Resolve the first installed TrueType/WOFF font from candidates."""
    for path in candidates:
        if path.is_file():
            return ImageFont.truetype(str(path), size=size)
    raise FileNotFoundError(f"No readable font found among: {[str(p) for p in candidates]}")


def mono_font(weight: int, size: int) -> ImageFont.FreeTypeFont:
    """Prefer bundled @fontsource IBM Plex Mono WOFF, falling back to system monospace."""
    woff_name = f"ibm-plex-mono-latin-{weight}-normal.woff"
    candidates = [base / woff_name for base in FONTSOURCE_MONO] + list(MONO_FALLBACK_CANDIDATES)
    return pick_font(candidates, size)


def text_box(draw: ImageDraw.ImageDraw, text: str, fnt: ImageFont.ImageFont) -> Tuple[int, int, int, int]:
    """Return Pillow's bounding box (left, top, right, bottom) at origin."""
    return draw.textbbox((0, 0), text, font=fnt)


def draw_registration_mark(
    draw: ImageDraw.ImageDraw,
    cx: float,
    cy: float,
    size: float,
    ring_color: Tuple[int, int, int, int] = INK,
    nucleus_color: Tuple[int, int, int, int] = SIGNAL,
    stroke_scale: float = 1.0,
) -> None:
    """Draw the Cpnucleo registration mark (Mark.astro / favicon.svg) centered at (cx, cy)."""
    scale = size / 32.0
    left = cx - size / 2.0
    top = cy - size / 2.0
    stroke = max(1, round(2.0 * scale * stroke_scale))

    ring_r = 9.0 * scale
    draw.ellipse(
        (cx - ring_r, cy - ring_r, cx + ring_r, cy + ring_r),
        outline=ring_color,
        width=stroke,
    )

    ticks = (
        ((16.0, 1.5), (16.0, 9.0)),
        ((16.0, 23.0), (16.0, 30.5)),
        ((1.5, 16.0), (9.0, 16.0)),
        ((23.0, 16.0), (30.5, 16.0)),
    )
    for (x1, y1), (x2, y2) in ticks:
        draw.line(
            (left + x1 * scale, top + y1 * scale, left + x2 * scale, top + y2 * scale),
            fill=ring_color,
            width=stroke,
        )

    nuc_r = 3.6 * scale
    draw.ellipse(
        (cx - nuc_r, cy - nuc_r, cx + nuc_r, cy + nuc_r),
        fill=nucleus_color,
    )


def draw_arrow(
    draw: ImageDraw.ImageDraw,
    points: Sequence[Tuple[float, float]],
    color: Tuple[int, int, int, int] = INK_MUTED,
    width: int = 2,
    head_size: float = 6.5,
) -> None:
    """Draw an orthogonal polyline ending with a crisp triangular arrowhead."""
    draw.line(list(points), fill=color, width=width)
    (x1, y1), (x2, y2) = points[-2], points[-1]
    dx = x2 - x1
    dy = y2 - y1
    if abs(dx) >= abs(dy):
        sx = 1.0 if dx > 0 else -1.0
        tip = (x2, y2)
        p2 = (x2 - sx * head_size, y2 - head_size * 0.55)
        p3 = (x2 - sx * head_size, y2 + head_size * 0.55)
    else:
        sy = 1.0 if dy > 0 else -1.0
        tip = (x2, y2)
        p2 = (x2 - head_size * 0.55, y2 - sy * head_size)
        p3 = (x2 + head_size * 0.55, y2 - sy * head_size)
    draw.polygon([tip, p2, p3], fill=color)


def draw_service_map(draw: ImageDraw.ImageDraw, x0: int, y0: int) -> None:
    """Draw the drafted ServiceMap.astro topology in paper-and-ink style."""
    bw, bh = 128, 48
    col_x = (x0, x0 + 144, x0 + 288)
    row_y = (y0 + 22, y0 + 124, y0 + 226, y0 + 328)

    font_name = pick_font(UI_SANS_BOLD_CANDIDATES, 14)
    font_note = mono_font(400, 10)

    # Orthogonal connector paths (drawn before boxes so ends meet cleanly at box borders)
    cx_left = col_x[0] + bw // 2
    cx_mid = col_x[1] + bw // 2
    cx_right = col_x[2] + bw // 2

    # WebClient -> IdentityApi (left offset from WebClient bottom)
    draw_arrow(
        draw,
        [
            (col_x[1] + 22, row_y[0] + bh),
            (col_x[1] + 22, row_y[0] + bh + 26),
            (cx_left, row_y[0] + bh + 26),
            (cx_left, row_y[1] - 2),
        ],
    )
    # WebClient -> NGINX
    draw_arrow(draw, [(cx_mid, row_y[0] + bh), (cx_mid, row_y[1] - 2)])
    # External gRPC clients -> GrpcServer
    draw_arrow(draw, [(cx_right, row_y[0] + 24), (cx_right, row_y[1] - 2)])
    # NGINX -> WebApi x 2
    draw_arrow(draw, [(cx_mid, row_y[1] + bh), (cx_mid, row_y[2] - 8)])
    # WebApi x 2 -> PostgreSQL
    draw_arrow(draw, [(cx_mid, row_y[2] + bh), (cx_mid, row_y[3] - 2)])
    # IdentityApi -> PostgreSQL
    draw_arrow(
        draw,
        [
            (cx_left, row_y[1] + bh),
            (cx_left, row_y[3] + bh // 2),
            (col_x[1] - 2, row_y[3] + bh // 2),
        ],
    )
    # GrpcServer -> PostgreSQL
    draw_arrow(
        draw,
        [
            (cx_right, row_y[1] + bh),
            (cx_right, row_y[3] + bh // 2),
            (col_x[1] + bw + 2, row_y[3] + bh // 2),
        ],
    )

    boxes = [
        (col_x[1], row_y[0], "WebClient", "Astro · preview.mjs", SHEET, SIGNAL, 2, False),
        (col_x[0], row_y[1], "IdentityApi", "OpenID Connect", SHEET, INK, 1, False),
        (col_x[1], row_y[1], "NGINX", "least_conn", SHEET, INK, 1, False),
        (col_x[2], row_y[1], "GrpcServer", "Remote Messaging", SHEET, INK, 1, False),
        (col_x[1], row_y[2], "WebApi × 2", "FastEndpoints REST", SHEET, INK, 1, True),
        (col_x[1], row_y[3], "PostgreSQL", "EF Core · Dapper", PAPER_SUNKEN, INK, 1, False),
    ]

    for bx, by, name, note, fill, border, bwidth, stacked in boxes:
        if stacked:
            draw.rounded_rectangle(
                (bx + 6, by - 6, bx + bw + 6, by + bh - 6),
                radius=2,
                fill=fill,
                outline=border,
                width=1,
            )
        draw.rounded_rectangle(
            (bx, by, bx + bw, by + bh),
            radius=2,
            fill=fill,
            outline=border,
            width=bwidth,
        )
        nb = text_box(draw, name, font_name)
        nw = nb[2] - nb[0]
        draw.text((bx + (bw - nw) / 2, by + 10), name, font=font_name, fill=INK)

        tb = text_box(draw, note, font_note)
        tw = tb[2] - tb[0]
        draw.text((bx + (bw - tw) / 2, by + 29), note, font=font_note, fill=INK_MUTED)


def draw_social(path: Path, size: Tuple[int, int] = (1200, 630)) -> None:
    """Render the primary paper-and-ink Open Graph social preview image."""
    w, h = size
    img = Image.new("RGBA", size, PAPER)
    draw = ImageDraw.Draw(img)

    margin_x = 64
    right_x = w - margin_x

    # Masthead: registration mark + wordmark on left, italic folio on right, double rule below.
    draw_registration_mark(draw, margin_x + 15, 56, 30, stroke_scale=1.15)
    f_wordmark = pick_font(DISPLAY_SERIF_CANDIDATES, 28)
    draw.text((margin_x + 42, 41), "Cpnucleo", font=f_wordmark, fill=INK)

    f_folio = pick_font(DISPLAY_ITALIC_CANDIDATES, 21)
    folio = "A .NET 10 architecture laboratory"
    fb = text_box(draw, folio, f_folio)
    draw.text((right_x - (fb[2] - fb[0]), 45), folio, font=f_folio, fill=INK_MUTED)

    # 3px double rule
    draw.line((margin_x, 96, right_x, 96), fill=RULE_STRONG, width=1)
    draw.line((margin_x, 100, right_x, 100), fill=RULE_STRONG, width=1)

    # Left hero headline: "One project / tracker, built / several ways."
    f_head = pick_font(DISPLAY_SERIF_CANDIDATES, 70)
    f_head_em = pick_font(DISPLAY_ITALIC_CANDIDATES, 70)

    head_x = margin_x
    head_y = 148
    line_step = 76

    draw.text((head_x, head_y), "One project", font=f_head, fill=INK)

    prefix = "tracker, "
    draw.text((head_x, head_y + line_step), prefix, font=f_head, fill=INK)
    pb = text_box(draw, prefix, f_head)
    draw.text((head_x + (pb[2] - pb[0]) + 4, head_y + line_step), "built", font=f_head_em, fill=SIGNAL)

    draw.text((head_x, head_y + line_step * 2), "several ways.", font=f_head_em, fill=SIGNAL)

    # Stack subtitle
    f_sub = pick_font(UI_SANS_CANDIDATES, 21)
    sub_y = 432
    draw.text(
        (head_x, sub_y),
        "REST and gRPC · EF Core and Dapper · OpenID Connect ·",
        font=f_sub,
        fill=INK_BODY,
    )
    draw.text((head_x, sub_y + 32), "PostgreSQL", font=f_sub, fill=INK_BODY)

    # Right drafted service map
    draw_service_map(draw, x0=716, y0=128)

    # Footer rule & canonical jonathanperis.dev/cpnucleo URL
    footer_rule_y = 546
    draw.line((margin_x, footer_rule_y, right_x, footer_rule_y), fill=RULE, width=1)

    f_footer = mono_font(400, 17)
    url_text = "jonathanperis.dev/cpnucleo"
    draw.text((margin_x, 566), url_text, font=f_footer, fill=INK_BODY)

    licence_text = "Open source, MIT licence"
    lb = text_box(draw, licence_text, f_footer)
    draw.text((right_x - (lb[2] - lb[0]), 566), licence_text, font=f_footer, fill=INK_BODY)

    img.convert("RGB").save(path, optimize=True)


def render_tile_icon(size: int) -> Image.Image:
    """Render a crisp rounded paper tile with the registration mark at high supersampling."""
    hi = 1024
    tile = Image.new("RGBA", (hi, hi), (0, 0, 0, 0))
    draw = ImageDraw.Draw(tile)
    radius = round(hi * 0.16)
    draw.rounded_rectangle((0, 0, hi - 1, hi - 1), radius=radius, fill=PAPER)
    draw_registration_mark(
        draw,
        cx=hi / 2.0,
        cy=hi / 2.0,
        size=hi * 0.80,
        ring_color=INK,
        nucleus_color=SIGNAL,
        stroke_scale=1.1,
    )
    return tile.resize((size, size), Image.Resampling.LANCZOS)


def make_icons() -> None:
    """Generate PNG and multi-frame ICO favicon/touch assets matching DESIGN.md."""
    icon256 = render_tile_icon(256)
    icon256.save(OUT_FAVICON_PNG, optimize=True)
    render_tile_icon(32).save(OUT_FAVICON_32, optimize=True)
    render_tile_icon(180).save(OUT_APPLE, optimize=True)
    icon256.save(FAVICON, format="ICO", sizes=[(32, 32), (256, 256)])


def assert_assets() -> None:
    """Verify generated image dimensions and formats before committing."""
    expected = {
        OUT_SOCIAL: (1200, 630),
        OUT_THUMB: (600, 315),
        OUT_FAVICON_PNG: (256, 256),
        OUT_FAVICON_32: (32, 32),
        OUT_APPLE: (180, 180),
    }
    for path, size in expected.items():
        im = Image.open(path)
        assert im.size == size, f"{path} expected {size}, got {im.size}"
        assert im.format == "PNG", f"{path} expected PNG, got {im.format}"
        assert path.stat().st_size > 500, f"{path} unexpectedly small"
    ico = Image.open(FAVICON)
    assert {(32, 32), (256, 256)}.issubset(ico.ico.sizes()), f"favicon.ico sizes {ico.ico.sizes()} missing expected frames"


def digest(paths: Iterable[Path]) -> str:
    """Return a stable digest for deterministic asset checks."""
    h = hashlib.sha256()
    for path in paths:
        h.update(path.name.encode())
        h.update(path.read_bytes())
    return h.hexdigest()


def main() -> None:
    """Generate every Cpnucleo social preview and icon fallback asset."""
    PUBLIC.mkdir(parents=True, exist_ok=True)
    make_icons()
    draw_social(OUT_SOCIAL, (1200, 630))
    # Downsample from primary preview to guarantee exact sibling composition at compact card scale.
    Image.open(OUT_SOCIAL).resize((600, 315), Image.Resampling.LANCZOS).save(OUT_THUMB, optimize=True)
    assert_assets()
    paths = [OUT_SOCIAL, OUT_THUMB, OUT_FAVICON_PNG, OUT_FAVICON_32, OUT_APPLE, FAVICON]
    print("generated")
    for path in paths:
        im = Image.open(path)
        print(f"{path.relative_to(ROOT)} {im.size} {path.stat().st_size} bytes")
    print("sha256", digest(paths))


if __name__ == "__main__":
    main()
