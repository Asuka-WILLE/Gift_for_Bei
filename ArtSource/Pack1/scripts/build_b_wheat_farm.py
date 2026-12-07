"""
S3 v2.0 Buildings Batch — B_WheatFarm Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 8.0m x 8.0m (4x4 primary 2m grid cells; geometry strictly <= 7.95m)
  - Doorway / Fence / Scarecrow scale: Calibrated for 1.0m Tuanzi!
  - Progression:
      Lv1: Golden wheat furrows + plump chibi scarecrow + hay bales + rustic fence (~2.6 - 3.2m)
      Lv2: Expanded fenced farmstead + timber tool shed / stone well / cart + lush wheat (~3.8 - 4.5m)
      Lv3: Rich harvest farm + cozy red/blue/green barn or round grain silo + watering trough (~5.2 - 6.0m)
      Lv4: Grand fairytale windmill farmstead + tall turning-sail windmill tower + barn + brook bridge (~6.8 - 7.8m)
  - Variants A / B / C / D:
      A: Classic Red Barn & Golden Windmill Farm (straw-hat scarecrow, red barn, classic wooden windmill)
      B: Sunflower & Stone Silo Farm (sunflower border, round stone grain silo, warm caramel roof)
      C: Brook-Bridge & Lavender Meadow Farm (cute miniature aqua brook + arched bridge, blue-slate roof)
      D: Pumpkin & Harvest Cart Estate (plump orange pumpkins + hayloft barn + peach-terracotta roofs)

Run via:
  D:\blender\blender.exe --background --python build_b_wheat_farm.py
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
    "A": {"barn": "mushroom_red", "roof": "roof_caramel", "trim": "white_clean", "accent": "awning_red",    "crop2": "tulip_yellow"},
    "B": {"barn": "butter_wall",  "roof": "roof_sage",    "trim": "wood_mid",    "accent": "wheat_gold",    "crop2": "tulip_yellow"},
    "C": {"barn": "cream_wall",   "roof": "roof_slate",   "trim": "white_clean", "accent": "sky_pastel",    "crop2": "lavender_purple"},
    "D": {"barn": "wall_peach",   "roof": "roof_peach",   "trim": "wood_light",  "accent": "maple_orange",  "crop2": "maple_orange"},
}


def add_wheat_patch(b, x0, y0, width, depth, rows=3, cols=6, z0=0.14):
    """Plump tilled warm-soil furrows bursting with golden drooping wheat ears!"""
    row_step = depth / max(1, rows)
    for r in range(rows):
        ry = y0 - depth * 0.5 + (r + 0.5) * row_step
        b.add_rounded_box((width, row_step * 0.72, 0.22), loc=(x0, ry, z0 + 0.08), bevel=0.08, swatch="soil_warm")
        for c in range(cols):
            wx = x0 - width * 0.44 + (c / max(1, cols - 1)) * (width * 0.88)
            wy = ry + math.sin(c * 1.6 + r) * 0.08
            for k in range(3):
                ang = k * 2.1 + c * 0.8
                dx, dy = math.cos(ang) * 0.08, math.sin(ang) * 0.08
                h = 0.72 + (k % 2) * 0.16
                b.add_capsule((wx + dx * 0.4, wy + dy * 0.4, z0 + 0.16),
                              (wx + dx * 1.4, wy + dy * 1.4, z0 + 0.16 + h),
                              0.028, 0.020, segs=6, swatch="sprout_green")
                b.add_sphere((0.068, 0.068, 0.19),
                             loc=(wx + dx * 1.9, wy + dy * 1.9, z0 + 0.18 + h),
                             rot_deg=(18 * math.sin(ang), 18 * math.cos(ang), 0),
                             u_segs=8, v_segs=6, swatch="wheat_gold")


def add_scarecrow(b, loc, tunic_sw="sky_pastel", hat_sw="straw_hat", rot_z_deg=0.0):
    """Adorable chibi scarecrow calibrated beside 1m Tuanzis (~1.95m tall)."""
    x, y, z = loc
    b.add_capsule((x, y, z), (x, y, z + 1.68), 0.058, 0.05, segs=8, swatch="wood_mid")
    ang = math.radians(rot_z_deg)
    ca, sa = math.cos(ang), math.sin(ang)
    b.add_capsule((x - ca * 0.58, y - sa * 0.58, z + 1.24),
                  (x + ca * 0.58, y + sa * 0.58, z + 1.24), 0.045, 0.045, segs=8, swatch="wood_mid")
    b.add_cylinder(0.28, 0.18, 0.58, segs=12, loc=(x, y, z + 1.06), bevel_caps=0.05, swatch=tunic_sw)
    b.add_sphere((0.26, 0.24, 0.23), loc=(x, y, z + 1.56), u_segs=12, v_segs=8, swatch="butter_wall")
    hat_prof = [(0, 0), (0.46, 0), (0.44, 0.05), (0.26, 0.12), (0.18, 0.32), (0, 0.36)]
    b.add_lathe(hat_prof, segs=16, loc=(x, y, z + 1.72), rot_deg=(-8, 10, rot_z_deg), swatch=hat_sw)
    b.add_torus(0.24, 0.036, major_segs=14, minor_segs=6, loc=(x, y, z + 1.80), rot_deg=(-8, 10, rot_z_deg), swatch="awning_red")


def add_hay_bales(b, loc, count=2, rot_z_deg=0.0):
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)
    b.add_cylinder(0.38, 0.38, 0.82, segs=14, loc=wpos((0, 0, 0.38)), rot_deg=(0, 90, rot_z_deg + 16), bevel_caps=0.06, swatch="wheat_gold")
    if count >= 2:
        b.add_cylinder(0.36, 0.36, 0.78, segs=14, loc=wpos((0.68, 0.35, 0.36)), rot_deg=(0, 90, rot_z_deg - 22), bevel_caps=0.06, swatch="straw_hat")
    if count >= 3:
        b.add_cylinder(0.35, 0.35, 0.76, segs=14, loc=wpos((0.32, 0.16, 0.96)), rot_deg=(0, 90, rot_z_deg + 4), bevel_caps=0.06, swatch="wheat_gold")


def add_pumpkins(b, loc):
    x, y, z = loc
    for dx, dy, r, sw in [(0, 0, 0.28, "maple_orange"), (0.46, -0.18, 0.22, "mushroom_amber"), (-0.38, -0.24, 0.20, "maple_orange")]:
        b.add_sphere((r, r, r * 0.78), loc=(x + dx, y + dy, z + r * 0.74), u_segs=12, v_segs=8, swatch=sw)
        b.add_capsule((x + dx, y + dy, z + r * 1.35), (x + dx + 0.04, y + dy, z + r * 1.65), 0.035, 0.025, segs=6, swatch="sprout_green")


def add_farm_barn(b, loc, size_xyz, wall_sw="mushroom_red", roof_sw="roof_caramel", trim_sw="white_clean"):
    """Charming chibi gambrel/pitched red/pastel farm barn with big cross-braced doors & hayloft window!"""
    sx, sy, sz = size_xyz
    x, y, z = loc
    b.add_rounded_box((sx, sy, sz), loc=(x, y, z + sz * 0.5), bevel=0.12, swatch=wall_sw)
    rise = sy * 0.45
    ang = math.degrees(math.atan2(rise, sy * 0.5))
    b.add_rounded_box((sx * 0.94, sy * 0.94, rise * 1.15), loc=(x, y, z + sz + rise * 0.45), bevel=0.05, swatch=wall_sw, taper_top=0.08)
    b.add_rounded_box((sx + 0.55, sy * 0.65 + 0.32, 0.24), loc=(x, y - sy * 0.28, z + sz + rise * 0.56), rot_deg=(ang, 0, 0), bevel=0.07, swatch=roof_sw)
    b.add_rounded_box((sx + 0.55, sy * 0.65 + 0.32, 0.24), loc=(x, y + sy * 0.28, z + sz + rise * 0.56), rot_deg=(-ang, 0, 0), bevel=0.07, swatch=roof_sw)
    b.add_capsule((x - sx * 0.5 - 0.28, y, z + sz + rise * 1.08), (x + sx * 0.5 + 0.28, y, z + sz + rise * 1.08), 0.11, 0.11, segs=10, swatch=trim_sw)
    # Barn double door with crisp white X trim (Tuanzi-sized 1.65m tall!)
    b.add_rounded_box((1.42, 0.20, 1.68), loc=(x, y - sy * 0.50, z + 0.84), bevel=0.04, swatch=trim_sw)
    b.add_rounded_box((1.22, 0.14, 1.50), loc=(x, y - sy * 0.54, z + 0.82), bevel=0.03, swatch="wood_dark")
    b.add_capsule((x - 0.55, y - sy * 0.60, z + 0.14), (x + 0.55, y - sy * 0.60, z + 1.48), 0.045, 0.045, segs=6, swatch=trim_sw)
    b.add_capsule((x + 0.55, y - sy * 0.60, z + 0.14), (x - 0.55, y - sy * 0.60, z + 1.48), 0.045, 0.045, segs=6, swatch=trim_sw)
    if sz >= 2.2:
        b.add_round_window((x, y - sy * 0.50, z + sz + 0.18), radius=0.34, frame_sw=trim_sw)


def add_grain_silo(b, loc, radius=1.05, height=4.15, roof_sw="roof_caramel"):
    """Round cozy stone/timber grain silo tower with conical dome cap."""
    x, y, z = loc
    b.add_cylinder(radius, radius * 0.94, height, segs=22, loc=(x, y, z + height * 0.5), bevel_caps=0.05, swatch="stone_warm")
    for hz in (height * 0.30, height * 0.66):
        b.add_torus(radius * 0.99, 0.06, major_segs=20, minor_segs=6, loc=(x, y, z + hz), swatch="wood_mid")
    prof = [(0, 0), (radius * 1.12, 0), (radius * 1.14, 0.14), (radius * 0.78, 0.72), (0, 1.25)]
    b.add_lathe(prof, segs=20, loc=(x, y, z + height - 0.04), swatch=roof_sw)
    b.add_sphere(0.14, loc=(x, y, z + height + 1.28), swatch="gold_bell")


def add_windmill_tower(b, loc, height=5.15, roof_sw="mushroom_red", wall_sw="cream_wall"):
    """Iconic fairytale farm windmill tower with 4 big wooden canvas sails facing -Y!"""
    x, y, z = loc
    # Stone base plinth + tapered cream tower
    b.add_cylinder(1.52, 1.38, 1.15, segs=20, loc=(x, y, z + 0.58), bevel_caps=0.05, swatch="stone_light")
    b.add_cylinder(1.36, 0.98, height - 1.10, segs=20, loc=(x, y, z + 1.10 + (height - 1.10) * 0.5), bevel_caps=0.04, swatch=wall_sw)
    # Conical shingle cap + golden spire
    cap_z = z + height - 0.05
    prof = [(0, 0), (1.18, 0), (1.20, 0.14), (0.85, 0.72), (0.35, 1.22), (0, 1.48)]
    b.add_lathe(prof, segs=20, loc=(x, y, cap_z), swatch=roof_sw)
    b.add_sphere(0.16, loc=(x, y, cap_z + 1.52), swatch="gold_bell")
    # Cozy arched doorway & glowing upper window
    b.add_arched_door((x, y - 1.38, z), width=1.10, height=1.60)
    b.add_round_window((x, y - 1.14, z + 2.85), radius=0.34)
    # Hero Windmill Hub & 4 Canvas Lattice Sails (at z + height - 0.65, facing -Y!)
    hub_y = y - 1.15
    hub_z = z + height - 0.62
    b.add_cylinder(0.24, 0.24, 0.55, segs=14, loc=(x, hub_y, hub_z), rot_deg=(90, 0, 0), swatch="wood_dark")
    b.add_sphere(0.22, loc=(x, hub_y - 0.26, hub_z), swatch="gold_bell")
    sail_y = hub_y - 0.24
    for i in range(4):
        ang = math.radians(32 + i * 90)
        ca, sa = math.cos(ang), math.sin(ang)
        # Main spar (1.88m radius clears neighboring barns with crisp margin!)
        b.add_capsule((x, sail_y, hub_z), (x + ca * 1.88, sail_y, hub_z + sa * 1.88), 0.062, 0.048, segs=8, swatch="wood_mid")
        # Plump cream canvas sail frame beside spar
        mid_x = x + ca * 1.12 - sa * 0.24
        mid_z = hub_z + sa * 1.12 + ca * 0.24
        b.add_rounded_box((1.34, 0.07, 0.48), loc=(mid_x, sail_y - 0.04, mid_z),
                          rot_deg=(0, -math.degrees(ang), 0), bevel=0.02, swatch="plaza_cream")


def add_farm_perimeter_fence(b, half=3.68, gate_w=2.15, swatch="wood_light", z0=0.10):
    """Chunky 8x8m farm perimeter fence with wide welcoming front gate!"""
    b.add_picket_fence((-half, -half, z0), (-gate_w * 0.5, -half, z0), height=0.72, spacing=0.52, swatch=swatch)
    b.add_picket_fence(( gate_w * 0.5, -half, z0), ( half, -half, z0), height=0.72, spacing=0.52, swatch=swatch)
    b.add_picket_fence((-half, -half, z0), (-half, half, z0), height=0.72, spacing=0.56, swatch=swatch)
    b.add_picket_fence(( half, -half, z0), ( half, half, z0), height=0.72, spacing=0.56, swatch=swatch)
    b.add_picket_fence((-half,  half, z0), ( half, half, z0), height=0.72, spacing=0.56, swatch=swatch)


def add_mini_well(b, loc):
    x, y, z = loc
    b.add_cylinder(0.62, 0.58, 0.68, segs=14, loc=(x, y, z + 0.34), bevel_caps=0.05, swatch="stone_light")
    b.add_cylinder(0.46, 0.46, 0.08, segs=12, loc=(x, y, z + 0.66), swatch="water_clear")
    for sx in (-0.52, 0.52):
        b.add_capsule((x + sx, y, z + 0.60), (x + sx, y, z + 1.55), 0.06, 0.055, segs=8, swatch="wood_mid")
    b.add_rounded_box((1.35, 0.68, 0.14), loc=(x, y - 0.24, z + 1.72), rot_deg=(28, 0, 0), bevel=0.04, swatch="roof_caramel")
    b.add_rounded_box((1.35, 0.68, 0.14), loc=(x, y + 0.24, z + 1.72), rot_deg=(-28, 0, 0), bevel=0.04, swatch="roof_caramel")


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR WHEAT FARM (8x8m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_farm_lv1(var):
    b = ChibiBuilder(f"B_WheatFarm_Lv1_{var}")
    th = THEMES[var]
    b.add_rounded_box((7.65, 7.65, 0.12), loc=(0, 0, 0.06), bevel=0.05, segments=1, swatch="grass_bright")
    z0 = 0.12
    add_farm_perimeter_fence(b, half=3.62, gate_w=2.25, swatch="wood_light" if var != "C" else "white_clean")

    if var == "A":
        add_wheat_patch(b, -0.75, 0.15, 4.95, 5.10, rows=4, cols=7, z0=z0)
        add_scarecrow(b, (2.35, 1.85, z0), tunic_sw="sky_pastel")
        add_hay_bales(b, (2.25, -0.85, z0), count=3)
        b.add_cylinder(0.28, 0.34, 0.55, segs=12, loc=(2.45, -2.25, z0 + 0.28), swatch="wood_mid")
        b.add_cylinder(0.29, 0.29, 0.06, segs=12, loc=(2.45, -2.25, z0 + 0.54), swatch="water_clear")

    elif var == "B":
        # Symmetrical twin wheat plots + central dirt lane + sunny scarecrow & sunflower tufts
        add_wheat_patch(b, -1.95, 0.25, 2.75, 5.05, rows=4, cols=4, z0=z0)
        add_wheat_patch(b,  1.95, 0.25, 2.75, 5.05, rows=4, cols=4, z0=z0)
        add_scarecrow(b, (0.0, 2.35, z0), tunic_sw="roof_sage", hat_sw="straw_hat")
        add_hay_bales(b, (0.0, 0.25, z0), count=2)
        for sx in (-1.45, 1.45):
            b.add_flower_tuft((sx, -2.85, z0), scale=1.55, flower_sw="tulip_yellow", num_blooms=5)

    elif var == "C":
        # Diagonal brook channel corner + lush wheat & lavender border!
        add_wheat_patch(b, -0.85, 0.65, 4.85, 4.45, rows=4, cols=7, z0=z0)
        # Cute little brook water corner front-right
        b.add_rounded_box((2.15, 2.35, 0.08), loc=(2.25, -1.85, z0 + 0.04), bevel=0.10, swatch="water_clear")
        b.add_rounded_box((1.55, 0.95, 0.14), loc=(2.25, -1.85, z0 + 0.14), rot_deg=(0, 0, 15), bevel=0.04, swatch="wood_light")
        add_scarecrow(b, (2.45, 1.95, z0), tunic_sw="lavender_purple")
        for gx in (-2.4, -1.2, 0.0):
            b.add_flower_tuft((gx, -2.75, z0), scale=1.45, flower_sw="lavender_purple", num_blooms=4)

    else:  # var == "D"
        # Wheat rows + big autumn pumpkin patch & harvest bales!
        add_wheat_patch(b, 0.65, 0.55, 5.05, 4.55, rows=4, cols=7, z0=z0)
        add_pumpkins(b, (-2.35, -1.55, z0))
        add_pumpkins(b, (-2.35,  0.55, z0))
        add_scarecrow(b, (-2.35, 2.15, z0), tunic_sw="maple_orange")
        add_hay_bales(b, (2.15, -2.25, z0), count=2)

    return b.build_object(ground_to_zero=True)


def build_farm_lv2(var):
    b = ChibiBuilder(f"B_WheatFarm_Lv2_{var}")
    th = THEMES[var]
    b.add_rounded_box((7.70, 7.70, 0.14), loc=(0, 0, 0.07), bevel=0.05, segments=1, swatch="grass_bright")
    z0 = 0.14
    add_farm_perimeter_fence(b, half=3.66, gate_w=2.25, swatch=th["trim"])

    if var == "A":
        add_farm_barn(b, (-1.85, 1.85, z0), (2.75, 2.25, 2.05), th["barn"], th["roof"], th["trim"])
        add_wheat_patch(b, 1.45, 0.45, 3.35, 5.25, rows=4, cols=5, z0=z0)
        add_scarecrow(b, (-1.95, -1.65, z0), tunic_sw="sky_pastel")
        add_hay_bales(b, (-0.35, -2.15, z0), count=3)

    elif var == "B":
        add_mini_well(b, (-2.25, -1.65, z0))
        add_farm_barn(b, (1.85, 1.85, z0), (2.65, 2.25, 2.05), th["barn"], th["roof"], th["trim"])
        add_wheat_patch(b, -1.45, 0.95, 3.35, 4.15, rows=3, cols=5, z0=z0)
        add_scarecrow(b, (1.95, -1.65, z0), tunic_sw="roof_sage")
        add_hay_bales(b, (0.45, -2.25, z0), count=2)

    elif var == "C":
        add_farm_barn(b, (0.0, 2.05, z0), (3.15, 2.15, 2.05), th["barn"], th["roof"], th["trim"])
        add_wheat_patch(b, -1.85, -1.05, 2.85, 3.25, rows=3, cols=4, z0=z0)
        add_wheat_patch(b,  1.85, -1.05, 2.85, 3.25, rows=3, cols=4, z0=z0)
        add_scarecrow(b, (2.45, 2.05, z0), tunic_sw="lavender_purple")
        add_mini_well(b, (-2.45, 2.05, z0))

    else:  # var == "D"
        add_farm_barn(b, (-1.75, 1.85, z0), (2.75, 2.25, 2.05), th["barn"], th["roof"], th["trim"])
        add_wheat_patch(b, 1.55, 0.75, 3.25, 4.65, rows=4, cols=5, z0=z0)
        add_pumpkins(b, (-2.15, -1.35, z0))
        add_pumpkins(b, (-0.65, -2.15, z0))
        add_scarecrow(b, (1.95, -2.25, z0), tunic_sw="maple_orange")
        add_hay_bales(b, (2.35, -1.85, z0), count=2)

    return b.build_object(ground_to_zero=True)


def build_farm_lv3(var):
    b = ChibiBuilder(f"B_WheatFarm_Lv3_{var}")
    th = THEMES[var]
    b.add_rounded_box((7.78, 7.78, 0.16), loc=(0, 0, 0.08), bevel=0.05, segments=1, swatch="grass_bright")
    z0 = 0.16
    add_farm_perimeter_fence(b, half=3.70, gate_w=2.35, swatch=th["trim"])

    if var == "A":
        # Big Red Barn + Round Silo + Lush Golden Wheat Field!
        add_farm_barn(b, (-1.35, 1.75, z0), (3.45, 2.55, 2.65), th["barn"], th["roof"], th["trim"])
        add_grain_silo(b, (1.95, 2.05, z0), radius=1.08, height=4.15, roof_sw=th["roof"])
        add_wheat_patch(b, -1.45, -1.35, 3.65, 3.15, rows=3, cols=5, z0=z0)
        add_hay_bales(b, (1.85, -1.35, z0), count=3)
        add_scarecrow(b, (2.55, -2.45, z0), tunic_sw="sky_pastel")
        add_mini_well(b, (2.15, -0.05, z0))

    elif var == "B":
        # Twin Stone Grain Silos + Cozy Sage Farmhouse + Wide Sunlit Wheat Field!
        add_grain_silo(b, (-2.25, 2.05, z0), radius=1.05, height=4.35, roof_sw=th["roof"])
        add_farm_barn(b, (0.95, 1.85, z0), (3.45, 2.45, 2.55), th["barn"], th["roof"], th["trim"])
        add_wheat_patch(b, 0.0, -1.35, 5.85, 3.05, rows=3, cols=8, z0=z0)
        add_scarecrow(b, (-2.55, 0.25, z0), tunic_sw="roof_sage")
        add_hay_bales(b, (2.35, -2.35, z0), count=2)

    elif var == "C":
        # Slate Farmhouse + Stone Brook & Arched Wooden Footbridge + Wheat & Lavender!
        add_farm_barn(b, (-1.45, 1.78, z0), (3.35, 2.55, 2.60), th["barn"], th["roof"], th["trim"])
        add_grain_silo(b, (1.88, 1.95, z0), radius=1.02, height=4.05, roof_sw=th["roof"])
        add_wheat_patch(b, -1.65, -1.35, 3.45, 3.05, rows=3, cols=5, z0=z0)
        # Sparkling brook & arched wooden bridge on front-right!
        b.add_rounded_box((2.55, 2.85, 0.10), loc=(1.95, -1.45, z0 + 0.04), bevel=0.12, swatch="water_clear")
        b.add_rounded_box((2.15, 1.15, 0.16), loc=(1.95, -1.45, z0 + 0.28), bevel=0.05, swatch="wood_light")
        b.add_picket_fence((0.95, -1.98, z0 + 0.30), (2.95, -1.98, z0 + 0.30), height=0.45, spacing=0.35, swatch="white_clean")
        b.add_picket_fence((0.95, -0.92, z0 + 0.30), (2.95, -0.92, z0 + 0.30), height=0.45, spacing=0.35, swatch="white_clean")
        add_scarecrow(b, (2.65, 0.35, z0), tunic_sw="lavender_purple")

    else:  # var == "D"
        # Warm Peach Harvest Barn + Silo + Pumpkin Patch + Loaded Harvest Hay-Stack!
        add_farm_barn(b, (1.35, 1.75, z0), (3.45, 2.55, 2.65), th["barn"], th["roof"], th["trim"])
        add_grain_silo(b, (-1.95, 2.05, z0), radius=1.08, height=4.15, roof_sw=th["roof"])
        add_wheat_patch(b, 1.35, -1.35, 3.75, 3.15, rows=3, cols=5, z0=z0)
        add_pumpkins(b, (-2.15, -1.15, z0))
        add_pumpkins(b, (-1.65, -2.25, z0))
        add_hay_bales(b, (-2.45, 0.25, z0), count=3)
        add_scarecrow(b, (-0.55, -2.45, z0), tunic_sw="maple_orange")

    return b.build_object(ground_to_zero=True)


def build_farm_lv4(var):
    b = ChibiBuilder(f"B_WheatFarm_Lv4_{var}")
    th = THEMES[var]
    b.add_rounded_box((7.86, 7.86, 0.18), loc=(0, 0, 0.09), bevel=0.06, segments=1, swatch="grass_bright")
    z0 = 0.18
    add_farm_perimeter_fence(b, half=3.74, gate_w=2.45, swatch=th["trim"])

    if var == "A":
        # GRAND WINDMILL & RED BARN ESTATE!
        add_windmill_tower(b, (-1.92, 1.65, z0), height=5.55, roof_sw="mushroom_red", wall_sw="cream_wall")
        add_farm_barn(b, (1.68, 1.65, z0), (3.05, 2.55, 2.60), th["barn"], th["roof"], th["trim"])
        add_wheat_patch(b, -1.55, -1.45, 3.65, 3.05, rows=3, cols=5, z0=z0)
        add_wheat_patch(b,  1.95, -1.45, 2.55, 3.05, rows=3, cols=4, z0=z0)
        add_hay_bales(b, (0.25, -2.45, z0), count=3)
        add_scarecrow(b, (0.15, 0.25, z0), tunic_sw="sky_pastel")

    elif var == "B":
        # GRAND SUNFLOWER WINDMILL & DOUBLE SILO ESTATE!
        add_windmill_tower(b, (0.0, 1.85, z0), height=5.55, roof_sw="roof_sage", wall_sw="butter_wall")
        add_grain_silo(b, (-2.35, 1.85, z0), radius=1.02, height=4.25, roof_sw="roof_caramel")
        add_grain_silo(b, ( 2.35, 1.85, z0), radius=1.02, height=4.25, roof_sw="roof_caramel")
        add_wheat_patch(b, -1.85, -1.45, 3.15, 3.05, rows=3, cols=5, z0=z0)
        add_wheat_patch(b,  1.85, -1.45, 3.15, 3.05, rows=3, cols=5, z0=z0)
        add_mini_well(b, (0.0, -1.45, z0))
        add_scarecrow(b, (-2.55, -3.10, z0), tunic_sw="roof_sage")
        add_hay_bales(b, (2.15, -3.05, z0), count=2)

    elif var == "C":
        # GRAND RIVERSIDE SLATE WINDMILL & BROOK-BRIDGE FARM!
        add_windmill_tower(b, (1.65, 1.65, z0), height=5.35, roof_sw="roof_slate", wall_sw="cream_wall")
        add_farm_barn(b, (-1.65, 1.65, z0), (3.15, 2.55, 2.65), th["barn"], th["roof"], th["trim"])
        add_wheat_patch(b, -1.65, -1.45, 3.55, 3.05, rows=3, cols=5, z0=z0)
        b.add_rounded_box((2.75, 2.95, 0.12), loc=(1.85, -1.45, z0 + 0.05), bevel=0.14, swatch="water_clear")
        b.add_rounded_box((2.25, 1.25, 0.18), loc=(1.85, -1.45, z0 + 0.32), bevel=0.05, swatch="wood_light")
        b.add_picket_fence((0.80, -2.02, z0 + 0.34), (2.90, -2.02, z0 + 0.34), height=0.46, spacing=0.35, swatch="white_clean")
        b.add_picket_fence((0.80, -0.88, z0 + 0.34), (2.90, -0.88, z0 + 0.34), height=0.46, spacing=0.35, swatch="white_clean")
        add_scarecrow(b, (0.0, -2.85, z0), tunic_sw="lavender_purple")

    else:  # var == "D"
        # GRAND AUTUMN HARVEST WINDMILL & PUMPKIN MANOR FARM!
        add_windmill_tower(b, (-1.90, 1.65, z0), height=5.55, roof_sw="roof_peach", wall_sw="wall_peach")
        add_farm_barn(b, (1.68, 1.65, z0), (3.05, 2.55, 2.60), th["barn"], th["roof"], th["trim"])
        add_wheat_patch(b, 1.55, -1.45, 3.65, 3.05, rows=3, cols=5, z0=z0)
        add_pumpkins(b, (-2.15, -1.15, z0))
        add_pumpkins(b, (-1.45, -2.25, z0))
        add_hay_bales(b, (-2.45, -2.25, z0), count=3)
        add_scarecrow(b, (-0.15, -0.45, z0), tunic_sw="maple_orange")

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Stage 1: Building 16 B_WheatFarm Variants (8x8m, {VERSION}) ===")
    clear_scene()
    ensure_palette_texture(force_rebuild=False)

    builders = {1: build_farm_lv1, 2: build_farm_lv2, 3: build_farm_lv3, 4: build_farm_lv4}
    grid_objs = {}
    all_objs = []
    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = builders[lv](var)
            xs = [v.co.x for v in obj.data.vertices]
            ys = [v.co.y for v in obj.data.vertices]
            dx, dy = max(xs) - min(xs), max(ys) - min(ys)
            assert dx <= 8.05 and dy <= 8.05, f"{obj.name} exceeded 8m: {dx:.2f}x{dy:.2f}m"
            export_unity_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK_DIR, "Pack1_B_WheatFarm.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_B_WheatFarm_{VERSION}.blend"))

    studio_objs, cam_obj = setup_studio(floor_radius=36.0)
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")
    for o in all_objs:
        o.hide_render = True
    rig, _ = append_tuanzi_reference((0.0, -3.55, 0.14), -8.0)

    cell = 420
    sheet = np.zeros((cell * 4, cell * 4, 4), dtype=np.float32)
    for r_idx, lv in enumerate((1, 2, 3, 4)):
        for c_idx, var in enumerate(("A", "B", "C", "D")):
            obj = grid_objs[(lv, var)]
            obj.hide_render = False
            rig.location = (0.0, -3.55, 0.14)
            bpy.context.view_layer.update()
            dist = 15.8 + (lv - 1) * 1.15
            tz = 1.65 + (lv - 1) * 0.65
            aim_camera(cam_obj, (dist * 0.56, -dist * 0.84, tz + 4.4), (0.0, 0.0, tz), lens=48.0)
            sheet[r_idx * cell:(r_idx + 1) * cell, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
            obj.hide_render = True
    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_B_WheatFarm_16Matrix.png"))

    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] 16 B_WheatFarm Variants ({VERSION}) built & verified!")


if __name__ == "__main__":
    main()
