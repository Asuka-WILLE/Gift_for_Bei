"""
Art_Pack2 Batch 3 Building 1 — B_CreamApartment Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

REBUILD (Lively Multi-Unit Residential Flats):
  - No longer a single pretty house: this is a dense apartment block where you can COUNT the
    households. Clear floor-slab bands, staggered per-unit bay facades, an exterior white-railed
    staircase + access gallery, and above all DIFFERENTIATED LIFE BALCONIES per unit (clotheslines
    with round laundry & quilts, flower boxes, private striped awnings, shuttered windows).
  - Footprint: Fixed 8.0m x 6.0m (4x3 grid; geometry strictly centered <= 7.96m x 5.96m)
  - Progression:
      Lv1: Cozy 2-story 4-unit row flats (2 differentiated balconies per floor + exterior stair + mailboxes)
      Lv2: 2.5-story L-shaped flats (projecting balcony wing + attic dormer unit + bench & bike rack)
      Lv3: Standard 3-story 9-unit French tenement (dense balconies, exterior gallery, twin dormers)
      Lv4: Landmark "Cream Garden Flats": 3.5-story symmetric block with rounded balcony corner
           bays, roof-garden sun terrace & glass greenhouse pavilion, mailbox gallery, bench, hedges
  - Variants A / B / C / D:
      A: Vanilla cream + peach tiles + mint shutters
      B: Strawberry macaron pink + sakura tiles + butter-yellow awnings
      C: Mint green + sea-salt blue-grey tiles + peach shutters
      D: Butter cream + lavender tiles + sky-blue awnings

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_cream_apartment.py
"""
import os
import sys
import math
import bpy
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack2_common import (  # noqa: E402
    VERSION,
    Pack2Builder,
    clear_scene,
    sync_pack2_palette_texture,
    export_pack2_fbx,
    save_pack2_blend,
    audit_mesh_object,
    render_16matrix_sheet,
)

THEMES = {
    "A": {"wall": "cream_wall",  "wall2": "plaza_cream", "roof": "roof_peach",      "awning": "candy_mint",
          "rail": "white_clean", "shutter": "roof_sage",  "flower": "sakura_pink",   "door": "wood_mid",
          "cloth": ("sakura_pink", "sky_pastel", "tulip_yellow"), "trim": "white_clean", "mail": "sky_pastel"},
    "B": {"wall": "wall_peach",  "wall2": "cream_wall",  "roof": "sakura_deep",     "awning": "butter_wall",
          "rail": "white_clean", "shutter": "white_clean", "flower": "rose_red",    "door": "wood_mid",
          "cloth": ("rose_red", "white_clean", "lavender_purple"), "trim": "white_clean", "mail": "sakura_pink"},
    "C": {"wall": "wall_mint",   "wall2": "cream_wall",  "roof": "roof_slate",      "awning": "roof_peach",
          "rail": "white_clean", "shutter": "roof_peach", "flower": "tulip_yellow", "door": "wood_mid",
          "cloth": ("tulip_yellow", "white_clean", "sakura_pink"), "trim": "white_clean", "mail": "candy_mint"},
    "D": {"wall": "butter_wall", "wall2": "cream_wall",  "roof": "lavender_purple", "awning": "sky_pastel",
          "rail": "white_clean", "shutter": "sky_pastel", "flower": "sakura_pink",  "door": "wood_mid",
          "cloth": ("sky_pastel", "tulip_coral", "white_clean"), "trim": "white_clean", "mail": "lavender_purple"},
}

LV = {
    1: {"units": 2, "uw": 1.85, "d": 2.25, "floors": 2, "fh": 1.78, "gallery": 1, "wing": None,
        "dormers": 0, "corner": False, "roof": "hip", "greenhouse": False, "bikes": False, "bench": False,
        "mail": 4, "lamps": 1},
    2: {"units": 2, "uw": 1.95, "d": 2.30, "floors": 2, "fh": 1.82, "gallery": 1, "wing": (1.60, 0.80),
        "dormers": 1, "corner": False, "roof": "mansard", "greenhouse": False, "bikes": True, "bench": True,
        "mail": 4, "lamps": 1},
    3: {"units": 3, "uw": 1.85, "d": 2.38, "floors": 3, "fh": 1.80, "gallery": 2, "wing": None,
        "dormers": 2, "corner": False, "roof": "mansard", "greenhouse": False, "bikes": True, "bench": True,
        "mail": 6, "lamps": 2},
    4: {"units": 3, "uw": 1.85, "d": 2.40, "floors": 3, "fh": 1.88, "gallery": 2, "wing": None,
        "dormers": 0, "corner": True, "roof": "terrace", "greenhouse": True, "bikes": True, "bench": True,
        "mail": 6, "lamps": 2},
}

YOFFS = (0.20, 0.08, 0.16)


def _beam_rot(p0, p1):
    d = Vector(p1) - Vector(p0)
    length = d.length
    pitch = math.degrees(math.asin(max(-1.0, min(1.0, d.z / length))))
    yaw = math.degrees(math.atan2(-d.x, d.y))
    return length, pitch, yaw


def add_beam(b, p0, p1, w=0.10, h=0.10, swatch="wood_mid", bevel=0.025, segments=1, mat_index=0):
    length, pitch, yaw = _beam_rot(p0, p1)
    mid = (Vector(p0) + Vector(p1)) * 0.5
    b.add_rounded_box((w, length, h), loc=tuple(mid), rot_deg=(pitch, 0, yaw),
                      bevel=bevel, segments=segments, swatch=swatch, mat_index=mat_index)


# ---------------------------------------------------------------------------
# APARTMENT FACADE COMPONENTS
# ---------------------------------------------------------------------------
def add_apt_window(b, loc, w=0.74, h=0.88, rot_z_deg=0.0, frame_sw="window_frame", shutter_sw=None,
                   sill_sw="white_clean"):
    """Warm-glowing residential window with cross mullions, sill and optional louver shutters."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((w, 0.13, h), loc=wpos((0, 0, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.035, segments=1, swatch=frame_sw)
    b.add_rounded_box((w - 0.16, 0.08, h - 0.16), loc=wpos((0, -0.04, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.02, segments=1, swatch="window_glow", mat_index=1)
    b.add_rounded_box((0.05, 0.05, h - 0.14), loc=wpos((0, -0.085, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.012, segments=1, swatch=frame_sw)
    b.add_rounded_box((w - 0.14, 0.05, 0.05), loc=wpos((0, -0.085, h * 0.14)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.012, segments=1, swatch=frame_sw)
    b.add_rounded_box((w + 0.18, 0.20, 0.09), loc=wpos((0, -0.07, -h * 0.5 - 0.03)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.03, segments=1, swatch=sill_sw)
    if shutter_sw:
        sw = w * 0.36
        for sgn in (-1.0, 1.0):
            b.add_rounded_box((sw, 0.06, h * 0.94), loc=wpos((sgn * (w * 0.5 + sw * 0.54), -0.05, 0)),
                              rot_deg=(0, 0, rot_z_deg), bevel=0.02, segments=1, swatch=shutter_sw)
            for k in range(3):
                b.add_rounded_box((sw * 0.78, 0.03, 0.035),
                                  loc=wpos((sgn * (w * 0.5 + sw * 0.54), -0.09, (k - 1) * h * 0.26)),
                                  rot_deg=(0, 0, rot_z_deg), bevel=0.01, segments=1, swatch=frame_sw)


def add_unit_door(b, loc, w=0.78, h=1.30, rot_z_deg=0.0, door_sw="wood_mid", frame_sw="white_clean", lamp=True):
    """Apartment unit door with a warm transom light and a porch lamp."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((w + 0.16, 0.16, h + 0.14), loc=wpos((0, 0, h * 0.5 + 0.05)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.04, segments=1, swatch=frame_sw)
    b.add_rounded_box((w, 0.10, h), loc=wpos((0, -0.05, h * 0.5)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.03, segments=1, swatch=door_sw)
    b.add_rounded_box((w - 0.20, 0.05, h * 0.30), loc=wpos((0, -0.10, h * 0.72)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.02, segments=1, swatch="window_glow", mat_index=1)
    b.add_sphere(0.05, loc=wpos((w * 0.30, -0.12, h * 0.46)), u_segs=8, v_segs=6, swatch="gold_bell")
    if lamp:
        b.add_sphere((0.09, 0.09, 0.11), loc=wpos((w * 0.5 + 0.16, -0.10, h * 0.92)),
                     u_segs=8, v_segs=6, swatch="window_glow", mat_index=1)
        b.add_cylinder(0.11, 0.05, 0.07, segs=8, loc=wpos((w * 0.5 + 0.16, -0.10, h * 0.92 + 0.11)),
                       rot_deg=(0, 0, rot_z_deg), bevel_caps=0.012, swatch="iron_dark")


def add_balcony(b, x, yf, z, w, style, th, depth=0.54):
    """Differentiated life balcony: 0 clothesline, 1 flower box, 2 private awning, 3 potted plants."""
    yc = yf - depth * 0.5 + 0.02
    b.add_rounded_box((w, depth, 0.12), loc=(x, yc, z), bevel=0.04, segments=1, swatch="white_clean")
    for sgn in (-1.0, 1.0):
        b.add_sphere((0.11, 0.15, 0.13), loc=(x + sgn * w * 0.34, yf - 0.14, z - 0.11), u_segs=8, v_segs=6, swatch=th["wall2"])
    front = yf - depth + 0.06
    rail_z = z + 0.46
    b.add_rounded_box((w + 0.02, 0.07, 0.07), loc=(x, front, rail_z), bevel=0.02, segments=1, swatch=th["rail"])
    for sgn in (-1.0, 1.0):
        sx = x + sgn * (w * 0.5 - 0.03)
        b.add_rounded_box((0.07, depth * 0.86, 0.07), loc=(sx, yc, rail_z), bevel=0.02, segments=1, swatch=th["rail"])
        b.add_rounded_box((0.06, 0.06, 0.44), loc=(sx, front, z + 0.24), bevel=0.015, segments=1, swatch=th["rail"])
    n_posts = max(3, int(round(w / 0.30)))
    for i in range(1, n_posts):
        px = x - w * 0.46 + (w * 0.92) * (i / n_posts)
        b.add_rounded_box((0.045, 0.045, 0.42), loc=(px, front, z + 0.24), bevel=0.012, segments=1, swatch=th["rail"])

    if style == 0:  # clothesline with round laundry & a quilt
        for sgn in (-1.0, 1.0):
            b.add_capsule((x + sgn * (w * 0.46), front, z + 0.05), (x + sgn * (w * 0.46), front, z + 1.05),
                          0.028, 0.024, segs=6, hemi=2, swatch="wood_mid")
        add_beam(b, (x - w * 0.46, front, z + 1.02), (x + w * 0.46, front, z + 1.02), w=0.025, h=0.025, swatch="straw_hat", bevel=0.008)
        cloth = th["cloth"]
        b.add_rounded_box((w * 0.42, 0.05, 0.42), loc=(x - w * 0.18, front, z + 0.80), bevel=0.03, segments=1, swatch=cloth[0])
        b.add_rounded_box((0.20, 0.05, 0.24), loc=(x + w * 0.16, front, z + 0.88), bevel=0.03, segments=1, swatch=cloth[1])
        b.add_sphere((0.09, 0.04, 0.09), loc=(x + w * 0.36, front, z + 0.93), u_segs=8, v_segs=6, swatch=cloth[2])
        b.add_sphere((0.08, 0.04, 0.08), loc=(x + w * 0.02, front, z + 0.95), u_segs=8, v_segs=6, swatch="white_clean")
    elif style == 1:  # lush flower box on the railing
        fb = min(w * 0.76, 1.10)
        b.add_rounded_box((fb, 0.22, 0.18), loc=(x, front - 0.08, z + 0.36), bevel=0.035, segments=1, swatch="wood_light")
        b.add_rounded_box((fb - 0.08, 0.18, 0.12), loc=(x, front - 0.08, z + 0.46), bevel=0.04, segments=1, swatch="pine_mid")
        for k in range(3):
            fx = x - fb * 0.30 + fb * 0.30 * k
            b.add_sphere(0.095, loc=(fx, front - 0.11, z + 0.55), u_segs=8, v_segs=6,
                         swatch=th["flower"] if k != 1 else "tulip_yellow")
    elif style == 2:  # private striped awning
        n = 4
        sw = (w + 0.10) / n
        for i in range(n):
            ax = x - (w + 0.10) * 0.5 + (i + 0.5) * sw
            b.add_rounded_box((sw * 1.02, 0.62, 0.09), loc=(ax, yf - 0.30, z + 1.36), rot_deg=(24, 0, 0),
                              bevel=0.03, segments=1, swatch=th["awning"] if i % 2 == 0 else "white_clean")
            b.add_sphere((sw * 0.46, 0.085, 0.085), loc=(ax, yf - 0.56, z + 1.22), u_segs=8, v_segs=6,
                         swatch=th["awning"] if i % 2 == 0 else "white_clean")
    else:  # potted plants & a tiny cafe table
        for (ox, r, sw) in ((-w * 0.30, 0.14, "sprout_green"), (w * 0.32, 0.12, "clover_green")):
            b.add_cylinder(r * 0.85, r * 0.70, 0.20, segs=10, loc=(x + ox, yc - 0.06, z + 0.16), bevel_caps=0.02, swatch="brick_warm")
            b.add_sphere((r, r, r * 1.15), loc=(x + ox, yc - 0.06, z + 0.38), u_segs=8, v_segs=6, swatch=sw)
            b.add_sphere(0.06, loc=(x + ox, yc - 0.06, z + 0.55), u_segs=8, v_segs=6, swatch=th["flower"])
        b.add_cylinder(0.16, 0.16, 0.05, segs=10, loc=(x, yc - 0.10, z + 0.32), bevel_caps=0.015, swatch="wood_light")
        b.add_capsule((x, yc - 0.10, z + 0.06), (x, yc - 0.10, z + 0.30), 0.03, 0.03, segs=6, hemi=2, swatch="iron_dark")


def add_gallery(b, x_wall, y0, y1, z, th, side=-1.0, w=0.75):
    """Exterior access gallery (semi-outdoor corridor) with white railing along a side wall."""
    xc = x_wall + side * w * 0.5
    length = y1 - y0
    yc = (y0 + y1) * 0.5
    b.add_rounded_box((w, length, 0.12), loc=(xc, yc, z), bevel=0.04, segments=1, swatch="white_clean")
    xo = x_wall + side * (w - 0.05)
    b.add_rounded_box((0.07, length, 0.07), loc=(xo, yc, z + 0.50), bevel=0.02, segments=1, swatch=th["rail"])
    b.add_rounded_box((0.05, length, 0.05), loc=(xo, yc, z + 0.26), bevel=0.015, segments=1, swatch=th["rail"])
    n = max(3, int(round(length / 0.55)))
    for i in range(n + 1):
        py = y0 + length * (i / n)
        b.add_rounded_box((0.055, 0.055, 0.48), loc=(xo, py, z + 0.26), bevel=0.015, segments=1, swatch=th["rail"])
    for k in range(3):
        py = y0 + length * (0.18 + 0.32 * k)
        b.add_rounded_box((w * 0.80, 0.09, 0.12), loc=(xc, py, z - 0.10), bevel=0.02, segments=1, swatch=th["wall2"])


def add_stair_flight(b, x, y_a, z_a, y_b, z_b, w=0.70, n=7, rail_sw="white_clean", tread_sw="stone_light",
                     rail_side=-1.0):
    """Exterior staircase flight (treads + stringers + white handrail) from (y_a, z_a) to (y_b, z_b)."""
    run = abs(y_b - y_a) / n
    for i in range(n):
        t = (i + 0.5) / n
        b.add_rounded_box((w, run + 0.06, 0.10), loc=(x, y_a + (y_b - y_a) * t, z_a + (z_b - z_a) * t),
                          bevel=0.03, segments=1, swatch=tread_sw)
    for sgn in (-1.0, 1.0):
        add_beam(b, (x + sgn * (w * 0.5 - 0.04), y_a, z_a - 0.04), (x + sgn * (w * 0.5 - 0.04), y_b, z_b - 0.04),
                 w=0.08, h=0.16, swatch="wood_mid")
    xo = x + rail_side * (w * 0.5 - 0.03)
    add_beam(b, (xo, y_a, z_a + 0.56), (xo, y_b, z_b + 0.56), w=0.07, h=0.07, swatch=rail_sw)
    for i in range(0, n + 1, 2):
        t = i / n
        yy, zz = y_a + (y_b - y_a) * t, z_a + (z_b - z_a) * t
        b.add_capsule((xo, yy, zz), (xo, yy, zz + 0.56), 0.03, 0.03, segs=6, hemi=2, swatch=rail_sw)


def add_roof_dormer(b, loc, th, width=1.02, height=1.00):
    """Attic dormer unit with a warm glowing window and a mini gable cap."""
    x, y, z = loc
    b.add_rounded_box((width, 0.86, height), loc=(x, y, z + height * 0.46), bevel=0.08, segments=1, swatch=th["wall"])
    add_apt_window(b, (x, y - 0.43, z + height * 0.46), w=width * 0.60, h=height * 0.62)
    b.add_rounded_box((width + 0.28, 1.00, 0.36), loc=(x, y - 0.02, z + height + 0.08),
                      bevel=0.09, segments=1, swatch=th["roof"], taper_top=0.26)
    b.add_sphere(0.085, loc=(x, y - 0.44, z + height + 0.28), u_segs=8, v_segs=6, swatch="white_clean")


def add_corner_bay(b, cx, cy, z0, r, floors, fh, th, side):
    """Rounded corner bay tower with wrap-around balconies on every floor."""
    for f in range(floors):
        zf = z0 + f * fh
        b.add_cylinder(r, r * 0.99, fh, segs=20, loc=(cx, cy, zf + fh * 0.5), bevel_caps=0.04, swatch=th["wall2"])
        b.add_torus(r * 1.02, 0.06, major_segs=20, minor_segs=6, loc=(cx, cy, zf + fh), swatch=th["trim"])
        b.add_round_window((cx, cy - r * 0.99, zf + fh * 0.60), radius=0.28, frame_sw="window_frame")
        for ang in (-90.0 - side * 52.0, -90.0, -90.0 + side * 52.0):
            a = math.radians(ang)
            px, py = cx + (r + 0.20) * math.cos(a), cy + (r + 0.20) * math.sin(a)
            rz = ang + 90.0
            b.add_rounded_box((0.70, 0.42, 0.11), loc=(px, py, zf + 0.10), rot_deg=(0, 0, rz),
                              bevel=0.035, segments=1, swatch="white_clean")
            ox, oy = cx + (r + 0.38) * math.cos(a), cy + (r + 0.38) * math.sin(a)
            b.add_rounded_box((0.70, 0.06, 0.06), loc=(ox, oy, zf + 0.52), rot_deg=(0, 0, rz),
                              bevel=0.02, segments=1, swatch=th["rail"])
            for sgn in (-1.0, 1.0):
                tx = ox + sgn * 0.30 * math.cos(math.radians(rz))
                ty = oy + sgn * 0.30 * math.sin(math.radians(rz))
                b.add_rounded_box((0.05, 0.05, 0.40), loc=(tx, ty, zf + 0.32), rot_deg=(0, 0, rz),
                                  bevel=0.012, segments=1, swatch=th["rail"])
            if f % 2 == 0:
                b.add_sphere(0.10, loc=(ox, oy, zf + 0.62), u_segs=8, v_segs=6, swatch=th["flower"])
            else:
                b.add_rounded_box((0.30, 0.05, 0.30), loc=(ox, oy, zf + 0.70), rot_deg=(0, 0, rz),
                                  bevel=0.025, segments=1, swatch=th["cloth"][f % 3])
    ztop = z0 + floors * fh
    b.add_lathe([(0.0, ztop), (r * 1.14, ztop), (r * 1.12, ztop + 0.16), (0.0, ztop + 0.92)],
                segs=20, loc=(cx, cy, 0), swatch=th["roof"])
    b.add_sphere(0.09, loc=(cx, cy, ztop + 0.96), u_segs=8, v_segs=6, swatch="gold_bell")


def add_greenhouse(b, loc, w=1.50, d=1.20, h=1.10, frame_sw="copper_warm"):
    """Glass greenhouse pavilion with glowing panes (mat_index=1)."""
    x, y, z = loc
    b.add_rounded_box((w + 0.16, d + 0.16, 0.16), loc=(x, y, z + 0.08), bevel=0.04, segments=1, swatch="stone_light")
    for sx in (-w * 0.5, w * 0.5):
        for sy in (-d * 0.5, d * 0.5):
            b.add_rounded_box((0.09, 0.09, h), loc=(x + sx, y + sy, z + 0.16 + h * 0.5), bevel=0.02, segments=1, swatch=frame_sw)
    b.add_rounded_box((w - 0.06, d - 0.06, h * 0.86), loc=(x, y, z + 0.16 + h * 0.45), bevel=0.03, segments=1,
                      swatch="window_glow", mat_index=1)
    for sy in (-d * 0.5, d * 0.5):
        b.add_rounded_box((w + 0.06, 0.07, 0.07), loc=(x, y + sy, z + 0.16 + h), bevel=0.02, segments=1, swatch=frame_sw)
    for sgn in (-1.0, 1.0):
        add_beam(b, (x + sgn * (w * 0.5 + 0.04), y, z + 0.18 + h), (x, y, z + 0.18 + h + 0.52),
                 w=d + 0.08, h=0.08, swatch="window_glow", bevel=0.025, mat_index=1)
        add_beam(b, (x + sgn * (w * 0.5 + 0.04), y - d * 0.5 - 0.04, z + 0.18 + h), (x, y - d * 0.5 - 0.04, z + 0.18 + h + 0.52),
                 w=0.07, h=0.10, swatch=frame_sw)
        add_beam(b, (x + sgn * (w * 0.5 + 0.04), y + d * 0.5 + 0.04, z + 0.18 + h), (x, y + d * 0.5 + 0.04, z + 0.18 + h + 0.52),
                 w=0.07, h=0.10, swatch=frame_sw)
    b.add_capsule((x, y - d * 0.5 - 0.06, z + 0.18 + h + 0.55), (x, y + d * 0.5 + 0.06, z + 0.18 + h + 0.55),
                  0.05, 0.05, segs=8, hemi=2, swatch=frame_sw)
    for (ox, oy) in ((-0.30, 0.10), (0.28, -0.12)):
        b.add_sphere((0.18, 0.18, 0.24), loc=(x + ox, y + oy, z + 0.34), u_segs=8, v_segs=6, swatch="sprout_green")


# ---------------------------------------------------------------------------
# FORECOURT COMPONENTS
# ---------------------------------------------------------------------------
def add_mailbox_bank(b, loc, n=4, accent_sw="sky_pastel", rot_z=0.0):
    """Community mailbox row on a wooden stand."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    w = 0.42 * n + 0.20
    for sx in (-w * 0.44, w * 0.44):
        b.add_rounded_box((0.09, 0.09, 0.92), loc=wpos((sx, 0, 0.46)), rot_deg=(0, 0, rot_z),
                          bevel=0.02, segments=1, swatch="wood_mid")
    b.add_rounded_box((w, 0.20, 0.52), loc=wpos((0, 0, 0.84)), rot_deg=(0, 0, rot_z),
                      bevel=0.035, segments=1, swatch="wood_light")
    for i in range(n):
        ox = -w * 0.5 + 0.21 + i * 0.42
        b.add_rounded_box((0.34, 0.06, 0.38), loc=wpos((ox, -0.10, 0.84)), rot_deg=(0, 0, rot_z),
                          bevel=0.02, segments=1, swatch=accent_sw)
        b.add_rounded_box((0.20, 0.03, 0.05), loc=wpos((ox, -0.14, 0.90)), rot_deg=(0, 0, rot_z),
                          bevel=0.01, segments=1, swatch="iron_dark")


def add_bike_rack(b, loc, n=2, rot_z=0.0):
    """Bicycle parking rail with cute chibi bicycles."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    w = 0.55 * n + 0.30
    for sx in (-w * 0.5, w * 0.5):
        b.add_capsule(wpos((sx, 0, 0.0)), wpos((sx, 0, 0.58)), 0.04, 0.035, segs=6, hemi=2, swatch="iron_dark")
    b.add_capsule(wpos((-w * 0.5, 0, 0.56)), wpos((w * 0.5, 0, 0.56)), 0.035, 0.035, segs=6, hemi=2, swatch="iron_dark")
    for i in range(n):
        ox = -w * 0.5 + 0.36 + i * 0.55
        for wy in (-0.26, 0.26):
            b.add_torus(0.19, 0.035, major_segs=14, minor_segs=6, loc=wpos((ox, wy, 0.20)),
                        rot_deg=(0, 90, rot_z), swatch="iron_dark")
        b.add_capsule(wpos((ox, -0.26, 0.20)), wpos((ox, 0.02, 0.52)), 0.03, 0.03, segs=6, hemi=2,
                      swatch=("awning_red", "sky_pastel", "candy_mint")[i % 3])
        b.add_capsule(wpos((ox, 0.26, 0.20)), wpos((ox, 0.02, 0.52)), 0.03, 0.03, segs=6, hemi=2,
                      swatch=("awning_red", "sky_pastel", "candy_mint")[i % 3])
        b.add_capsule(wpos((ox, 0.26, 0.20)), wpos((ox, 0.20, 0.66)), 0.028, 0.028, segs=6, hemi=2, swatch="iron_dark")
        b.add_rounded_box((0.10, 0.22, 0.06), loc=wpos((ox, -0.02, 0.56)), rot_deg=(0, 0, rot_z),
                          bevel=0.02, segments=1, swatch="leather_tan")
        b.add_capsule(wpos((ox - 0.16, 0.20, 0.68)), wpos((ox + 0.16, 0.20, 0.68)), 0.025, 0.025,
                      segs=6, hemi=2, swatch="iron_dark")


def add_bench(b, loc, rot_z=0.0):
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for sx in (-0.52, 0.52):
        b.add_rounded_box((0.09, 0.42, 0.34), loc=wpos((sx, 0, 0.17)), rot_deg=(0, 0, rot_z),
                          bevel=0.02, segments=1, swatch="iron_dark")
    b.add_rounded_box((1.24, 0.44, 0.08), loc=wpos((0, 0, 0.38)), rot_deg=(0, 0, rot_z),
                      bevel=0.03, segments=1, swatch="wood_light")
    b.add_rounded_box((1.24, 0.08, 0.36), loc=wpos((0, 0.20, 0.62)), rot_deg=(-10, 0, rot_z),
                      bevel=0.03, segments=1, swatch="wood_light")


def add_topiary(b, loc):
    """Potted topiary tree (Var A forecourt)."""
    x, y, z = loc
    b.add_cylinder(0.24, 0.19, 0.30, segs=12, loc=(x, y, z + 0.15), bevel_caps=0.03, swatch="brick_warm")
    b.add_capsule((x, y, z + 0.28), (x, y, z + 0.62), 0.045, 0.04, segs=6, hemi=2, swatch="bark_brown")
    b.add_sphere((0.26, 0.26, 0.24), loc=(x, y, z + 0.78), u_segs=10, v_segs=8, swatch="hedge_dark")
    b.add_sphere((0.18, 0.18, 0.17), loc=(x, y, z + 1.08), u_segs=10, v_segs=8, swatch="pine_mid")


def add_planter_tree(b, loc):
    """Round stone planter with a little garden tree (Var C forecourt)."""
    x, y, z = loc
    b.add_cylinder(0.46, 0.40, 0.34, segs=14, loc=(x, y, z + 0.17), bevel_caps=0.04, swatch="stone_light")
    b.add_cylinder(0.36, 0.36, 0.06, segs=14, loc=(x, y, z + 0.33), bevel_caps=0.0, swatch="soil_warm")
    b.add_capsule((x, y, z + 0.32), (x, y, z + 1.05), 0.07, 0.055, segs=8, hemi=2, swatch="bark_brown")
    b.add_sphere((0.42, 0.42, 0.36), loc=(x, y, z + 1.30), u_segs=12, v_segs=10, swatch="clover_green")
    b.add_sphere((0.30, 0.30, 0.26), loc=(x + 0.22, y - 0.10, z + 1.52), u_segs=10, v_segs=8, swatch="sprout_green")


def add_bird_bath(b, loc):
    """Little courtyard bird bath / fountain (Var D forecourt)."""
    x, y, z = loc
    b.add_cylinder(0.34, 0.28, 0.12, segs=14, loc=(x, y, z + 0.06), bevel_caps=0.03, swatch="stone_light")
    b.add_capsule((x, y, z + 0.10), (x, y, z + 0.56), 0.09, 0.07, segs=8, hemi=2, swatch="stone_light")
    b.add_cylinder(0.40, 0.42, 0.14, segs=16, loc=(x, y, z + 0.62), bevel_caps=0.04, swatch="stone_warm")
    b.add_cylinder(0.34, 0.34, 0.04, segs=16, loc=(x, y, z + 0.69), bevel_caps=0.0, swatch="water_clear")
    b.add_sphere(0.09, loc=(x + 0.10, y - 0.10, z + 0.76), u_segs=8, v_segs=6, swatch="sky_pastel")


def add_hedge(b, x0, x1, y, z0, h=0.44, w=0.44):
    """Low trimmed garden hedge with leafy tufts."""
    b.add_rounded_box((x1 - x0, w, h), loc=((x0 + x1) * 0.5, y, z0 + h * 0.5), bevel=0.10, segments=2, swatch="hedge_dark")
    n = max(2, int((x1 - x0) / 0.55))
    for i in range(n):
        px = x0 + (x1 - x0) * ((i + 0.5) / n)
        b.add_sphere((0.20, 0.16, 0.10), loc=(px, y, z0 + h + 0.02), u_segs=8, v_segs=6, swatch="pine_mid")
        b.add_sphere(0.075, loc=(px + 0.10, y - 0.12, z0 + h + 0.06), u_segs=8, v_segs=6, swatch="sakura_pink")


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDER FOR CREAM APARTMENT (8x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_apartment(lv, var):
    b = Pack2Builder(f"B_CreamApartment_Lv{lv}_{var}")
    th = THEMES[var]
    c = LV[lv]
    z0 = 0.12
    units, uw, D, floors, fh = c["units"], c["uw"], c["d"], c["floors"], c["fh"]
    W = units * uw
    xl = (1.50 - W) * 0.5
    xr = xl + W
    cx = (xl + xr) * 0.5
    yf = 0.28
    yb = yf + D
    top_z = z0 + floors * fh

    # 1) Community forecourt: grass base, stone paving, path tiles, hedges ----------
    b.add_rounded_box((7.90, 5.90, 0.12), loc=(0, 0, 0.06), bevel=0.05, segments=1, swatch="grass_bright")
    b.add_rounded_box((7.72, (yb + 0.16) + 2.86, 0.04), loc=(0, (yb + 0.16 - 2.86) * 0.5, z0 + 0.02),
                      bevel=0.03, segments=1, swatch="stone_warm")
    lobby_i = units // 2 if units > 2 else 0
    lobby_x = xl + (lobby_i + 0.5) * uw
    b.add_rounded_box((1.26, yf + 2.86, 0.05), loc=(lobby_x, (yf - 2.86) * 0.5, z0 + 0.045),
                      bevel=0.03, segments=1, swatch="plaza_cream")
    add_hedge(b, -3.80, lobby_x - 0.95, -2.60, z0 + 0.03)
    add_hedge(b, lobby_x + 0.95, 3.80, -2.60, z0 + 0.03)

    # 2) Apartment block: per-floor body + white slab bands ------------------------
    for f in range(floors):
        zf = z0 + f * fh
        b.add_rounded_box((W, D, fh), loc=(cx, yf + D * 0.5, zf + fh * 0.5), bevel=0.10, segments=2, swatch=th["wall"])
        b.add_rounded_box((W + 0.22, D + 0.22, 0.14), loc=(cx, yf + D * 0.5, zf + fh), bevel=0.05, segments=1, swatch=th["trim"])
        if f == 0:
            b.add_rounded_box((W + 0.18, D + 0.18, 0.26), loc=(cx, yf + D * 0.5, z0 + 0.13),
                              bevel=0.06, segments=1, swatch="stone_light")

    # 3) Individual unit bays with staggered facades & differentiated balconies ----
    for f in range(floors):
        zf = z0 + f * fh
        for i in range(units):
            ux = xl + (i + 0.5) * uw
            yoff = YOFFS[(i + f) % 3]
            style = (i * 2 + f * 3 + lv) % 4
            is_corner = c["corner"] and i in (0, units - 1)
            # back elevation window (every unit, every floor)
            add_apt_window(b, (ux, yb, zf + fh * 0.56), w=0.70, h=0.82, rot_z_deg=180.0)
            if lv >= 3:
                b.add_rounded_box((0.76, 0.20, 0.16), loc=(ux, yb + 0.13, zf + fh * 0.56 - 0.54),
                                  bevel=0.03, segments=1, swatch="wood_light")
                b.add_sphere(0.085, loc=(ux - 0.20, yb + 0.15, zf + fh * 0.56 - 0.44), u_segs=8, v_segs=6, swatch=th["flower"])
                b.add_sphere(0.085, loc=(ux + 0.18, yb + 0.15, zf + fh * 0.56 - 0.44), u_segs=8, v_segs=6, swatch="tulip_yellow")
            if is_corner:
                continue
            y_face = yf - yoff
            b.add_rounded_box((uw - 0.10, 0.62, fh - 0.16), loc=(ux, y_face + 0.31, zf + fh * 0.5),
                              bevel=0.08, segments=2, swatch=th["wall2"])
            if f == 0 and i == lobby_i:
                add_unit_door(b, (ux, y_face, zf + 0.02), w=0.92, h=1.38, door_sw=th["door"], lamp=True)
                b.add_rounded_box((1.30, 0.44, 0.12), loc=(ux, y_face - 0.30, z0 + 0.08), bevel=0.04, segments=1, swatch="stone_light")
                b.add_rounded_box((1.06, 0.34, 0.12), loc=(ux, y_face - 0.18, z0 + 0.19), bevel=0.04, segments=1, swatch="stone_light")
                add_beam(b, (ux - 0.62, y_face - 0.06, zf + 1.52), (ux + 0.62, y_face - 0.06, zf + 1.52),
                         w=0.30, h=0.10, swatch=th["awning"])
            else:
                add_apt_window(b, (ux, y_face, zf + fh * 0.56), w=0.74, h=0.86,
                               shutter_sw=th["shutter"] if style == 3 else None)
                add_balcony(b, ux, y_face, zf + 0.10, uw - 0.24, style, th)
        # right side elevation windows
        for fy in (0.28, 0.72):
            add_apt_window(b, (xr, yf + D * fy, zf + fh * 0.56), w=0.66, h=0.80, rot_z_deg=90.0)
        # left side: gallery doors + windows
        add_unit_door(b, (xl, yf + D * 0.30, zf + 0.02), w=0.70, h=1.24, rot_z_deg=-90.0, door_sw=th["door"], lamp=False)
        add_apt_window(b, (xl, yf + D * 0.72, zf + fh * 0.56), w=0.62, h=0.78, rot_z_deg=-90.0)

    # 4) Projecting balcony wing (Lv2) --------------------------------------------
    if c["wing"]:
        ww, wd = c["wing"]
        wxc = xr - ww * 0.5
        for f in range(floors):
            zf = z0 + f * fh
            b.add_rounded_box((ww, wd + 0.30, fh), loc=(wxc, yf - wd * 0.5 + 0.15, zf + fh * 0.5),
                              bevel=0.10, segments=2, swatch=th["wall2"])
            b.add_rounded_box((ww + 0.20, wd + 0.52, 0.14), loc=(wxc, yf - wd * 0.5 + 0.15, zf + fh),
                              bevel=0.05, segments=1, swatch=th["trim"])
            y_face = yf - wd
            add_apt_window(b, (wxc, y_face, zf + fh * 0.56), w=0.78, h=0.88, shutter_sw=th["shutter"])
            add_balcony(b, wxc, y_face, zf + 0.10, ww - 0.26, (f + 1) % 4, th)
            add_apt_window(b, (xr, yf - wd * 0.45, zf + fh * 0.56), w=0.56, h=0.74, rot_z_deg=90.0)
        b.add_rounded_box((ww + 0.30, wd + 0.60, 0.80), loc=(wxc, yf - wd * 0.5 + 0.15, top_z + 0.36),
                          bevel=0.14, segments=2, swatch=th["roof"], taper_top=0.42)

    # 5) Rounded balcony corner bays (Lv4) ----------------------------------------
    if c["corner"]:
        for sgn, bx in ((-1.0, xl + 0.62), (1.0, xr - 0.62)):
            add_corner_bay(b, bx, yf, z0, 0.62, floors, fh, th, sgn)

    # 6) Exterior staircase + access gallery ---------------------------------------
    xs = xl - 1.15
    add_stair_flight(b, xs, yf - 1.78, z0 + 0.06, yf + D * 0.55, z0 + fh, w=0.70, n=7, rail_sw=th["rail"])
    for g in range(c["gallery"]):
        gz = z0 + (g + 1) * fh
        add_gallery(b, xl, yf, yb, gz, th, side=-1.0, w=0.75)
    if c["gallery"] >= 2:
        add_stair_flight(b, xs, yf + D * 0.55, z0 + fh, yf - 0.60, z0 + 2 * fh, w=0.70, n=7,
                         rail_sw=th["rail"], rail_side=-1.0)
        b.add_rounded_box((0.80, 0.90, 0.12), loc=(xs + 0.20, yf - 0.78, z0 + 2 * fh), bevel=0.04, segments=1, swatch="white_clean")
        b.add_rounded_box((0.06, 0.90, 0.06), loc=(xs - 0.17, yf - 0.78, z0 + 2 * fh + 0.50), bevel=0.02, segments=1, swatch=th["rail"])
        for sy in (-1.20, -0.40):
            b.add_rounded_box((0.055, 0.055, 0.48), loc=(xs - 0.17, yf + sy, z0 + 2 * fh + 0.26), bevel=0.015, segments=1, swatch=th["rail"])

    # 7) Roof ----------------------------------------------------------------------
    if c["roof"] == "hip":
        b.add_rounded_box((W + 0.44, D + 0.44, 1.02), loc=(cx, yf + D * 0.5, top_z + 0.44),
                          bevel=0.16, segments=2, swatch=th["roof"], taper_top=0.34)
        b.add_chimney((xr - 0.55, yb - 0.45, top_z + 0.95), width=0.44, height=0.80, brick_sw="brick_warm")
    elif c["roof"] == "mansard":
        b.add_rounded_box((W + 0.44, D + 0.44, 1.05), loc=(cx, yf + D * 0.5, top_z + 0.46),
                          bevel=0.16, segments=2, swatch=th["roof"], taper_top=0.66)
        b.add_rounded_box((W * 0.70, D * 0.60, 0.16), loc=(cx, yf + D * 0.5, top_z + 1.02),
                          bevel=0.05, segments=1, swatch=th["wall2"])
        b.add_chimney((xr - 0.55, yb - 0.40, top_z + 1.05), width=0.44, height=0.78, brick_sw="brick_warm")
    else:  # roof-garden sun terrace
        b.add_rounded_box((W + 0.30, D + 0.30, 0.16), loc=(cx, yf + D * 0.5, top_z + 0.06), bevel=0.05, segments=1, swatch="plaza_cream")
        for (px, py, sx, sy) in ((cx, yf - 0.06, W + 0.30, 0.14), (cx, yb + 0.06, W + 0.30, 0.14),
                                 (xl - 0.08, yf + D * 0.5, 0.14, D + 0.30), (xr + 0.08, yf + D * 0.5, 0.14, D + 0.30)):
            b.add_rounded_box((sx, sy, 0.34), loc=(px, py, top_z + 0.26), bevel=0.05, segments=1, swatch=th["wall2"])
        if c["greenhouse"]:
            add_greenhouse(b, (cx + 0.55, yf + D * 0.55, top_z + 0.12), w=1.60, d=1.24, h=1.06)
        for (hx, hy) in ((xl + 0.75, yf + 0.35), (xl + 0.75, yf + 1.05)):
            b.add_rounded_box((0.90, 0.36, 0.26), loc=(hx, hy, top_z + 0.26), bevel=0.05, segments=1, swatch="wood_light")
            b.add_sphere((0.20, 0.16, 0.16), loc=(hx - 0.20, hy, top_z + 0.44), u_segs=8, v_segs=6, swatch="sprout_green")
            b.add_sphere((0.18, 0.15, 0.15), loc=(hx + 0.20, hy, top_z + 0.42), u_segs=8, v_segs=6, swatch="clover_green")
            b.add_sphere(0.075, loc=(hx, hy, top_z + 0.52), u_segs=8, v_segs=6, swatch=th["flower"])
    for d_i in range(c["dormers"]):
        dx = xl + W * ((d_i + 0.5) / c["dormers"])
        add_roof_dormer(b, (dx, yf + 0.42, top_z + 0.22), th)

    # 8) Forecourt life: mailboxes, bikes, bench, entrance lamps ------------------
    add_mailbox_bank(b, (2.85, -1.55, z0 + 0.04), n=c["mail"] // 2, accent_sw=th["mail"], rot_z=-12.0)
    if lv >= 3:
        add_mailbox_bank(b, (1.60, -2.05, z0 + 0.04), n=c["mail"] // 2, accent_sw=th["mail"], rot_z=6.0)
    if c["bikes"]:
        add_bike_rack(b, (2.95, -0.45, z0 + 0.04), n=2 if lv < 4 else 3, rot_z=0.0)
    if c["bench"]:
        add_bench(b, (-0.55, -2.25, z0 + 0.04), rot_z=4.0)
    for k in range(c["lamps"]):
        lx = lobby_x + (-1.05 if k == 0 else 1.05)
        b.add_capsule((lx, yf - 0.52, z0), (lx, yf - 0.52, z0 + 1.92), 0.055, 0.048, segs=8, hemi=2, swatch="iron_dark")
        b.add_sphere((0.14, 0.14, 0.16), loc=(lx, yf - 0.52, z0 + 1.98), u_segs=10, v_segs=8, swatch="window_glow", mat_index=1)
        b.add_cylinder(0.17, 0.05, 0.10, segs=10, loc=(lx, yf - 0.52, z0 + 2.13), bevel_caps=0.02, swatch="iron_dark")
    for (fx, fy, fsw) in ((-2.30, -2.05, th["flower"]), (-1.50, -1.20, "tulip_yellow"), (1.98, -0.70, th["flower"])):
        b.add_flower_tuft((fx, fy, z0 + 0.04), scale=1.20, flower_sw=fsw, leaf_sw="sprout_green", num_blooms=5)
    # Variant-specific forecourt life
    if var == "A":
        for sgn in (-1.0, 1.0):
            add_topiary(b, (lobby_x + sgn * 0.86, yf - 1.42, z0 + 0.04))
    elif var == "B":
        b.add_cafe_umbrella_set((1.15, -1.18, z0 + 0.04), umbrella_sw=th["awning"], stripe_sw="white_clean",
                                has_chairs=True, scale=0.62)
    elif var == "C":
        add_planter_tree(b, (1.10, -1.12, z0 + 0.04))
    else:
        add_bird_bath(b, (1.10, -1.12, z0 + 0.04))

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 3.1: Building 16 B_CreamApartment Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    grid_objs = {}
    all_objs = []
    max_dx, max_dy = 0.0, 0.0

    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = build_apartment(lv, var)
            info = audit_mesh_object(obj, max_width=7.96, max_depth=5.96)
            max_dx = max(max_dx, info["dx"])
            max_dy = max(max_dy, info["dy"])
            export_pack2_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    print(f"[Audit] All 16 B_CreamApartment verified <= 8x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_CreamApartment.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_CreamApartment_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.20,
        dist_fn=lambda lv: 15.8 + (lv - 1) * 1.25,
        tz_fn=lambda lv: 2.35 + (lv - 1) * 0.62,
    )
    print(f"[Done] 16 B_CreamApartment Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
