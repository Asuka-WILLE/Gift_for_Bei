"""
Art_Pack2 Batch 3 Building 2 — B_WarmCanteen Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

REBUILD (v2.0): "Grand Timber Hearth Dining Hall" — the plain two-story white block + giant rooftop
soup bowl is GONE. The building itself is now a low, wide, heavy TIMBER-FRAME dining hall:
  - Warm stone paving (stone_warm) + raised wooden porch deck (wood_mid) — no lawn box!
  - Exposed dark timber posts / beams / diagonal braces (half-timbered) over a warm brick wainscot,
    with wide horizontal glowing LATTICE SLIDING DOORS (mat_index=1) instead of cottage arched windows.
  - Signature raised MONITOR ROOF (smoke clerestory) along the ridge with continuous glowing louver
    windows + rising steam clouds, plus a thick red-brick chimney.
  - Side semi-open HEARTH KITCHEN ANNEX: red-brick stove with a big iron wok, stacked bamboo
    steamers with fluffy steam, firewood stack, hanging ladle rack.
  - Deep eave porch with timber posts, split NOREN curtains, paper lanterns, and long wooden
    dining tables with benches, red clay soup pots, rice bowls & teapots.
  - Progression:
      Lv1: Wide single-story timber hall + monitor roof + brick hearth annex + noren porch + 1 table (~4.6m)
      Lv2: Bigger hearth annex (double steamer row + firewood shed) + wider porch + lantern row
           + 2 yard tables + menu board (~4.8m)
      Lv3: Soaring central hall + left hearth kitchen wing + right semi-open timber dining pavilion
           + yard lantern strings + 2 big tables (~5.9m)
      Lv4: Landmark double-eave (hip-and-gable) banquet hall + glowing top monitor + symmetric twin
           steamer kitchen wings + tea bar + lantern corridor + 3 banquet tables (~6.9m)
  - Variants A / B / C / D:
      A: Classic red tile + warm brick + vermilion noren     B: Caramel timber + autumn-orange noren
      C: Dark pine + bamboo-green noren                      D: Sakura pink timber + sakura lantern tea house
  - Footprint: Fixed 8.0m x 8.0m (4x4 grid); geometry strictly centered <= 7.96m x 7.96m
  - Scale: Calibrated for 1.0m Tuanzi diners & chefs (lattice door 1.28m, porch 2.3m)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_warm_canteen.py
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
    "A": {"wall": "cream_wall",  "timber": "wood_dark", "roof": "mushroom_red",  "roof2": "brick_red",
          "noren": "awning_red",   "pot": "brick_red",   "flower": "tulip_yellow"},
    "B": {"wall": "butter_wall", "timber": "wood_mid",  "roof": "roof_caramel",  "roof2": "maple_orange",
          "noren": "maple_orange", "pot": "maple_orange", "flower": "rose_red"},
    "C": {"wall": "wall_mint",   "timber": "wood_dark", "roof": "roof_slate",    "roof2": "roof_sage",
          "noren": "roof_sage",   "pot": "roof_sage",   "flower": "sakura_pink"},
    "D": {"wall": "wall_peach",  "timber": "wood_mid",  "roof": "sakura_deep",   "roof2": "sakura_pink",
          "noren": "sakura_deep", "pot": "sakura_deep", "flower": "tulip_yellow"},
}


# ---------------------------------------------------------------------------
# GEOMETRY HELPERS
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


def add_prism_x(b, prof_yz, x0, x1, bevel=0.05, segments=2, swatch="cream_wall", mat_index=0):
    """Extrude a YZ profile along X (house-shaped walls, gable roofs, monitors)."""
    add_solid(b, [(x0, y, z) for y, z in prof_yz], [(x1, y, z) for y, z in prof_yz],
              bevel=bevel, segments=segments, swatch=swatch, mat_index=mat_index)


def add_gable_roof(b, x0, x1, yf, zf, yr, zr, yb, zb, swatch, thick=0.18, cap_sw=None, courses=2):
    """Thick double-pitch roof shell extruded along X, with ridge cap and tile-course ribs."""
    prof = [(yf, zf), (yr, zr), (yb, zb), (yb, zb - thick), (yr, zr - thick * 1.15), (yf, zf - thick)]
    add_prism_x(b, prof, x0, x1, bevel=0.05, segments=2, swatch=swatch)
    if cap_sw:
        b.add_capsule((x0 + 0.12, yr, zr + 0.03), (x1 - 0.12, yr, zr + 0.03), 0.09, 0.09, segs=8, swatch=cap_sw)
    for i in range(courses):
        t = (i + 1.0) / (courses + 1.0)
        for (ya, za, yc, zc) in ((yf, zf, yr, zr), (yb, zb, yr, zr)):
            y = ya + (yc - ya) * t
            z = za + (zc - za) * t + 0.02
            b.add_capsule((x0 + 0.05, y, z), (x1 - 0.05, y, z), 0.05, 0.05, segs=6, swatch=swatch)


def add_lattice_door(b, loc, width, height, rot_z_deg, th):
    """Wide horizontal glowing lattice sliding door (the canteen's signature opening)."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((width, 0.14, height), loc=wpos((0, 0, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.04, swatch=th["timber"])
    b.add_rounded_box((width - 0.16, 0.10, height - 0.16), loc=wpos((0, -0.04, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.02, swatch="window_glow", mat_index=1)
    n = 4
    for i in range(1, n):
        ox = -width * 0.5 + width * i / n
        b.add_rounded_box((0.05, 0.06, height - 0.14), loc=wpos((ox, -0.085, 0)), rot_deg=(0, 0, rot_z_deg),
                          bevel=0.012, segments=1, swatch=th["timber"])
    for j in range(1, 3):
        oz = -height * 0.5 + height * j / 3.0
        b.add_rounded_box((width - 0.14, 0.06, 0.05), loc=wpos((0, -0.085, oz)), rot_deg=(0, 0, rot_z_deg),
                          bevel=0.012, segments=1, swatch=th["timber"])


def add_paper_lantern(b, loc, th, s=1.0):
    """Glowing paper lantern with a coloured band."""
    x, y, z = loc
    b.add_capsule((x, y, z), (x, y, z - 0.14 * s), 0.015 * s, 0.015 * s, segs=6, swatch="iron_dark")
    b.add_cylinder(0.09 * s, 0.09 * s, 0.05 * s, segs=8, loc=(x, y, z - 0.16 * s), swatch="iron_dark")
    b.add_sphere((0.17 * s, 0.17 * s, 0.21 * s), loc=(x, y, z - 0.37 * s), u_segs=12, v_segs=8,
                 swatch="window_glow", mat_index=1)
    b.add_torus(0.17 * s, 0.024 * s, major_segs=12, minor_segs=6, loc=(x, y, z - 0.37 * s), swatch=th["noren"])
    b.add_cylinder(0.09 * s, 0.09 * s, 0.05 * s, segs=8, loc=(x, y, z - 0.59 * s), swatch="iron_dark")


def add_noren(b, x0, x1, y, z_top, th, n=4, drop=0.62):
    """Split cloth noren curtain hanging from a rod."""
    w = (x1 - x0) / n
    b.add_rounded_box((x1 - x0 + 0.10, 0.07, 0.08), loc=((x0 + x1) * 0.5, y, z_top), bevel=0.02, swatch=th["timber"])
    for i in range(n):
        px = x0 + w * (i + 0.5)
        b.add_rounded_box((w - 0.07, 0.05, drop), loc=(px, y, z_top - drop * 0.5 - 0.04), bevel=0.02, segments=1,
                          swatch=th["noren"])
        b.add_sphere(0.075, loc=(px, y - 0.03, z_top - drop * 0.55), u_segs=6, v_segs=4, swatch="white_clean")


def add_light_string(b, p0, p1, count, sag=0.26, glow_idx=1, wire_sw="iron_dark"):
    """Sagging wire with glowing bulbs / mini lanterns."""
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
        b.add_sphere(0.09, loc=(p0[0] + (p1[0] - p0[0]) * t,
                                 p0[1] + (p1[1] - p0[1]) * t,
                                 p0[2] + (p1[2] - p0[2]) * t - sag * 4.0 * t * (1.0 - t) - 0.09),
                     u_segs=8, v_segs=6, swatch=glow_sw, mat_index=glow_idx)


def add_steam_puffs(b, x, y, z, n=3, s=1.0):
    """Fluffy white steam clouds rising from steamers / the smoke monitor."""
    for k in range(n):
        b.add_sphere((0.17 + k * 0.05) * s, loc=(x + k * 0.07 * s, y + k * 0.03 * s, z + k * 0.30 * s),
                     u_segs=10, v_segs=8, swatch="white_clean")


def add_long_table(b, loc, th, s=1.0, rot_z_deg=0.0):
    """Long wooden dining table with two benches, red clay soup pot, rice bowls & teapot."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((1.90 * s, 0.72 * s, 0.10 * s), loc=wpos((0, 0, 0.62 * s)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.03 * s, swatch="wood_light")
    for ox in (-0.72 * s, 0.72 * s):
        b.add_rounded_box((0.14 * s, 0.60 * s, 0.58 * s), loc=wpos((ox, 0, 0.29 * s)), rot_deg=(0, 0, rot_z_deg),
                          bevel=0.03 * s, swatch="wood_mid")
    for oy in (-0.62 * s, 0.62 * s):
        b.add_rounded_box((1.80 * s, 0.28 * s, 0.08 * s), loc=wpos((0, oy, 0.36 * s)), rot_deg=(0, 0, rot_z_deg),
                          bevel=0.025 * s, swatch="wood_light")
        for ox in (-0.70 * s, 0.70 * s):
            b.add_rounded_box((0.10 * s, 0.24 * s, 0.32 * s), loc=wpos((ox, oy, 0.16 * s)), rot_deg=(0, 0, rot_z_deg),
                              bevel=0.02 * s, swatch="wood_mid")
    b.add_cylinder(0.20 * s, 0.25 * s, 0.20 * s, segs=12, loc=wpos((0, 0, 0.77 * s)), bevel_caps=0.04 * s, swatch="brick_red")
    b.add_cylinder(0.22 * s, 0.22 * s, 0.04 * s, segs=12, loc=wpos((0, 0, 0.87 * s)), swatch="wheat_gold")
    b.add_sphere(0.10 * s, loc=wpos((0.05 * s, 0.0, 1.02 * s)), u_segs=8, v_segs=6, swatch="white_clean")
    for ox, oy in ((-0.55 * s, -0.18 * s), (0.55 * s, 0.18 * s), (-0.55 * s, 0.20 * s), (0.55 * s, -0.20 * s)):
        b.add_cylinder(0.11 * s, 0.13 * s, 0.08 * s, segs=10, loc=wpos((ox, oy, 0.71 * s)), bevel_caps=0.02 * s,
                       swatch="white_clean")
    b.add_sphere((0.13 * s, 0.13 * s, 0.11 * s), loc=wpos((0.36 * s, -0.10 * s, 0.78 * s)), u_segs=10, v_segs=8,
                 swatch=th["pot"])
    b.add_capsule(wpos((0.46 * s, -0.10 * s, 0.80 * s)), wpos((0.58 * s, -0.10 * s, 0.86 * s)), 0.025 * s, 0.02 * s,
                  segs=6, swatch=th["pot"])


def add_menu_board(b, loc, th, rot_z_deg=0.0):
    """Wooden menu board on two legs."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    for ox in (-0.34, 0.34):
        b.add_rounded_box((0.09, 0.09, 1.40), loc=wpos((ox, 0, 0.70)), rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch=th["timber"])
    b.add_rounded_box((0.86, 0.08, 0.60), loc=wpos((0, 0, 1.05)), rot_deg=(0, 0, rot_z_deg), bevel=0.03, swatch="wood_light")
    for i, oz in enumerate((1.20, 1.05, 0.90)):
        b.add_rounded_box((0.58 - i * 0.10, 0.04, 0.06), loc=wpos((0, -0.05, oz)), rot_deg=(0, 0, rot_z_deg),
                          bevel=0.01, segments=1, swatch=th["noren"])


# ---------------------------------------------------------------------------
# GROUND, TIMBER HALL, MONITOR, HEARTH KITCHEN, PAVILION
# ---------------------------------------------------------------------------
def add_canteen_ground(b):
    """Warm stone paving + raised wooden porch deck (no lawn frame)."""
    b.add_rounded_box((7.86, 7.86, 0.10), loc=(0, 0, 0.05), bevel=0.05, segments=1, swatch="stone_warm")
    for ix in range(-3, 4):
        for iy in (-3, -2):
            sw = "stone_light" if (ix + iy) % 2 == 0 else "stone_warm"
            b.add_rounded_box((0.95, 0.95, 0.05), loc=(ix, iy, 0.125), bevel=0.02, segments=1, swatch=sw)
    b.add_rounded_box((7.30, 2.05, 0.12), loc=(0, -0.78, 0.16), bevel=0.04, segments=1, swatch="wood_mid")
    for sx in (-2.7, -1.35, 0.0, 1.35, 2.7):
        b.add_rounded_box((0.05, 1.95, 0.02), loc=(sx, -0.78, 0.225), bevel=0.008, segments=1, swatch="wood_dark")
    return 0.15, 0.22


def add_timber_hall(b, z0, th, x0, x1, y0, y1, yf, zf, yr, zr, yb, zb, front_panels=3, back_panels=2,
                    courses=2, gable_window=True):
    """Heavy timber-frame hall: brick wainscot, house-shaped plaster body, exposed posts/beams/braces."""
    cx, cy = (x0 + x1) * 0.5, (y0 + y1) * 0.5
    w, d = x1 - x0, y1 - y0
    z_front = zf + (y0 - yf) / (yr - yf) * (zr - zf) - 0.10
    z_back = zr - (y1 - yr) / (yb - yr) * (zr - zb) - 0.10
    b.add_rounded_box((w + 0.14, d + 0.14, 0.72), loc=(cx, cy, z0 + 0.36), bevel=0.05, segments=1, swatch="brick_warm")
    add_prism_x(b, [(y0, z0), (y1, z0), (y1, z_back), (yr, zr - 0.12), (y0, z_front)], x0, x1,
                bevel=0.05, segments=1, swatch=th["wall"])
    for (yy, out, zw) in ((y0, -1.0, z_front), (y1, 1.0, z_back)):
        n = max(2, int(round(w / 1.55)))
        for i in range(n + 1):
            px = x0 + 0.11 + (w - 0.22) * i / n
            b.add_rounded_box((0.22, 0.14, zw), loc=(px, yy + out * 0.06, z0 + zw * 0.5), bevel=0.03, segments=1,
                              swatch=th["timber"])
        b.add_rounded_box((w + 0.16, 0.18, 0.22), loc=(cx, yy + out * 0.06, z0 + zw - 0.11), bevel=0.04, swatch=th["timber"])
        b.add_rounded_box((w + 0.10, 0.16, 0.16), loc=(cx, yy + out * 0.06, z0 + 0.80), bevel=0.03, swatch=th["timber"])
        for sgn in (-1.0, 1.0):
            bx = x0 + 0.24 if sgn < 0 else x1 - 0.24
            b.add_capsule((bx, yy + out * 0.08, z0 + 0.92), (bx - sgn * 0.72, yy + out * 0.08, z0 + zw - 0.34),
                          0.07, 0.07, segs=6, swatch=th["timber"])
    for (xx, out) in ((x0, -1.0), (x1, 1.0)):
        for py in (y0 + 0.11, y1 - 0.11):
            b.add_rounded_box((0.14, 0.22, z_back), loc=(xx + out * 0.06, py, z0 + z_back * 0.5), bevel=0.03, segments=1,
                              swatch=th["timber"])
        b.add_rounded_box((0.18, d + 0.10, 0.16), loc=(xx + out * 0.06, cy, z0 + 0.80), bevel=0.03, swatch=th["timber"])
        add_lattice_door(b, (xx + out * 0.04, cy, z0 + 1.50), min(1.50, d - 0.90), 1.15, 90.0 * out, th)
        if gable_window:
            b.add_rounded_box((0.10, 0.50, 0.42), loc=(xx + out * 0.05, yr, z0 + zr - 0.62), bevel=0.02, segments=1,
                              swatch="window_glow", mat_index=1)
            b.add_rounded_box((0.14, 0.62, 0.10), loc=(xx + out * 0.06, yr, z0 + zr - 0.38), bevel=0.02, swatch=th["timber"])
    pw = (w - 0.50) / front_panels
    for i in range(front_panels):
        px = x0 + 0.25 + pw * (i + 0.5)
        add_lattice_door(b, (px, y0 - 0.04, z0 + 1.52), pw - 0.12, 1.28, 0.0, th)
    pw = (w - 0.50) / back_panels
    for i in range(back_panels):
        px = x0 + 0.25 + pw * (i + 0.5)
        add_lattice_door(b, (px, y1 + 0.04, z0 + 1.50), pw - 0.12, 1.10, 180.0, th)
    add_gable_roof(b, x0 - 0.35, x1 + 0.35, yf, zf, yr, zr, yb, zb, th["roof"], cap_sw=th["timber"], courses=courses)
    return z_front


def add_monitor(b, x0, x1, cy, z_base, th, h=0.60, roof_h=0.46):
    """Raised smoke monitor (clerestory) on the ridge: continuous glowing louvers + mini gable roof."""
    w = x1 - x0
    cx = (x0 + x1) * 0.5
    b.add_rounded_box((w, 0.98, h), loc=(cx, cy, z_base + h * 0.5), bevel=0.05, segments=1, swatch=th["wall"])
    for sy in (-1.0, 1.0):
        b.add_rounded_box((w - 0.30, 0.08, h * 0.56), loc=(cx, cy + sy * 0.49, z_base + h * 0.52), bevel=0.02,
                          segments=1, swatch="window_glow", mat_index=1)
        n = max(3, int((w - 0.30) / 0.36))
        for i in range(n + 1):
            px = cx - (w - 0.30) * 0.5 + (w - 0.30) * i / n
            b.add_rounded_box((0.06, 0.10, h * 0.64), loc=(px, cy + sy * 0.51, z_base + h * 0.52), bevel=0.015,
                              segments=1, swatch=th["timber"])
    add_gable_roof(b, x0 - 0.20, x1 + 0.20, cy - 0.76, z_base + h + 0.02, cy, z_base + h + roof_h,
                   cy + 0.76, z_base + h + 0.02, th["roof2"], thick=0.12, cap_sw=th["timber"], courses=0)
    add_steam_puffs(b, x0 + 0.25, cy, z_base + h + roof_h + 0.20, n=3)
    add_steam_puffs(b, x1 - 0.25, cy, z_base + h + roof_h + 0.20, n=2, s=0.9)


def add_hearth_annex(b, z0, th, x0, x1, y0, y1, outer=-1.0, steamers=3, chimney=True, firewood=True):
    """Semi-open red-brick hearth kitchen: big iron wok, stacked bamboo steamers + steam, firewood, ladle rack."""
    cx, cy = (x0 + x1) * 0.5, (y0 + y1) * 0.5
    w, d = x1 - x0, y1 - y0
    ox = x0 if outer < 0 else x1
    b.add_rounded_box((w, 0.24, 2.05), loc=(cx, y1 - 0.12, z0 + 1.025), bevel=0.05, segments=1, swatch="brick_warm")
    b.add_rounded_box((0.24, d, 2.05), loc=(ox + outer * 0.12, cy, z0 + 1.025), bevel=0.05, segments=1, swatch="brick_warm")
    for px in (x0 + 0.14, x1 - 0.14):
        b.add_rounded_box((0.26, 0.26, 2.05), loc=(px, y0 + 0.14, z0 + 1.025), bevel=0.05, swatch=th["timber"])
    b.add_rounded_box((w + 0.10, 0.24, 0.22), loc=(cx, y0 + 0.14, z0 + 2.05), bevel=0.05, swatch=th["timber"])
    z_hi, z_lo = z0 + 2.32, z0 + 2.02
    xa, xb = (x0 - 0.16, x1 + 0.04) if outer < 0 else (x0 - 0.04, x1 + 0.16)
    za, zb = (z_lo, z_hi) if outer < 0 else (z_hi, z_lo)
    slab = [(xa, y0 - 0.28, za), (xb, y0 - 0.28, zb), (xb, y1 + 0.16, zb), (xa, y1 + 0.16, za)]
    add_solid(b, slab, [(p[0], p[1], p[2] + 0.14) for p in slab], bevel=0.04, segments=1, swatch=th["roof"])
    # red-brick stove block with a glowing fire mouth and a big iron wok
    sx = cx + outer * 0.10
    b.add_rounded_box((w - 0.55, 1.05, 0.84), loc=(sx, cy + 0.25, z0 + 0.42), bevel=0.06, segments=1, swatch="brick_red")
    b.add_rounded_box((0.52, 0.10, 0.34), loc=(sx - outer * 0.28, cy - 0.28, z0 + 0.34), bevel=0.03, segments=1,
                      swatch="window_glow", mat_index=1)
    wx = sx - outer * 0.28
    b.add_cylinder(0.40, 0.50, 0.20, segs=16, loc=(wx, cy + 0.22, z0 + 0.94), bevel_caps=0.04, swatch="iron_dark")
    b.add_cylinder(0.42, 0.42, 0.05, segs=16, loc=(wx, cy + 0.22, z0 + 1.03), swatch="wheat_gold")
    add_steam_puffs(b, wx, cy + 0.22, z0 + 1.20, n=2, s=0.8)
    # stacked bamboo steamers
    stx = sx + outer * 0.42
    for i in range(steamers):
        zz = z0 + 0.95 + i * 0.23
        b.add_cylinder(0.34, 0.34, 0.22, segs=16, loc=(stx, cy + 0.30, zz), bevel_caps=0.03, swatch="straw_hat")
        b.add_torus(0.34, 0.03, major_segs=16, minor_segs=6, loc=(stx, cy + 0.30, zz + 0.09), swatch="wood_mid")
    b.add_cylinder(0.33, 0.28, 0.10, segs=16, loc=(stx, cy + 0.30, z0 + 0.95 + steamers * 0.23 - 0.07), swatch="straw_hat")
    add_steam_puffs(b, stx, cy + 0.30, z0 + 0.95 + steamers * 0.23 + 0.12, n=3)
    # hanging ladle / spatula rack
    rx = cx
    b.add_rounded_box((w - 0.50, 0.08, 0.08), loc=(rx, y1 - 0.30, z0 + 1.75), bevel=0.02, swatch=th["timber"])
    for i in range(3):
        px = rx - 0.45 + i * 0.45
        b.add_capsule((px, y1 - 0.30, z0 + 1.72), (px, y1 - 0.30, z0 + 1.28), 0.025, 0.025, segs=6, swatch="wood_light")
        b.add_sphere((0.10, 0.10, 0.07), loc=(px, y1 - 0.30, z0 + 1.22), u_segs=8, v_segs=6, swatch="iron_dark")
    if firewood:
        for i in range(3):
            for j in range(3 - i):
                b.add_cylinder(0.13, 0.13, 0.72, segs=8,
                               loc=(ox - outer * 0.30 - outer * (j * 0.27 + i * 0.13), y0 + 0.60, z0 + 0.13 + i * 0.24),
                               rot_deg=(90, 0, 0), bevel_caps=0.02, swatch="bark_brown")
    if chimney:
        b.add_chimney((ox - outer * 0.55, y1 - 0.55, z0 + 2.70), width=0.62, height=2.10, brick_sw="brick_red",
                      cap_sw="stone_warm", has_smoke_puff=True)
    # rear details so the annex reads from behind: glowing window + timber battens
    b.add_rounded_box((0.74, 0.10, 0.60), loc=(cx, y1 + 0.03, z0 + 1.38), bevel=0.03, segments=1,
                      swatch="window_glow", mat_index=1)
    b.add_rounded_box((0.90, 0.14, 0.12), loc=(cx, y1 + 0.04, z0 + 1.74), bevel=0.03, swatch=th["timber"])
    b.add_rounded_box((0.90, 0.14, 0.10), loc=(cx, y1 + 0.04, z0 + 1.04), bevel=0.03, swatch=th["timber"])
    for i in range(3):
        px = x0 + 0.16 + (w - 0.32) * i / 2.0
        if abs(px - cx) > 0.45:
            b.add_rounded_box((0.14, 0.08, 2.00), loc=(px, y1 + 0.03, z0 + 1.00), bevel=0.02, segments=1, swatch=th["timber"])


def add_dining_pavilion(b, z0, th, x0, x1, y0, y1):
    """Semi-open timber dining pavilion (posts + low rails + gable roof) for the right wing."""
    cx, cy = (x0 + x1) * 0.5, (y0 + y1) * 0.5
    for px in (x0 + 0.15, x1 - 0.15):
        for py in (y0 + 0.15, y1 - 0.15):
            b.add_rounded_box((0.26, 0.26, 2.15), loc=(px, py, z0 + 1.075), bevel=0.05, swatch=th["timber"])
    b.add_rounded_box((x1 - x0 + 0.20, 0.22, 0.22), loc=(cx, y0 + 0.15, z0 + 2.15), bevel=0.05, swatch=th["timber"])
    b.add_rounded_box((x1 - x0 + 0.20, 0.22, 0.22), loc=(cx, y1 - 0.15, z0 + 2.15), bevel=0.05, swatch=th["timber"])
    b.add_rounded_box((0.22, y1 - y0 + 0.20, 0.22), loc=(x1 - 0.15, cy, z0 + 2.15), bevel=0.05, swatch=th["timber"])
    b.add_rounded_box((0.12, y1 - y0 - 0.40, 0.12), loc=(x1 - 0.15, cy, z0 + 0.62), bevel=0.03, swatch=th["timber"])
    b.add_rounded_box((x1 - x0 - 0.40, 0.12, 0.12), loc=(cx, y1 - 0.15, z0 + 0.62), bevel=0.03, swatch=th["timber"])
    add_gable_roof(b, x0 - 0.20, x1 + 0.20, y0 - 0.35, z0 + 2.24, cy, z0 + 2.86, y1 + 0.35, z0 + 2.24,
                   th["roof"], thick=0.16, cap_sw=th["timber"], courses=1)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR WARM CANTEEN (8x8m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_canteen_lv1(var):
    b = Pack2Builder(f"B_WarmCanteen_Lv1_{var}")
    th = THEMES[var]
    z0, zd = add_canteen_ground(b)

    x0, x1, y0, y1 = -2.20, 2.90, 0.20, 3.00
    yf, zf, yr, zr, yb, zb = -1.25, z0 + 2.32, 1.60, z0 + 3.32, 3.35, z0 + 2.46
    add_timber_hall(b, z0, th, x0, x1, y0, y1, yf, zf, yr, zr, yb, zb, front_panels=3, back_panels=2)
    add_monitor(b, -1.60, 2.30, yr, zr - 0.30, th)
    add_hearth_annex(b, z0, th, -3.70, -2.20, 0.35, 2.60, outer=-1.0, steamers=3)

    # porch: posts + beam + noren + lanterns
    py, pz = yf + 0.18, zf - 0.26
    posts = (-2.05, -0.45, 1.15, 2.75)
    for px in posts:
        b.add_rounded_box((0.26, 0.26, pz - zd), loc=(px, py, zd + (pz - zd) * 0.5), bevel=0.05, swatch=th["timber"])
    b.add_rounded_box((5.30, 0.24, 0.24), loc=(0.35, py, pz), bevel=0.05, swatch=th["timber"])
    add_noren(b, -1.90, -0.60, py, pz - 0.14, th, n=4)
    add_noren(b, 1.30, 2.60, py, pz - 0.14, th, n=4)
    for px in (-1.25, 0.35, 1.95):
        add_paper_lantern(b, (px, py, pz - 0.12), th)

    add_long_table(b, (-1.60, -2.80, z0), th)
    add_menu_board(b, (3.20, -1.90, z0), th, rot_z_deg=-25.0)
    return b.build_object(ground_to_zero=True)


def build_canteen_lv2(var):
    b = Pack2Builder(f"B_WarmCanteen_Lv2_{var}")
    th = THEMES[var]
    z0, zd = add_canteen_ground(b)

    x0, x1, y0, y1 = -2.20, 2.90, 0.20, 3.00
    yf, zf, yr, zr, yb, zb = -1.45, z0 + 2.32, 1.60, z0 + 3.36, 3.35, z0 + 2.46
    add_timber_hall(b, z0, th, x0, x1, y0, y1, yf, zf, yr, zr, yb, zb, front_panels=3, back_panels=2)
    add_monitor(b, -1.70, 2.40, yr, zr - 0.30, th, h=0.66, roof_h=0.50)
    add_hearth_annex(b, z0, th, -3.70, -2.20, 0.10, 2.70, outer=-1.0, steamers=4)

    # firewood shed in front of the annex
    b.add_rounded_box((1.40, 0.90, 0.10), loc=(-3.05, -0.95, z0 + 1.25), bevel=0.03, swatch=th["roof"])
    for px in (-3.65, -2.45):
        b.add_rounded_box((0.14, 0.14, 1.25), loc=(px, -1.30, z0 + 0.625), bevel=0.03, swatch=th["timber"])
    for i in range(3):
        for j in range(3 - i):
            b.add_cylinder(0.13, 0.13, 0.80, segs=8, loc=(-3.30 + j * 0.27 + i * 0.13, -0.95, z0 + 0.13 + i * 0.24),
                           rot_deg=(90, 0, 0), bevel_caps=0.02, swatch="bark_brown")

    py, pz = yf + 0.18, zf - 0.26
    posts = (-2.05, -0.65, 0.75, 2.15, 2.90)
    for px in posts:
        b.add_rounded_box((0.26, 0.26, pz - zd), loc=(px, py, zd + (pz - zd) * 0.5), bevel=0.05, swatch=th["timber"])
    b.add_rounded_box((5.40, 0.24, 0.24), loc=(0.42, py, pz), bevel=0.05, swatch=th["timber"])
    add_noren(b, -1.90, -0.80, py, pz - 0.14, th, n=4)
    add_noren(b, 0.90, 2.00, py, pz - 0.14, th, n=4)
    for px in (-1.35, -0.05, 1.35, 2.55):
        add_paper_lantern(b, (px, py, pz - 0.12), th)

    add_long_table(b, (-1.60, -2.80, z0), th)
    add_long_table(b, (2.85, -2.60, z0), th, rot_z_deg=90.0)
    add_menu_board(b, (1.05, -2.05, z0), th, rot_z_deg=-18.0)
    return b.build_object(ground_to_zero=True)


def build_canteen_lv3(var):
    b = Pack2Builder(f"B_WarmCanteen_Lv3_{var}")
    th = THEMES[var]
    z0, zd = add_canteen_ground(b)

    x0, x1, y0, y1 = -1.75, 1.75, 0.20, 3.00
    yf, zf, yr, zr, yb, zb = -1.45, z0 + 2.70, 1.60, z0 + 4.10, 3.35, z0 + 2.75
    add_timber_hall(b, z0, th, x0, x1, y0, y1, yf, zf, yr, zr, yb, zb, front_panels=2, back_panels=2, courses=3)
    add_monitor(b, -1.30, 1.30, yr, zr - 0.32, th, h=0.72, roof_h=0.56)
    add_hearth_annex(b, z0, th, -3.70, -1.75, 0.10, 2.70, outer=-1.0, steamers=4)
    add_dining_pavilion(b, z0, th, 1.75, 3.70, 0.25, 2.85)

    py, pz = yf + 0.18, zf - 0.26
    for px in (-1.65, 0.0, 1.65):
        b.add_rounded_box((0.26, 0.26, pz - zd), loc=(px, py, zd + (pz - zd) * 0.5), bevel=0.05, swatch=th["timber"])
    b.add_rounded_box((3.70, 0.24, 0.24), loc=(0.0, py, pz), bevel=0.05, swatch=th["timber"])
    add_noren(b, -1.50, -0.15, py, pz - 0.14, th, n=4)
    add_noren(b, 0.15, 1.50, py, pz - 0.14, th, n=4)
    for px in (-0.85, 0.85):
        add_paper_lantern(b, (px, py, pz - 0.12), th, s=1.1)

    add_long_table(b, (2.75, 1.55, z0 + 0.10), th, s=0.85, rot_z_deg=90.0)
    add_long_table(b, (-1.75, -2.80, z0), th)
    add_long_table(b, (2.85, -2.60, z0), th, rot_z_deg=90.0)
    add_menu_board(b, (0.55, -2.10, z0), th, rot_z_deg=-15.0)

    for sx in (-1.0, 1.0):
        b.add_rounded_box((0.16, 0.16, 2.50), loc=(sx * 3.55, -3.45, z0 + 1.25), bevel=0.03, swatch=th["timber"])
        add_light_string(b, (sx * 3.55, -3.45, z0 + 2.45), (sx * 1.65, py, pz + 0.05), 6, sag=0.30, glow_idx=1)
    add_light_string(b, (-3.55, -3.45, z0 + 2.45), (3.55, -3.45, z0 + 2.45), 8, sag=0.34, glow_idx=2)
    return b.build_object(ground_to_zero=True)


def build_canteen_lv4(var):
    b = Pack2Builder(f"B_WarmCanteen_Lv4_{var}")
    th = THEMES[var]
    z0, zd = add_canteen_ground(b)

    # main hall (lower tier) + lower skirt roof
    x0, x1, y0, y1 = -2.10, 2.10, 0.20, 3.00
    yf, zf, yr, zr, yb, zb = -1.55, z0 + 2.72, 1.60, z0 + 3.42, 3.35, z0 + 2.78
    add_timber_hall(b, z0, th, x0, x1, y0, y1, yf, zf, yr, zr, yb, zb, front_panels=3, back_panels=2,
                    courses=0, gable_window=False)
    # upper tier (double-eave hip-and-gable) + glowing top monitor
    ux0, ux1, uy0, uy1 = -1.55, 1.55, 0.85, 2.45
    add_prism_x(b, [(uy0, z0 + 3.05), (uy1, z0 + 3.05), (uy1, z0 + 3.95), (yr, z0 + 4.15), (uy0, z0 + 3.95)],
                ux0, ux1, bevel=0.05, segments=1, swatch=th["wall"])
    for px in (ux0 + 0.10, 0.0, ux1 - 0.10):
        b.add_rounded_box((0.20, 0.14, 0.95), loc=(px, uy0 - 0.05, z0 + 3.50), bevel=0.03, segments=1, swatch=th["timber"])
    for px in (-0.85, 0.85):
        add_lattice_door(b, (px, uy0 - 0.04, z0 + 3.52), 1.20, 0.70, 0.0, th)
        add_lattice_door(b, (px, uy1 + 0.04, z0 + 3.52), 1.20, 0.70, 180.0, th)
    b.add_rounded_box((3.30, 0.16, 0.18), loc=(0, uy0 - 0.05, z0 + 3.92), bevel=0.04, swatch=th["timber"])
    add_gable_roof(b, ux0 - 0.45, ux1 + 0.45, uy0 - 0.55, z0 + 3.90, yr, z0 + 4.72, uy1 + 0.55, z0 + 3.90,
                   th["roof"], cap_sw=th["timber"], courses=2)
    add_monitor(b, -1.15, 1.15, yr, z0 + 4.72 - 0.30, th, h=0.70, roof_h=0.54)

    # symmetric twin steamer kitchen wings
    add_hearth_annex(b, z0, th, -3.70, -2.10, 0.10, 2.70, outer=-1.0, steamers=4)
    add_hearth_annex(b, z0, th, 2.10, 3.70, 0.10, 2.70, outer=1.0, steamers=3)

    # wide lantern corridor porch
    py, pz = yf + 0.18, zf - 0.26
    posts = (-2.05, -0.70, 0.70, 2.05)
    for px in posts:
        b.add_rounded_box((0.26, 0.26, pz - zd), loc=(px, py, zd + (pz - zd) * 0.5), bevel=0.05, swatch=th["timber"])
    b.add_rounded_box((4.50, 0.24, 0.24), loc=(0.0, py, pz), bevel=0.05, swatch=th["timber"])
    add_noren(b, -1.90, -0.85, py, pz - 0.14, th, n=4)
    add_noren(b, 0.85, 1.90, py, pz - 0.14, th, n=4)
    for px in (-1.40, -0.35, 0.35, 1.40):
        add_paper_lantern(b, (px, py, pz - 0.12), th, s=1.1)

    # tea bar on the right wing porch
    b.add_rounded_box((1.30, 0.50, 0.80), loc=(2.95, -0.60, zd + 0.40), bevel=0.05, swatch="wood_mid")
    b.add_rounded_box((1.40, 0.60, 0.09), loc=(2.95, -0.60, zd + 0.84), bevel=0.03, swatch="wood_light")
    for i, sw in enumerate(("white_clean", th["pot"], "copper_warm")):
        b.add_sphere((0.14, 0.14, 0.12), loc=(2.50 + i * 0.42, -0.60, zd + 0.96), u_segs=10, v_segs=8, swatch=sw)
        b.add_capsule((2.62 + i * 0.42, -0.60, zd + 0.98), (2.72 + i * 0.42, -0.60, zd + 1.04), 0.025, 0.02, segs=6, swatch=sw)

    add_long_table(b, (-2.35, -2.85, z0), th)
    add_long_table(b, (2.85, -2.65, z0), th, rot_z_deg=90.0)
    add_long_table(b, (-0.25, -1.50, zd), th, s=0.85)
    add_menu_board(b, (0.95, -2.20, z0), th, rot_z_deg=-15.0)

    for sx in (-1.0, 1.0):
        b.add_rounded_box((0.16, 0.16, 2.60), loc=(sx * 3.55, -3.45, z0 + 1.30), bevel=0.03, swatch=th["timber"])
        add_light_string(b, (sx * 3.55, -3.45, z0 + 2.55), (sx * 2.05, py, pz + 0.05), 6, sag=0.28, glow_idx=1)
    add_light_string(b, (-3.55, -3.45, z0 + 2.55), (3.55, -3.45, z0 + 2.55), 9, sag=0.36, glow_idx=1)
    add_light_string(b, (-3.55, -3.45, z0 + 2.30), (0.0, -3.45, z0 + 2.30), 5, sag=0.20, glow_idx=2)
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 3.2: Building 16 B_WarmCanteen Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_canteen_lv1, 2: build_canteen_lv2, 3: build_canteen_lv3, 4: build_canteen_lv4}
    grid_objs = {}
    all_objs = []
    max_dx, max_dy = 0.0, 0.0

    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = builders[lv](var)
            info = audit_mesh_object(obj, max_width=7.96, max_depth=7.96)
            max_dx = max(max_dx, info["dx"])
            max_dy = max(max_dy, info["dy"])
            export_pack2_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    print(f"[Audit] All 16 B_WarmCanteen verified <= 8x8m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_WarmCanteen.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_WarmCanteen_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.62 if lv <= 2 else -2.70,
        dist_fn=lambda lv: 16.0 + (lv - 1) * 1.05,
        tz_fn=lambda lv: 2.05 + (lv - 1) * 0.50,
    )
    print(f"[Done] 16 B_WarmCanteen Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
