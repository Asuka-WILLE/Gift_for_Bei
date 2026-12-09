"""
Art_Pack2 Batch 1 Building 3 — B_StrawberryOrchard Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

REFACTORED ARCHITECTURE — Arched Glass Berry Greenhouse & Tiered Berry Patch.
Zero white cottage + giant rooftop strawberry.

Specs:
  - Footprint: Fixed 8.0m x 8.0m (4x4 primary 2m grid cells; geometry strictly centered <= 7.96m x 7.96m)
  - Scale: Calibrated for 1.0m Tuanzi Farmers/Gardeners (greenhouse arch door ~1.45m)
  - Signature silhouette (fully readable with every roof prop removed):
      * Fertile warm-soil planting field + grass orchard base, half-enclosed by a low white fence
      * LARGE ARCHED GLASS GREENHOUSE: white/mint curved ribs wrapping a wide glowing glass vault
        with an open arched double door showing berry rows inside
      * 3~4 rows of raised soil ridges / wooden troughs packed with leafy clumps, plump red
        strawberries and white blossoms
      * Small corner wooden sorting shed (mono-pitch roof) with berry crates, baskets, buckets
        and a watering can — NO giant fake strawberry anywhere
  - Progression:
      Lv1: Medium arched glass greenhouse + 2 open berry rows + simple sorting table & crates
      Lv2: Lengthened greenhouse + wooden sorting shed + 3 raised troughs + fence + water barrel
      Lv3: Twin side-by-side greenhouses with a connecting corridor + roof vents + tiered berry
           racks + berry cart + sorting shed
      Lv4: Central tall glass dome atrium + symmetric long glass wings + tiered berry garden +
           sorting shed + warm plant-grow light posts
  - Variants A / B / C / D:
      A: Classic white-rib greenhouse + crimson berries + red-roofed shed
      B: Cream-pink sakura berry greenhouse
      C: Mint glass conservatory + golden & red berries
      D: Sky-blue arched sun greenhouse

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_strawberry_orchard.py
"""
import os
import sys
import math
import bpy
import bmesh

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
    "A": {"rib": "white_clean", "berry": "rose_red",    "berry2": "rose_red",     "leaf": "clover_green",
          "shed_wall": "wood_light", "shed_roof": "mushroom_red", "trim": "wood_mid",
          "accent": "awning_red"},
    "B": {"rib": "sakura_pink", "berry": "sakura_deep", "berry2": "rose_red",     "leaf": "clover_green",
          "shed_wall": "wood_light", "shed_roof": "roof_peach",   "trim": "wood_mid",
          "accent": "sakura_deep"},
    "C": {"rib": "candy_mint",  "berry": "rose_red",    "berry2": "tulip_yellow", "leaf": "sprout_green",
          "shed_wall": "wood_light", "shed_roof": "roof_sage",    "trim": "wood_dark",
          "accent": "candy_mint"},
    "D": {"rib": "sky_pastel",  "berry": "rose_red",    "berry2": "rose_red",     "leaf": "clover_green",
          "shed_wall": "wood_light", "shed_roof": "roof_slate",   "trim": "wood_dark",
          "accent": "sky_pastel"},
}

ZG = 0.22


# ---------------------------------------------------------------------------
# LOW-LEVEL SHAPE HELPERS
# ---------------------------------------------------------------------------
def add_wedge(b, size, loc, swatch, bevel=0.03, rot_z_deg=0.0, mat_index=0):
    """Right-triangle prism: near-zero height at local -Y, full height at local +Y."""
    sx, sy, sz = size
    verts = b.add_rounded_box((sx, sy, sz), loc=(0.0, 0.0, 0.0), bevel=bevel,
                              swatch=swatch, mat_index=mat_index)
    for v in verts:
        t = max(0.07, min(1.0, (v.co.y + sy * 0.5) / sy))
        v.co.z = (v.co.z + sz * 0.5) * t
    b._transform_verts(verts, loc=loc, rot_deg=(0.0, 0.0, rot_z_deg))
    return verts


def add_sloped_slab(b, x0, x1, ya, za, yb, zb, thick, swatch, bevel=0.05, extend=0.0):
    w = x1 - x0
    cx = (x0 + x1) * 0.5
    dy, dz = yb - ya, zb - za
    L = math.hypot(dy, dz)
    ang = math.degrees(math.atan2(dz, dy))
    if extend:
        ux, uz = dy / L, dz / L
        ya -= ux * extend
        za -= uz * extend
        yb += ux * extend
        zb += uz * extend
        L += 2.0 * extend
    b.add_rounded_box((w, L, thick), loc=(cx, (ya + yb) * 0.5, (za + zb) * 0.5), rot_deg=(ang, 0, 0),
                      bevel=bevel, swatch=swatch)


def add_arch_shell(b, cx, cy, z_base, half_w, length, rise, thick, swatch, mat_index=0, segs=16, y_segs=1):
    """Half-ellipse arch shell with real thickness (the glass greenhouse vault)."""
    rings = []
    for j in range(y_segs + 1):
        yy = cy - length * 0.5 + length * j / y_segs
        outer, inner = [], []
        for i in range(segs + 1):
            a = math.pi * i / segs
            outer.append(b.bm.verts.new((cx + half_w * math.cos(a), yy, z_base + rise * math.sin(a))))
            inner.append(b.bm.verts.new((cx + (half_w - thick) * math.cos(a), yy,
                                         z_base + max(0.0, rise - thick) * math.sin(a))))
        rings.append((outer, inner))
    faces = []
    for j in range(y_segs):
        o0, i0 = rings[j]
        o1, i1 = rings[j + 1]
        for i in range(segs):
            faces.append(b.bm.faces.new((o0[i], o0[i + 1], o1[i + 1], o1[i])))
            faces.append(b.bm.faces.new((i0[i + 1], i0[i], i1[i], i1[i + 1])))
        for idx in (0, segs):
            faces.append(b.bm.faces.new((o0[idx], o1[idx], i1[idx], i0[idx])))
    for (o, inn), flip in ((rings[0], False), (rings[-1], True)):
        for i in range(segs):
            quad = (o[i], inn[i], inn[i + 1], o[i + 1])
            faces.append(b.bm.faces.new(quad if not flip else tuple(reversed(quad))))
    bmesh.ops.recalc_face_normals(b.bm, faces=faces)
    b._finish_faces(faces, swatch, mat_index=mat_index)


def add_arch_plate(b, cx, y, z_base, half_w, rise, thick, swatch, mat_index=0, segs=16):
    """Filled half-ellipse slab (greenhouse end wall / door surround)."""
    front, back = [], []
    for i in range(segs + 1):
        a = math.pi * i / segs
        px, pz = cx + half_w * math.cos(a), z_base + rise * math.sin(a)
        front.append(b.bm.verts.new((px, y - thick * 0.5, pz)))
        back.append(b.bm.verts.new((px, y + thick * 0.5, pz)))
    faces = [b.bm.faces.new(front), b.bm.faces.new(list(reversed(back)))]
    for i in range(segs):
        faces.append(b.bm.faces.new((front[i], back[i], back[i + 1], front[i + 1])))
    faces.append(b.bm.faces.new((front[0], front[segs], back[segs], back[0])))
    bmesh.ops.recalc_face_normals(b.bm, faces=faces)
    b._finish_faces(faces, swatch, mat_index=mat_index)


# ---------------------------------------------------------------------------
# GROUND: SOIL FIELD + GRASS ORCHARD
# ---------------------------------------------------------------------------
def add_orchard_ground(b, th, w=7.84, d=7.84):
    b.add_rounded_box((w, d, 0.14), loc=(0, 0, 0.07), bevel=0.05, swatch="grass_bright")
    b.add_rounded_box((w - 0.30, d - 0.30, 0.10), loc=(0, 0, 0.17), bevel=0.04, swatch="grass_bright")
    return ZG


def add_soil_field(b, x0, x1, y0, y1, z, sw="soil_warm", rows=0, row_sw="soil_warm"):
    w, d = x1 - x0, y1 - y0
    b.add_rounded_box((w, d, 0.08), loc=((x0 + x1) * 0.5, (y0 + y1) * 0.5, z + 0.02), bevel=0.04, swatch=sw)
    return z + 0.06


# ---------------------------------------------------------------------------
# STRAWBERRY PLANTS
# ---------------------------------------------------------------------------
def add_berry(b, loc, s=1.0, sw="rose_red"):
    """Plump visible strawberry: pointed tip down, leafy green calyx on top."""
    x, y, z = loc
    prof = [(0.0, 0.0), (0.05 * s, 0.02 * s), (0.115 * s, 0.11 * s), (0.12 * s, 0.19 * s),
            (0.06 * s, 0.25 * s), (0.0, 0.26 * s)]
    b.add_lathe(prof, segs=7, loc=(x, y, z), swatch=sw)
    b.add_sphere((0.085 * s, 0.085 * s, 0.035 * s), loc=(x, y, z + 0.255 * s), u_segs=6, v_segs=3,
                 swatch="sprout_green")


def add_berry_clump(b, loc, s=1.0, berry_sw="rose_red", leaf_sw="clover_green", n_berries=2, flowers=2):
    """Leafy strawberry clump loaded with berries and white blossoms."""
    x, y, z = loc
    b.add_sphere((0.27 * s, 0.25 * s, 0.17 * s), loc=(x, y, z + 0.13 * s), u_segs=8, v_segs=5, swatch=leaf_sw)
    b.add_sphere((0.18 * s, 0.17 * s, 0.13 * s), loc=(x + 0.05 * s, y - 0.04 * s, z + 0.25 * s),
                 u_segs=6, v_segs=4, swatch="sprout_green")
    for k in range(n_berries):
        a = 2.0 * math.pi * k / n_berries + x * 1.9 + y * 1.3
        bx = x + math.cos(a) * 0.27 * s
        by = y + math.sin(a) * 0.25 * s
        add_berry(b, (bx, by, z + 0.02 * s), 0.92 * s, berry_sw)
    for k in range(flowers):
        a = 2.0 * math.pi * k / max(1, flowers) + x * 2.3 + y * 0.7 + 1.1
        fx = x + math.cos(a) * 0.15 * s
        fy = y + math.sin(a) * 0.14 * s
        b.add_sphere(0.06 * s, loc=(fx, fy, z + 0.33 * s), u_segs=6, v_segs=4, swatch="white_clean")
        b.add_sphere(0.032 * s, loc=(fx, fy, z + 0.38 * s), u_segs=6, v_segs=3, swatch="tulip_yellow")


def add_berry_bed(b, th, x0, x1, y, z_base, height=0.28, width=0.66, clumps=6, wooden=True,
                  berries=2, berry_sw=None, flowers=2):
    """Raised strawberry bed: wooden trough or tilled soil ridge packed with fruiting clumps."""
    cx = (x0 + x1) * 0.5
    L = x1 - x0
    berry_sw = berry_sw or th["berry"]
    if wooden:
        b.add_rounded_box((L, width, height), loc=(cx, y, z_base + height * 0.5), bevel=0.06, swatch="wood_light")
        b.add_rounded_box((L + 0.06, width + 0.06, 0.07), loc=(cx, y, z_base + height - 0.04), bevel=0.03,
                          segments=1, swatch="wood_mid")
        top = z_base + height + 0.01
    else:
        b.add_rounded_box((L, width, height), loc=(cx, y, z_base + height * 0.5), bevel=0.11, swatch="soil_warm")
        top = z_base + height * 0.85
    b.add_rounded_box((L - 0.12, width - 0.14, 0.08), loc=(cx, y, top), bevel=0.03, segments=1, swatch="soil_warm")
    for i in range(clumps):
        px = x0 + 0.30 + (L - 0.60) * i / max(1, clumps - 1)
        sw = berry_sw if i % 3 != 2 else th["berry2"]
        add_berry_clump(b, (px, y, top + 0.02), s=1.0, berry_sw=sw, leaf_sw=th["leaf"], n_berries=berries,
                        flowers=flowers)


def add_tiered_rack(b, th, x0, x1, y_front, z_base, tiers=3, tier_h=0.34, tier_d=0.70, clumps=5):
    """Stadium-style stepped strawberry rack."""
    for i in range(tiers):
        yy = y_front + i * tier_d
        zz = z_base + i * tier_h
        for px in (x0 + 0.18, x1 - 0.18):
            b.add_capsule((px, yy, z_base), (px, yy, zz + 0.06), 0.065, 0.065, segs=6, swatch="wood_mid")
        add_berry_bed(b, th, x0, x1, yy, zz, height=0.26, width=tier_d - 0.14, clumps=clumps,
                      berries=2, berry_sw=th["berry"] if i % 2 == 0 else th["berry2"])


# ---------------------------------------------------------------------------
# ARCHED GLASS GREENHOUSE
# ---------------------------------------------------------------------------
def add_greenhouse(b, th, cx, cy, z_base, half_w, length, rise, ribs=6, knee=0.34, door=True,
                   vents=False, berry_rows=2):
    """Wide arched glass greenhouse: white ribs, glowing glass vault, open arched double door."""
    b.add_rounded_box((half_w * 2.0 + 0.12, length + 0.12, knee), loc=(cx, cy, z_base + knee * 0.5),
                      bevel=0.06, swatch=th["rib"])
    za = z_base + knee - 0.03
    add_arch_shell(b, cx, cy, za, half_w, length, rise, 0.11, "window_glow", mat_index=1, segs=16)
    add_arch_plate(b, cx, cy + length * 0.5 - 0.04, za, half_w - 0.05, rise - 0.05, 0.09, "window_glow",
                   mat_index=1)
    for i in range(ribs):
        yy = cy - length * 0.5 + length * i / (ribs - 1)
        pts = []
        for k in range(11):
            a = math.pi * k / 10.0
            pts.append((cx + (half_w + 0.05) * math.cos(a), yy, za + (rise + 0.05) * math.sin(a)))
        b.add_curved_tube(pts, 0.07, segs=6, swatch=th["rib"])
    b.add_capsule((cx, cy - length * 0.5 - 0.06, za + rise + 0.07),
                  (cx, cy + length * 0.5 + 0.06, za + rise + 0.07), 0.08, 0.08, segs=8, swatch=th["rib"])
    for s in (-1.0, 1.0):
        b.add_capsule((cx + s * (half_w + 0.04), cy - length * 0.5, za + 0.06),
                      (cx + s * (half_w + 0.04), cy + length * 0.5, za + 0.06), 0.075, 0.075, segs=8,
                      swatch=th["rib"])
    if vents:
        for vy in (cy - length * 0.25, cy + length * 0.25):
            b.add_rounded_box((half_w * 0.70, 0.62, 0.10), loc=(cx, vy, za + rise + 0.16),
                              rot_deg=(0, 0, 0), bevel=0.03, swatch=th["rib"])
            b.add_rounded_box((half_w * 0.56, 0.48, 0.08), loc=(cx, vy, za + rise + 0.22), bevel=0.02,
                              swatch="window_glow", mat_index=1)
    # Indoor strawberry rows glimpsed through the open door
    for r in range(berry_rows):
        yy = cy - length * 0.5 + 0.55 + r * 0.72
        if yy > cy + length * 0.5 - 0.4:
            break
        add_berry_bed(b, th, cx - half_w + 0.30, cx + half_w - 0.30, yy, z_base + 0.04, height=0.22,
                      width=0.52, clumps=max(2, int(half_w * 1.2)), wooden=False, berries=2, flowers=0)
    if door:
        fy = cy - length * 0.5 - 0.04
        dw = half_w * 0.92
        dh = min(rise * 0.80, 1.42)
        rect_h = dh - dw * 0.5
        b.add_rounded_box((dw + 0.22, 0.16, rect_h + 0.10), loc=(cx, fy, za + rect_h * 0.5 + 0.03),
                          bevel=0.04, swatch=th["rib"])
        b.add_cylinder(dw * 0.5 + 0.11, dw * 0.5 + 0.11, 0.16, segs=18, loc=(cx, fy, za + rect_h),
                       rot_deg=(90, 0, 0), bevel_caps=0.03, swatch=th["rib"])
        # Fairy-glow garland around the greenhouse entrance arch
        for k in range(1, 10):
            a = math.pi * k / 10.0
            b.add_sphere(0.078, loc=(cx + (half_w + 0.10) * math.cos(a), fy - 0.02,
                                     za + (rise + 0.10) * math.sin(a)),
                         u_segs=8, v_segs=6, swatch="fairy_glow", mat_index=2)
        for s in (-1.0, 1.0):
            phi = math.radians(72.0)
            dx, dy = -s * math.cos(phi), -math.sin(phi)
            hx = cx + s * dw * 0.5
            lcx, lcy = hx + dx * dw * 0.22, fy + dy * dw * 0.22
            rz = math.degrees(math.atan2(dy, dx))
            b.add_rounded_box((dw * 0.44, 0.09, dh), loc=(lcx, lcy, za + dh * 0.5), rot_deg=(0, 0, rz),
                              bevel=0.03, swatch=th["trim"])
            b.add_rounded_box((dw * 0.32, 0.12, dh * 0.78), loc=(lcx, lcy, za + dh * 0.5), rot_deg=(0, 0, rz),
                              bevel=0.02, swatch="window_glow", mat_index=1)
    return za + rise


# ---------------------------------------------------------------------------
# FARM PROPS
# ---------------------------------------------------------------------------
def add_berry_crate(b, loc, s=1.0, sw="wood_light", berry_sw="rose_red", rot_z=0.0):
    x, y, z = loc
    b.add_rounded_box((0.64 * s, 0.46 * s, 0.26 * s), loc=(x, y, z + 0.13 * s), rot_deg=(0, 0, rot_z),
                      bevel=0.04, swatch=sw)
    b.add_rounded_box((0.68 * s, 0.50 * s, 0.06 * s), loc=(x, y, z + 0.24 * s), rot_deg=(0, 0, rot_z),
                      bevel=0.02, segments=1, swatch="wood_mid")
    for i in range(3):
        for j in range(2):
            b.add_sphere((0.11 * s, 0.11 * s, 0.10 * s),
                         loc=(x + (i - 1) * 0.19 * s, y + (j - 0.5) * 0.19 * s, z + 0.29 * s),
                         u_segs=6, v_segs=4, swatch=berry_sw)


def add_basket(b, loc, s=1.0, sw="straw_hat", berry_sw="rose_red"):
    x, y, z = loc
    prof = [(0.0, 0.0), (0.17 * s, 0.0), (0.27 * s, 0.22 * s), (0.29 * s, 0.31 * s), (0.0, 0.31 * s)]
    b.add_lathe(prof, segs=14, loc=(x, y, z), swatch=sw)
    b.add_torus(0.29 * s, 0.036 * s, major_segs=14, minor_segs=6, loc=(x, y, z + 0.31 * s), swatch="wood_mid")
    for i in range(4):
        a = 2.0 * math.pi * i / 4.0 + 0.6
        b.add_sphere(0.11 * s, loc=(x + math.cos(a) * 0.13 * s, y + math.sin(a) * 0.13 * s, z + 0.33 * s),
                     u_segs=6, v_segs=4, swatch=berry_sw)
    b.add_sphere(0.11 * s, loc=(x, y, z + 0.38 * s), u_segs=6, v_segs=4, swatch=berry_sw)
    b.add_bezier_tube((x - 0.29 * s, y, z + 0.31 * s), (x, y, z + 0.66 * s), (x + 0.29 * s, y, z + 0.31 * s),
                      0.03 * s, 0.03 * s, steps=6, segs=6, swatch="wood_mid")


def add_watering_can(b, loc, s=1.0, sw="sky_pastel"):
    x, y, z = loc
    b.add_cylinder(0.19 * s, 0.17 * s, 0.32 * s, segs=12, loc=(x, y, z + 0.16 * s), bevel_caps=0.03, swatch=sw)
    b.add_capsule((x + 0.15 * s, y, z + 0.12 * s), (x + 0.44 * s, y, z + 0.36 * s), 0.036 * s, 0.03 * s, segs=6,
                  swatch=sw)
    b.add_sphere((0.07 * s, 0.07 * s, 0.035 * s), loc=(x + 0.46 * s, y, z + 0.38 * s), u_segs=8, v_segs=6,
                 swatch=sw)
    b.add_bezier_tube((x - 0.10 * s, y, z + 0.32 * s), (x - 0.32 * s, y, z + 0.36 * s),
                      (x - 0.17 * s, y, z + 0.06 * s), 0.028 * s, 0.028 * s, steps=6, segs=6, swatch=sw)


def add_water_barrel(b, loc, s=1.0):
    x, y, z = loc
    prof = [(0.0, 0.0), (0.30 * s, 0.0), (0.38 * s, 0.40 * s), (0.30 * s, 0.80 * s), (0.0, 0.80 * s)]
    b.add_lathe(prof, segs=14, loc=(x, y, z), swatch="wood_mid")
    for hz in (0.20 * s, 0.60 * s):
        b.add_torus(0.36 * s, 0.03 * s, major_segs=14, minor_segs=6, loc=(x, y, z + hz), swatch="iron_dark")
    b.add_cylinder(0.27 * s, 0.27 * s, 0.05 * s, segs=12, loc=(x, y, z + 0.79 * s), bevel_caps=0.015,
                   swatch="water_clear")


def add_berry_cart(b, loc, s=1.0, rot_z=0.0, berry_sw="rose_red"):
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    b.add_rounded_box((0.98 * s, 0.60 * s, 0.14 * s), loc=wpos((0, 0, 0.38 * s)), rot_deg=(0, 0, rot_z),
                      bevel=0.035, swatch="wood_light")
    for sy in (-1.0, 1.0):
        b.add_rounded_box((0.98 * s, 0.06 * s, 0.22 * s), loc=wpos((0, sy * 0.28 * s, 0.50 * s)),
                          rot_deg=(0, 0, rot_z), bevel=0.02, segments=1, swatch="wood_mid")
        b.add_cylinder(0.21 * s, 0.21 * s, 0.08 * s, segs=14, loc=wpos((-0.18 * s, sy * 0.35 * s, 0.21 * s)),
                       rot_deg=(90, 0, rot_z), bevel_caps=0.02, swatch="iron_dark")
        b.add_capsule(wpos((0.44 * s, sy * 0.24 * s, 0.42 * s)), wpos((1.00 * s, sy * 0.24 * s, 0.64 * s)),
                      0.036 * s, 0.036 * s, segs=6, swatch="wood_dark")
    for i in range(2):
        add_berry_crate(b, wpos(((i - 0.5) * 0.46 * s, 0, 0.45 * s)), s=0.62 * s, berry_sw=berry_sw,
                        rot_z=rot_z)


def add_sorting_table(b, loc, s=1.0, rot_z=0.0, berry_sw="rose_red"):
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    b.add_rounded_box((1.35 * s, 0.62 * s, 0.10 * s), loc=wpos((0, 0, 0.58 * s)), rot_deg=(0, 0, rot_z),
                      bevel=0.035, swatch="wood_light")
    for sx in (-0.58, 0.58):
        for sy in (-0.24, 0.24):
            b.add_capsule(wpos((sx * s, sy * s, 0.0)), wpos((sx * s, sy * s, 0.55 * s)), 0.055 * s, 0.05 * s,
                          segs=8, swatch="wood_mid")
    add_berry_crate(b, wpos((-0.30 * s, 0, 0.63 * s)), s=0.66 * s, berry_sw=berry_sw, rot_z=rot_z)
    add_basket(b, wpos((0.36 * s, 0, 0.63 * s)), s=0.62 * s, berry_sw=berry_sw)


def add_sorting_shed(b, th, loc, w=1.85, d=1.50, h=1.48, rise=0.40):
    """Compact wooden fruit-sorting shed with a mono-pitch roof and a berry counter."""
    x, y, z = loc
    b.add_rounded_box((w, d, h), loc=(x, y, z + h * 0.5), bevel=0.09, swatch=th["shed_wall"])
    b.add_rounded_box((w + 0.12, d + 0.12, 0.24), loc=(x, y, z + 0.12), bevel=0.06, swatch="stone_mid")
    for i in range(1, 4):
        b.add_rounded_box((w + 0.05, d + 0.05, 0.06), loc=(x, y, z + 0.28 + (h - 0.34) * i / 4.0),
                          bevel=0.02, segments=1, swatch="wood_mid")
    for gx in (x - w * 0.5 + 0.13, x + w * 0.5 - 0.13):
        add_wedge(b, (0.26, d, rise), (gx, y, z + h - 0.02), th["shed_wall"], bevel=0.03)
    add_sloped_slab(b, x - w * 0.5 - 0.20, x + w * 0.5 + 0.20, y - d * 0.5 - 0.22, z + h - 0.04,
                    y + d * 0.5 + 0.18, z + h + rise, 0.15, th["shed_roof"], bevel=0.05)
    fy = y - d * 0.5
    b.add_arched_door((x - w * 0.24, fy - 0.02, z + 0.02), width=0.76, height=1.16, frame_sw=th["trim"],
                      panel_sw="wood_dark", step_sw=None, has_window=False)
    b.add_rounded_box((w * 0.46, 0.32, 0.10), loc=(x + w * 0.22, fy - 0.17, z + 0.70), bevel=0.03,
                      swatch=th["trim"])
    add_berry_crate(b, (x + w * 0.22, fy - 0.17, z + 0.75), s=0.58, berry_sw=th["berry"])
    b.add_hanging_lantern((x + w * 0.22, fy - 0.30, z + h + 0.02), chain_len=0.14, scale=0.85, glow_idx=1)
    return z + h + rise


def add_grow_light(b, loc, h=1.85, glow_idx=1):
    """Warm plant-grow light post."""
    x, y, z = loc
    b.add_cylinder(0.16, 0.14, 0.14, segs=10, loc=(x, y, z + 0.07), bevel_caps=0.03, swatch="stone_mid")
    b.add_capsule((x, y, z + 0.12), (x, y, z + h), 0.06, 0.05, segs=8, swatch="wood_mid")
    b.add_bezier_tube((x, y, z + h), (x, y - 0.30, z + h + 0.24), (x, y - 0.52, z + h + 0.02), 0.035, 0.03,
                      steps=6, segs=8, swatch="iron_dark")
    b.add_cylinder(0.17, 0.06, 0.14, segs=10, loc=(x, y - 0.52, z + h - 0.02), bevel_caps=0.02,
                   swatch="iron_dark")
    b.add_cylinder(0.10, 0.12, 0.14, segs=10, loc=(x, y - 0.52, z + h - 0.16), bevel_caps=0.02,
                   swatch="window_glow", mat_index=glow_idx)


def add_orchard_fence(b, zg, front_x1=-0.90):
    """Low white picket fence half-enclosing the orchard plot."""
    b.add_picket_fence((-3.84, -3.72, zg), (-3.84, 3.72, zg), height=0.56, spacing=0.62,
                       swatch="white_clean", rail_sw="white_clean")
    b.add_picket_fence((3.84, -3.72, zg), (3.84, 3.72, zg), height=0.56, spacing=0.62,
                       swatch="white_clean", rail_sw="white_clean")
    b.add_picket_fence((-3.84, -3.72, zg), (front_x1, -3.72, zg), height=0.56, spacing=0.62,
                       swatch="white_clean", rail_sw="white_clean")


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS — B_StrawberryOrchard (8x8m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_orchard_lv1(var):
    b = Pack2Builder(f"B_StrawberryOrchard_Lv1_{var}")
    th = THEMES[var]
    zg = add_orchard_ground(b, th)
    zs = add_soil_field(b, -3.55, 3.55, -3.45, 3.55, zg)

    add_greenhouse(b, th, -0.90, 1.45, zg, half_w=1.85, length=3.90, rise=1.80, ribs=6, berry_rows=2)

    add_sorting_table(b, (2.75, 2.45, zg), s=0.95, rot_z=-6.0, berry_sw=th["berry"])
    add_berry_crate(b, (3.05, 1.30, zg), s=0.95, berry_sw=th["berry"], rot_z=10.0)
    add_berry_crate(b, (2.35, 1.20, zg), s=0.88, berry_sw=th["berry2"], rot_z=-12.0)
    add_basket(b, (1.65, 0.75, zg), s=0.95, berry_sw=th["berry"])

    add_berry_bed(b, th, -3.35, 3.35, -1.45, zs, height=0.26, width=0.70, clumps=8, wooden=False, berries=2)
    add_berry_bed(b, th, -3.35, 3.35, -2.55, zs, height=0.26, width=0.70, clumps=8, wooden=False, berries=3)

    add_watering_can(b, (1.35, -0.45, zg), s=0.95, sw="sky_pastel")
    add_orchard_fence(b, zg, front_x1=-0.60)
    add_grow_light(b, (-3.40, -0.45, zg), h=1.55, glow_idx=2)

    return b.build_object(ground_to_zero=True)


def build_orchard_lv2(var):
    b = Pack2Builder(f"B_StrawberryOrchard_Lv2_{var}")
    th = THEMES[var]
    zg = add_orchard_ground(b, th)
    zs = add_soil_field(b, -3.60, 3.60, -3.50, 3.60, zg)

    add_greenhouse(b, th, -0.85, 1.45, zg, half_w=2.00, length=4.40, rise=1.95, ribs=7, berry_rows=3)

    add_sorting_shed(b, th, (2.85, 2.60, zg), w=1.70, d=1.35, h=1.42, rise=0.36)
    add_berry_crate(b, (2.60, 1.30, zg), s=0.98, berry_sw=th["berry"], rot_z=8.0)
    add_berry_crate(b, (3.28, 1.20, zg), s=0.92, berry_sw=th["berry2"], rot_z=-14.0)
    add_basket(b, (1.85, 0.65, zg), s=1.0, berry_sw=th["berry"])
    add_water_barrel(b, (3.38, 0.45, zg), s=0.85)

    add_berry_bed(b, th, -3.40, 3.40, -1.05, zs, height=0.30, width=0.62, clumps=8, wooden=True, berries=2)
    add_berry_bed(b, th, -3.40, 3.40, -1.95, zs, height=0.30, width=0.62, clumps=8, wooden=True, berries=2)
    add_berry_bed(b, th, -3.40, 3.40, -2.85, zs, height=0.30, width=0.62, clumps=8, wooden=True, berries=3)

    add_watering_can(b, (1.20, -0.20, zg), s=0.95, sw="sky_pastel")
    add_orchard_fence(b, zg, front_x1=-0.30)
    add_grow_light(b, (-3.42, -0.35, zg), h=1.65, glow_idx=2)

    return b.build_object(ground_to_zero=True)


def build_orchard_lv3(var):
    b = Pack2Builder(f"B_StrawberryOrchard_Lv3_{var}")
    th = THEMES[var]
    zg = add_orchard_ground(b, th)
    zs = add_soil_field(b, -3.62, 3.62, -3.55, 3.62, zg)

    # Twin side-by-side greenhouses with a connecting glass corridor
    add_greenhouse(b, th, -1.80, 1.45, zg, half_w=1.34, length=4.20, rise=1.58, ribs=6, berry_rows=3,
                   vents=True)
    add_greenhouse(b, th, 1.00, 1.45, zg, half_w=1.16, length=4.20, rise=1.36, ribs=6, berry_rows=3,
                   door=True)
    add_arch_shell(b, -0.38, 1.45, zg + 0.30, 0.42, 1.30, 0.72, 0.09, "window_glow", mat_index=1, segs=10)
    b.add_rounded_box((0.90, 1.34, 0.30), loc=(-0.38, 1.45, zg + 0.15), bevel=0.05, swatch=th["rib"])

    add_sorting_shed(b, th, (3.02, 2.62, zg), w=1.55, d=1.30, h=1.46, rise=0.36)
    add_berry_cart(b, (2.85, -0.25, zg), s=0.92, rot_z=18.0, berry_sw=th["berry"])
    add_berry_crate(b, (2.30, 1.05, zg), s=0.95, berry_sw=th["berry2"], rot_z=-10.0)
    add_basket(b, (3.35, 1.25, zg), s=0.95, berry_sw=th["berry"])
    add_water_barrel(b, (3.45, 0.45, zg), s=0.80)

    add_tiered_rack(b, th, -3.45, 0.55, -2.05, zs, tiers=3, tier_h=0.34, tier_d=0.70, clumps=5)
    add_berry_bed(b, th, 0.95, 3.45, -1.35, zs, height=0.30, width=0.64, clumps=4, wooden=True, berries=3)
    add_berry_bed(b, th, 0.95, 3.45, -2.25, zs, height=0.30, width=0.64, clumps=4, wooden=True, berries=3)
    add_berry_bed(b, th, 0.95, 3.45, -3.10, zs, height=0.30, width=0.64, clumps=4, wooden=True, berries=3)

    add_watering_can(b, (1.20, -0.35, zg), s=0.95, sw="sky_pastel")
    add_grow_light(b, (-3.35, -0.55, zg), h=1.75, glow_idx=2)
    add_orchard_fence(b, zg, front_x1=0.10)

    return b.build_object(ground_to_zero=True)


def build_orchard_lv4(var):
    b = Pack2Builder(f"B_StrawberryOrchard_Lv4_{var}")
    th = THEMES[var]
    zg = add_orchard_ground(b, th)
    zs = add_soil_field(b, -3.64, 3.64, -3.58, 3.64, zg)

    # Central tall glass dome atrium + symmetric long glass wings
    add_greenhouse(b, th, 0.0, 1.55, zg, half_w=1.34, length=2.30, rise=2.55, ribs=4, berry_rows=2,
                   vents=True)
    add_greenhouse(b, th, -2.52, 1.55, zg, half_w=1.12, length=4.20, rise=1.34, ribs=6, berry_rows=3)
    add_greenhouse(b, th, 2.52, 1.55, zg, half_w=1.12, length=4.20, rise=1.34, ribs=6, berry_rows=3)
    for s in (-1.0, 1.0):
        add_arch_shell(b, s * 1.36, 1.55, zg + 0.30, 0.36, 1.20, 0.66, 0.09, "window_glow", mat_index=1,
                       segs=10)
        b.add_rounded_box((0.80, 1.24, 0.30), loc=(s * 1.36, 1.55, zg + 0.15), bevel=0.05, swatch=th["rib"])

    add_sorting_shed(b, th, (3.05, -2.95, zg), w=1.50, d=1.20, h=1.44, rise=0.34)
    add_berry_cart(b, (1.85, -2.85, zg), s=0.90, rot_z=196.0, berry_sw=th["berry"])
    add_berry_crate(b, (2.10, -1.55, zg), s=0.98, berry_sw=th["berry"], rot_z=10.0)
    add_berry_crate(b, (3.35, -1.55, zg), s=0.92, berry_sw=th["berry2"], rot_z=-12.0)
    add_basket(b, (2.75, -1.05, zg), s=1.0, berry_sw=th["berry"])
    add_water_barrel(b, (3.45, -0.55, zg), s=0.80)

    add_tiered_rack(b, th, -3.45, -0.35, -2.20, zs, tiers=3, tier_h=0.36, tier_d=0.72, clumps=5)
    add_berry_bed(b, th, -3.45, -0.35, -3.10, zs, height=0.30, width=0.66, clumps=5, wooden=True, berries=3)
    add_berry_bed(b, th, 0.20, 1.65, -1.35, zs, height=0.30, width=0.66, clumps=4, wooden=True, berries=3)
    add_berry_bed(b, th, 0.20, 1.65, -2.25, zs, height=0.30, width=0.66, clumps=4, wooden=True, berries=3)

    add_watering_can(b, (-0.20, -0.45, zg), s=0.95, sw="sky_pastel")
    add_grow_light(b, (-3.40, -0.55, zg), h=1.85)
    add_grow_light(b, (0.05, -0.55, zg), h=1.85, glow_idx=2)
    add_grow_light(b, (3.45, -1.95, zg), h=1.70)
    add_orchard_fence(b, zg, front_x1=-0.60)

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 1.3: Building 16 B_StrawberryOrchard Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_orchard_lv1, 2: build_orchard_lv2, 3: build_orchard_lv3, 4: build_orchard_lv4}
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

    print(f"[Audit] All 16 B_StrawberryOrchard verified <= 8x8m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_StrawberryOrchard.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_StrawberryOrchard_16Matrix.png",
        tuanzi_y_fn=lambda lv: -3.28 if lv <= 2 else -3.55,
        dist_fn=lambda lv: 16.5 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 2.0 + (lv - 1) * 0.52,
    )
    print(f"[Done] 16 B_StrawberryOrchard Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
