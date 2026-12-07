"""
S3 v2.0 Buildings Batch — B_CozyBakery Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 6.0m x 6.0m (3x3 primary 2m grid cells; geometry strictly <= 5.95m)
  - Doorway scale: Calibrated for 1.0m Tuanzi (door ~1.62 - 1.72m)
  - Signature silhouette: Giant golden croissant / cupcake / pretzel / bread-loaf signboards,
    striped candy awnings, glowing pastry display windows, brick bakery chimneys & outdoor cafe tables!
  - Progression:
      Lv1: Cozy single-story pastry kiosk / brick oven bakehouse + outdoor bread shelf (~3.8 - 4.4m)
      Lv2: Expanded butter-cream bakery shop + striped awning + café bistro table + fence (~4.6 - 5.2m)
      Lv3: Two-story storybook patisserie + dormer attic / croissant tower + warm glowing windows (~5.4 - 6.1m)
      Lv4: Grand fairytale dessert chateau + 2nd-story tea terrace + giant roof pastry crown + twin ovens (~6.2 - 7.1m)
  - Variants A / B / C / D:
      A: Caramel Classic Croissant Bakery (butter cream + caramel roof + red/white awning + giant croissant sign)
      B: Berry Cupcake Patisserie (blush peach wall + berry roof + pink/white awning + giant frosted cupcake dome!)
      C: Mint Tea & Brioche Cafe (pastel mint wall + slate roof + mint/white awning + golden pretzel & tea terrace!)
      D: Honey Brick Oven Boulangerie (warm cream wall + terracotta peach roof + giant stone dome oven + golden baguette sign!)

Run via:
  D:\blender\blender.exe --background --python build_b_cozy_bakery.py
"""
import os
import sys
import math
import shutil
import numpy as np
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack1_common import (
    VERSION, PACK_DIR, PREVIEW_DIR, VER_DIR,
    ChibiBuilder, clear_scene, ensure_palette_texture,
    export_unity_fbx, append_tuanzi_reference,
    setup_studio, aim_camera, render_to_numpy, save_sheet_png,
)

THEMES = {
    "A": {"wall": "butter_wall", "roof": "roof_caramel",   "awning": "awning_red",    "shutter": "roof_sage",       "flower": "sakura_pink"},
    "B": {"wall": "wall_peach",  "roof": "mushroom_berry", "awning": "sakura_deep",   "shutter": "lavender_purple", "flower": "rose_red"},
    "C": {"wall": "wall_mint",   "roof": "roof_slate",     "awning": "candy_mint",    "shutter": "roof_slate",      "flower": "tulip_yellow"},
    "D": {"wall": "cream_wall",  "roof": "roof_peach",     "awning": "roof_caramel",  "shutter": "roof_sage",       "flower": "tulip_coral"},
}


def add_croissant_sign(b, loc, scale=1.0, rot_z_deg=0.0):
    """Iconic giant plump golden croissant signboard!"""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)
    b.add_rounded_box((1.42 * scale, 0.16 * scale, 0.66 * scale), loc=wpos((0, 0, 0)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.06 * scale, swatch="wood_dark")
    segs = [
        (-0.46, -0.09, -0.06, 0.13, 0.15, -32),
        (-0.24, -0.12,  0.03, 0.18, 0.21, -16),
        ( 0.00, -0.14,  0.07, 0.22, 0.25,   0),
        ( 0.24, -0.12,  0.03, 0.18, 0.21,  16),
        ( 0.46, -0.09, -0.06, 0.13, 0.15,  32),
    ]
    for cx, cy, cz, rx, rz, roll in segs:
        b.add_sphere((rx * scale, 0.14 * scale, rz * scale),
                     loc=wpos((cx * scale, cy * scale, cz * scale)),
                     rot_deg=(0, roll, rot_z_deg), u_segs=10, v_segs=8, swatch="bread_crust")


def add_cupcake_crown(b, loc, scale=1.0):
    """Adorable giant decorative frosted strawberry cupcake topper for Var B!"""
    x, y, z = loc
    b.add_cylinder(0.42 * scale, 0.52 * scale, 0.46 * scale, segs=16, loc=(x, y, z + 0.23 * scale),
                   bevel_caps=0.04, swatch="bread_crust")
    b.add_sphere((0.58 * scale, 0.58 * scale, 0.40 * scale), loc=(x, y, z + 0.56 * scale),
                 u_segs=16, v_segs=10, swatch="sakura_pink")
    b.add_sphere((0.36 * scale, 0.36 * scale, 0.26 * scale), loc=(x, y, z + 0.86 * scale),
                 u_segs=14, v_segs=8, swatch="white_clean")
    b.add_sphere(0.14 * scale, loc=(x, y, z + 1.12 * scale), u_segs=10, v_segs=8, swatch="rose_red")


def add_pretzel_sign(b, loc, scale=1.0, rot_z_deg=0.0):
    """Cute stylized golden pretzel ring sign for Var C!"""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)
    b.add_rounded_box((1.28 * scale, 0.14 * scale, 0.72 * scale), loc=wpos((0, 0, 0)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.06 * scale, swatch="wood_dark")
    for sx in (-0.22 * scale, 0.22 * scale):
        b.add_torus(major_r=0.22 * scale, minor_r=0.075 * scale, major_segs=16, minor_segs=6,
                    loc=wpos((sx, -0.10 * scale, 0.02 * scale)), rot_deg=(90, 0, rot_z_deg), swatch="bread_crust")
    b.add_sphere(0.10 * scale, loc=wpos((0, -0.13 * scale, -0.10 * scale)), u_segs=8, v_segs=6, swatch="gold_bell")


def add_striped_awning(b, loc, width=2.15, depth=0.88, stripes=7, rot_z_deg=0.0, sw_a="awning_red"):
    """Plump scalloped candy-striped bakery awning!"""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)
    step = width / stripes
    for i in range(stripes):
        ax = -width * 0.5 + (i + 0.5) * step
        sw = sw_a if i % 2 == 0 else "white_clean"
        b.add_rounded_box((step * 1.02, depth, 0.12), loc=wpos((ax, -depth * 0.42, 0.0)),
                          rot_deg=(24, 0, rot_z_deg), bevel=0.04, swatch=sw)
        b.add_sphere((step * 0.48, 0.10, 0.10), loc=wpos((ax, -depth * 0.84, -0.18)),
                     u_segs=8, v_segs=6, swatch=sw)


def add_display_window_shelf(b, loc, width=1.68, height=1.05, rot_z_deg=0.0):
    """Warm glowing pastry display window + outdoor bread counter loaded with golden loaves!"""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)
    b.add_rounded_box((width, 0.18, height), loc=wpos((0, 0, 0)), rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch="window_frame")
    b.add_rounded_box((width - 0.22, 0.12, height - 0.22), loc=wpos((0, -0.05, 0)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch="window_glow", mat_index=1)
    # Outdoor wooden counter shelf + 3 plump baked loaves
    b.add_rounded_box((width + 0.12, 0.46, 0.12), loc=wpos((0, -0.26, -height * 0.52)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.04, swatch="wood_light")
    for ox, sw, rx in ((-width * 0.30, "bread_crust", 0.21), (0.0, "wheat_gold", 0.18), (width * 0.30, "bread_crust", 0.20)):
        b.add_sphere((rx, 0.14, 0.13), loc=wpos((ox, -0.28, -height * 0.52 + 0.14)),
                     rot_deg=(0, 0, rot_z_deg + ox * 15), u_segs=10, v_segs=8, swatch=sw)


def add_bistro_table(b, loc, umbrella_sw=None):
    """Cute outdoor bakery café table + 2 stools (+ optional pastel sun parasol!)."""
    x, y, z = loc
    b.add_cylinder(0.10, 0.08, 0.56, segs=10, loc=(x, y, z + 0.28), swatch="iron_dark")
    b.add_cylinder(0.46, 0.46, 0.08, segs=16, loc=(x, y, z + 0.58), bevel_caps=0.025, swatch="white_clean")
    # Cute cake/bread plate on table
    b.add_cylinder(0.15, 0.15, 0.04, segs=12, loc=(x, y, z + 0.64), swatch="sakura_pink")
    b.add_sphere(0.08, loc=(x, y, z + 0.70), u_segs=8, v_segs=6, swatch="bread_crust")
    for sx in (-0.56, 0.56):
        b.add_cylinder(0.18, 0.18, 0.34, segs=12, loc=(x + sx, y, z + 0.17), bevel_caps=0.03, swatch="wood_light")
    if umbrella_sw:
        b.add_capsule((x, y, z + 0.60), (x, y, z + 2.15), 0.045, 0.04, segs=8, swatch="wood_mid")
        prof = [(0.0, 2.28), (0.45, 2.18), (0.98, 1.92), (1.02, 1.84), (0.0, 1.92)]
        b.add_lathe(prof, segs=12, loc=(x, y, z), swatch=umbrella_sw)


def add_brick_oven_dome(b, loc, radius=0.95):
    """Chubby storybook outdoor terracotta stone bakery oven dome with glowing ember mouth!"""
    x, y, z = loc
    b.add_cylinder(radius * 0.96, radius * 0.92, 0.78, segs=18, loc=(x, y, z + 0.39), bevel_caps=0.05, swatch="stone_light")
    prof = [(0.0, 0.76), (radius * 0.95, 0.76), (radius * 0.92, 1.15), (radius * 0.68, 1.56), (0.0, 1.78)]
    b.add_lathe(prof, segs=18, loc=(x, y, z), swatch="brick_warm")
    # Glowing oven fire arch facing -Y
    b.add_cylinder(radius * 0.42, radius * 0.42, 0.28, segs=14, loc=(x, y - radius * 0.85, z + 1.02),
                   rot_deg=(90, 0, 0), swatch="window_glow", mat_index=1)
    b.add_chimney((x, y + 0.15, z + 2.05), width=0.38, height=0.85, has_smoke_puff=True)


def add_bakery_base(b, lv):
    pad = 5.55 + (lv - 1) * 0.08
    b.add_rounded_box((pad, pad, 0.10), loc=(0, 0, 0.05), bevel=0.04, segments=1, swatch="grass_bright")
    if lv == 1:
        b.add_rounded_box((4.85, 4.65, 0.14), loc=(0, 0.10, 0.10), bevel=0.06, swatch="stone_warm")
    elif lv == 2:
        b.add_rounded_box((5.18, 4.95, 0.18), loc=(0, 0.08, 0.12), bevel=0.06, swatch="stone_warm")
        b.add_rounded_box((4.65, 4.40, 0.08), loc=(0, 0.08, 0.22), bevel=0.04, swatch="plaza_cream")
    elif lv == 3:
        b.add_rounded_box((5.45, 5.20, 0.22), loc=(0, 0.06, 0.14), bevel=0.07, swatch="stone_warm")
        b.add_rounded_box((4.95, 4.68, 0.10), loc=(0, 0.06, 0.26), bevel=0.04, swatch="plaza_cream")
        b.add_rounded_box((1.90, 0.54, 0.14), loc=(0, -2.52, 0.11), bevel=0.04, swatch="stone_light")
    else:
        b.add_rounded_box((5.65, 5.45, 0.26), loc=(0, 0.04, 0.16), bevel=0.08, swatch="stone_warm")
        b.add_rounded_box((5.18, 4.95, 0.12), loc=(0, 0.04, 0.30), bevel=0.05, swatch="plaza_cream")
        b.add_rounded_box((2.15, 0.60, 0.20), loc=(0, -2.58, 0.14), bevel=0.05, swatch="stone_light")


def add_bakery_box(b, loc, size_xyz, wall_sw, roof_sw, roof_style="gable"):
    """Soft-beveled toybox bakery building block with roof style ('gable', 'hip', 'mansard', 'dome')."""
    sx, sy, sz = size_xyz
    x, y, z = loc
    b.add_rounded_box((sx, sy, sz), loc=(x, y, z + sz * 0.5), bevel=0.16, swatch=wall_sw, taper_top=0.96)
    b.add_rounded_box((sx + 0.16, sy + 0.16, 0.34), loc=(x, y, z + 0.17), bevel=0.08, swatch="stone_light")
    for cx in (-sx * 0.46, sx * 0.46):
        for cy in (-sy * 0.46, sy * 0.46):
            b.add_cylinder(0.13, 0.12, sz, segs=10, loc=(x + cx, y + cy, z + sz * 0.5), bevel_caps=0.03, swatch="wood_mid")

    if roof_style == "gable":
        rise = sy * 0.42
        ang = math.degrees(math.atan2(rise, sy * 0.5))
        b.add_rounded_box((sx * 0.94, sy * 0.94, rise * 1.15), loc=(x, y, z + sz + rise * 0.42), bevel=0.06, swatch=wall_sw, taper_top=0.08)
        b.add_rounded_box((sx + 0.62, sy * 0.64 + 0.35, 0.26), loc=(x, y - sy * 0.28, z + sz + rise * 0.54), rot_deg=(ang, 0, 0), bevel=0.08, swatch=roof_sw)
        b.add_rounded_box((sx + 0.62, sy * 0.64 + 0.35, 0.26), loc=(x, y + sy * 0.28, z + sz + rise * 0.54), rot_deg=(-ang, 0, 0), bevel=0.08, swatch=roof_sw)
        b.add_capsule((x - sx * 0.5 - 0.32, y, z + sz + rise * 1.06), (x + sx * 0.5 + 0.32, y, z + sz + rise * 1.06), 0.12, 0.12, segs=10, swatch="cream_wall")
        return z + sz + rise * 1.08
    elif roof_style == "mansard":
        h = 1.25
        b.add_rounded_box((sx + 0.55, sy + 0.55, h), loc=(x, y, z + sz + h * 0.48), bevel=0.18, swatch=roof_sw, taper_top=0.66)
        b.add_rounded_box((sx * 0.72, sy * 0.72, 0.18), loc=(x, y, z + sz + h + 0.04), bevel=0.06, swatch="cream_wall")
        return z + sz + h + 0.14
    elif roof_style == "hip":
        h = 1.48
        b.add_rounded_box((sx + 0.58, sy + 0.58, h), loc=(x, y, z + sz + h * 0.46), bevel=0.22, swatch=roof_sw, taper_top=0.14)
        return z + sz + h
    else:  # 'dome' pastry roof
        r = max(sx, sy) * 0.56
        prof = [(0, 0), (r * 1.05, 0), (r * 1.08, 0.24), (r * 0.92, 0.78), (r * 0.52, 1.28), (0, 1.48)]
        b.add_lathe(prof, segs=24, loc=(x, y, z + sz - 0.04), scale=(sx / max(sx, sy), sy / max(sx, sy), 1.0), swatch=roof_sw)
        return z + sz + 1.44


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR COZY BAKERY (16 Distinct Models)
# ---------------------------------------------------------------------------
def build_bakery_lv1(var):
    b = ChibiBuilder(f"B_CozyBakery_Lv1_{var}")
    th = THEMES[var]
    add_bakery_base(b, 1)
    z0 = 0.16

    if var == "A":
        top = add_bakery_box(b, (0, 0.45, z0), (3.55, 2.65, 2.25), th["wall"], th["roof"], "gable")
        b.add_arched_door((0.92, 0.45 - 1.32, z0), width=1.10, height=1.62)
        add_display_window_shelf(b, (-0.68, 0.45 - 1.32, z0 + 1.18), width=1.55, height=0.96)
        add_striped_awning(b, (-0.68, 0.45 - 1.38, z0 + 1.98), width=1.82, depth=0.78, sw_a=th["awning"])
        add_croissant_sign(b, (-0.52, 0.45 - 1.42, z0 + 2.68), scale=0.95)
        b.add_chimney((-1.25, 1.15, top - 0.15), width=0.52, height=1.25, has_smoke_puff=True)
        b.add_flower_tuft((1.88, -1.65, z0), scale=1.25, flower_sw=th["flower"])

    elif var == "B":
        top = add_bakery_box(b, (0, 0.42, z0), (3.35, 2.65, 2.20), th["wall"], th["roof"], "dome")
        add_cupcake_crown(b, (0, 0.42, top - 0.12), scale=1.05)
        b.add_arched_door((-0.88, 0.42 - 1.32, z0), width=1.10, height=1.62)
        add_display_window_shelf(b, (0.68, 0.42 - 1.32, z0 + 1.16), width=1.48, height=0.94)
        add_striped_awning(b, (0.68, 0.42 - 1.38, z0 + 1.96), width=1.74, depth=0.76, sw_a=th["awning"])
        b.add_chimney((1.18, 1.12, top - 0.35), width=0.48, height=1.18)
        b.add_flower_tuft((-1.85, -1.65, z0), scale=1.25, flower_sw=th["flower"])

    elif var == "C":
        top = add_bakery_box(b, (-0.32, 0.42, z0), (3.45, 2.65, 2.25), th["wall"], th["roof"], "mansard")
        b.add_arched_door((-1.15, 0.42 - 1.32, z0), width=1.10, height=1.62)
        add_display_window_shelf(b, (0.42, 0.42 - 1.32, z0 + 1.16), width=1.55, height=0.96)
        add_striped_awning(b, (0.42, 0.42 - 1.38, z0 + 1.96), width=1.82, depth=0.78, sw_a=th["awning"])
        add_pretzel_sign(b, (-0.32, 0.42 - 1.38, z0 + 2.72), scale=0.95)
        add_bistro_table(b, (1.65, -1.45, z0))
        b.add_chimney((-1.45, 1.15, top - 0.15), width=0.48, height=1.18, has_smoke_puff=True)

    else:  # var == "D"
        # Honey Boulangerie with outdoor brick oven dome on right!
        top = add_bakery_box(b, (-0.58, 0.45, z0), (3.05, 2.55, 2.20), th["wall"], th["roof"], "hip")
        b.add_arched_door((-1.18, 0.45 - 1.26, z0), width=1.08, height=1.60)
        add_display_window_shelf(b, (0.18, 0.45 - 1.26, z0 + 1.14), width=1.28, height=0.92)
        add_striped_awning(b, (0.18, 0.45 - 1.32, z0 + 1.94), width=1.52, depth=0.74, sw_a=th["awning"])
        add_brick_oven_dome(b, (1.68, 0.25, z0), radius=0.92)
        add_croissant_sign(b, (-0.58, 0.45 - 1.32, z0 + 2.65), scale=0.88)

    return b.build_object(ground_to_zero=True)


def build_bakery_lv2(var):
    b = ChibiBuilder(f"B_CozyBakery_Lv2_{var}")
    th = THEMES[var]
    add_bakery_base(b, 2)
    z0 = 0.24

    if var == "A":
        top = add_bakery_box(b, (0, 0.55, z0), (4.15, 2.75, 2.42), th["wall"], th["roof"], "gable")
        b.add_arched_door((1.05, 0.55 - 1.36, z0), width=1.14, height=1.66)
        add_display_window_shelf(b, (-0.75, 0.55 - 1.36, z0 + 1.20), width=1.78, height=1.02)
        add_striped_awning(b, (-0.75, 0.55 - 1.42, z0 + 2.08), width=2.12, depth=0.88, sw_a=th["awning"])
        add_croissant_sign(b, (-0.55, 0.55 - 1.46, z0 + 2.92), scale=1.08)
        b.add_chimney((-1.55, 1.25, top - 0.15), width=0.56, height=1.35, has_smoke_puff=True)
        add_bistro_table(b, (-1.45, -1.62, z0), umbrella_sw=th["awning"])
        b.add_picket_fence((1.55, -2.35, 0.10), (2.52, -2.35, 0.10), swatch="white_clean")
        b.add_flower_tuft((2.05, -1.78, z0), scale=1.35, flower_sw=th["flower"])

    elif var == "B":
        top = add_bakery_box(b, (-0.25, 0.52, z0), (3.75, 2.75, 2.45), th["wall"], th["roof"], "dome")
        add_cupcake_crown(b, (-0.25, 0.52, top - 0.12), scale=1.22)
        # Cute side pastel pastry kiosk wing on right
        add_bakery_box(b, (1.88, 0.72, z0), (1.35, 1.85, 1.85), "cream_wall", "sakura_deep", "hip")
        b.add_arched_door((-1.05, 0.52 - 1.36, z0), width=1.14, height=1.66)
        add_display_window_shelf(b, (0.58, 0.52 - 1.36, z0 + 1.20), width=1.68, height=1.00)
        add_striped_awning(b, (0.58, 0.52 - 1.42, z0 + 2.06), width=1.98, depth=0.86, sw_a=th["awning"])
        add_bistro_table(b, (1.58, -1.62, z0), umbrella_sw="sakura_pink")
        b.add_chimney((-1.55, 1.22, top - 0.35), width=0.52, height=1.32, has_smoke_puff=True)

    elif var == "C":
        top = add_bakery_box(b, (0, 0.55, z0), (4.10, 2.75, 2.45), th["wall"], th["roof"], "mansard")
        b.add_arched_door((-1.15, 0.55 - 1.36, z0), width=1.14, height=1.66)
        add_display_window_shelf(b, (0.65, 0.55 - 1.36, z0 + 1.20), width=1.82, height=1.02)
        add_striped_awning(b, (0.65, 0.55 - 1.42, z0 + 2.08), width=2.12, depth=0.88, sw_a=th["awning"])
        add_pretzel_sign(b, (0.0, 0.55 - 1.40, z0 + 2.98), scale=1.08)
        add_bistro_table(b, (-1.45, -1.65, z0), umbrella_sw="candy_mint")
        add_bistro_table(b, (1.45, -1.65, z0))
        b.add_chimney((-1.58, 1.25, top - 0.10), width=0.54, height=1.32, has_smoke_puff=True)

    else:  # var == "D"
        top = add_bakery_box(b, (-0.52, 0.52, z0), (3.45, 2.75, 2.40), th["wall"], th["roof"], "gable")
        b.add_arched_door((-1.25, 0.52 - 1.36, z0), width=1.14, height=1.66)
        add_display_window_shelf(b, (0.28, 0.52 - 1.36, z0 + 1.20), width=1.58, height=1.00)
        add_striped_awning(b, (0.28, 0.52 - 1.42, z0 + 2.06), width=1.86, depth=0.86, sw_a=th["awning"])
        add_croissant_sign(b, (-0.52, 0.52 - 1.44, z0 + 2.92), scale=1.02)
        add_brick_oven_dome(b, (1.76, 0.35, z0), radius=1.02)
        add_bistro_table(b, (1.55, -1.65, z0), umbrella_sw="wheat_gold")

    return b.build_object(ground_to_zero=True)


def build_bakery_lv3(var):
    b = ChibiBuilder(f"B_CozyBakery_Lv3_{var}")
    th = THEMES[var]
    add_bakery_base(b, 3)
    z0 = 0.30

    if var == "A":
        # Two-story Classic French Croissant Patisserie + Upper Balcony!
        add_bakery_box(b, (0, 0.55, z0), (4.45, 2.85, 2.25), th["wall"], th["roof"], "mansard")
        top = add_bakery_box(b, (0, 0.55, z0 + 2.20), (3.75, 2.45, 1.75), "cream_wall", th["roof"], "gable")
        b.add_arched_door((1.15, 0.55 - 1.42, z0), width=1.16, height=1.70)
        add_display_window_shelf(b, (-0.75, 0.55 - 1.42, z0 + 1.18), width=1.92, height=1.04)
        add_striped_awning(b, (-0.75, 0.55 - 1.48, z0 + 2.05), width=2.25, depth=0.92, sw_a=th["awning"])
        add_croissant_sign(b, (0.0, 0.55 - 1.28, z0 + 4.35), scale=1.20)
        for sx in (-0.92, 0.92):
            b.add_arched_window((sx, 0.55 - 1.22, z0 + 3.12), width=0.72, height=0.88,
                                has_shutters=True, shutter_sw=th["shutter"], has_flowerbox=True, flower_sw=th["flower"])
        b.add_chimney((-1.65, 1.28, top - 0.15), width=0.58, height=1.55, has_smoke_puff=True)
        add_bistro_table(b, (-1.55, -1.68, z0), umbrella_sw=th["awning"])
        add_bistro_table(b, (1.55, -1.68, z0))

    elif var == "B":
        # Two-story Berry Cupcake Tower Bakery!
        add_bakery_box(b, (-0.25, 0.52, z0), (4.15, 2.80, 2.30), th["wall"], th["roof"], "mansard")
        top = add_bakery_box(b, (-0.25, 0.52, z0 + 2.25), (3.15, 2.35, 1.70), "cream_wall", th["roof"], "dome")
        add_cupcake_crown(b, (-0.25, 0.52, top - 0.10), scale=1.35)
        b.add_arched_door((-1.18, 0.52 - 1.40, z0), width=1.16, height=1.70)
        add_display_window_shelf(b, (0.62, 0.52 - 1.40, z0 + 1.18), width=1.82, height=1.02)
        add_striped_awning(b, (0.62, 0.52 - 1.46, z0 + 2.05), width=2.14, depth=0.90, sw_a=th["awning"])
        b.add_arched_window((-0.25, 0.52 - 1.18, z0 + 3.12), width=0.86, height=0.96, has_shutters=True, shutter_sw=th["shutter"])
        add_bistro_table(b, (1.62, -1.65, z0), umbrella_sw="sakura_deep")
        b.add_picket_fence((-2.58, -2.38, 0.12), (-1.15, -2.38, 0.12), swatch="white_clean")
        b.add_flower_tuft((-1.85, -1.85, z0), scale=1.45, flower_sw="rose_red", num_blooms=5)

    elif var == "C":
        # Mint Tea & Pretzel Two-Story Bistro + Round Corner Turret!
        add_bakery_box(b, (-0.42, 0.55, z0), (3.65, 2.75, 2.28), th["wall"], th["roof"], "mansard")
        top = add_bakery_box(b, (-0.42, 0.55, z0 + 2.22), (3.25, 2.40, 1.75), "cream_wall", th["roof"], "mansard")
        # Round café turret on right
        b.add_cylinder(0.95, 0.90, 4.15, segs=20, loc=(1.75, 0.45, z0 + 2.08), swatch="cream_wall")
        b.add_cylinder(1.18, 0.08, 1.35, segs=20, loc=(1.75, 0.45, z0 + 4.78), swatch=th["roof"])
        b.add_sphere(0.15, loc=(1.75, 0.45, z0 + 5.52), swatch="gold_bell")
        b.add_round_window((1.75, -0.45, z0 + 3.15), radius=0.35)
        b.add_arched_door((-1.32, 0.55 - 1.36, z0), width=1.16, height=1.70)
        add_display_window_shelf(b, (0.28, 0.55 - 1.36, z0 + 1.18), width=1.68, height=1.02)
        add_striped_awning(b, (0.28, 0.55 - 1.42, z0 + 2.04), width=1.96, depth=0.88, sw_a=th["awning"])
        add_pretzel_sign(b, (-0.42, 0.55 - 1.24, z0 + 4.35), scale=1.15)
        b.add_arched_window((-0.42, 0.55 - 1.20, z0 + 3.10), width=0.84, height=0.92, has_flowerbox=True, flower_sw=th["flower"])
        add_bistro_table(b, (-1.55, -1.65, z0), umbrella_sw="candy_mint")

    else:  # var == "D"
        # Two-story Honey Boulangerie + Giant Outdoor Brick Kiln + Twin Chimneys!
        add_bakery_box(b, (-0.48, 0.52, z0), (3.65, 2.75, 2.25), th["wall"], th["roof"], "mansard")
        top = add_bakery_box(b, (-0.48, 0.52, z0 + 2.20), (3.15, 2.40, 1.75), "butter_wall", th["roof"], "gable")
        b.add_arched_door((-1.28, 0.52 - 1.36, z0), width=1.16, height=1.70)
        add_display_window_shelf(b, (0.28, 0.52 - 1.36, z0 + 1.18), width=1.64, height=1.02)
        add_striped_awning(b, (0.28, 0.52 - 1.42, z0 + 2.05), width=1.92, depth=0.88, sw_a=th["awning"])
        add_croissant_sign(b, (-0.48, 0.52 - 1.24, z0 + 4.25), scale=1.12)
        b.add_arched_window((-0.48, 0.52 - 1.20, z0 + 3.12), width=0.84, height=0.92, has_shutters=True, shutter_sw="roof_sage")
        add_brick_oven_dome(b, (1.82, 0.38, z0), radius=1.06)
        b.add_chimney((-1.68, 1.28, top - 0.15), width=0.56, height=1.45, has_smoke_puff=True)
        add_bistro_table(b, (1.42, -1.68, z0), umbrella_sw="roof_peach")

    return b.build_object(ground_to_zero=True)


def build_bakery_lv4(var):
    b = ChibiBuilder(f"B_CozyBakery_Lv4_{var}")
    th = THEMES[var]
    add_bakery_base(b, 4)
    z0 = 0.36

    if var == "A":
        # GRAND CROISSANT CHATEAU — 2.5-Story Grand Bakery + Rooftop Croissant Crown + Dual Bistro Terrace!
        add_bakery_box(b, (0, 0.52, z0), (4.65, 2.95, 2.38), th["wall"], th["roof"], "mansard")
        top = add_bakery_box(b, (0, 0.52, z0 + 2.34), (3.85, 2.48, 1.92), "cream_wall", th["roof"], "mansard")
        # Giant golden croissant roof sculpture!
        add_croissant_sign(b, (0.0, 0.52 - 1.18, top + 0.25), scale=1.42)
        b.add_arched_door((1.22, 0.52 - 1.46, z0), width=1.18, height=1.74)
        add_display_window_shelf(b, (-0.75, 0.52 - 1.46, z0 + 1.22), width=2.05, height=1.08)
        add_striped_awning(b, (-0.75, 0.52 - 1.52, z0 + 2.15), width=2.40, depth=0.95, sw_a=th["awning"])
        # 2nd-floor balcony + twin French windows
        b.add_rounded_box((3.25, 0.68, 0.16), loc=(0.0, -0.96, z0 + 2.45), bevel=0.04, swatch="wood_mid")
        b.add_picket_fence((-1.55, -1.24, z0 + 2.52), (1.55, -1.24, z0 + 2.52), height=0.46, spacing=0.28, swatch="white_clean")
        for sx in (-0.98, 0.98):
            b.add_arched_window((sx, 0.52 - 1.24, z0 + 3.38), width=0.76, height=0.94,
                                has_shutters=True, shutter_sw=th["shutter"], has_flowerbox=True, flower_sw=th["flower"])
        b.add_chimney((-1.82, 1.28, top - 0.15), width=0.58, height=1.65, has_smoke_puff=True)
        b.add_chimney(( 1.82, 1.28, top - 0.15), width=0.58, height=1.45)
        add_bistro_table(b, (-1.62, -1.72, z0), umbrella_sw=th["awning"])
        add_bistro_table(b, ( 1.62, -1.72, z0), umbrella_sw="wheat_gold")

    elif var == "B":
        # GRAND BERRY CUPCAKE PALACE — 2-Story Palace + Symmetrical Side Pastry Pavilions + Giant Crown Cupcake!
        add_bakery_box(b, (0, 0.52, z0), (4.65, 2.85, 2.38), th["wall"], th["roof"], "mansard")
        top = add_bakery_box(b, (0, 0.52, z0 + 2.34), (3.45, 2.45, 1.88), "cream_wall", th["roof"], "dome")
        add_cupcake_crown(b, (0, 0.52, top - 0.12), scale=1.55)
        b.add_arched_door((0.0, 0.52 - 1.42, z0), width=1.18, height=1.74)
        for sx in (-1.48, 1.48):
            add_display_window_shelf(b, (sx, 0.52 - 1.42, z0 + 1.20), width=1.22, height=0.96)
            add_striped_awning(b, (sx, 0.52 - 1.48, z0 + 2.08), width=1.46, depth=0.84, sw_a=th["awning"])
        for sx in (-0.88, 0.88):
            b.add_arched_window((sx, 0.52 - 1.22, z0 + 3.35), width=0.72, height=0.90, has_shutters=True, shutter_sw=th["shutter"])
        add_bistro_table(b, (-1.72, -1.72, z0), umbrella_sw="sakura_deep")
        add_bistro_table(b, ( 1.72, -1.72, z0), umbrella_sw="sakura_pink")
        for sx in (-2.28, 2.28):
            b.add_flower_tuft((sx, -1.10, z0), scale=1.4, flower_sw="rose_red", num_blooms=5)

    elif var == "C":
        # GRAND MINT TEA & BRIOCHE CONSERVATORY — Two-Story Bistro + Twin Corner Turrets + Giant Pretzel Emblem!
        add_bakery_box(b, (0, 0.55, z0), (3.85, 2.80, 2.35), th["wall"], th["roof"], "mansard")
        top = add_bakery_box(b, (0, 0.55, z0 + 2.30), (3.25, 2.45, 1.85), "cream_wall", th["roof"], "mansard")
        add_pretzel_sign(b, (0.0, 0.55 - 1.22, top + 0.18), scale=1.35)
        for side in (-1.0, 1.0):
            tx = side * 1.84
            b.add_cylinder(0.80, 0.76, 4.45, segs=18, loc=(tx, 0.48, z0 + 2.22), swatch="cream_wall")
            b.add_cylinder(0.98, 0.08, 1.38, segs=18, loc=(tx, 0.48, z0 + 5.10), swatch=th["roof"])
            b.add_sphere(0.14, loc=(tx, 0.48, z0 + 5.85), swatch="gold_bell")
            b.add_round_window((tx, 0.48 - 0.78, z0 + 3.35), radius=0.30)
            b.add_round_window((tx, 0.48 - 0.80, z0 + 1.45), radius=0.30, has_flowerbox=True, flower_sw=th["flower"])
        b.add_arched_door((-0.82, 0.55 - 1.40, z0), width=1.18, height=1.74)
        add_display_window_shelf(b, (0.68, 0.55 - 1.40, z0 + 1.20), width=1.56, height=1.00)
        add_striped_awning(b, (0.68, 0.55 - 1.46, z0 + 2.08), width=1.82, depth=0.86, sw_a=th["awning"])
        b.add_arched_window((0.0, 0.55 - 1.22, z0 + 3.25), width=0.92, height=0.96, has_flowerbox=True, flower_sw="tulip_yellow")
        add_bistro_table(b, (-1.58, -1.72, z0), umbrella_sw="candy_mint")
        add_bistro_table(b, ( 1.58, -1.72, z0), umbrella_sw="sky_pastel")

    else:  # var == "D"
        # GRAND HONEY ARTISAN BOULANGERIE — 2-Story Bakery + Giant Glowing Brick Kiln + Bell Spire + Café Patio!
        add_bakery_box(b, (-0.52, 0.52, z0), (3.75, 2.85, 2.38), th["wall"], th["roof"], "mansard")
        top = add_bakery_box(b, (-0.52, 0.52, z0 + 2.34), (3.15, 2.45, 1.92), "butter_wall", th["roof"], "gable")
        add_croissant_sign(b, (-0.52, 0.52 - 1.24, top - 0.12), scale=1.28)
        b.add_arched_door((-1.32, 0.52 - 1.42, z0), width=1.18, height=1.74)
        add_display_window_shelf(b, (0.28, 0.52 - 1.42, z0 + 1.20), width=1.68, height=1.04)
        add_striped_awning(b, (0.28, 0.52 - 1.48, z0 + 2.10), width=1.96, depth=0.90, sw_a=th["awning"])
        for sx in (-1.22, 0.18):
            b.add_arched_window((sx, 0.52 - 1.22, z0 + 3.35), width=0.68, height=0.88, has_shutters=True, shutter_sw="roof_sage")
        add_brick_oven_dome(b, (1.85, 0.42, z0), radius=1.08)
        b.add_chimney((-1.78, 1.28, top - 0.10), width=0.58, height=1.60, has_smoke_puff=True)
        add_bistro_table(b, (-1.62, -1.75, z0), umbrella_sw="roof_peach")
        add_bistro_table(b, ( 1.48, -1.75, z0), umbrella_sw="wheat_gold")

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Stage 1: Building 16 B_CozyBakery Variants ({VERSION}) ===")
    clear_scene()
    ensure_palette_texture(force_rebuild=False)

    builders = {1: build_bakery_lv1, 2: build_bakery_lv2, 3: build_bakery_lv3, 4: build_bakery_lv4}
    grid_objs = {}
    all_objs = []
    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = builders[lv](var)
            xs = [v.co.x for v in obj.data.vertices]
            ys = [v.co.y for v in obj.data.vertices]
            dx, dy = max(xs) - min(xs), max(ys) - min(ys)
            assert dx <= 6.02 and dy <= 6.02, f"{obj.name} exceeded 6m: {dx:.2f}x{dy:.2f}m"
            export_unity_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK_DIR, "Pack1_B_CozyBakery.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_B_CozyBakery_{VERSION}.blend"))

    studio_objs, cam_obj = setup_studio(floor_radius=32.0)
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")
    for o in all_objs:
        o.hide_render = True
    rig, _ = append_tuanzi_reference((0.72, -2.55, 0.10), -10.0)

    cell = 420
    sheet = np.zeros((cell * 4, cell * 4, 4), dtype=np.float32)
    for r_idx, lv in enumerate((1, 2, 3, 4)):
        for c_idx, var in enumerate(("A", "B", "C", "D")):
            obj = grid_objs[(lv, var)]
            obj.hide_render = False
            rig.location = (0.75, -2.45 if lv <= 2 else -2.68, 0.10)
            bpy.context.view_layer.update()
            dist = 12.8 + (lv - 1) * 1.25
            tz = 1.95 + (lv - 1) * 0.50
            aim_camera(cam_obj, (dist * 0.56, -dist * 0.84, tz + 3.45), (0.0, 0.0, tz), lens=50.0)
            sheet[r_idx * cell:(r_idx + 1) * cell, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
            obj.hide_render = True
    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_B_CozyBakery_16Matrix.png"))

    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] 16 B_CozyBakery Variants ({VERSION}) built & verified!")


if __name__ == "__main__":
    main()
