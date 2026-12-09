"""
Art_Pack2 Pilot Building 2 — B_CornerCafe Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

REBUILD (v2.0): "Corner Parisian Bistro & Conservatory" — the square cream box + giant rooftop
coffee cup is GONE. The building itself is now an asymmetric L-shaped European corner bistro:
  - Warm BRICK SIDEWALK corner paving (brick_red / stone_warm checker) + L-shaped raised
    wooden deck (wood_light) enclosed by low wrought-iron railings (iron_dark).
  - Chamfered 45-degree CORNER ENTRANCE (glowing glazed double door) — no symmetric box!
  - Low dark walnut / warm-brick wainscot (0.65m) + huge floor-to-ceiling GRID WINDOWS
    (mat_index=1 warm cafe light + slim muntins) wrapping the front and side.
  - Signature sloped GLASS CONSERVATORY (lean-to glowing glass roof + iron ribs + posts).
  - Outdoor cafe culture: A-frame chalkboard menu, bistro tables with coffee cups, copper wall
    lamps, trimmed hedge planters. Roof = dark European slate hip/mansard + small chimney.
  - Progression:
      Lv1: Single-story corner bistro + 45deg corner door + L-shaped grid windows + deck table (~3.9m)
      Lv2: + sloped glass conservatory + retro dark striped awning + iron rail & chalkboard (~4.1m)
      Lv3: Two-story Parisian apartment-style cafe + iron balcony + shutters + mansard w/ dormers (~5.4m)
      Lv4: + octagonal retro CLOCK CORNER TOWER + conservatory + courtyard string lights (~6.6m)
  - Variants A / B / C / D:
      A: Classic bakery walnut + warm brick + dark-green awning
      B: Paris sea-salt blue-grey slate + cream stone wall
      C: Vienna caramel wood + burgundy velvet awning
      D: Morning mint green + warm oak
  - Footprint: Fixed 6.0m x 6.0m (3x3 grid); geometry strictly centered <= 5.96m x 5.96m
  - Scale: Calibrated for 1.0m Tuanzi (corner door ~1.72m)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_corner_cafe.py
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
    "A": {"wall": "cream_wall",  "wainscot": "wood_dark",   "frame": "wood_dark",  "roof": "iron_dark",
          "awning": "hedge_dark", "base": "stone_warm",      "trim": "plaza_cream", "cup": "white_clean",
          "flower": "rose_red",    "shutter": "roof_sage"},
    "B": {"wall": "plaza_cream", "wainscot": "stone_mid",   "frame": "roof_slate", "roof": "roof_slate",
          "awning": "postman_blue", "base": "stone_light",   "trim": "white_clean", "cup": "sky_pastel",
          "flower": "tulip_yellow", "shutter": "roof_slate"},
    "C": {"wall": "butter_wall", "wainscot": "roof_caramel", "frame": "wood_mid",  "roof": "roof_caramel",
          "awning": "merchant_velvet", "base": "stone_warm", "trim": "plaza_cream", "cup": "white_clean",
          "flower": "tulip_coral", "shutter": "merchant_velvet"},
    "D": {"wall": "wall_mint",   "wainscot": "wood_light",  "frame": "wood_mid",   "roof": "roof_sage",
          "awning": "candy_mint", "base": "stone_warm",      "trim": "plaza_cream", "cup": "sakura_pink",
          "flower": "sakura_pink", "shutter": "roof_sage"},
}

# Chamfered-corner building footprint (CCW). Front = -Y, chamfer faces front-right (-45deg).
BLD = [(-2.30, -0.55), (1.15, -0.55), (2.15, 0.45), (2.15, 2.35), (-2.30, 2.35)]


# ---------------------------------------------------------------------------
# GEOMETRY HELPERS
# ---------------------------------------------------------------------------
def _polar(cx, cy, r, a_deg):
    a = math.radians(a_deg)
    return cx + r * math.cos(a), cy + r * math.sin(a)


def offset_poly(poly, d):
    """Offset a convex CCW polygon outward by d (negative = inward)."""
    n = len(poly)
    lines = []
    for i in range(n):
        x1, y1 = poly[i]
        x2, y2 = poly[(i + 1) % n]
        ex, ey = x2 - x1, y2 - y1
        ln = math.hypot(ex, ey)
        lines.append(((x1 + ey / ln * d, y1 - ex / ln * d), (ex / ln, ey / ln)))
    out = []
    for i in range(n):
        (p1, d1), (p2, d2) = lines[i - 1], lines[i]
        den = d1[0] * d2[1] - d1[1] * d2[0]
        if abs(den) < 1e-9:
            out.append(p2)
            continue
        t = ((p2[0] - p1[0]) * d2[1] - (p2[1] - p1[1]) * d2[0]) / den
        out.append((p1[0] + d1[0] * t, p1[1] + d1[1] * t))
    return out


def face_pt(a, b_, t, out=0.0):
    """Point at fraction t along polygon edge a->b, pushed `out` along the outward normal."""
    x1, y1 = a
    x2, y2 = b_
    ex, ey = x2 - x1, y2 - y1
    ln = math.hypot(ex, ey)
    return ((x1 + ex * t + ey / ln * out, y1 + ey * t - ex / ln * out),
            math.degrees(math.atan2(ey, ex)))


def point_in_poly(pt, poly):
    x, y = pt
    inside = False
    n = len(poly)
    for i in range(n):
        x1, y1 = poly[i]
        x2, y2 = poly[(i + 1) % n]
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1:
            inside = not inside
    return inside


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


def add_prism(b, poly_xy, z0, z1, bevel=0.05, segments=2, swatch="cream_wall", mat_index=0):
    add_solid(b, [(x, y, z0) for x, y in poly_xy], [(x, y, z1) for x, y in poly_xy],
              bevel=bevel, segments=segments, swatch=swatch, mat_index=mat_index)


def add_grid_window(b, loc, width, height, rot_z_deg, frame_sw, cols=3, rows=2):
    """Huge floor-to-ceiling cafe grid window: glowing glass + slim wooden muntins."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((width, 0.14, height), loc=wpos((0, 0, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.04, swatch=frame_sw)
    b.add_rounded_box((width - 0.16, 0.10, height - 0.16), loc=wpos((0, -0.045, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.02, swatch="window_glow", mat_index=1)
    for i in range(1, cols):
        ox = -width * 0.5 + width * i / cols
        b.add_rounded_box((0.055, 0.06, height - 0.14), loc=wpos((ox, -0.09, 0)), rot_deg=(0, 0, rot_z_deg),
                          bevel=0.015, swatch=frame_sw)
    for j in range(1, rows):
        oz = -height * 0.5 + height * j / rows
        b.add_rounded_box((width - 0.14, 0.06, 0.055), loc=wpos((0, -0.09, oz)), rot_deg=(0, 0, rot_z_deg),
                          bevel=0.015, swatch=frame_sw)


def add_cafe_door(b, loc, rot_z_deg, th, w=1.20, step_w=1.50, step_d=0.62):
    """Glazed cafe double door with glowing glass, brass handles, transom & doorstep."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((w, 0.22, 1.86), loc=wpos((0, 0, 0.93)), rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch=th["frame"])
    b.add_rounded_box((w - 0.20, 0.12, 1.62), loc=wpos((0, -0.06, 0.87)), rot_deg=(0, 0, rot_z_deg), bevel=0.03,
                      swatch="window_glow", mat_index=1)
    b.add_rounded_box((0.06, 0.08, 1.58), loc=wpos((0, -0.11, 0.87)), rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch=th["frame"])
    for oz in (0.55, 1.30):
        b.add_rounded_box((w - 0.22, 0.07, 0.055), loc=wpos((0, -0.11, oz)), rot_deg=(0, 0, rot_z_deg), bevel=0.015, swatch=th["frame"])
    for ox in (-0.12, 0.12):
        b.add_sphere(0.05, loc=wpos((ox, -0.16, 0.86)), u_segs=8, v_segs=6, swatch="gold_bell")
    b.add_rounded_box((w + 0.06, 0.24, 0.26), loc=wpos((0, 0, 2.02)), rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch=th["trim"])
    b.add_rounded_box((step_w, step_d, 0.12), loc=wpos((0, -0.30, 0.06)), rot_deg=(0, 0, rot_z_deg), bevel=0.04, swatch="stone_warm")


def add_iron_rail(b, p0, p1, height=0.52, swatch="iron_dark"):
    """Low wrought-iron railing with ball finials."""
    n = max(2, int(round(math.hypot(p1[0] - p0[0], p1[1] - p0[1]) / 0.42)) + 1)
    for i in range(n):
        t = i / (n - 1)
        x = p0[0] + (p1[0] - p0[0]) * t
        y = p0[1] + (p1[1] - p0[1]) * t
        b.add_cylinder(0.035, 0.035, height, segs=6, loc=(x, y, p0[2] + height * 0.5), swatch=swatch)
        b.add_sphere(0.06, loc=(x, y, p0[2] + height + 0.03), u_segs=6, v_segs=4, swatch=swatch)
    for rz in (height * 0.92, height * 0.45):
        b.add_capsule((p0[0], p0[1], p0[2] + rz), (p1[0], p1[1], p1[2] + rz), 0.028, 0.028, segs=6, swatch=swatch)


def add_bistro_set(b, loc, th, s=1.0):
    """Classic round bistro table with coffee cups, cake plate & two chairs (no parasol)."""
    x, y, z = loc
    b.add_cylinder(0.20 * s, 0.15 * s, 0.07 * s, segs=12, loc=(x, y, z + 0.035 * s), swatch="iron_dark")
    b.add_cylinder(0.06 * s, 0.05 * s, 0.52 * s, segs=8, loc=(x, y, z + 0.30 * s), swatch="iron_dark")
    b.add_cylinder(0.46 * s, 0.46 * s, 0.07 * s, segs=16, loc=(x, y, z + 0.59 * s), bevel_caps=0.025 * s, swatch=th["trim"])
    for ox, oy, sw in ((-0.17 * s, -0.05 * s, "white_clean"), (0.16 * s, 0.06 * s, th["cup"])):
        b.add_cylinder(0.065 * s, 0.072 * s, 0.10 * s, segs=10, loc=(x + ox, y + oy, z + 0.675 * s),
                       bevel_caps=0.015 * s, swatch=sw)
        b.add_cylinder(0.055 * s, 0.055 * s, 0.016 * s, segs=8, loc=(x + ox, y + oy, z + 0.728 * s), swatch="sunflower_brown")
    b.add_cylinder(0.13 * s, 0.13 * s, 0.035 * s, segs=10, loc=(x, y - 0.17 * s, z + 0.645 * s), swatch="white_clean")
    b.add_sphere((0.07 * s, 0.07 * s, 0.05 * s), loc=(x, y - 0.17 * s, z + 0.69 * s), u_segs=8, v_segs=6, swatch="bread_crust")
    for side in (-1.0, 1.0):
        cx = x + side * 0.66 * s
        b.add_cylinder(0.17 * s, 0.17 * s, 0.33 * s, segs=10, loc=(cx, y, z + 0.165 * s), bevel_caps=0.03 * s, swatch=th["frame"])
        b.add_rounded_box((0.30 * s, 0.30 * s, 0.07 * s), loc=(cx, y, z + 0.36 * s), bevel=0.025 * s, swatch=th["awning"])
        b.add_rounded_box((0.07 * s, 0.28 * s, 0.32 * s), loc=(cx + side * 0.13 * s, y, z + 0.53 * s),
                          bevel=0.025 * s, swatch=th["awning"])


def add_chalkboard(b, loc, rot_z_deg=0.0, frame_sw="wood_mid"):
    """A-frame chalkboard coffee menu."""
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


def add_wall_lamp(b, loc, rot_z_deg, th):
    """Retro copper wall lamp with a warm glowing bulb."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((0.10, 0.28, 0.08), loc=wpos((0, -0.13, 0.0)), rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch="copper_warm")
    b.add_cylinder(0.07, 0.14, 0.11, segs=10, loc=wpos((0, -0.28, -0.02)), bevel_caps=0.02, swatch="copper_warm")
    b.add_sphere(0.115, loc=wpos((0, -0.28, -0.15)), u_segs=10, v_segs=8, swatch="window_glow", mat_index=1)


def add_cafe_sign(b, loc, rot_z_deg, th):
    """Small wrought-iron hanging cafe sign with a tiny coffee-cup icon (light accent only)."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_capsule(wpos((0, 0, 0)), wpos((0, -0.50, 0)), 0.03, 0.03, segs=6, swatch="iron_dark")
    b.add_capsule(wpos((0, 0, -0.32)), wpos((0, -0.36, 0)), 0.022, 0.022, segs=6, swatch="iron_dark")
    for oy in (-0.16, -0.40):
        b.add_capsule(wpos((0, oy, 0)), wpos((0, oy, -0.12)), 0.014, 0.014, segs=6, swatch="iron_dark")
    b.add_rounded_box((0.06, 0.44, 0.36), loc=wpos((0, -0.28, -0.30)), rot_deg=(0, 0, rot_z_deg), bevel=0.03, swatch="iron_dark")
    for side in (-1.0, 1.0):
        b.add_cylinder(0.10, 0.10, 0.03, segs=12, loc=wpos((side * 0.035, -0.28, -0.33)),
                       rot_deg=(0, 90, rot_z_deg), swatch="white_clean")
        b.add_torus(0.055, 0.02, major_segs=10, minor_segs=6, loc=wpos((side * 0.035, -0.40, -0.33)),
                    rot_deg=(0, 90, rot_z_deg), swatch="white_clean")
        b.add_sphere(0.032, loc=wpos((side * 0.035, -0.30, -0.19)), u_segs=6, v_segs=4, swatch="wheat_gold")


def add_hedge_planter(b, loc, length, th, rot_z_deg=0.0):
    """Trimmed dark hedge in a wooden planter box."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((length, 0.42, 0.34), loc=wpos((0, 0, 0.17)), rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch="wood_dark")
    b.add_rounded_box((length - 0.10, 0.34, 0.44), loc=wpos((0, 0, 0.52)), rot_deg=(0, 0, rot_z_deg), bevel=0.10, swatch="hedge_dark")
    n = max(2, int(length / 0.36))
    for i in range(n):
        ox = -length * 0.5 + 0.18 + i * (length - 0.36) / max(1, n - 1)
        b.add_sphere(0.07, loc=wpos((ox, 0, 0.77)), u_segs=6, v_segs=4, swatch=th["flower"])


def add_light_string(b, p0, p1, count, sag=0.24, glow_idx=1, wire_sw="iron_dark"):
    """Sagging wire with warm/fairy glowing bulbs (courtyard cafe lights)."""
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
        b.add_sphere(0.08, loc=(p0[0] + (p1[0] - p0[0]) * t,
                                 p0[1] + (p1[1] - p0[1]) * t,
                                 p0[2] + (p1[2] - p0[2]) * t - sag * 4.0 * t * (1.0 - t) - 0.07),
                     u_segs=8, v_segs=6, swatch=glow_sw, mat_index=glow_idx)


# ---------------------------------------------------------------------------
# GROUND, BODY, ROOF & CONSERVATORY
# ---------------------------------------------------------------------------
def add_street_ground(b, th):
    """Warm brick sidewalk checker + L-shaped raised wooden cafe deck."""
    b.add_rounded_box((5.86, 5.86, 0.10), loc=(0, 0, 0.05), bevel=0.05, segments=1, swatch="brick_red")
    for ix in range(-2, 3):
        for iy in range(-2, 3):
            if point_in_poly((ix, iy), BLD):
                continue
            sw = "stone_warm" if (ix + iy) % 2 == 0 else "brick_red"
            b.add_rounded_box((0.95, 0.95, 0.05), loc=(ix, iy, 0.125), bevel=0.02, segments=1, swatch=sw)
    b.add_rounded_box((5.14, 2.32, 0.10), loc=(0.29, -1.71, 0.15), bevel=0.03, segments=1, swatch="wood_light")
    b.add_rounded_box((0.68, 2.30, 0.10), loc=(2.52, 0.58, 0.15), bevel=0.03, segments=1, swatch="wood_light")
    for sx in (-1.65, -0.55, 0.55, 1.65):
        b.add_rounded_box((0.05, 2.20, 0.02), loc=(sx, -1.71, 0.205), bevel=0.008, segments=1, swatch="wood_mid")
    for sy in (0.10, 0.80, 1.45):
        b.add_rounded_box((0.60, 0.05, 0.02), loc=(2.52, sy, 0.205), bevel=0.008, segments=1, swatch="wood_mid")
    return 0.10, 0.20


def add_cafe_body(b, z0, h, th, right_window_t=0.50):
    """Chamfered-corner bistro body: plinth, walls, dark wainscot, cornice, grid windows, corner door."""
    add_prism(b, offset_poly(BLD, 0.10), z0, z0 + 0.22, bevel=0.05, segments=1, swatch=th["base"])
    add_prism(b, BLD, z0, z0 + h, bevel=0.07, segments=2, swatch=th["wall"])
    add_prism(b, offset_poly(BLD, 0.06), z0 + 0.20, z0 + 0.70, bevel=0.04, segments=1, swatch=th["wainscot"])
    add_prism(b, offset_poly(BLD, 0.10), z0 + h - 0.16, z0 + h + 0.02, bevel=0.04, segments=1, swatch=th["trim"])
    zc = z0 + 1.38
    for t in (0.24, 0.68):
        (x, y), rot = face_pt(BLD[0], BLD[1], t, 0.03)
        add_grid_window(b, (x, y, zc), 1.34, 1.30, rot, th["frame"])
    (x, y), rot = face_pt(BLD[2], BLD[3], right_window_t, 0.03)
    add_grid_window(b, (x, y, zc), 1.26, 1.30, rot, th["frame"])
    (x, y), rot = face_pt(BLD[4], BLD[0], 0.50, 0.03)
    add_grid_window(b, (x, y, zc), 1.30, 1.30, rot, th["frame"])
    for t in (0.30, 0.72):
        (x, y), rot = face_pt(BLD[3], BLD[4], t, 0.03)
        add_grid_window(b, (x, y, zc), 1.20, 1.30, rot, th["frame"], cols=2)
    (x, y), rot = face_pt(BLD[1], BLD[2], 0.50, 0.04)
    add_cafe_door(b, (x, y, z0), rot, th)
    return rot


def add_hip_roof(b, poly, z, h, roof_sw, overhang=0.20, inset=0.85, cap_sw="plaza_cream"):
    """European dark slate hip roof (tapered frustum built from the exact footprint polygon)."""
    base = offset_poly(poly, overhang)
    top = offset_poly(poly, -inset)
    add_solid(b, [(x, y, z) for x, y in base], [(x, y, z + h) for x, y in top],
              bevel=0.08, segments=2, swatch=roof_sw)
    cap = offset_poly(poly, -inset + 0.14)
    add_prism(b, cap, z + h - 0.04, z + h + 0.10, bevel=0.05, segments=1, swatch=cap_sw)
    return z + h + 0.10


def add_mansard_roof(b, poly, z, h, roof_sw, th, overhang=0.18, inset=0.42):
    """Parisian mansard (steep slate slope + flat top) with glowing dormer windows."""
    base = offset_poly(poly, overhang)
    top = offset_poly(poly, -inset)
    add_solid(b, [(x, y, z) for x, y in base], [(x, y, z + h) for x, y in top],
              bevel=0.07, segments=2, swatch=roof_sw)
    cap = offset_poly(poly, -inset + 0.10)
    add_prism(b, cap, z + h - 0.04, z + h + 0.12, bevel=0.05, segments=1, swatch="plaza_cream")
    dormers = [(BLD[0], BLD[1], 0.26), (BLD[0], BLD[1], 0.70), (BLD[2], BLD[3], 0.52), (BLD[4], BLD[0], 0.50)]
    for a, b_, t in dormers:
        (x, y), rot = face_pt(a, b_, t, -0.06)
        b.add_rounded_box((0.72, 0.46, 0.62), loc=(x, y, z + 0.36), rot_deg=(0, 0, rot), bevel=0.05, swatch=th["wall"])
        (gx, gy), _ = face_pt(a, b_, t, 0.16)
        b.add_rounded_box((0.50, 0.08, 0.44), loc=(gx, gy, z + 0.34), rot_deg=(0, 0, rot), bevel=0.02,
                          swatch="window_glow", mat_index=1)
        b.add_rounded_box((0.84, 0.58, 0.12), loc=(x, y, z + 0.72), rot_deg=(0, 0, rot), bevel=0.04, swatch=roof_sw)
    return z + h + 0.12


def add_conservatory(b, x0, x1, y_wall, y_front, zf, zw, zfr, th):
    """Signature sloped glass conservatory: glowing lean-to glass roof + iron ribs + posts."""
    for i in range(4):
        px = x0 + (x1 - x0) * i / 3.0
        b.add_cylinder(0.06, 0.06, zfr - zf, segs=8, loc=(px, y_front, zf + (zfr - zf) * 0.5), swatch="iron_dark")
        b.add_sphere(0.085, loc=(px, y_front, zfr + 0.03), u_segs=6, v_segs=4, swatch="copper_warm")
    b.add_rounded_box((x1 - x0 + 0.18, 0.12, 0.14), loc=((x0 + x1) * 0.5, y_front, zfr), bevel=0.04, swatch="iron_dark")
    b.add_rounded_box((x1 - x0 + 0.18, 0.12, 0.14), loc=((x0 + x1) * 0.5, y_wall - 0.07, zw), bevel=0.04, swatch="iron_dark")
    lo = [(x0 - 0.06, y_wall - 0.02, zw - 0.07), (x1 + 0.06, y_wall - 0.02, zw - 0.07),
          (x1 + 0.06, y_front - 0.12, zfr - 0.07), (x0 - 0.06, y_front - 0.12, zfr - 0.07)]
    add_solid(b, lo, [(p[0], p[1], p[2] + 0.07) for p in lo], bevel=0.02, segments=1,
              swatch="window_glow", mat_index=1)
    for i in range(5):
        px = x0 - 0.06 + (x1 - x0 + 0.12) * i / 4.0
        b.add_capsule((px, y_wall - 0.02, zw + 0.02), (px, y_front - 0.12, zfr + 0.02), 0.04, 0.04, segs=6, swatch="iron_dark")
    for t in (0.34, 0.67):
        py = y_wall + (y_front - 0.12 - y_wall) * t
        pz = zw + (zfr - zw) * t
        b.add_capsule((x0 - 0.06, py, pz + 0.02), (x1 + 0.06, py, pz + 0.02), 0.03, 0.03, segs=6, swatch="iron_dark")
    # left end glazed wall
    side = [(x0 - 0.03, y_wall, zf + 0.55), (x0 - 0.03, y_front, zf + 0.55),
            (x0 - 0.03, y_front, zfr - 0.12), (x0 - 0.03, y_wall, zw - 0.12)]
    add_solid(b, side, [(p[0] + 0.06, p[1], p[2]) for p in side], bevel=0.02, segments=1,
              swatch="window_glow", mat_index=1)
    b.add_rounded_box((0.12, y_wall - y_front, 0.55), loc=(x0, (y_wall + y_front) * 0.5, zf + 0.28),
                      bevel=0.04, swatch=th["wainscot"])
    b.add_capsule((x0, y_front, zf + 0.55), (x0, y_wall, zf + 0.55), 0.035, 0.035, segs=6, swatch="iron_dark")
    b.add_capsule((x0, y_front, zfr - 0.12), (x0, y_wall, zw - 0.12), 0.035, 0.035, segs=6, swatch="iron_dark")
    # greenhouse greenery: potted blooms + hanging baskets under the front beam
    for px in (x0 + 0.28, x1 - 0.28):
        b.add_cylinder(0.20, 0.16, 0.26, segs=10, loc=(px, y_front + 0.30, zf + 0.13), bevel_caps=0.03, swatch="brick_warm")
        b.add_flower_tuft((px, y_front + 0.30, zf + 0.22), scale=1.15, flower_sw=th["flower"], num_blooms=4)
    for i in range(3):
        px = x0 + (x1 - x0) * (i + 0.5) / 3.0
        b.add_capsule((px, y_front, zfr - 0.06), (px, y_front, zfr - 0.30), 0.018, 0.018, segs=6, swatch="iron_dark")
        b.add_sphere((0.15, 0.15, 0.12), loc=(px, y_front, zfr - 0.38), u_segs=8, v_segs=6, swatch="copper_warm")
        b.add_sphere(0.09, loc=(px, y_front, zfr - 0.27), u_segs=6, v_segs=4, swatch=th["flower"])


def add_clock_tower(b, cx, cy, z0, r, h, th):
    """Octagonal retro clock corner tower with glowing clock faces, arched windows & spire."""
    d = r * math.cos(math.radians(22.5)) + 0.02
    b.add_cylinder(r + 0.07, r + 0.07, 0.30, segs=8, loc=(cx, cy, z0 + 0.15), rot_deg=(0, 0, 22.5),
                   bevel_caps=0.04, swatch=th["base"])
    b.add_cylinder(r, r, h, segs=8, loc=(cx, cy, z0 + h * 0.5), rot_deg=(0, 0, 22.5), bevel_caps=0.04, swatch=th["wall"])
    b.add_cylinder(r + 0.05, r + 0.05, 0.70, segs=8, loc=(cx, cy, z0 + 0.45), rot_deg=(0, 0, 22.5),
                   bevel_caps=0.03, swatch=th["wainscot"])
    b.add_cylinder(r + 0.11, r + 0.11, 0.18, segs=8, loc=(cx, cy, z0 + h - 0.09), rot_deg=(0, 0, 22.5),
                   bevel_caps=0.04, swatch=th["trim"])
    b.add_cylinder(r + 0.06, r + 0.06, 0.14, segs=8, loc=(cx, cy, z0 + 2.42), rot_deg=(0, 0, 22.5),
                   bevel_caps=0.03, swatch=th["trim"])
    zc = z0 + h - 0.80
    for ang in (-45.0, -90.0, 0.0):
        x, y = _polar(cx, cy, d, ang)
        b.add_cylinder(0.40, 0.40, 0.08, segs=18, loc=(x, y, zc), rot_deg=(90, 0, ang + 90.0),
                       bevel_caps=0.02, swatch="copper_warm")
        b.add_cylinder(0.33, 0.33, 0.11, segs=18, loc=(x, y, zc), rot_deg=(90, 0, ang + 90.0), swatch="plaza_cream")
        nx, ny = math.cos(math.radians(ang)), math.sin(math.radians(ang))
        hx, hy = x + nx * 0.07, y + ny * 0.07
        b.add_capsule((hx, hy, zc), (hx, hy, zc + 0.24), 0.032, 0.02, segs=6, swatch="iron_dark")
        b.add_capsule((hx, hy, zc), (hx - ny * 0.17, hy + nx * 0.17, zc + 0.05), 0.032, 0.02, segs=6, swatch="iron_dark")
        wx, wy = _polar(cx, cy, d, ang)
        b.add_arched_window((wx, wy, z0 + h - 1.95), width=0.52, height=0.72, rot_z_deg=ang + 90.0,
                            frame_sw=th["frame"])
    b.add_cylinder(r * 1.14, 0.10, 1.40, segs=8, loc=(cx, cy, z0 + h + 0.70), rot_deg=(0, 0, 22.5),
                   bevel_caps=0.03, swatch=th["roof"])
    b.add_sphere(0.15, loc=(cx, cy, z0 + h + 1.46), u_segs=8, v_segs=6, swatch="gold_bell")
    return z0 + h + 1.60


def add_upper_floor(b, z0, h, th, with_balcony=True):
    """Second story: Parisian shuttered windows + wrought-iron balcony + flowerboxes."""
    add_prism(b, BLD, z0, z0 + h, bevel=0.07, segments=2, swatch=th["wall"])
    add_prism(b, offset_poly(BLD, 0.10), z0 - 0.10, z0 + 0.06, bevel=0.04, segments=1, swatch=th["trim"])
    zc = z0 + h * 0.50
    for t in (0.18, 0.50, 0.82):
        (x, y), rot = face_pt(BLD[0], BLD[1], t, 0.03)
        b.add_arched_window((x, y, zc), width=0.62, height=0.92, rot_z_deg=rot, frame_sw=th["frame"],
                            has_shutters=True, shutter_sw=th["shutter"], has_flowerbox=True, flower_sw=th["flower"])
    for a, b_, t in ((BLD[2], BLD[3], 0.55), (BLD[4], BLD[0], 0.35), (BLD[4], BLD[0], 0.72),
                     (BLD[3], BLD[4], 0.28), (BLD[3], BLD[4], 0.72)):
        (x, y), rot = face_pt(a, b_, t, 0.03)
        b.add_arched_window((x, y, zc), width=0.62, height=0.92, rot_z_deg=rot, frame_sw=th["frame"],
                            has_shutters=True, shutter_sw=th["shutter"])
    (x, y), rot = face_pt(BLD[1], BLD[2], 0.50, 0.03)
    b.add_arched_window((x, y, zc), width=0.58, height=0.92, rot_z_deg=rot, frame_sw=th["frame"],
                        has_shutters=True, shutter_sw=th["shutter"])
    if with_balcony:
        bx0, bx1 = -2.05, 0.95
        b.add_rounded_box((bx1 - bx0, 0.50, 0.10), loc=((bx0 + bx1) * 0.5, -0.55 - 0.22, z0 - 0.02),
                          bevel=0.04, swatch=th["trim"])
        add_iron_rail(b, (bx0 + 0.05, -0.55 - 0.44, z0 + 0.03), (bx1 - 0.05, -0.55 - 0.44, z0 + 0.03), height=0.46)
        add_iron_rail(b, (bx0 + 0.05, -0.55 - 0.05, z0 + 0.03), (bx0 + 0.05, -0.55 - 0.44, z0 + 0.03), height=0.46)
        add_iron_rail(b, (bx1 - 0.05, -0.55 - 0.05, z0 + 0.03), (bx1 - 0.05, -0.55 - 0.44, z0 + 0.03), height=0.46)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR CORNER CAFE (6x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_cafe_lv1(var):
    b = Pack2Builder(f"B_CornerCafe_Lv1_{var}")
    th = THEMES[var]
    z0, zd = add_street_ground(b, th)
    h1 = 2.35

    add_cafe_body(b, z0, h1, th)
    top = add_hip_roof(b, BLD, z0 + h1, 0.95, th["roof"])
    b.add_chimney((1.15, 1.75, z0 + h1 + 0.45), width=0.50, height=1.20, brick_sw="brick_warm",
                  cap_sw="stone_warm", has_smoke_puff=True)

    add_bistro_set(b, (-0.45, -1.85, zd), th)
    add_chalkboard(b, (1.80, -2.20, zd), rot_z_deg=28.0)
    add_hedge_planter(b, (-1.60, -2.45, zd), 1.20, th)
    add_iron_rail(b, (-2.20, -2.80, zd), (0.95, -2.80, zd))
    add_iron_rail(b, (-2.20, -2.80, zd), (-2.20, -0.70, zd))
    add_iron_rail(b, (2.80, 0.70, zd), (2.80, 1.70, zd))

    (x, y), rot = face_pt(BLD[0], BLD[1], 0.93, 0.06)
    add_wall_lamp(b, (x, y, z0 + 1.98), rot, th)
    (x, y), rot = face_pt(BLD[2], BLD[3], 0.10, 0.02)
    add_cafe_sign(b, (x, y, z0 + 2.14), rot, th)
    (x, y), rot = face_pt(BLD[2], BLD[3], 0.92, 0.06)
    add_wall_lamp(b, (x, y, z0 + 1.98), rot, th)
    return b.build_object(ground_to_zero=True)


def build_cafe_lv2(var):
    b = Pack2Builder(f"B_CornerCafe_Lv2_{var}")
    th = THEMES[var]
    z0, zd = add_street_ground(b, th)
    h1 = 2.35

    add_cafe_body(b, z0, h1, th)
    top = add_hip_roof(b, BLD, z0 + h1, 0.98, th["roof"])
    b.add_chimney((1.15, 1.75, z0 + h1 + 0.45), width=0.52, height=1.25, brick_sw="brick_warm",
                  cap_sw="stone_warm", has_smoke_puff=True)

    add_conservatory(b, -2.25, -0.55, -0.55, -2.15, zd, z0 + 2.16, z0 + 1.72, th)
    b.add_striped_canopy((0.32, -0.60, z0 + 2.18), width=1.86, depth=0.86, stripes=7, sw_a=th["awning"], sw_b="plaza_cream")

    add_bistro_set(b, (-1.45, -1.30, zd), th, s=0.92)
    add_bistro_set(b, (-0.05, -1.95, zd), th)
    add_chalkboard(b, (1.85, -2.20, zd), rot_z_deg=28.0)
    add_iron_rail(b, (-0.45, -2.80, zd), (0.95, -2.80, zd))
    add_iron_rail(b, (2.80, 0.70, zd), (2.80, 1.70, zd))

    (x, y), rot = face_pt(BLD[0], BLD[1], 0.93, 0.06)
    add_wall_lamp(b, (x, y, z0 + 1.98), rot, th)
    (x, y), rot = face_pt(BLD[2], BLD[3], 0.10, 0.02)
    add_cafe_sign(b, (x, y, z0 + 2.14), rot, th)
    (x, y), rot = face_pt(BLD[2], BLD[3], 0.92, 0.06)
    add_wall_lamp(b, (x, y, z0 + 1.98), rot, th)
    return b.build_object(ground_to_zero=True)


def build_cafe_lv3(var):
    b = Pack2Builder(f"B_CornerCafe_Lv3_{var}")
    th = THEMES[var]
    z0, zd = add_street_ground(b, th)
    h1, h2 = 2.35, 1.50

    add_cafe_body(b, z0, h1, th)
    add_upper_floor(b, z0 + h1 + 0.04, h2, th, with_balcony=True)
    top = add_mansard_roof(b, BLD, z0 + h1 + h2 + 0.04, 1.15, th["roof"], th)
    b.add_chimney((-1.55, 1.75, top - 0.05), width=0.52, height=1.15, brick_sw="brick_warm",
                  cap_sw="stone_warm", has_smoke_puff=True)

    b.add_striped_canopy((0.32, -0.60, z0 + 2.18), width=1.86, depth=0.86, stripes=7, sw_a=th["awning"], sw_b="plaza_cream")
    add_bistro_set(b, (-1.45, -1.75, zd), th)
    add_bistro_set(b, (-0.05, -1.95, zd), th)
    add_chalkboard(b, (1.85, -2.20, zd), rot_z_deg=28.0)
    add_hedge_planter(b, (-1.60, -2.50, zd), 1.10, th)
    add_iron_rail(b, (-2.20, -2.80, zd), (0.95, -2.80, zd))
    add_iron_rail(b, (-2.20, -2.80, zd), (-2.20, -0.70, zd))
    add_iron_rail(b, (2.80, 0.70, zd), (2.80, 1.70, zd))

    (x, y), rot = face_pt(BLD[0], BLD[1], 0.93, 0.06)
    add_wall_lamp(b, (x, y, z0 + 1.98), rot, th)
    (x, y), rot = face_pt(BLD[2], BLD[3], 0.10, 0.02)
    add_cafe_sign(b, (x, y, z0 + 2.14), rot, th)
    (x, y), rot = face_pt(BLD[2], BLD[3], 0.92, 0.06)
    add_wall_lamp(b, (x, y, z0 + 1.98), rot, th)
    return b.build_object(ground_to_zero=True)


def build_cafe_lv4(var):
    b = Pack2Builder(f"B_CornerCafe_Lv4_{var}")
    th = THEMES[var]
    z0, zd = add_street_ground(b, th)
    h1, h2 = 2.35, 1.50

    add_cafe_body(b, z0, h1, th, right_window_t=0.62)
    add_upper_floor(b, z0 + h1 + 0.04, h2, th, with_balcony=True)
    top = add_mansard_roof(b, BLD, z0 + h1 + h2 + 0.04, 1.15, th["roof"], th)
    b.add_chimney((-1.55, 1.75, top - 0.05), width=0.52, height=1.15, brick_sw="brick_warm",
                  cap_sw="stone_warm", has_smoke_puff=True)

    # Octagonal retro clock tower rising out of the chamfered corner
    tx, ty = 1.58, 0.08
    add_clock_tower(b, tx, ty, z0, 0.80, 5.05, th)
    (x, y), rot = face_pt((tx - 0.6, ty - 0.6), (tx + 0.6, ty + 0.6), 0.50, 0.76)
    add_cafe_door(b, (x, y, z0), rot, th, w=1.00, step_w=0.90, step_d=0.50)

    add_conservatory(b, -2.25, -0.55, -0.55, -2.15, zd, z0 + 2.16, z0 + 1.72, th)
    b.add_striped_canopy((0.32, -0.60, z0 + 2.18), width=1.86, depth=0.86, stripes=7, sw_a=th["awning"], sw_b="plaza_cream")

    add_bistro_set(b, (-1.45, -1.30, zd), th, s=0.92)
    add_bistro_set(b, (-0.05, -1.95, zd), th)
    add_chalkboard(b, (1.80, -2.35, zd), rot_z_deg=28.0)
    add_iron_rail(b, (-0.45, -2.80, zd), (0.95, -2.80, zd))
    add_iron_rail(b, (2.80, 0.70, zd), (2.80, 1.70, zd))

    add_light_string(b, (-2.25, -2.15, z0 + 1.80), (-0.55, -2.15, z0 + 1.80), 5, sag=0.16, glow_idx=1)
    add_light_string(b, (-0.55, -2.15, z0 + 1.80), (2.10, -0.55, z0 + 2.30), 7, sag=0.30, glow_idx=2)
    add_light_string(b, (2.25, 0.45, z0 + 2.30), (2.80, 1.70, z0 + 2.30), 4, sag=0.14, glow_idx=1)

    (x, y), rot = face_pt(BLD[0], BLD[1], 0.93, 0.06)
    add_wall_lamp(b, (x, y, z0 + 1.98), rot, th)
    (x, y), rot = face_pt(BLD[2], BLD[3], 0.10, 0.02)
    add_cafe_sign(b, (x, y, z0 + 2.14), rot, th)
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Pilot 2: Building 16 B_CornerCafe Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_cafe_lv1, 2: build_cafe_lv2, 3: build_cafe_lv3, 4: build_cafe_lv4}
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

    print(f"[Audit] All 16 B_CornerCafe verified <= 6x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_CornerCafe.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_CornerCafe_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.50 if lv <= 2 else -2.56,
        dist_fn=lambda lv: 12.2 + (lv - 1) * 0.95,
        tz_fn=lambda lv: 1.75 + (lv - 1) * 0.45,
    )
    print(f"[Done] 16 B_CornerCafe Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
