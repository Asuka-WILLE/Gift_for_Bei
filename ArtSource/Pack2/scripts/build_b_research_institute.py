"""
Art_Pack2 Pilot Building 1 — B_ResearchInstitute Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

REBUILD (Observatory Rotunda & Science Lab):
  - No more square cream box with a ball on the roof. The building IS an observatory:
    a fat cylindrical ASTRONOMY ROTUNDA (more than half of the volume) crowned with a
    hemispherical dome that has a real SLIT SHUTTER, out of which a chunky brass telescope
    pokes; a CURVED GLASS LAB WING wraps around the tower with glowing culture pods,
    exposed brass pipes, pressure gauges and roof gears; the forecourt is an astrolabe
    stone floor with a brass armillary sphere, weather mast and formula blackboard.
  - Footprint: Fixed 8.0m x 6.0m (4x3 grid; geometry strictly centered <= 7.96m x 5.96m)
  - Progression:
      Lv1: Mid-size domed observatory rotunda + small side lab bench + courtyard armillary
      Lv2: Taller rotunda + curved glass lab wing with external glowing culture pods & brass
           pipes + weather vane + glowing blueprint board
      Lv3: Two-tier stepped observatory + two-story curved glass lab wing + gallery ring
           + twin brass telescopes + glowing crystal reactor column
      Lv4: Landmark "Royal Tuanzi Academy": three-tier giant slit-dome observatory + huge
           telescope + secondary domed lab tower + curved glowing main lab + rooftop double-ring
           brass orrery + courtyard crystal energy pillars & warm science lamps
  - Variants A / B / C / D:
      A: Classic blue-slate dome + ivory tower + brass
      B: Magic teal dome + mint glass laboratory
      C: Dreamy violet star dome + gold-copper fittings
      D: Retro red-copper steampunk observatory

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_research_institute.py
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
    "A": {"wall": "cream_wall",  "dome": "roof_slate",      "metal": "copper_warm", "trim": "plaza_cream",
          "wing": "cream_wall",  "roof": "roof_slate",      "frame": "copper_warm", "glow": "crystal_cyan"},
    "B": {"wall": "wall_mint",   "dome": "mushroom_teal",   "metal": "copper_warm", "trim": "white_clean",
          "wing": "wall_mint",   "roof": "mushroom_teal",   "frame": "copper_warm", "glow": "candy_mint"},
    "C": {"wall": "plaza_cream", "dome": "lavender_purple", "metal": "gold_bell",   "trim": "white_clean",
          "wing": "plaza_cream", "roof": "lavender_purple", "frame": "gold_bell",   "glow": "lavender_purple"},
    "D": {"wall": "butter_wall", "dome": "copper_warm",     "metal": "copper_warm", "trim": "roof_caramel",
          "wing": "butter_wall", "roof": "roof_caramel",    "frame": "iron_dark",   "glow": "crystal_cyan"},
}

LV = {
    1: {"rx": -1.35, "ry": 0.45, "tiers": [(1.70, 2.65)], "tel": 2.35, "wing": None, "pods": 0,
        "gallery": False, "second": False, "orrery": False, "pillars": 0, "vane": False, "reactor": False},
    2: {"rx": -1.30, "ry": 0.42, "tiers": [(1.80, 3.05)], "tel": 2.60,
        "wing": {"segs": 3, "floors": 1, "fh": 2.20, "a0": -50.0, "a1": 20.0, "depth": 1.35},
        "pods": 2, "gallery": False, "second": False, "orrery": False, "pillars": 0, "vane": True, "reactor": False},
    3: {"rx": -1.25, "ry": 0.40, "tiers": [(1.95, 1.85), (1.62, 1.70)], "tel": 2.85,
        "wing": {"segs": 4, "floors": 2, "fh": 1.78, "a0": -54.0, "a1": 24.0, "depth": 1.40},
        "pods": 3, "gallery": True, "second": False, "orrery": False, "pillars": 0, "vane": True, "reactor": True},
    4: {"rx": -1.20, "ry": 0.38, "tiers": [(2.10, 1.85), (1.75, 1.55), (1.45, 1.42)], "tel": 3.10,
        "wing": {"segs": 5, "floors": 2, "fh": 1.88, "a0": -54.0, "a1": 26.0, "depth": 1.45},
        "pods": 4, "gallery": True, "second": True, "orrery": True, "pillars": 2, "vane": True, "reactor": True},
}


# ---------------------------------------------------------------------------
# SHARED HELPERS
# ---------------------------------------------------------------------------
def _beam_rot(p0, p1):
    d = Vector(p1) - Vector(p0)
    length = d.length
    pitch = math.degrees(math.asin(max(-1.0, min(1.0, d.z / length))))
    yaw = math.degrees(math.atan2(-d.x, d.y))
    return length, pitch, yaw


def add_beam(b, p0, p1, w=0.12, h=0.12, swatch="wood_mid", bevel=0.03, segments=1, mat_index=0):
    length, pitch, yaw = _beam_rot(p0, p1)
    mid = (Vector(p0) + Vector(p1)) * 0.5
    b.add_rounded_box((w, length, h), loc=tuple(mid), rot_deg=(pitch, 0, yaw),
                      bevel=bevel, segments=segments, swatch=swatch, mat_index=mat_index)


def add_ring_flat(b, cx, cy, z, r, w=0.10, h=0.04, swatch="roof_slate", segs=32):
    """Flat inlaid ring on the floor (lathe annulus with no caps)."""
    b.add_lathe([(r - w * 0.5, z), (r + w * 0.5, z), (r + w * 0.5, z + h), (r - w * 0.5, z + h)],
                segs=segs, loc=(cx, cy, 0), cap_bottom=False, cap_top=False, swatch=swatch)


# ---------------------------------------------------------------------------
# ASTROLABE FLOOR
# ---------------------------------------------------------------------------
def add_astrolabe_floor(b, z0, th, tc, tr, cc=(2.75, -1.25), cr=1.12):
    """Geometric concentric star-chart paving (plaza_cream + roof_slate star rings)."""
    b.add_rounded_box((7.90, 5.90, 0.12), loc=(0, 0, 0.06), bevel=0.05, segments=1, swatch="stone_warm")
    # Rectangular inlaid border line
    for (x0, y0, x1, y1) in ((-3.62, -2.66, 3.62, -2.66), (-3.62, 2.66, 3.62, 2.66),
                             (-3.62, -2.66, -3.62, 2.66), (3.62, -2.66, 3.62, 2.66)):
        add_beam(b, (x0, y0, z0 + 0.015), (x1, y1, z0 + 0.015), w=0.10, h=0.03, swatch="roof_slate", bevel=0.012)
    cx, cy = tc
    b.add_cylinder(tr, tr, 0.03, segs=32, loc=(cx, cy, z0 + 0.012), bevel_caps=0.0, swatch="plaza_cream")
    for rr, w in ((tr, 0.12), (tr * 0.76, 0.07), (tr * 0.52, 0.07)):
        add_ring_flat(b, cx, cy, z0 + 0.024, rr, w=w, h=0.03, swatch="roof_slate")
    for k in range(8):
        ang = math.radians(k * 45.0 + 22.5)
        ca, sa = math.cos(ang), math.sin(ang)
        add_beam(b, (cx + ca * tr * 0.30, cy + sa * tr * 0.30, z0 + 0.035),
                 (cx + ca * tr * 0.98, cy + sa * tr * 0.98, z0 + 0.035), w=0.06, h=0.03, swatch="roof_slate", bevel=0.012)
    for k in range(8):
        ang = math.radians(k * 45.0)
        ca, sa = math.cos(ang), math.sin(ang)
        b.add_sphere((0.10, 0.10, 0.05), loc=(cx + ca * tr * 0.88, cy + sa * tr * 0.88, z0 + 0.04),
                     u_segs=8, v_segs=6, swatch="gold_bell")
    # Secondary courtyard star disc
    if cr > 0.0:
        b.add_cylinder(cr, cr, 0.03, segs=24, loc=(cc[0], cc[1], z0 + 0.012), bevel_caps=0.0, swatch="plaza_cream")
        add_ring_flat(b, cc[0], cc[1], z0 + 0.024, cr, w=0.09, h=0.03, swatch="roof_slate", segs=24)
        add_ring_flat(b, cc[0], cc[1], z0 + 0.024, cr * 0.55, w=0.06, h=0.03, swatch="roof_slate", segs=24)
        for k in range(6):
            ang = math.radians(k * 60.0)
            b.add_sphere((0.08, 0.08, 0.04), loc=(cc[0] + math.cos(ang) * cr * 0.80, cc[1] + math.sin(ang) * cr * 0.80, z0 + 0.04),
                         u_segs=8, v_segs=6, swatch="gold_bell")


# ---------------------------------------------------------------------------
# OBSERVATORY ROTUNDA
# ---------------------------------------------------------------------------
def add_slitted_dome(b, cx, cy, z_rim, r, dome_sw, metal_sw, slit_w=0.50):
    """Hemispherical observatory dome with a dark slit shutter flanked by brass rails."""
    prof = [(0.0, z_rim)]
    for k in range(7):
        phi = math.radians(k * 15.0)
        prof.append((r * 1.03 * math.cos(phi), z_rim + r * 1.03 * math.sin(phi)))
    b.add_lathe(prof, segs=24, loc=(cx, cy, 0), swatch=dome_sw)
    b.add_torus(r * 1.04, 0.08, major_segs=24, minor_segs=8, loc=(cx, cy, z_rim + 0.02), swatch=metal_sw)
    pts = []
    for k in range(8):
        phi = math.radians(10.0 + k * 20.0)
        pts.append((cx, cy - r * 1.055 * math.cos(phi), z_rim + r * 1.055 * math.sin(phi)))
    for i in range(len(pts) - 1):
        add_beam(b, pts[i], pts[i + 1], w=slit_w, h=0.09, swatch="iron_dark", bevel=0.03)
        for sgn in (-1.0, 1.0):
            off = sgn * (slit_w * 0.5 + 0.07)
            add_beam(b, (pts[i][0] + off, pts[i][1], pts[i][2] + 0.03),
                     (pts[i + 1][0] + off, pts[i + 1][1], pts[i + 1][2] + 0.03),
                     w=0.11, h=0.17, swatch=metal_sw, bevel=0.035)
    return z_rim + r * 1.03


def add_telescope(b, base, direction, length, r=0.24, tube_sw="copper_warm", ring_sw="gold_bell",
                  lens_sw="crystal_cyan"):
    """Chunky brass refractor telescope: eyepiece, barrel, gold rings, glowing objective lens."""
    d = Vector(direction).normalized()
    p0 = Vector(base)
    p1 = p0 + d * (length * 0.50)
    p2 = p0 + d * length
    b.add_capsule(tuple(p0 - d * 0.36), tuple(p0), r * 0.48, r * 0.70, segs=12, hemi=2, swatch="iron_dark")
    b.add_capsule(tuple(p0), tuple(p1), r * 0.80, r * 0.88, segs=14, hemi=2, swatch=tube_sw)
    b.add_capsule(tuple(p1 - d * 0.06), tuple(p1 + d * 0.06), r * 1.08, r * 1.08, segs=14, hemi=2, swatch=ring_sw)
    b.add_capsule(tuple(p1), tuple(p2), r * 1.00, r * 1.24, segs=14, hemi=2, swatch=tube_sw)
    b.add_capsule(tuple(p2 - d * 0.14), tuple(p2 - d * 0.02), r * 1.36, r * 1.36, segs=14, hemi=2, swatch=ring_sw)
    b.add_capsule(tuple(p2 - d * 0.03), tuple(p2 + d * 0.10), r * 1.20, r * 1.04, segs=14, hemi=2, swatch=lens_sw)
    b.add_capsule(tuple(p2 + d * 0.07), tuple(p2 + d * 0.16), r * 0.66, r * 0.48, segs=12, hemi=2,
                  swatch="fairy_glow", mat_index=2)
    return p2


def add_tripod_telescope(b, loc, s=1.0, tube_sw="copper_warm"):
    """Portable brass field telescope on a wooden tripod."""
    x, y, z = loc
    for k in range(3):
        ang = math.radians(k * 120.0 + 30.0)
        b.add_capsule((x + math.cos(ang) * 0.36 * s, y + math.sin(ang) * 0.36 * s, z),
                      (x, y, z + 0.88 * s), 0.036 * s, 0.03 * s, segs=6, hemi=2, swatch="wood_mid")
    b.add_sphere(0.09 * s, loc=(x, y, z + 0.90 * s), u_segs=8, v_segs=6, swatch="gold_bell")
    add_telescope(b, (x, y, z + 0.98 * s), (-0.34, -0.60, 0.72), 1.05 * s, r=0.15 * s, tube_sw=tube_sw)


def add_gallery(b, cx, cy, z, r, metal_sw, post_n=16):
    """Ring balcony walkway with brass railing around an upper tower tier."""
    b.add_lathe([(r - 0.34, z), (r + 0.12, z), (r + 0.12, z + 0.10), (r - 0.34, z + 0.10)],
                segs=28, loc=(cx, cy, 0), cap_bottom=False, cap_top=False, swatch="stone_light")
    b.add_torus(r + 0.06, 0.035, major_segs=28, minor_segs=6, loc=(cx, cy, z + 0.50), swatch=metal_sw)
    for i in range(post_n):
        ang = 2.0 * math.pi * i / post_n
        px, py = cx + (r + 0.06) * math.cos(ang), cy + (r + 0.06) * math.sin(ang)
        b.add_capsule((px, py, z + 0.08), (px, py, z + 0.50), 0.028, 0.028, segs=6, hemi=2, swatch=metal_sw)


def add_rotunda(b, cx, cy, z0, tiers, th, gallery=False):
    """Fat cylindrical astronomy tower (stepped tiers) + slit dome + brass telescope."""
    b.add_cylinder(tiers[0][0] * 1.07, tiers[0][0] * 1.04, 0.28, segs=26, loc=(cx, cy, z0 + 0.14),
                   bevel_caps=0.05, swatch="stone_light")
    z = z0 + 0.22
    for i, (r, h) in enumerate(tiers):
        b.add_cylinder(r, r * 0.985, h, segs=26, loc=(cx, cy, z + h * 0.5), bevel_caps=0.04, swatch=th["wall"])
        b.add_torus(r * 1.015, 0.075, major_segs=26, minor_segs=8, loc=(cx, cy, z + h), swatch=th["trim"])
        if i > 0:
            b.add_torus(r * 1.01, 0.06, major_segs=26, minor_segs=6, loc=(cx, cy, z + 0.03), swatch=th["metal"])
        # glowing portholes facing the street & sides
        yaws = (-145.0, -35.0, 155.0, 25.0) if h >= 1.4 else (-150.0, -30.0)
        for yaw in yaws:
            if i == 0 and abs(yaw + 90.0) < 30.0:
                continue  # door position
            ang = math.radians(yaw)
            px = cx + math.sin(ang) * r * 0.99
            py = cy - math.cos(ang) * r * 0.99
            b.add_round_window((px, py, z + h * 0.56), radius=0.27 if h > 1.4 else 0.23,
                               rot_z_deg=yaw, frame_sw=th["metal"], has_mullions=True)
        # slim pilaster strips + mid band so the drum never reads as a plain cylinder
        for k in range(8):
            ang = math.radians(k * 45.0 + 22.5)
            px, py = cx + math.sin(ang) * r * 1.00, cy - math.cos(ang) * r * 1.00
            b.add_rounded_box((0.11, 0.07, h * 0.90), loc=(px, py, z + h * 0.5),
                              rot_deg=(0, 0, math.degrees(ang)), bevel=0.025, segments=1, swatch=th["trim"])
        if h >= 2.0:
            b.add_torus(r * 1.012, 0.05, major_segs=26, minor_segs=6, loc=(cx, cy, z + h * 0.30), swatch=th["metal"])
        z += h
    if gallery:
        add_gallery(b, cx, cy, z0 + 0.22 + tiers[0][1] + 0.02, tiers[1][0] + 0.30, th["metal"])
    dome_r = tiers[-1][0] * 0.90
    b.add_cylinder(dome_r * 1.08, dome_r * 1.05, 0.18, segs=24, loc=(cx, cy, z + 0.07),
                   bevel_caps=0.03, swatch=th["trim"])
    dome_top = add_slitted_dome(b, cx, cy, z + 0.12, dome_r, th["dome"], th["metal"])
    return z + 0.12, dome_r, dome_top


# ---------------------------------------------------------------------------
# CURVED GLASS LAB WING
# ---------------------------------------------------------------------------
def add_lab_window(b, loc, w, h, rot_z_deg, frame_sw="copper_warm"):
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((w, 0.14, h), loc=wpos((0, 0, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.04, segments=1, swatch=frame_sw)
    b.add_rounded_box((w - 0.16, 0.09, h - 0.16), loc=wpos((0, -0.045, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.02, segments=1, swatch="window_glow", mat_index=1)
    b.add_rounded_box((0.05, 0.05, h - 0.14), loc=wpos((0, -0.09, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.012, segments=1, swatch=frame_sw)
    b.add_rounded_box((w - 0.14, 0.05, 0.05), loc=wpos((0, -0.09, h * 0.16)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.012, segments=1, swatch=frame_sw)


def add_culture_pod(b, loc, h=1.15, r=0.20, cap_sw="copper_warm"):
    """External glowing glass culture pod (fairy_glow, mat_index=2) with copper caps."""
    x, y, z = loc
    b.add_cylinder(r * 1.28, r * 1.16, 0.14, segs=12, loc=(x, y, z + 0.07), bevel_caps=0.03, swatch=cap_sw)
    b.add_cylinder(r, r, h, segs=12, loc=(x, y, z + 0.14 + h * 0.5), bevel_caps=0.0, swatch="fairy_glow", mat_index=2)
    b.add_cylinder(r * 1.22, r * 0.78, 0.17, segs=12, loc=(x, y, z + 0.14 + h + 0.085), bevel_caps=0.03, swatch=cap_sw)
    b.add_torus(r * 1.03, 0.026, major_segs=12, minor_segs=6, loc=(x, y, z + 0.14 + h * 0.5), swatch=cap_sw)


def add_gear(b, loc, r=0.34, teeth=8, rot_z_deg=0.0, swatch="gold_bell", hub_sw="copper_warm"):
    """Chunky clockwork gear mounted facing -Y (rotated by rot_z_deg)."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_cylinder(r, r, 0.10, segs=16, loc=wpos((0, 0, 0)), rot_deg=(90, 0, rot_z_deg), bevel_caps=0.02, swatch=swatch)
    b.add_cylinder(r * 0.42, r * 0.42, 0.14, segs=12, loc=wpos((0, -0.02, 0)), rot_deg=(90, 0, rot_z_deg),
                   bevel_caps=0.02, swatch=hub_sw)
    for i in range(teeth):
        ang = 2.0 * math.pi * i / teeth
        b.add_rounded_box((r * 0.34, 0.10, r * 0.30), loc=wpos((math.cos(ang) * r * 1.06, 0, math.sin(ang) * r * 1.06)),
                          rot_deg=(0, -math.degrees(ang), rot_z_deg), bevel=0.02, segments=1, swatch=swatch)


def add_pressure_gauge(b, loc, r=0.17, rot_z_deg=0.0, rim_sw="copper_warm"):
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_cylinder(r, r, 0.08, segs=14, loc=wpos((0, 0, 0)), rot_deg=(90, 0, rot_z_deg), bevel_caps=0.02, swatch=rim_sw)
    b.add_cylinder(r * 0.78, r * 0.78, 0.06, segs=14, loc=wpos((0, -0.03, 0)), rot_deg=(90, 0, rot_z_deg),
                   bevel_caps=0.0, swatch="white_clean")
    b.add_rounded_box((0.03, 0.03, r * 0.70), loc=wpos((0.02, -0.07, 0.03)), rot_deg=(0, 28, rot_z_deg),
                      bevel=0.01, segments=1, swatch="iron_dark")


def add_curved_lab_wing(b, cx, cy, z0, r_in, th, cfg, pods=2):
    """Curved glass laboratory wing built from arc-arranged wall segments with glowing windows."""
    segs, floors, fh = cfg["segs"], cfg["floors"], cfg["fh"]
    a0, a1, depth = cfg["a0"], cfg["a1"], cfg["depth"]
    r_mid = r_in + depth * 0.5
    arc = math.radians(a1 - a0)
    seg_w = 2.0 * r_mid * math.tan(arc / (2.0 * segs)) + 0.08
    centers = []
    for i in range(segs):
        ang = math.radians(a0 + (a1 - a0) * (i + 0.5) / segs)
        ca, sa = math.cos(ang), math.sin(ang)
        px, py = cx + r_mid * ca, cy + r_mid * sa
        rz = math.degrees(ang) + 90.0
        centers.append((ang, px, py, rz))
        for f in range(floors):
            zb = z0 + f * fh
            b.add_rounded_box((seg_w, depth, fh), loc=(px, py, zb + fh * 0.5), rot_deg=(0, 0, rz),
                              bevel=0.10, segments=2, swatch=th["wing"])
            ox, oy = cx + (r_in + depth) * ca, cy + (r_in + depth) * sa
            add_lab_window(b, (ox, oy, zb + fh * 0.56), w=seg_w * 0.74, h=fh * 0.60, rot_z_deg=rz, frame_sw=th["frame"])
            if f > 0:
                b.add_rounded_box((seg_w + 0.06, depth + 0.16, 0.12), loc=(px, py, zb + 0.02),
                                  rot_deg=(0, 0, rz), bevel=0.04, segments=1, swatch=th["trim"])
        b.add_rounded_box((seg_w + 0.12, depth + 0.26, 0.22), loc=(px, py, z0 + floors * fh + 0.08),
                          rot_deg=(0, 0, rz), bevel=0.06, segments=1, swatch=th["roof"])
    # External glowing culture pods + brass pipe run + gauges
    r_out = r_in + depth
    for k in range(pods):
        ang = math.radians(a0 + (a1 - a0) * (k + 0.5) / max(1, pods))
        ca, sa = math.cos(ang), math.sin(ang)
        add_culture_pod(b, (cx + (r_out + 0.30) * ca, cy + (r_out + 0.30) * sa, z0),
                        h=fh * 0.62 if floors == 1 else fh * 0.72, cap_sw=th["metal"])
    pipe_pts, pipe_r = [], []
    for k in range(9):
        ang = math.radians(a0 + (a1 - a0) * (k / 8.0))
        pipe_pts.append((cx + (r_out + 0.10) * math.cos(ang), cy + (r_out + 0.10) * math.sin(ang), z0 + fh * 0.94))
        pipe_r.append(0.065)
    b.add_curved_tube(pipe_pts, pipe_r, segs=8, swatch=th["metal"])
    if floors > 1:
        pipe2 = [(p[0], p[1], z0 + fh * 1.94) for p in pipe_pts]
        b.add_curved_tube(pipe2, pipe_r, segs=8, swatch=th["metal"])
    for k in (1, max(1, segs - 2)):
        ang, px, py, rz = centers[k]
        ca, sa = math.cos(ang), math.sin(ang)
        add_pressure_gauge(b, (cx + (r_out + 0.06) * ca, cy + (r_out + 0.06) * sa, z0 + fh * 0.24),
                           r=0.16, rot_z_deg=rz, rim_sw=th["metal"])
    return centers, r_out, seg_w


# ---------------------------------------------------------------------------
# COURTYARD SCIENCE PROPS
# ---------------------------------------------------------------------------
def add_armillary(b, loc, s=1.0, metal_sw="gold_bell", ring2_sw="copper_warm", stand_sw="stone_light"):
    """Brass armillary sphere / star gyroscope with a softly glowing core."""
    x, y, z = loc
    b.add_cylinder(0.34 * s, 0.26 * s, 0.22 * s, segs=14, loc=(x, y, z + 0.11 * s), bevel_caps=0.04, swatch=stand_sw)
    b.add_capsule((x, y, z + 0.20 * s), (x, y, z + 0.54 * s), 0.065 * s, 0.05 * s, segs=8, hemi=2, swatch=metal_sw)
    c = (x, y, z + 0.92 * s)
    b.add_torus(0.36 * s, 0.038 * s, major_segs=20, minor_segs=6, loc=c, swatch=metal_sw)
    b.add_torus(0.36 * s, 0.038 * s, major_segs=20, minor_segs=6, loc=c, rot_deg=(90, 0, 0), swatch=metal_sw)
    b.add_torus(0.36 * s, 0.032 * s, major_segs=20, minor_segs=6, loc=c, rot_deg=(58, 0, 38), swatch=ring2_sw)
    b.add_sphere(0.13 * s, loc=c, u_segs=10, v_segs=8, swatch="fairy_glow", mat_index=2)
    b.add_capsule((x, y, z + 0.56 * s), (x, y, z + 1.30 * s), 0.025 * s, 0.02 * s, segs=6, hemi=2, swatch=metal_sw)


def add_weather_mast(b, loc, h=2.60, metal_sw="copper_warm", dish=True):
    """Anemometer cups + wind vane + radar dish mast."""
    x, y, z = loc
    b.add_cylinder(0.24, 0.18, 0.20, segs=12, loc=(x, y, z + 0.10), bevel_caps=0.04, swatch="stone_light")
    b.add_capsule((x, y, z + 0.18), (x, y, z + h), 0.06, 0.045, segs=8, hemi=2, swatch="iron_dark")
    for k in range(3):
        ang = math.radians(k * 120.0 + 20.0)
        px, py = x + math.cos(ang) * 0.34, y + math.sin(ang) * 0.34
        b.add_capsule((x, y, z + h - 0.22), (px, py, z + h - 0.22), 0.022, 0.022, segs=6, hemi=2, swatch=metal_sw)
        b.add_sphere(0.085, loc=(px, py, z + h - 0.22), u_segs=8, v_segs=6, swatch=metal_sw)
    add_beam(b, (x - 0.42, y, z + h), (x + 0.42, y, z + h), w=0.05, h=0.05, swatch=metal_sw)
    b.add_rounded_box((0.26, 0.04, 0.22), loc=(x - 0.42, y, z + h), bevel=0.015, segments=1, swatch="awning_red")
    b.add_sphere(0.07, loc=(x, y, z + h + 0.06), u_segs=8, v_segs=6, swatch="gold_bell")
    if dish:
        b.add_lathe([(0.0, 0.0), (0.20, 0.05), (0.34, 0.16), (0.36, 0.22), (0.0, 0.10)], segs=16,
                    loc=(x, y - 0.10, z + h * 0.62), rot_deg=(58, 0, 20), swatch="white_clean")
        b.add_sphere(0.05, loc=(x - 0.06, y - 0.28, z + h * 0.62 + 0.16), u_segs=8, v_segs=6, swatch=metal_sw)


def add_formula_board(b, loc, rot_z=0.0, board_sw="postman_blue", frame_sw="wood_mid"):
    """Chalkboard / glowing blueprint board with formula strokes."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for sx in (-0.52, 0.52):
        b.add_rounded_box((0.10, 0.10, 1.30), loc=wpos((sx, 0, 0.65)), rot_deg=(0, 0, rot_z),
                          bevel=0.025, segments=1, swatch=frame_sw)
    b.add_rounded_box((1.22, 0.12, 0.84), loc=wpos((0, 0, 0.96)), rot_deg=(0, 0, rot_z),
                      bevel=0.035, segments=1, swatch=frame_sw)
    b.add_rounded_box((1.04, 0.08, 0.68), loc=wpos((0, -0.04, 0.96)), rot_deg=(0, 0, rot_z),
                      bevel=0.02, segments=1, swatch=board_sw)
    for (ox, oz, ln, rz) in ((-0.20, 1.14, 0.52, 0.0), (0.10, 0.98, 0.44, 14.0), (-0.16, 0.82, 0.36, -10.0)):
        b.add_rounded_box((ln, 0.04, 0.05), loc=wpos((ox, -0.09, oz)), rot_deg=(0, rz, rot_z),
                          bevel=0.012, segments=1, swatch="white_clean")
    b.add_sphere(0.07, loc=wpos((0.36, -0.09, 1.14)), u_segs=8, v_segs=6, swatch="fairy_glow", mat_index=2)


def add_crystal_pillar(b, loc, s=1.0, sw="crystal_cyan", base_sw="stone_light"):
    """Courtyard glowing crystal energy pillar."""
    x, y, z = loc
    b.add_cylinder(0.36 * s, 0.30 * s, 0.26 * s, segs=12, loc=(x, y, z + 0.13 * s), bevel_caps=0.04, swatch=base_sw)
    b.add_torus(0.30 * s, 0.045 * s, major_segs=14, minor_segs=6, loc=(x, y, z + 0.27 * s), swatch="copper_warm")
    b.add_cylinder(0.20 * s, 0.04 * s, 1.05 * s, segs=6, loc=(x, y, z + 0.26 * s + 0.52 * s), bevel_caps=0.0, swatch=sw)
    b.add_cylinder(0.13 * s, 0.03 * s, 0.72 * s, segs=6, loc=(x + 0.17 * s, y - 0.05 * s, z + 0.26 * s + 0.36 * s),
                   rot_deg=(0, 22, 0), bevel_caps=0.0, swatch=sw)
    b.add_cylinder(0.11 * s, 0.03 * s, 0.58 * s, segs=6, loc=(x - 0.16 * s, y + 0.04 * s, z + 0.26 * s + 0.29 * s),
                   rot_deg=(0, -24, 0), bevel_caps=0.0, swatch="fairy_glow", mat_index=2)


def add_star_globe(b, loc, s=1.0):
    """Celestial globe on a brass stand (Var A)."""
    x, y, z = loc
    b.add_cylinder(0.30 * s, 0.24 * s, 0.18 * s, segs=12, loc=(x, y, z + 0.09 * s), bevel_caps=0.03, swatch="stone_light")
    b.add_capsule((x, y, z + 0.16 * s), (x, y, z + 0.54 * s), 0.05 * s, 0.04 * s, segs=6, hemi=2, swatch="gold_bell")
    b.add_torus(0.30 * s, 0.03 * s, major_segs=18, minor_segs=6, loc=(x, y, z + 0.84 * s),
                rot_deg=(68, 0, 20), swatch="gold_bell")
    b.add_sphere(0.27 * s, loc=(x, y, z + 0.84 * s), u_segs=12, v_segs=10, swatch="postman_blue")
    for (ox, oy, oz) in ((0.10, -0.24, 0.88), (-0.14, -0.20, 0.72), (0.02, -0.26, 1.00)):
        b.add_sphere(0.035 * s, loc=(x + ox * s, y + oy * s, z + oz * s), u_segs=6, v_segs=5,
                     swatch="fairy_glow", mat_index=2)


def add_chart_table(b, loc, rot_z=0.0):
    """Star-chart drafting table with a glowing orb (Var C)."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for sx in (-0.46, 0.46):
        for sy in (-0.22, 0.22):
            b.add_rounded_box((0.09, 0.09, 0.62), loc=wpos((sx, sy, 0.31)), rot_deg=(0, 0, rot_z),
                              bevel=0.02, segments=1, swatch="wood_mid")
    b.add_rounded_box((1.16, 0.66, 0.09), loc=wpos((0, 0, 0.66)), rot_deg=(0, 0, rot_z),
                      bevel=0.03, segments=1, swatch="wood_light")
    b.add_rounded_box((0.74, 0.46, 0.03), loc=wpos((-0.12, 0, 0.72)), rot_deg=(0, 0, rot_z + 8),
                      bevel=0.012, segments=1, swatch="postman_blue")
    b.add_sphere(0.13, loc=wpos((0.36, 0.04, 0.86)), u_segs=10, v_segs=8, swatch="fairy_glow", mat_index=2)
    b.add_cylinder(0.10, 0.07, 0.08, segs=10, loc=wpos((0.36, 0.04, 0.74)), bevel_caps=0.015, swatch="copper_warm")


def add_copper_boiler(b, loc, s=1.0):
    """Steampunk copper boiler tank with flue pipe and gauge (Var D)."""
    x, y, z = loc
    b.add_cylinder(0.34 * s, 0.32 * s, 0.14 * s, segs=14, loc=(x, y, z + 0.07 * s), bevel_caps=0.03, swatch="iron_dark")
    b.add_cylinder(0.30 * s, 0.30 * s, 0.62 * s, segs=14, loc=(x, y, z + 0.14 * s + 0.31 * s), bevel_caps=0.05, swatch="copper_warm")
    for fz in (0.24, 0.62):
        b.add_torus(0.305 * s, 0.03 * s, major_segs=14, minor_segs=6, loc=(x, y, z + fz * s), swatch="gold_bell")
    b.add_lathe([(0.0, z + 0.76 * s), (0.30 * s, z + 0.76 * s), (0.26 * s, z + 0.90 * s), (0.0, z + 1.00 * s)],
                segs=14, loc=(x, y, 0), swatch="copper_warm")
    b.add_capsule((x + 0.10 * s, y + 0.06 * s, z + 0.95 * s), (x + 0.10 * s, y + 0.06 * s, z + 1.55 * s),
                  0.06 * s, 0.055 * s, segs=8, hemi=2, swatch="iron_dark")
    b.add_sphere(0.09 * s, loc=(x + 0.10 * s, y + 0.06 * s, z + 1.62 * s), u_segs=8, v_segs=6, swatch="white_clean")
    add_pressure_gauge(b, (x, y - 0.30 * s, z + 0.50 * s), r=0.12 * s, rot_z_deg=0.0, rim_sw="gold_bell")


def add_science_lamp(b, x, y, z0, h=2.05, metal_sw="iron_dark"):
    b.add_capsule((x, y, z0), (x, y, z0 + h), 0.065, 0.055, segs=8, hemi=2, swatch=metal_sw)
    b.add_cylinder(0.20, 0.06, 0.12, segs=10, loc=(x, y, z0 + h + 0.06), bevel_caps=0.02, swatch=metal_sw)
    b.add_sphere((0.15, 0.15, 0.17), loc=(x, y, z0 + h - 0.08), u_segs=10, v_segs=8, swatch="window_glow", mat_index=1)


def add_lab_bench(b, loc, rot_z=0.0, glow_idx=2, cap_sw="copper_warm"):
    """Small open side laboratory bench with glowing flasks (Lv1)."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for sx in (-0.60, 0.60):
        for sy in (-0.22, 0.22):
            b.add_rounded_box((0.10, 0.10, 0.66), loc=wpos((sx, sy, 0.33)), rot_deg=(0, 0, rot_z),
                              bevel=0.02, segments=1, swatch="wood_mid")
    b.add_rounded_box((1.46, 0.66, 0.10), loc=wpos((0, 0, 0.70)), rot_deg=(0, 0, rot_z),
                      bevel=0.03, segments=1, swatch="wood_light")
    glow_sw = "fairy_glow" if glow_idx == 2 else "window_glow"
    for (ox, r, hh) in ((-0.44, 0.15, 0.30), (0.0, 0.19, 0.38), (0.44, 0.13, 0.26)):
        b.add_sphere((r, r, r), loc=wpos((ox, 0.02, 0.75 + r * 0.9)), u_segs=10, v_segs=8, swatch=glow_sw, mat_index=glow_idx)
        b.add_cylinder(r * 0.34, r * 0.40, hh * 0.55, segs=10, loc=wpos((ox, 0.02, 0.75 + r * 1.8 + hh * 0.2)),
                       bevel_caps=0.015, swatch=glow_sw, mat_index=glow_idx)
        b.add_cylinder(r * 0.48, r * 0.30, 0.07, segs=10, loc=wpos((ox, 0.02, 0.75 + r * 2.0 + hh * 0.5)),
                       bevel_caps=0.015, swatch=cap_sw)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDER FOR RESEARCH INSTITUTE (8x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_institute(lv, var):
    b = Pack2Builder(f"B_ResearchInstitute_Lv{lv}_{var}")
    th = THEMES[var]
    c = LV[lv]
    z0 = 0.12
    rx, ry = c["rx"], c["ry"]
    r0 = c["tiers"][0][0]
    tdir = {"A": (-0.42, -0.56, 0.72), "B": (0.36, -0.60, 0.72),
            "C": (-0.50, -0.50, 0.70), "D": (0.44, -0.52, 0.74)}[var]

    # 1) Astrolabe stone floor ---------------------------------------------------
    add_astrolabe_floor(b, z0, th, (rx, ry), min(2.44, 2.98 - abs(ry) - 0.04))

    # 2) Observatory rotunda: stepped cylinder tower + slit dome + brass telescope --
    rim_z, top_r, dome_top = add_rotunda(b, rx, ry, z0, c["tiers"], th, gallery=c["gallery"])
    b.add_arched_door((rx, ry - r0, z0 + 0.18), width=1.10, height=1.62, frame_sw=th["metal"],
                      panel_sw="wood_dark", step_sw="stone_light")
    tel_base = (rx, ry - top_r * 0.18, rim_z + top_r * 0.42)
    add_telescope(b, tel_base, tdir, c["tel"], r=0.22 + 0.015 * lv, tube_sw=th["metal"],
                  ring_sw="gold_bell", lens_sw=th["glow"])
    if lv >= 3:
        add_telescope(b, (rx + top_r * 0.30, ry + top_r * 0.16, rim_z + top_r * 0.40),
                      (0.62, 0.36, 0.70), c["tel"] * 0.60, r=0.18, tube_sw="metal_soft",
                      ring_sw=th["metal"], lens_sw=th["glow"])

    # 3) Curved glass lab wing ---------------------------------------------------
    if c["wing"]:
        centers, r_out, seg_w = add_curved_lab_wing(b, rx, ry, z0, r0 - 0.08, th, c["wing"], pods=c["pods"])
        if lv >= 3:
            ang, px, py, rz = centers[min(1, len(centers) - 1)]
            add_gear(b, (px, py, z0 + c["wing"]["floors"] * c["wing"]["fh"] + 0.52), r=0.34, teeth=8,
                     rot_z_deg=rz, swatch="gold_bell", hub_sw=th["metal"])
            add_gear(b, (px + math.cos(ang) * 0.50, py + math.sin(ang) * 0.50,
                         z0 + c["wing"]["floors"] * c["wing"]["fh"] + 0.40), r=0.24, teeth=6,
                     rot_z_deg=rz, swatch=th["metal"], hub_sw="gold_bell")
            if c["reactor"]:
                ang2, px2, py2, rz2 = centers[min(2, len(centers) - 1)]
                add_culture_pod(b, (px2, py2, z0 + c["wing"]["floors"] * c["wing"]["fh"] + 0.18),
                                h=0.78, r=0.24, cap_sw=th["metal"])
    else:
        add_lab_bench(b, (rx + r0 + 1.25, ry + 0.20, z0), rot_z=-10.0, glow_idx=2, cap_sw=th["metal"])
        add_culture_pod(b, (rx + r0 + 2.40, ry + 0.55, z0), h=1.20, r=0.24, cap_sw=th["metal"])
        add_culture_pod(b, (rx + r0 + 2.95, ry - 0.10, z0), h=0.92, r=0.20, cap_sw=th["metal"])
        add_tripod_telescope(b, (2.35, -0.55, z0), s=1.0, tube_sw=th["metal"])

    # 4) Secondary domed lab tower (Lv4) + rooftop double-ring orrery -------------
    if c["second"]:
        sx, sy = 2.70, 1.58
        b.add_cylinder(0.98, 0.96, 0.26, segs=20, loc=(sx, sy, z0 + 0.13), bevel_caps=0.05, swatch="stone_light")
        b.add_cylinder(0.92, 0.90, 2.85, segs=20, loc=(sx, sy, z0 + 0.24 + 1.425), bevel_caps=0.04, swatch=th["wall"])
        for fz in (0.34, 0.70):
            b.add_torus(0.925, 0.055, major_segs=20, minor_segs=6, loc=(sx, sy, z0 + 0.24 + 2.85 * fz), swatch=th["metal"])
        for yaw in (-60.0, 0.0, 60.0):
            ang = math.radians(yaw)
            b.add_round_window((sx + math.sin(ang) * 0.91, sy - math.cos(ang) * 0.91, z0 + 1.85), radius=0.25,
                               rot_z_deg=yaw, frame_sw=th["metal"])
        srim = z0 + 0.24 + 2.85
        add_slitted_dome(b, sx, sy, srim, 0.92, th["dome"], th["metal"], slit_w=0.36)
        add_telescope(b, (sx, sy - 0.16, srim + 0.38), (0.30, -0.62, 0.72), 1.55, r=0.17,
                      tube_sw="metal_soft", ring_sw=th["metal"], lens_sw=th["glow"])
        if c["orrery"]:
            oz = srim + 0.92 * 1.03 + 0.44
            b.add_capsule((sx, sy, srim + 0.84), (sx, sy, oz + 0.36), 0.04, 0.03, segs=6, hemi=2, swatch="gold_bell")
            for (rr, rot, sw) in ((0.46, (0, 0, 0), "gold_bell"), (0.46, (90, 0, 30), "gold_bell"),
                                  (0.34, (55, 0, 70), "copper_warm")):
                b.add_torus(rr, 0.035, major_segs=20, minor_segs=6, loc=(sx, sy, oz), rot_deg=rot, swatch=sw)
            b.add_sphere(0.14, loc=(sx, sy, oz), u_segs=10, v_segs=8, swatch="fairy_glow", mat_index=2)

    # 5) Science courtyard -------------------------------------------------------
    add_armillary(b, (2.80, -1.30, z0), s=1.05 + 0.06 * lv, metal_sw="gold_bell", ring2_sw=th["metal"])
    if c["vane"]:
        add_weather_mast(b, (3.52, 0.22, z0), h=2.60 + 0.15 * lv, metal_sw=th["metal"], dish=(lv >= 3))
    add_formula_board(b, (1.95, -2.42, z0), rot_z=12.0)
    if c["pillars"]:
        add_crystal_pillar(b, (3.42, -2.28, z0), s=1.05, sw=th["glow"])
        add_crystal_pillar(b, (3.50, -0.55, z0), s=0.88, sw=th["glow"])
    add_science_lamp(b, -3.40, -2.38, z0, h=2.10, metal_sw="iron_dark")
    if lv >= 2:
        add_science_lamp(b, -0.55, -2.58, z0, h=1.95, metal_sw="iron_dark")
    # Variant-specific courtyard instrument
    if var == "A":
        add_star_globe(b, (-2.85, -1.35, z0), s=1.0)
    elif var == "B":
        add_culture_pod(b, (-3.05, -1.30, z0), h=1.05, r=0.22, cap_sw=th["metal"])
        add_culture_pod(b, (-2.55, -1.05, z0), h=0.78, r=0.18, cap_sw=th["metal"])
    elif var == "C":
        add_chart_table(b, (-2.75, -1.40, z0), rot_z=24.0)
    else:
        add_copper_boiler(b, (-2.80, -1.35, z0), s=1.0)

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Pilot 1: Building 16 B_ResearchInstitute Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    grid_objs = {}
    all_objs = []
    max_dx, max_dy = 0.0, 0.0

    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = build_institute(lv, var)
            info = audit_mesh_object(obj, max_width=7.96, max_depth=5.96)
            max_dx = max(max_dx, info["dx"])
            max_dy = max(max_dy, info["dy"])
            export_pack2_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    print(f"[Audit] All 16 B_ResearchInstitute verified <= 8x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_ResearchInstitute.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_ResearchInstitute_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.30,
        dist_fn=lambda lv: 15.2 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 2.0 + (lv - 1) * 0.52,
    )
    print(f"[Done] 16 B_ResearchInstitute Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
