"""
Art_Pack2 Batch 2 Building 4 — B_ConvenienceStore Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

REBUILD (v2.0): "Open-Front Town Grocer & Market Stall" — the enclosed white box + giant rooftop
coin is GONE. The building itself is now a wide-open market shed:
  - Warm sandstone / red-brick MARKET PAVING (no lawn!) facing the street.
  - 75% of the front is a single wide OPEN SHOPFRONT (no wall, no small arched door!).
    Inside: a warm glowing SHELF WALL (mat_index=1) with 3 wooden shelves packed with colourful
    cans / snack boxes / bottles, plus a wooden CHECKOUT COUNTER with cash register & abacus.
  - Stepped outdoor PRODUCE RACKS overflowing with red apples, golden oranges, green veg crates,
    plus a cold-drink freezer, gashapon machines and gift boxes.
  - Signature asymmetric SINGLE-SLOPE CANTILEVER ROOF (striped colour planks) propped by thick
    diagonal timber braces, an extra-wide FASCIA SIGNBOARD, pennant BUNTING and warm bulb strings.
  - Progression:
      Lv1: Open-front timber market stall + big cantilever roof + 3 produce crate groups (~3.9m)
      Lv2: + L-shaped corner stall extension + freezer / gashapon station + bunting + sun panels (~4.0m)
      Lv3: + staggered 2nd-story storage LOFT (cargo window, hoist beam, banner) + double-span
           stalls + glowing cabinets + string lights (~5.2m)
      Lv4: Bustling 2-story MARKET DEPARTMENT STORE: 3-side-open U-shaped ground stalls + freezer
           + gift racks + 2F wooden gallery + big glowing sign lightbox + high striped tent roof (~6.0m)
  - Variants A / B / C / D:
      A: Classic red-white Japanese grocery shed    B: Warm-orange harvest produce stall
      C: Sky-blue seaside corner shop               D: Mint stationery & snack shop
  - Footprint: Fixed 6.0m x 6.0m (3x3 grid); geometry strictly centered <= 5.96m x 5.96m
  - Scale: Calibrated for 1.0m Tuanzi Shop Clerks (counter 0.85m, opening 2.35m)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_convenience_store.py
"""
import os
import sys
import math
import bmesh
import bpy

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
    "A": {"wall": "cream_wall",  "post": "wood_dark", "roof_a": "awning_red",   "roof_b": "white_clean",
          "sign": "awning_red",   "accent": "gold_bell",   "flower": "tulip_yellow", "floor": "wood_mid"},
    "B": {"wall": "butter_wall", "post": "wood_mid",  "roof_a": "maple_orange", "roof_b": "wheat_gold",
          "sign": "maple_orange", "accent": "maple_red",  "flower": "tulip_coral",  "floor": "wood_mid"},
    "C": {"wall": "white_clean", "post": "wood_mid",  "roof_a": "sky_pastel",   "roof_b": "white_clean",
          "sign": "postman_blue", "accent": "crystal_cyan", "flower": "sakura_pink", "floor": "wood_light"},
    "D": {"wall": "wall_mint",   "post": "wood_dark", "roof_a": "candy_mint",   "roof_b": "white_clean",
          "sign": "candy_mint",   "accent": "sakura_pink", "flower": "tulip_yellow", "floor": "wood_mid"},
}

GOODS = ("rose_red", "tulip_yellow", "sky_pastel", "sprout_green", "sakura_pink",
         "maple_orange", "lavender_purple", "wheat_gold", "candy_mint", "white_clean")
PENNANTS = ("awning_red", "tulip_yellow", "sky_pastel", "sprout_green", "sakura_pink", "maple_orange")


# ---------------------------------------------------------------------------
# HELPERS
# ---------------------------------------------------------------------------
def add_solid(b, poly_a, poly_b, bevel=0.05, segments=2, swatch="cream_wall", mat_index=0):
    """Generic pillowy beveled solid between two matching 3D polygons (any orientation)."""
    va = [b.bm.verts.new(p) for p in poly_a]
    vb = [b.bm.verts.new(p) for p in poly_b]
    faces = [b.bm.faces.new(va), b.bm.faces.new(list(reversed(vb)))]
    n = len(va)
    for i in range(n):
        j = (i + 1) % n
        faces.append(b.bm.faces.new((va[i], vb[i], vb[j], va[j])))
    allv = va + vb
    bmesh.ops.recalc_face_normals(b.bm, faces=faces)
    if bevel > 1e-4:
        edges = list({e for v in allv for e in v.link_edges})
        bev = bmesh.ops.bevel(b.bm, geom=edges, offset=bevel, offset_type='OFFSET',
                              segments=segments, profile=0.55, affect='EDGES', clamp_overlap=True)
        allv = [v for v in (set(allv) | set(bev['verts'])) if v.is_valid]
    faces = list({f for v in allv for f in v.link_faces})
    bmesh.ops.recalc_face_normals(b.bm, faces=faces)
    b._finish_faces(faces, swatch, mat_index=mat_index)


def add_roof_strip(b, x0, x1, y_front, z_front, y_back, z_back, thick, swatch):
    """One sloped roof plank of the single-pitch cantilever roof."""
    a = [(x0, y_back, z_back), (x1, y_back, z_back), (x1, y_front, z_front), (x0, y_front, z_front)]
    add_solid(b, a, [(p[0], p[1], p[2] + thick) for p in a], bevel=0.03, segments=1, swatch=swatch)


def add_light_string(b, p0, p1, count, sag=0.22, glow_idx=1, wire_sw="iron_dark"):
    """Sagging wire with warm/fairy glowing bulbs under the eave."""
    steps = max(6, count * 2)
    pts, rads = [], []
    for i in range(steps + 1):
        t = i / steps
        pts.append((p0[0] + (p1[0] - p0[0]) * t,
                    p0[1] + (p1[1] - p0[1]) * t,
                    p0[2] + (p1[2] - p0[2]) * t - sag * 4.0 * t * (1.0 - t)))
        rads.append(0.020)
    b.add_curved_tube(pts, rads, segs=6, swatch=wire_sw)
    glow_sw = "window_glow" if glow_idx == 1 else "fairy_glow"
    for i in range(count):
        t = (i + 0.5) / count
        b.add_sphere(0.085, loc=(p0[0] + (p1[0] - p0[0]) * t,
                                 p0[1] + (p1[1] - p0[1]) * t,
                                 p0[2] + (p1[2] - p0[2]) * t - sag * 4.0 * t * (1.0 - t) - 0.08),
                     u_segs=8, v_segs=6, swatch=glow_sw, mat_index=glow_idx)


def add_bunting(b, p0, p1, count, sag, colors, wire_sw="iron_dark"):
    """Rope with triangular pennant flags (festive market bunting)."""
    steps = count * 2
    pts = []
    for i in range(steps + 1):
        t = i / steps
        pts.append((p0[0] + (p1[0] - p0[0]) * t,
                    p0[1] + (p1[1] - p0[1]) * t,
                    p0[2] + (p1[2] - p0[2]) * t - sag * 4.0 * t * (1.0 - t)))
    b.add_curved_tube(pts, 0.016, segs=5, swatch=wire_sw)
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    ln = math.hypot(dx, dy)
    ux, uy = dx / ln, dy / ln
    ox, oy = -uy * 0.02, ux * 0.02
    w = 0.20
    for i in range(count):
        t = (i + 0.5) / count
        x = p0[0] + (p1[0] - p0[0]) * t
        y = p0[1] + (p1[1] - p0[1]) * t
        z = p0[2] + (p1[2] - p0[2]) * t - sag * 4.0 * t * (1.0 - t) - 0.02
        tri_a = [(x - ux * w - ox, y - uy * w - oy, z), (x + ux * w - ox, y + uy * w - oy, z), (x - ox, y - oy, z - 0.34)]
        tri_b = [(x - ux * w + ox, y - uy * w + oy, z), (x + ux * w + ox, y + uy * w + oy, z), (x + ox, y + oy, z - 0.34)]
        add_solid(b, tri_a, tri_b, bevel=0.0, segments=1, swatch=colors[i % len(colors)])


def add_shelf_goods(b, x0, x1, y, z):
    """Colourful cans / snack boxes / bottles packed along one shelf board."""
    n = max(2, int((x1 - x0) / 0.38))
    for i in range(n):
        x = x0 + (x1 - x0) * (i + 0.5) / n
        sw = GOODS[(i * 3 + int(z * 7.0)) % len(GOODS)]
        k = (i + int(z * 5.0)) % 3
        if k == 0:
            b.add_cylinder(0.11, 0.11, 0.24, segs=10, loc=(x, y, z + 0.12), bevel_caps=0.02, swatch=sw)
            b.add_cylinder(0.115, 0.115, 0.04, segs=10, loc=(x, y, z + 0.25), swatch="white_clean")
        elif k == 1:
            b.add_rounded_box((0.25, 0.17, 0.30), loc=(x, y, z + 0.15), bevel=0.03, segments=1, swatch=sw)
        else:
            b.add_cylinder(0.085, 0.085, 0.22, segs=10, loc=(x, y, z + 0.11), bevel_caps=0.02, swatch=sw)
            b.add_cylinder(0.04, 0.04, 0.12, segs=8, loc=(x, y, z + 0.28), swatch="white_clean")


def add_produce_rack(b, loc, width, rot_z_deg=0.0, tiers=2):
    """Stepped two-tier wooden produce rack overflowing with colourful fruit / veg crates."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    for tier in range(tiers):
        oy = -0.30 + tier * 0.52
        oz = 0.21 + tier * 0.36
        hh = oz * 2.0
        b.add_rounded_box((width, 0.50, hh), loc=wpos((0, oy, hh * 0.5)), rot_deg=(0, 0, rot_z_deg),
                          bevel=0.04, segments=1, swatch="wood_light")
        n = max(2, int(round(width / 0.62)))
        for i in range(n):
            ox = -width * 0.5 + width * (i + 0.5) / n
            sw = GOODS[(tier * 3 + i * 2) % 6]
            b.add_rounded_box((width / n - 0.08, 0.40, 0.17), loc=wpos((ox, oy, hh + 0.07)),
                              rot_deg=(10, 0, rot_z_deg), bevel=0.03, segments=1, swatch="wood_mid")
            for gx in (-0.09, 0.09):
                for gy in (-0.08, 0.08):
                    b.add_sphere(0.088, loc=wpos((ox + gx, oy + gy, hh + 0.19)), u_segs=6, v_segs=4, swatch=sw)


def add_freezer(b, loc, th, rot_z_deg=0.0):
    """Cold-drink freezer with a glowing glass front and colourful bottles."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((1.05, 0.62, 0.80), loc=wpos((0, 0, 0.40)), rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch="white_clean")
    b.add_rounded_box((1.10, 0.66, 0.10), loc=wpos((0, 0, 0.84)), rot_deg=(0, 0, rot_z_deg), bevel=0.03, swatch=th["sign"])
    b.add_rounded_box((0.92, 0.10, 0.46), loc=wpos((0, -0.28, 0.46)), rot_deg=(0, 0, rot_z_deg), bevel=0.02,
                      swatch="window_glow", mat_index=1)
    for i, sw in enumerate(("rose_red", "tulip_yellow", "sky_pastel", "sprout_green", "sakura_pink")):
        b.add_cylinder(0.07, 0.07, 0.22, segs=8, loc=wpos((-0.34 + i * 0.17, -0.35, 0.42)), bevel_caps=0.015, swatch=sw)


def add_gashapon(b, loc, th, s=1.0):
    """Cute capsule-toy machine with a clear dome full of colourful capsules."""
    x, y, z = loc
    b.add_rounded_box((0.46 * s, 0.46 * s, 0.50 * s), loc=(x, y, z + 0.25 * s), bevel=0.05 * s, swatch=th["sign"])
    b.add_cylinder(0.26 * s, 0.26 * s, 0.06 * s, segs=12, loc=(x, y, z + 0.52 * s), swatch="white_clean")
    b.add_sphere((0.24 * s, 0.24 * s, 0.24 * s), loc=(x, y, z + 0.74 * s), u_segs=12, v_segs=8, swatch="water_clear")
    for k, sw in enumerate(("rose_red", "tulip_yellow", "sky_pastel")):
        a = k * 2.1
        b.add_sphere(0.075 * s, loc=(x + math.cos(a) * 0.10 * s, y + math.sin(a) * 0.10 * s, z + 0.68 * s),
                     u_segs=6, v_segs=4, swatch=sw)
    b.add_cylinder(0.07 * s, 0.07 * s, 0.06 * s, segs=8, loc=(x, y - 0.24 * s, z + 0.28 * s),
                   rot_deg=(90, 0, 0), swatch="gold_bell")


def add_checkout(b, loc, th, rot_z_deg=0.0):
    """Wooden checkout counter with cash register (glowing display) & abacus."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((0.95, 0.52, 0.80), loc=wpos((0, 0, 0.40)), rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch="wood_mid")
    b.add_rounded_box((1.05, 0.62, 0.09), loc=wpos((0, 0, 0.84)), rot_deg=(0, 0, rot_z_deg), bevel=0.03, swatch="wood_light")
    b.add_rounded_box((0.38, 0.32, 0.24), loc=wpos((-0.22, 0.02, 0.99)), rot_deg=(0, 0, rot_z_deg), bevel=0.04, swatch=th["sign"])
    b.add_rounded_box((0.26, 0.06, 0.12), loc=wpos((-0.22, -0.15, 1.05)), rot_deg=(0, 0, rot_z_deg), bevel=0.02,
                      swatch="window_glow", mat_index=1)
    b.add_rounded_box((0.30, 0.20, 0.06), loc=wpos((-0.22, -0.06, 0.89)), rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch="gold_bell")
    b.add_rounded_box((0.40, 0.06, 0.26), loc=wpos((0.26, -0.05, 1.00)), rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch="wood_dark")
    for i in range(4):
        b.add_sphere(0.036, loc=wpos((0.12 + i * 0.09, -0.09, 1.00)), u_segs=6, v_segs=4, swatch="gold_bell")


def add_chalkboard(b, loc, rot_z_deg=0.0, frame_sw="wood_mid"):
    """A-frame chalkboard price board."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    for side in (-1.0, 1.0):
        b.add_rounded_box((0.60, 0.07, 1.05), loc=wpos((0, side * 0.16, 0.50)), rot_deg=(side * 12.0, 0, rot_z_deg),
                          bevel=0.03, swatch=frame_sw)
    b.add_rounded_box((0.50, 0.05, 0.72), loc=wpos((0, -0.215, 0.56)), rot_deg=(-12.0, 0, rot_z_deg),
                      bevel=0.02, swatch="sunflower_brown")
    for i, oz in enumerate((0.78, 0.62, 0.46)):
        b.add_rounded_box((0.34 - i * 0.07, 0.03, 0.05), loc=wpos((0, -0.25, oz)), rot_deg=(-12.0, 0, rot_z_deg),
                          bevel=0.01, swatch="white_clean")
    b.add_sphere(0.055, loc=wpos((0.13, -0.27, 0.30)), u_segs=6, v_segs=4, swatch="wheat_gold")


def add_fascia_sign(b, loc, width, th, rot_z_deg=0.0):
    """Extra-wide shop signboard with glowing lettering blocks."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((width, 0.16, 0.64), loc=wpos((0, 0, 0)), rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch=th["sign"])
    b.add_rounded_box((width - 0.16, 0.08, 0.48), loc=wpos((0, -0.07, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.03, swatch="plaza_cream")
    n = max(3, int((width - 0.70) / 0.44))
    span = width - 0.70
    for i in range(n):
        ox = -span * 0.5 + span * (i + 0.5) / n
        b.add_rounded_box((0.28, 0.06, 0.28), loc=wpos((ox, -0.11, 0.0)), rot_deg=(0, 0, rot_z_deg),
                          bevel=0.03, segments=1, swatch="window_glow", mat_index=1)
    for ox in (-width * 0.5 + 0.18, width * 0.5 - 0.18):
        b.add_sphere(0.10, loc=wpos((ox, -0.10, 0.0)), u_segs=8, v_segs=6, swatch=th["accent"])


# ---------------------------------------------------------------------------
# GROUND, SHED CORE, INTERIOR, UPPER LEVELS
# ---------------------------------------------------------------------------
def add_market_ground(b):
    """Warm sandstone / red-brick market paving (open to the street, no garden lawn)."""
    b.add_rounded_box((5.86, 5.86, 0.10), loc=(0, 0, 0.05), bevel=0.05, segments=1, swatch="brick_warm")
    for ix in range(-2, 3):
        for iy in range(-2, 3):
            if iy >= 0:
                continue
            sw = "sandstone" if (ix + iy) % 2 == 0 else "brick_warm"
            b.add_rounded_box((0.95, 0.95, 0.05), loc=(ix, iy, 0.125), bevel=0.02, segments=1, swatch=sw)
    return 0.15


def add_shed_core(b, z0, th, roof_back_y, roof_back_z, roof_front_z, open_right=False, mid_post=False):
    """Open-front timber shed: plank walls, posts, lintel, striped single-slope cantilever roof + braces."""
    b.add_rounded_box((5.0, 2.9, 0.10), loc=(0, 1.05, z0 + 0.05), bevel=0.03, segments=1, swatch=th["floor"])
    b.add_rounded_box((5.0, 0.22, 2.35), loc=(0, 2.39, z0 + 1.175), bevel=0.05, segments=1, swatch=th["wall"])
    b.add_rounded_box((0.22, 2.9, 2.35), loc=(-2.39, 1.05, z0 + 1.175), bevel=0.05, segments=1, swatch=th["wall"])
    if not open_right:
        b.add_rounded_box((0.22, 2.9, 2.35), loc=(2.39, 1.05, z0 + 1.175), bevel=0.05, segments=1, swatch=th["wall"])
    # closed quarter (left 25%) — the remaining 75% of the front is a wide-open shopfront!
    b.add_rounded_box((1.25, 0.22, 2.35), loc=(-1.875, -0.39, z0 + 1.175), bevel=0.05, segments=1, swatch=th["wall"])
    b.add_rounded_box((0.80, 0.10, 0.70), loc=(-1.875, -0.50, z0 + 1.35), bevel=0.03, segments=1, swatch=th["sign"])
    b.add_rounded_box((0.58, 0.06, 0.48), loc=(-1.875, -0.55, z0 + 1.35), bevel=0.02, segments=1,
                      swatch="window_glow", mat_index=1)
    b.add_rounded_box((5.3, 0.26, 0.26), loc=(0, -0.39, z0 + 2.35), bevel=0.05, swatch=th["post"])
    posts = [-2.48, -1.25, 2.48]
    if mid_post:
        posts.append(0.62)
    for px in posts:
        b.add_rounded_box((0.26, 0.26, 2.35), loc=(px, -0.39, z0 + 1.175), bevel=0.05, swatch=th["post"])
    # plank battens, glowing side/back windows & service door so the rear reads as a real shed
    for i in range(6):
        b.add_rounded_box((0.07, 0.06, 2.25), loc=(-2.30 + i * 0.92, 2.52, z0 + 1.15), bevel=0.02, segments=1, swatch=th["post"])
    for i in range(3):
        b.add_rounded_box((0.06, 0.07, 2.25), loc=(-2.52, -0.10 + i * 1.10, z0 + 1.15), bevel=0.02, segments=1, swatch=th["post"])
        if not open_right:
            b.add_rounded_box((0.06, 0.07, 2.25), loc=(2.52, -0.10 + i * 1.10, z0 + 1.15), bevel=0.02, segments=1, swatch=th["post"])
    b.add_rounded_box((1.10, 0.10, 0.86), loc=(1.20, 2.53, z0 + 1.35), bevel=0.03, segments=1, swatch="window_glow", mat_index=1)
    b.add_rounded_box((1.24, 0.14, 0.14), loc=(1.20, 2.54, z0 + 1.84), bevel=0.03, swatch=th["post"])
    b.add_rounded_box((1.24, 0.14, 0.12), loc=(1.20, 2.54, z0 + 0.88), bevel=0.03, swatch=th["post"])
    b.add_rounded_box((0.86, 0.12, 1.66), loc=(-1.20, 2.52, z0 + 0.92), bevel=0.04, swatch=th["post"])
    b.add_rounded_box((0.60, 0.08, 0.52), loc=(-1.20, 2.58, z0 + 1.30), bevel=0.02, segments=1, swatch="window_glow", mat_index=1)
    b.add_rounded_box((0.10, 1.00, 0.82), loc=(-2.53, 1.05, z0 + 1.35), bevel=0.03, segments=1, swatch="window_glow", mat_index=1)
    b.add_rounded_box((0.14, 1.14, 0.14), loc=(-2.54, 1.05, z0 + 1.82), bevel=0.03, swatch=th["post"])
    for by, sw in ((2.35, "wood_mid"), (1.90, "wood_light")):
        b.add_cylinder(0.20, 0.18, 0.52, segs=12, loc=(-2.70, by, z0 + 0.26), bevel_caps=0.03, swatch=sw)
        b.add_torus(0.20, 0.025, major_segs=12, minor_segs=6, loc=(-2.70, by, z0 + 0.38), swatch="iron_dark")
    n = 6
    x0, w = -2.80, 5.60 / 6.0
    for i in range(n):
        add_roof_strip(b, x0 + i * w, x0 + (i + 1) * w, -2.35, roof_front_z, roof_back_y, roof_back_z, 0.14,
                       th["roof_a"] if i % 2 == 0 else th["roof_b"])
    b.add_rounded_box((5.64, 0.16, 0.16), loc=(0, -2.28, roof_front_z - 0.06), bevel=0.04, swatch=th["post"])
    for bx in (-2.48, -1.25, 2.48):
        b.add_capsule((bx, -0.45, z0 + 1.85), (bx, -1.72, roof_front_z - 0.22), 0.10, 0.10, segs=8, swatch=th["post"])


def add_interior(b, z0, th):
    """Glowing shelf wall packed with goods + checkout counter inside the open shopfront."""
    b.add_rounded_box((4.3, 0.10, 1.50), loc=(0.15, 2.24, z0 + 1.30), bevel=0.03, segments=1,
                      swatch="window_glow", mat_index=1)
    for sz in (0.60, 1.10, 1.60):
        b.add_rounded_box((4.4, 0.36, 0.07), loc=(0.15, 2.12, z0 + sz), bevel=0.02, segments=1, swatch="wood_mid")
        add_shelf_goods(b, -1.95, 2.25, 2.08, z0 + sz + 0.035)
    add_checkout(b, (-0.80, -0.22, z0 + 0.10), th)


def add_loft(b, z0, th):
    """Lv3 staggered second-story storage loft: timber frame, cargo window + hoist, banner sign."""
    zt = z0 + 2.35
    b.add_rounded_box((5.0, 1.60, 1.75), loc=(0, 1.70, zt + 0.875), bevel=0.06, swatch=th["wall"])
    for px in (-2.48, 0.0, 2.48):
        b.add_rounded_box((0.24, 0.24, 1.75), loc=(px, 0.92, zt + 0.875), bevel=0.04, swatch=th["post"])
    b.add_rounded_box((5.2, 0.20, 0.20), loc=(0, 0.92, zt + 1.66), bevel=0.04, swatch=th["post"])
    b.add_rounded_box((0.92, 0.14, 0.72), loc=(1.30, 0.88, zt + 1.12), bevel=0.04, swatch=th["post"])
    b.add_rounded_box((0.70, 0.10, 0.50), loc=(1.30, 0.83, zt + 1.12), bevel=0.02, swatch="sunflower_brown")
    b.add_rounded_box((0.16, 1.05, 0.16), loc=(1.30, 0.42, zt + 1.60), bevel=0.03, swatch=th["post"])
    b.add_capsule((1.30, 0.02, zt + 1.54), (1.30, 0.02, zt + 0.98), 0.02, 0.02, segs=6, swatch="iron_dark")
    b.add_rounded_box((0.46, 0.42, 0.34), loc=(1.30, 0.02, zt + 0.82), bevel=0.04, swatch="wood_light")
    for i in range(3):
        b.add_sphere(0.09, loc=(1.16 + i * 0.14, 0.02, zt + 1.02), u_segs=6, v_segs=4, swatch=GOODS[i])
    b.add_rounded_box((2.30, 0.10, 0.66), loc=(-1.25, 0.86, zt + 1.12), bevel=0.04, swatch=th["sign"])
    b.add_rounded_box((2.06, 0.06, 0.44), loc=(-1.25, 0.80, zt + 1.12), bevel=0.02, swatch="plaza_cream")
    for i in range(4):
        b.add_rounded_box((0.30, 0.06, 0.26), loc=(-1.95 + i * 0.47, 0.76, zt + 1.12), bevel=0.03, segments=1,
                          swatch="window_glow", mat_index=1)
    for i in range(6):
        add_roof_strip(b, -2.80 + i * (5.60 / 6.0), -2.80 + (i + 1) * (5.60 / 6.0), 0.62, zt + 1.92, 2.62, zt + 1.66,
                       0.13, th["roof_a"] if i % 2 == 0 else th["roof_b"])
    b.add_rounded_box((5.64, 0.14, 0.14), loc=(0, 0.66, zt + 1.85), bevel=0.04, swatch=th["post"])
    for i in range(6):
        b.add_rounded_box((0.07, 0.06, 1.65), loc=(-2.30 + i * 0.92, 2.52, zt + 0.85), bevel=0.02, segments=1, swatch=th["post"])
    for px in (-1.20, 1.20):
        b.add_rounded_box((0.90, 0.10, 0.70), loc=(px, 2.53, zt + 1.05), bevel=0.03, segments=1,
                          swatch="window_glow", mat_index=1)
        b.add_rounded_box((1.04, 0.14, 0.13), loc=(px, 2.54, zt + 1.46), bevel=0.03, swatch=th["post"])


def add_upper_store(b, z0, th):
    """Lv4 second-story market gallery: wooden deck + railing, glowing doors & big sign lightbox."""
    zt = z0 + 2.35
    b.add_rounded_box((5.0, 1.60, 1.85), loc=(0, 1.70, zt + 0.925), bevel=0.06, swatch=th["wall"])
    b.add_rounded_box((5.0, 0.86, 0.12), loc=(0, 0.47, zt + 0.06), bevel=0.04, swatch=th["floor"])
    b.add_picket_fence((-2.42, 0.12, zt + 0.12), (2.42, 0.12, zt + 0.12), height=0.52, spacing=0.30,
                       swatch=th["post"], rail_sw=th["post"])
    for px in (-2.48, 2.48):
        b.add_rounded_box((0.24, 0.24, 1.85), loc=(px, 0.92, zt + 0.925), bevel=0.04, swatch=th["post"])
    for px in (-1.62, 0.0, 1.62):
        b.add_rounded_box((1.02, 0.12, 1.16), loc=(px, 0.87, zt + 0.74), bevel=0.03, segments=1,
                          swatch="window_glow", mat_index=1)
        b.add_rounded_box((1.14, 0.16, 0.14), loc=(px, 0.86, zt + 1.38), bevel=0.03, swatch=th["post"])
        b.add_rounded_box((0.06, 0.08, 1.14), loc=(px, 0.83, zt + 0.74), bevel=0.02, swatch=th["post"])
    b.add_rounded_box((3.70, 0.18, 0.74), loc=(0, 0.84, zt + 1.86), bevel=0.05, swatch=th["sign"])
    b.add_rounded_box((3.46, 0.08, 0.52), loc=(0, 0.77, zt + 1.86), bevel=0.03, swatch="plaza_cream")
    for i in range(6):
        b.add_rounded_box((0.36, 0.06, 0.34), loc=(-1.45 + i * 0.58, 0.72, zt + 1.86), bevel=0.03, segments=1,
                          swatch="window_glow", mat_index=1)
    for i in range(6):
        add_roof_strip(b, -2.80 + i * (5.60 / 6.0), -2.80 + (i + 1) * (5.60 / 6.0), 0.62, zt + 2.32, 2.62, zt + 2.00,
                       0.13, th["roof_a"] if i % 2 == 0 else th["roof_b"])
    b.add_rounded_box((5.64, 0.14, 0.14), loc=(0, 0.66, zt + 2.25), bevel=0.04, swatch=th["post"])


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR CONVENIENCE STORE (6x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_store_lv1(var):
    b = Pack2Builder(f"B_ConvenienceStore_Lv1_{var}")
    th = THEMES[var]
    z0 = add_market_ground(b)
    zf = z0 + 3.22

    add_shed_core(b, z0, th, roof_back_y=2.62, roof_back_z=z0 + 2.48, roof_front_z=zf)
    add_interior(b, z0, th)
    add_fascia_sign(b, (0.0, -2.26, zf - 0.42), 4.30, th)

    add_produce_rack(b, (1.32, -1.30, z0), 2.05)
    add_produce_rack(b, (-1.90, -1.30, z0), 1.00)
    add_chalkboard(b, (-0.55, -2.10, z0), rot_z_deg=18.0)
    return b.build_object(ground_to_zero=True)


def build_store_lv2(var):
    b = Pack2Builder(f"B_ConvenienceStore_Lv2_{var}")
    th = THEMES[var]
    z0 = add_market_ground(b)
    zf = z0 + 3.28

    add_shed_core(b, z0, th, roof_back_y=2.62, roof_back_z=z0 + 2.48, roof_front_z=zf)
    add_interior(b, z0, th)
    add_fascia_sign(b, (0.0, -2.26, zf - 0.42), 4.40, th)

    # L-shaped corner stall extension: front racks + right-side freezer / gashapon station
    add_produce_rack(b, (0.85, -1.30, z0), 1.75)
    add_produce_rack(b, (-1.90, -1.30, z0), 1.00)
    add_freezer(b, (2.42, -1.20, z0), th, rot_z_deg=-90.0)
    add_gashapon(b, (2.42, -2.15, z0), th)
    add_gashapon(b, (2.42, -2.62, z0), th, s=0.85)
    add_chalkboard(b, (-0.75, -2.15, z0), rot_z_deg=18.0)

    # side wooden sun panels + bunting + eave bulbs
    for sx in (-1.0, 1.0):
        b.add_rounded_box((0.10, 1.25, 0.78), loc=(sx * 2.74, -1.05, zf - 0.50), bevel=0.03, swatch="wood_light")
        for py in (-1.45, -1.05, -0.65):
            b.add_rounded_box((0.12, 0.05, 0.74), loc=(sx * 2.74, py, zf - 0.50), bevel=0.015, segments=1, swatch=th["post"])
    add_bunting(b, (-2.55, -1.85, zf - 0.95), (2.55, -1.85, zf - 0.95), 9, 0.20, PENNANTS)
    add_light_string(b, (-2.55, -1.30, zf - 0.10), (2.55, -1.30, zf - 0.10), 8, sag=0.20, glow_idx=1)
    return b.build_object(ground_to_zero=True)


def build_store_lv3(var):
    b = Pack2Builder(f"B_ConvenienceStore_Lv3_{var}")
    th = THEMES[var]
    z0 = add_market_ground(b)
    zf = z0 + 3.28

    add_shed_core(b, z0, th, roof_back_y=0.95, roof_back_z=z0 + 2.50, roof_front_z=zf, mid_post=True)
    add_interior(b, z0, th)
    add_loft(b, z0, th)
    add_fascia_sign(b, (0.0, -2.26, zf - 0.42), 4.40, th)

    # double-span front stalls + extra glowing cabinets
    add_produce_rack(b, (-0.30, -1.30, z0), 1.20)
    add_produce_rack(b, (1.35, -1.30, z0), 1.45)
    add_produce_rack(b, (-1.90, -1.30, z0), 1.00)
    add_freezer(b, (2.42, -1.20, z0), th, rot_z_deg=-90.0)
    add_gashapon(b, (2.42, -2.15, z0), th)
    b.add_rounded_box((0.90, 0.42, 1.35), loc=(-1.90, -0.95, z0 + 0.675), bevel=0.05, swatch=th["sign"])
    b.add_rounded_box((0.72, 0.08, 0.95), loc=(-1.90, -1.17, z0 + 0.78), bevel=0.02, segments=1,
                      swatch="window_glow", mat_index=1)
    for i in range(3):
        add_shelf_goods(b, -2.20, -1.60, -1.20, z0 + 0.42 + i * 0.32)
    add_chalkboard(b, (-0.85, -2.15, z0), rot_z_deg=18.0)

    add_bunting(b, (-2.55, -1.85, zf - 0.95), (2.55, -1.85, zf - 0.95), 9, 0.20, PENNANTS)
    add_light_string(b, (-2.55, -1.30, zf - 0.10), (2.55, -1.30, zf - 0.10), 8, sag=0.20, glow_idx=1)
    add_light_string(b, (-2.55, -2.30, zf - 0.12), (2.55, -2.30, zf - 0.12), 9, sag=0.18, glow_idx=2)
    return b.build_object(ground_to_zero=True)


def build_store_lv4(var):
    b = Pack2Builder(f"B_ConvenienceStore_Lv4_{var}")
    th = THEMES[var]
    z0 = add_market_ground(b)
    zf = z0 + 3.52

    add_shed_core(b, z0, th, roof_back_y=0.10, roof_back_z=z0 + 2.58, roof_front_z=zf,
                  open_right=True, mid_post=True)
    add_interior(b, z0, th)
    add_upper_store(b, z0, th)
    add_fascia_sign(b, (0.0, -2.26, zf - 0.42), 4.50, th)

    # U-shaped 3-side-open market stalls: front racks + right-side freezer & gift rack + left gift shelf
    add_produce_rack(b, (-0.30, -1.30, z0), 1.20)
    add_produce_rack(b, (1.35, -1.30, z0), 1.45)
    add_freezer(b, (2.42, -1.05, z0), th, rot_z_deg=-90.0)
    add_gashapon(b, (2.42, -1.95, z0), th)
    b.add_rounded_box((0.90, 0.42, 1.35), loc=(-1.90, -0.95, z0 + 0.675), bevel=0.05, swatch=th["sign"])
    b.add_rounded_box((0.72, 0.08, 0.95), loc=(-1.90, -1.17, z0 + 0.78), bevel=0.02, segments=1,
                      swatch="window_glow", mat_index=1)
    for i in range(3):
        add_shelf_goods(b, -2.20, -1.60, -1.20, z0 + 0.42 + i * 0.32)
    b.add_rounded_box((0.60, 1.60, 1.30), loc=(2.42, 0.95, z0 + 0.65), bevel=0.05, swatch=th["sign"])
    b.add_rounded_box((0.08, 1.36, 0.92), loc=(2.10, 0.95, z0 + 0.75), bevel=0.02, segments=1,
                      swatch="window_glow", mat_index=1)
    for i in range(3):
        for k in range(3):
            b.add_rounded_box((0.20, 0.32, 0.24), loc=(2.06, 0.50 + k * 0.45, z0 + 0.44 + i * 0.30),
                              bevel=0.03, segments=1, swatch=GOODS[(i * 3 + k) % len(GOODS)])
    add_chalkboard(b, (-0.85, -2.20, z0), rot_z_deg=18.0)

    add_bunting(b, (-2.60, -1.90, zf - 0.98), (2.60, -1.90, zf - 0.98), 10, 0.22, PENNANTS)
    add_bunting(b, (-2.60, -0.85, zf - 1.15), (2.60, -0.85, zf - 1.15), 10, 0.18, PENNANTS[::-1])
    add_light_string(b, (-2.60, -2.32, zf - 0.12), (2.60, -2.32, zf - 0.12), 10, sag=0.18, glow_idx=1)
    add_light_string(b, (-2.60, -1.40, zf - 0.12), (2.60, -1.40, zf - 0.12), 9, sag=0.20, glow_idx=2)
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 2.4: Building 16 B_ConvenienceStore Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_store_lv1, 2: build_store_lv2, 3: build_store_lv3, 4: build_store_lv4}
    grid_objs = {}
    all_objs = []
    max_dx, max_dy = 0.0, 0.0

    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = builders[lv](var)
            info = audit_mesh_object(obj, max_width=5.96, max_depth=5.96)
            max_dx = max(max_dx, info["dx"])
            max_dy = max(max_dy, info["dy"])
            export_pack2_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    print(f"[Audit] All 16 B_ConvenienceStore verified <= 6x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_ConvenienceStore.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_ConvenienceStore_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.58,
        dist_fn=lambda lv: 12.2 + (lv - 1) * 0.95,
        tz_fn=lambda lv: 1.75 + (lv - 1) * 0.45,
    )
    print(f"[Done] 16 B_ConvenienceStore Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
