"""
Build & self-verify the 5 core 1-star Pack1 buildings for 《唐唐笨笨团团镇》 (S3):
  1. B_MushroomCottage (3x3, Residential)
  2. B_LumberCamp      (3x3, Wood Gathering)
  3. B_WheatFarm       (4x4, Wheat Farming)
  4. B_CozyBakery      (3x3, Bread Production)
  5. B_TownPlaza       (4x4, Mayor Recruitment Plaza)

Run via:
  D:\blender\blender.exe --background --python build_pack1_buildings.py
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


# ---------------------------------------------------------------------------
# 1. B_MushroomCottage (3x3 — Cozy Red-Spotted Mushroom Home for 3 Tuanzis)
# ---------------------------------------------------------------------------
def build_mushroom_cottage():
    b = ChibiBuilder("B_MushroomCottage")

    # Cozy stone foundation ring pad (fits inside 3x3: r=1.34m)
    b.add_cylinder(r_bot=1.36, r_top=1.30, height=0.14, segs=24, loc=(0, 0, 0.07), bevel_caps=0.04, swatch="stone_warm")
    # Decorative cobblestone rim nuggets around base
    for i in range(14):
        ang = 2 * math.pi * i / 14.0
        if -math.pi * 0.65 < ang < -math.pi * 0.35:
            continue  # Leave front doorstep open
        cx, cy = math.cos(ang) * 1.24, math.sin(ang) * 1.24
        b.add_sphere((0.16, 0.14, 0.09), loc=(cx, cy, 0.09), rot_deg=(0, 0, math.degrees(ang)),
                     u_segs=12, v_segs=8, swatch="stone_light" if i % 2 == 0 else "stone_mid")

    # Plump organic mushroom stem house body (soft inward waist, cozy rounded bulge)
    stem_profile = [
        (1.06, 0.10),
        (1.09, 0.45),
        (1.04, 0.90),
        (0.95, 1.35),
        (0.90, 1.68),
        (0.0,  1.72),
    ]
    b.add_lathe(stem_profile, segs=28, swatch="cream_wall")

    # Juicy giant strawberry-red mushroom cap dome (overhangs to r=1.42m!)
    cap_profile = [
        (0.0,  1.62),
        (0.92, 1.58),
        (1.34, 1.56),
        (1.42, 1.68),
        (1.38, 1.92),
        (1.20, 2.25),
        (0.88, 2.55),
        (0.46, 2.75),
        (0.0,  2.84),
    ]
    b.add_lathe(cap_profile, segs=32, swatch="mushroom_red")

    # Soft cream gills collar tucked cleanly beneath cap rim
    b.add_torus(major_r=1.08, minor_r=0.14, major_segs=24, minor_segs=10,
                loc=(0, 0, 1.58), scale=(1.0, 1.0, 0.65), swatch="butter_wall")

    # 9 plump raised cream-white mushroom cap polka dots seated cleanly ON the outer red dome surface!
    # Cap outer radius at z=2.05 is ~1.30m, at z=2.35 is ~1.12m, at z=2.66 is ~0.68m
    spot_specs = [
        # (azimuth_deg, z, dome_r, spot_r, tilt_deg)
        ( -90, 2.08, 1.30, 0.25, 42),  # Front center hero dot (-Y)
        (-138, 2.02, 1.32, 0.22, 46),  # Front-left
        ( -42, 2.02, 1.32, 0.22, 46),  # Front-right
        (-175, 2.12, 1.26, 0.23, 42),  # Left flank
        (  10, 2.08, 1.29, 0.21, 44),  # Right flank
        ( 132, 2.08, 1.29, 0.24, 44),  # Back-left
        (  56, 2.12, 1.26, 0.22, 42),  # Back-right
        (-112, 2.58, 0.78, 0.20, 24),  # Upper front crown
        (  85, 2.56, 0.80, 0.20, 24),  # Upper back crown
    ]
    for az_deg, sz, r_surf, sr, tilt in spot_specs:
        az = math.radians(az_deg)
        # Push slightly outward (+0.02m) along surface normal so every dot pops vibrantly!
        sx = math.cos(az) * (r_surf + 0.015)
        sy = math.sin(az) * (r_surf + 0.015)
        b.add_sphere((sr, sr, sr * 0.45), loc=(sx, sy, sz), rot_deg=(tilt, 0, az_deg + 90),
                     u_segs=14, v_segs=10, swatch="white_clean")

    # Cozy arched wooden front door (y=-1.04, door height ~1.26m so 1.0m Tuanzi fits adorably!)
    b.add_rounded_box((0.92, 0.22, 1.02), loc=(0, -1.00, 0.60), bevel=0.07, swatch="wood_mid")
    b.add_cylinder(r_bot=0.46, r_top=0.46, height=0.22, segs=20, loc=(0, -1.00, 1.05),
                   rot_deg=(90, 0, 0), bevel_caps=0.05, swatch="wood_mid")
    # Recessed darker wooden door panel + round brass doorknob
    b.add_rounded_box((0.72, 0.14, 0.90), loc=(0, -1.07, 0.57), bevel=0.04, swatch="wood_dark")
    b.add_cylinder(r_bot=0.36, r_top=0.36, height=0.14, segs=18, loc=(0, -1.07, 0.98),
                   rot_deg=(90, 0, 0), bevel_caps=0.03, swatch="wood_dark")
    b.add_sphere(0.06, loc=(0.22, -1.16, 0.62), u_segs=12, v_segs=8, swatch="gold_bell")
    # Cute rounded wood doorstep
    b.add_rounded_box((0.96, 0.36, 0.13), loc=(0, -1.24, 0.08), bevel=0.05, swatch="stone_light")

    # 2 warm glowing round cottage windows on left & right front-flank walls
    for side in (-1.0, 1.0):
        ang = math.radians(side * 60.0)
        wx = math.sin(ang) * 1.01
        wy = -math.cos(ang) * 1.01
        rot_z = side * 60.0
        # Chunky wooden circular window frame
        b.add_torus(major_r=0.25, minor_r=0.055, major_segs=18, minor_segs=8,
                    loc=(wx, wy, 0.92), rot_deg=(90, 0, rot_z), swatch="window_frame")
        # Warm glowing glass pane (mat_index = 1!)
        b.add_cylinder(r_bot=0.23, r_top=0.23, height=0.06, segs=16,
                       loc=(wx * 0.98, wy * 0.98, 0.92), rot_deg=(90, 0, rot_z),
                       bevel_caps=0.01, swatch="window_glow", mat_index=1)
        # Cute flowerbox under window with tiny colorful blooms
        fx, fy = math.sin(ang) * 1.10, -math.cos(ang) * 1.10
        b.add_rounded_box((0.46, 0.18, 0.16), loc=(fx, fy, 0.60), rot_deg=(0, 0, rot_z), bevel=0.03, swatch="wood_light")
        for off_x, f_sw in ((-0.12, "sakura_pink"), (0.0, "gold_bell"), (0.12, "sakura_pink")):
            bx = fx + math.cos(ang) * off_x
            by = fy + math.sin(ang) * off_x
            b.add_sphere(0.065, loc=(bx, by, 0.71), u_segs=10, v_segs=8, swatch="grass_bright")
            b.add_sphere(0.045, loc=(bx, by, 0.76), u_segs=10, v_segs=8, swatch=f_sw)

    # Whimsical tilted brick chimney poking out the right mushroom slope
    b.add_rounded_box((0.34, 0.34, 0.78), loc=(0.76, 0.18, 2.52), rot_deg=(4, 14, 0), bevel=0.05, swatch="brick_warm")
    b.add_rounded_box((0.44, 0.44, 0.14), loc=(0.85, 0.15, 2.90), rot_deg=(4, 14, 0), bevel=0.04, swatch="stone_warm")

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# 2. B_LumberCamp (3x3 — Rustic Timber Shelter + Chopping Stump + Log Pile)
# ---------------------------------------------------------------------------
def build_lumber_camp():
    b = ChibiBuilder("B_LumberCamp")

    # Cozy earth & timber work yard pad (2.78m x 2.78m)
    b.add_rounded_box((2.78, 2.78, 0.12), loc=(0, 0, 0.06), bevel=0.05, swatch="soil_warm")
    b.add_rounded_box((2.52, 1.32, 0.10), loc=(0, 0.60, 0.12), bevel=0.03, swatch="wood_light")

    # Open timber shelter posts (4 chunky rounded oak posts on back half)
    posts = [
        (-1.08, 0.06, 1.72), (1.08, 0.06, 1.72),
        (-1.08, 1.12, 1.48), (1.08, 1.12, 1.48),
    ]
    for px, py, ph in posts:
        b.add_cylinder(r_bot=0.105, r_top=0.095, height=ph, segs=14,
                       loc=(px, py, 0.12 + ph * 0.5), bevel_caps=0.025, swatch="wood_mid")

    # Cross beams supporting sloped cabin roof
    b.add_capsule((-1.20, 0.06, 1.82), (1.20, 0.06, 1.82), 0.08, 0.08, segs=12, swatch="wood_dark")
    b.add_capsule((-1.20, 1.12, 1.58), (1.20, 1.12, 1.58), 0.08, 0.08, segs=12, swatch="wood_dark")
    for rx in (-0.95, -0.32, 0.32, 0.95):
        b.add_capsule((rx, -0.14, 1.94), (rx, 1.32, 1.60), 0.065, 0.065, segs=10, swatch="wood_mid")

    # Plump overlapping wooden shingle planks on pitched roof (tilted gently toward back)
    for i in range(5):
        ty = -0.10 + i * 0.34
        tz = 2.02 - i * 0.082
        b.add_rounded_box((2.64, 0.40, 0.11), loc=(0, ty, tz), rot_deg=(-13.5, 0, 0),
                          bevel=0.035, swatch="roof_caramel" if i % 2 == 0 else "wood_mid")

    # Cozy wooden back rail & hanging warm lantern under front eaves
    b.add_rounded_box((2.16, 0.12, 0.52), loc=(0, 1.12, 0.58), bevel=0.03, swatch="wood_light")
    b.add_capsule((-0.82, 0.02, 1.80), (-0.82, 0.02, 1.54), 0.02, 0.02, segs=8, swatch="wood_dark")
    b.add_cylinder(r_bot=0.11, r_top=0.09, height=0.20, segs=12, loc=(-0.82, 0.02, 1.42),
                   bevel_caps=0.02, swatch="window_glow", mat_index=1)
    b.add_cylinder(r_bot=0.14, r_top=0.06, height=0.08, segs=12, loc=(-0.82, 0.02, 1.54),
                   bevel_caps=0.015, swatch="wood_dark")

    # HERO Chopping Stump (front-left) + Chunky Cartoon Axe embedded at playful angle!
    stump_x, stump_y = -0.58, -0.66
    b.add_cylinder(r_bot=0.40, r_top=0.34, height=0.52, segs=18, loc=(stump_x, stump_y, 0.34),
                   bevel_caps=0.04, swatch="bark_brown")
    b.add_cylinder(r_bot=0.31, r_top=0.31, height=0.05, segs=18, loc=(stump_x, stump_y, 0.59),
                   bevel_caps=0.015, swatch="log_cut")
    # Cartoon axe: rounded blade wedged into stump + plump curved wooden handle!
    b.add_rounded_box((0.28, 0.07, 0.22), loc=(stump_x + 0.04, stump_y - 0.02, 0.68),
                      rot_deg=(0, -24, 15), bevel=0.025, swatch="metal_soft")
    b.add_capsule((stump_x + 0.10, stump_y - 0.02, 0.68), (stump_x + 0.44, stump_y - 0.14, 1.18),
                  0.042, 0.048, segs=12, swatch="wood_light")

    # Stacked Plump Fresh-Cut Log Pyramid (front-right: 3 bottom, 2 mid, 1 top)
    log_positions = [
        (0.42, -0.52, 0.25), (0.74, -0.52, 0.25), (1.06, -0.52, 0.25),
        (0.58, -0.52, 0.51), (0.90, -0.52, 0.51),
        (0.74, -0.52, 0.77),
    ]
    for lx, ly, lz in log_positions:
        b.add_cylinder(r_bot=0.145, r_top=0.145, height=0.92, segs=14, loc=(lx, ly, lz),
                       rot_deg=(90, 0, 4), bevel_caps=0.025, swatch="bark_brown")
        # Bright creamy cut ends on front & back
        b.add_cylinder(r_bot=0.115, r_top=0.115, height=0.95, segs=12, loc=(lx, ly, lz),
                       rot_deg=(90, 0, 4), bevel_caps=0.01, swatch="log_cut")

    # Log rack side stakes holding log pile neatly
    for sx in (0.24, 1.24):
        b.add_capsule((sx, -0.82, 0.10), (sx, -0.82, 0.68), 0.045, 0.04, segs=10, swatch="wood_dark")
        b.add_capsule((sx, -0.22, 0.10), (sx, -0.22, 0.68), 0.045, 0.04, segs=10, swatch="wood_dark")

    # Cute timber sign post at front-left entrance
    b.add_capsule((-1.15, -1.06, 0.10), (-1.15, -1.06, 0.92), 0.055, 0.05, segs=10, swatch="wood_dark")
    b.add_rounded_box((0.52, 0.08, 0.30), loc=(-1.12, -1.10, 0.84), rot_deg=(0, 0, 8), bevel=0.025, swatch="wood_light")

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# 3. B_WheatFarm (4x4 — Golden Wheat Rows + Mini Scarecrow + Hay Bales)
# ---------------------------------------------------------------------------
def build_wheat_farm():
    b = ChibiBuilder("B_WheatFarm")

    # Soft pastel grass base border (3.82m x 3.82m)
    b.add_rounded_box((3.82, 3.82, 0.10), loc=(0, 0, 0.05), bevel=0.04, swatch="grass_bright")

    # 3 plump raised warm-soil tilled furrows
    for row_y in (-0.82, 0.06, 0.94):
        b.add_rounded_box((2.92, 0.62, 0.16), loc=(-0.18, row_y, 0.12), bevel=0.07, swatch="soil_warm")

    # Lush clusters of plump golden wheat stalks along the 3 furrows (21 bunches!)
    for row_idx, row_y in enumerate((-0.82, 0.06, 0.94)):
        for col_idx in range(7):
            # Leave corner spot in back-right for adorable Scarecrow!
            if row_idx == 2 and col_idx >= 5:
                continue
            wx = -1.36 + col_idx * 0.40 + (row_idx % 2) * 0.06
            wy = row_y + math.sin(col_idx * 1.7 + row_idx) * 0.08
            # 3 curved golden stalks per wheat tuft
            for k in range(3):
                ang = (k * 2.1 + col_idx * 0.7)
                dx, dy = math.cos(ang) * 0.07, math.sin(ang) * 0.07
                h = 0.62 + (k % 2) * 0.12
                b.add_capsule((wx + dx * 0.4, wy + dy * 0.4, 0.16),
                              (wx + dx * 1.4, wy + dy * 1.4, 0.16 + h),
                              0.024, 0.018, segs=8, swatch="sprout_green")
                # Plump drooping golden wheat head ear
                b.add_sphere((0.055, 0.055, 0.16),
                             loc=(wx + dx * 1.9, wy + dy * 1.9, 0.18 + h),
                             rot_deg=(18 * math.sin(ang), 18 * math.cos(ang), 0),
                             u_segs=10, v_segs=8, swatch="wheat_gold")

    # ADORABLE MINI CHIBI SCARECROW (back-right corner x=1.18, y=0.98)
    sx, sy = 1.18, 0.98
    b.add_capsule((sx, sy, 0.08), (sx, sy, 1.38), 0.045, 0.04, segs=10, swatch="wood_mid")
    b.add_capsule((sx - 0.44, sy, 1.06), (sx + 0.44, sy, 1.06), 0.036, 0.036, segs=10, swatch="wood_mid")
    # Cute sky-blue tunic body
    b.add_cylinder(r_bot=0.22, r_top=0.14, height=0.44, segs=14, loc=(sx, sy, 0.92), bevel_caps=0.04, swatch="sky_pastel")
    # Plump burlap mochi head
    b.add_sphere((0.20, 0.19, 0.18), loc=(sx, sy, 1.30), u_segs=14, v_segs=10, swatch="butter_wall")
    # Cute miniature conical farmer straw hat tilted playfully!
    hat_prof = [(0.0, 0.0), (0.36, 0.0), (0.34, 0.04), (0.20, 0.09), (0.14, 0.24), (0.0, 0.28)]
    b.add_lathe(hat_prof, segs=18, loc=(sx, sy, 1.42), rot_deg=(-8, 10, 0), swatch="straw_hat")
    b.add_torus(major_r=0.19, minor_r=0.028, major_segs=16, minor_segs=6,
                loc=(sx, sy, 1.49), rot_deg=(-8, 10, 0), swatch="awning_red")

    # Cozy golden hay bales & sky-blue water bucket (front-right & side)
    b.add_cylinder(r_bot=0.28, r_top=0.28, height=0.58, segs=16, loc=(1.22, -0.30, 0.36),
                   rot_deg=(0, 90, 22), bevel_caps=0.05, swatch="wheat_gold")
    b.add_cylinder(r_bot=0.25, r_top=0.25, height=0.54, segs=16, loc=(1.12, 0.24, 0.33),
                   rot_deg=(0, 90, -18), bevel_caps=0.05, swatch="straw_hat")
    # Water bucket
    b.add_cylinder(r_bot=0.14, r_top=0.18, height=0.28, segs=14, loc=(1.32, -0.96, 0.24),
                   bevel_caps=0.02, swatch="wood_mid")
    b.add_cylinder(r_bot=0.15, r_top=0.15, height=0.04, segs=14, loc=(1.32, -0.96, 0.35),
                   bevel_caps=0.01, swatch="sky_pastel")

    # Chunky rounded wooden farm perimeter fence (with wide 1.45m welcoming front entrance!)
    fence_posts = [
        (-1.76, -1.76), (-0.82, -1.76), (0.82, -1.76), (1.76, -1.76),
        (-1.76, -0.58), (-1.76, 0.58), (-1.76, 1.76),
        (1.76, -0.58),  (1.76, 0.58),  (1.76, 1.76),
        (-0.58, 1.76),  (0.58, 1.76),
    ]
    for fx, fy in fence_posts:
        b.add_capsule((fx, fy, 0.10), (fx, fy, 0.66), 0.065, 0.058, segs=10, swatch="wood_light")

    fence_spans = [
        ((-1.76, -1.76), (-0.82, -1.76)),
        ((0.82, -1.76),  (1.76, -1.76)),
        ((-1.76, -1.76), (-1.76, 1.76)),
        ((1.76, -1.76),  (1.76, 1.76)),
        ((-1.76, 1.76),  (1.76, 1.76)),
    ]
    for (x0, y0), (x1, y1) in fence_spans:
        for rz in (0.30, 0.54):
            b.add_capsule((x0, y0, rz), (x1, y1, rz), 0.036, 0.036, segs=8, swatch="wood_light")

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# 4. B_CozyBakery (3x3 — Butter-Cream Bakery + Croissant Sign + Awning)
# ---------------------------------------------------------------------------
def build_cozy_bakery():
    b = ChibiBuilder("B_CozyBakery")

    # Warm cream stone foundation pad (2.78m x 2.78m)
    b.add_rounded_box((2.78, 2.78, 0.14), loc=(0, 0, 0.07), bevel=0.06, swatch="stone_warm")

    # Plump butter-cream cottage body (soft beveled walls + slightly wider cute base)
    b.add_rounded_box((2.22, 1.92, 1.62), loc=(0, 0.12, 0.90), bevel=0.14, segments=3,
                      swatch="butter_wall", taper_top=0.95)

    # Chunky caramel-oak corner beams & stone base skirt
    for sx in (-1.04, 1.04):
        for sy in (-0.78, 1.02):
            b.add_cylinder(r_bot=0.11, r_top=0.10, height=1.60, segs=12, loc=(sx, sy, 0.90),
                           bevel_caps=0.03, swatch="wood_mid")
    b.add_rounded_box((2.32, 2.02, 0.28), loc=(0, 0.12, 0.24), bevel=0.08, swatch="stone_light")

    # Cozy caramel-brown pitched toy roof (two thick rounded roof slopes + ridge cap)
    b.add_rounded_box((2.64, 1.46, 0.22), loc=(0, -0.44, 2.08), rot_deg=(34, 0, 0), bevel=0.08, swatch="roof_caramel")
    b.add_rounded_box((2.64, 1.46, 0.22), loc=(0, 0.68, 2.08), rot_deg=(-34, 0, 0), bevel=0.08, swatch="roof_caramel")
    # Cute rounded roof ridge beam & seamless solid gable wall infill right up to roof peak
    b.add_capsule((-1.32, 0.12, 2.52), (1.32, 0.12, 2.52), 0.12, 0.12, segs=12, swatch="cream_wall")
    b.add_rounded_box((2.14, 1.84, 0.88), loc=(0, 0.12, 2.02), bevel=0.06, swatch="butter_wall", taper_top=0.08)

    # Chunky bakery oven chimney on back-left
    b.add_rounded_box((0.44, 0.44, 1.08), loc=(-0.78, 0.62, 2.48), bevel=0.06, swatch="brick_warm")
    b.add_rounded_box((0.56, 0.56, 0.16), loc=(-0.78, 0.62, 3.04), bevel=0.05, swatch="stone_warm")

    # SIGNATURE GIANT GOLDEN CROISSANT SIGN mounted above front awning (instant silhouette!)
    b.add_rounded_box((1.06, 0.12, 0.50), loc=(-0.22, -0.96, 1.88), bevel=0.05, swatch="wood_dark")
    # 5 plump croissant segments forming an iconic crescent
    crois = [
        (-0.56, -1.04, 1.83, 0.10, 0.12, -32),
        (-0.40, -1.07, 1.90, 0.14, 0.16, -16),
        (-0.22, -1.09, 1.93, 0.17, 0.19,   0),
        (-0.04, -1.07, 1.90, 0.14, 0.16,  16),
        ( 0.12, -1.04, 1.83, 0.10, 0.12,  32),
    ]
    for cx, cy, cz, rx, rz, roll in crois:
        b.add_sphere((rx, 0.11, rz), loc=(cx, cy, cz), rot_deg=(0, roll, 0), u_segs=12, v_segs=10, swatch="bread_crust")

    # Striped Red & Cream Scalloped Bakery Awning (over left display window)
    for i in range(5):
        ax = -0.84 + i * 0.25
        sw = "awning_red" if i % 2 == 0 else "white_clean"
        b.add_rounded_box((0.25, 0.64, 0.10), loc=(ax, -1.08, 1.44), rot_deg=(24, 0, 0), bevel=0.035, swatch=sw)
        b.add_sphere((0.12, 0.08, 0.08), loc=(ax, -1.36, 1.30), u_segs=10, v_segs=8, swatch=sw)

    # Warm Glowing Bakery Display Window + Outdoor Pastry Shelf with Golden Loaves!
    b.add_rounded_box((0.98, 0.14, 0.66), loc=(-0.34, -0.85, 0.96), bevel=0.04, swatch="window_frame")
    b.add_rounded_box((0.84, 0.10, 0.52), loc=(-0.34, -0.88, 0.96), bevel=0.02, swatch="window_glow", mat_index=1)
    # Outdoor wooden counter shelf with 3 plump baked loaves/buns
    b.add_rounded_box((1.04, 0.34, 0.10), loc=(-0.34, -1.04, 0.56), bevel=0.03, swatch="wood_light")
    b.add_sphere((0.17, 0.11, 0.10), loc=(-0.64, -1.06, 0.67), u_segs=12, v_segs=8, swatch="bread_crust")
    b.add_sphere((0.15, 0.11, 0.09), loc=(-0.34, -1.06, 0.66), rot_deg=(0, 0, 12), u_segs=12, v_segs=8, swatch="bread_crust")
    b.add_sphere((0.14, 0.11, 0.10), loc=(-0.06, -1.06, 0.67), u_segs=12, v_segs=8, swatch="wheat_gold")

    # Welcoming arched wooden Bakery door on front-right (height ~1.30m for 1m Tuanzi)
    b.add_rounded_box((0.76, 0.18, 0.96), loc=(0.60, -0.86, 0.58), bevel=0.05, swatch="wood_mid")
    b.add_cylinder(r_bot=0.38, r_top=0.38, height=0.18, segs=16, loc=(0.60, -0.86, 1.02),
                   rot_deg=(90, 0, 0), bevel_caps=0.04, swatch="wood_mid")
    b.add_rounded_box((0.58, 0.12, 0.84), loc=(0.60, -0.91, 0.55), bevel=0.03, swatch="wood_dark")
    # Cute mini window inside door + brass knob
    b.add_sphere((0.14, 0.06, 0.14), loc=(0.60, -0.96, 0.92), u_segs=12, v_segs=8, swatch="window_glow", mat_index=1)
    b.add_sphere(0.05, loc=(0.78, -0.98, 0.58), u_segs=10, v_segs=8, swatch="gold_bell")
    # Doorstep stone
    b.add_rounded_box((0.86, 0.34, 0.12), loc=(0.60, -1.14, 0.08), bevel=0.04, swatch="stone_light")

    # Side glowing round windows
    for side in (-1.0, 1.0):
        b.add_torus(major_r=0.24, minor_r=0.05, major_segs=16, minor_segs=8,
                    loc=(side * 1.12, 0.16, 0.96), rot_deg=(0, 90, 0), swatch="window_frame")
        b.add_cylinder(r_bot=0.22, r_top=0.22, height=0.06, segs=14,
                       loc=(side * 1.10, 0.16, 0.96), rot_deg=(0, 90, 0),
                       bevel_caps=0.01, swatch="window_glow", mat_index=1)

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# 5. B_TownPlaza (4x4 — Mayor Recruitment Bell Pavilion & Notice Board)
# ---------------------------------------------------------------------------
def build_town_plaza():
    b = ChibiBuilder("B_TownPlaza")

    # Plump circular cream-stone plaza terrace (r=1.84m, fits cleanly in 4x4)
    b.add_cylinder(r_bot=1.86, r_top=1.80, height=0.16, segs=24, loc=(0, 0, 0.08), bevel_caps=0.05, swatch="stone_warm")
    b.add_cylinder(r_bot=1.18, r_top=1.12, height=0.10, segs=20, loc=(0, 0.12, 0.20), bevel_caps=0.03, swatch="stone_light")

    # Welcoming front stone steps
    b.add_rounded_box((1.38, 0.42, 0.12), loc=(0, -1.78, 0.06), bevel=0.04, swatch="stone_light")

    # Central Recruitment Bell Pavilion (4 chunky oak pillars + flared red/cream dome + GOLDEN BELL!)
    pav_y = 0.12
    for px in (-0.64, 0.64):
        for py in (-0.64, 0.64):
            b.add_cylinder(r_bot=0.11, r_top=0.095, height=1.82, segs=14,
                           loc=(px, pav_y + py, 1.12), bevel_caps=0.03, swatch="wood_mid")
            # Cute stone pillar plinth
            b.add_cylinder(r_bot=0.16, r_top=0.14, height=0.18, segs=12,
                           loc=(px, pav_y + py, 0.30), bevel_caps=0.03, swatch="stone_warm")

    # Cross timber ring supporting pavilion roof
    b.add_torus(major_r=0.90, minor_r=0.09, major_segs=20, minor_segs=8,
                loc=(0, pav_y, 2.04), swatch="wood_dark")

    # Cheerful flared chibi dome roof (warm red + cream trim + golden spire knob!)
    dome_prof = [
        (0.0,  2.06),
        (1.24, 2.02),
        (1.30, 2.12),
        (1.14, 2.38),
        (0.84, 2.68),
        (0.42, 2.94),
        (0.0,  3.06),
    ]
    b.add_lathe(dome_prof, segs=24, loc=(0, pav_y, 0.0), swatch="mushroom_red")
    b.add_torus(major_r=1.22, minor_r=0.08, major_segs=24, minor_segs=8,
                loc=(0, pav_y, 2.08), swatch="cream_wall")
    b.add_sphere(0.16, loc=(0, pav_y, 3.14), u_segs=14, v_segs=10, swatch="gold_bell")

    # SHINY GOLDEN TOWN RALLY BELL hanging in the center of the pavilion!
    b.add_capsule((0, pav_y, 2.08), (0, pav_y, 1.88), 0.03, 0.03, segs=8, swatch="wood_dark")
    bell_prof = [
        (0.0,  1.48),
        (0.26, 1.48),
        (0.28, 1.54),
        (0.21, 1.66),
        (0.17, 1.82),
        (0.0,  1.88),
    ]
    b.add_lathe(bell_prof, segs=20, loc=(0, pav_y, 0.0), swatch="gold_bell")
    b.add_sphere(0.075, loc=(0, pav_y, 1.45), u_segs=10, v_segs=8, swatch="gold_bell")

    # Mayor's Notice Board (front-left of plaza) with posts cleanly rotated 26 deg to match board!
    nx, ny = -1.24, -0.92
    ang_nb = math.radians(26.0)
    for dx in (-0.34, 0.34):
        px = nx + math.cos(ang_nb) * dx
        py = ny + math.sin(ang_nb) * dx
        b.add_capsule((px, py, 0.14), (px, py, 1.22), 0.055, 0.05, segs=10, swatch="wood_dark")
    b.add_rounded_box((0.84, 0.10, 0.56), loc=(nx, ny, 0.90), rot_deg=(0, 0, 26), bevel=0.03, swatch="wood_light")
    # Cute mini shingle roof over notice board
    b.add_rounded_box((0.96, 0.32, 0.10), loc=(nx, ny, 1.24), rot_deg=(16, 0, 26), bevel=0.03, swatch="roof_caramel")
    # 3 pinned pastel notes on front of board
    for off, sw in ((-0.20, "white_clean"), (0.0, "sakura_pink"), (0.20, "sky_pastel")):
        px = nx + math.cos(ang_nb) * off + math.sin(ang_nb) * 0.06
        py = ny + math.sin(ang_nb) * off - math.cos(ang_nb) * 0.06
        b.add_rounded_box((0.15, 0.03, 0.20), loc=(px, py, 0.92), rot_deg=(0, 0, 26), bevel=0.008, swatch=sw)

    # 2 Cozy Stone Flower Planters flanking the plaza with plump bushes & pastel blooms
    for px, py in ((1.28, -0.88), (-1.28, 1.02), (1.28, 1.02)):
        b.add_cylinder(r_bot=0.34, r_top=0.38, height=0.28, segs=14, loc=(px, py, 0.26), bevel_caps=0.04, swatch="stone_light")
        b.add_sphere((0.32, 0.32, 0.22), loc=(px, py, 0.48), u_segs=14, v_segs=10, swatch="pine_mid")
        for k, fsw in enumerate(("sakura_pink", "gold_bell", "white_clean")):
            a = k * 2.09 + 0.5
            b.add_sphere(0.07, loc=(px + math.cos(a) * 0.16, py + math.sin(a) * 0.16, 0.64), u_segs=10, v_segs=8, swatch=fsw)

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# BUILD ALL 5 BUILDINGS, EXPORT FBXs, & RENDER 4-VIEWS + 1m TUANZI SCALE SHOT
# ---------------------------------------------------------------------------
def main():
    print(f"=== Building Art_Pack1 Buildings ({VERSION}) ===")
    clear_scene()
    ensure_palette_texture()

    builders = [
        ("B_MushroomCottage", build_mushroom_cottage, 3.0),
        ("B_LumberCamp",      build_lumber_camp,      3.0),
        ("B_WheatFarm",       build_wheat_farm,       4.0),
        ("B_CozyBakery",      build_cozy_bakery,      3.0),
        ("B_TownPlaza",       build_town_plaza,       4.0),
    ]

    built_objs = []
    for name, fn, grid_sz in builders:
        obj = fn()
        export_unity_fbx(obj, "Buildings")
        built_objs.append((name, obj, grid_sz))

    # Save master Buildings .blend (+ versioned backup)
    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK_DIR, "Pack1_Buildings.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_Buildings_{VERSION}.blend"))

    # Studio 4-View Renders (Front, 3/4 Hero, Side, Back)
    studio_objs, cam_obj = setup_studio(floor_radius=20.0)
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")

    def render_4views_sheet(group_items, out_filename):
        cell = 440
        rows = len(group_items)
        sheet = np.zeros((cell * rows, cell * 4, 4), dtype=np.float32)

        for o_name, o, _ in built_objs:
            o.hide_render = True

        for r_idx, (name, obj, grid_sz) in enumerate(group_items):
            obj.hide_render = False
            obj.location = (0, 0, 0)
            dist = 7.2 if grid_sz <= 3.0 else 8.8
            target_z = 1.25 if grid_sz <= 3.0 else 1.15
            views = [
                (0.0,          -dist,        target_z + 1.55),  # Front
                (dist * 0.66,  -dist * 0.74, target_z + 2.35),  # 3/4 Hero
                (dist,          0.0,         target_z + 1.55),  # Side
                (0.0,           dist,        target_z + 1.55),  # Back
            ]
            for c_idx, pos in enumerate(views):
                aim_camera(cam_obj, pos, (0.0, 0.0, target_z), lens=54.0)
                sheet[r_idx * cell:(r_idx + 1) * cell, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
            obj.hide_render = True

        save_sheet_png(sheet, os.path.join(PREVIEW_DIR, out_filename))

    render_4views_sheet(built_objs[:3], "Preview_Buildings_4View_A.png")
    render_4views_sheet(built_objs[3:], "Preview_Buildings_4View_B.png")

    # 1m TUANZI SCALE LINEUP PHOTO (All 5 buildings side-by-side with real v1.4 Tuanzis at every doorstep!)
    for _, obj, _ in built_objs:
        obj.hide_render = False

    # Arrange in cozy village semicircle so ALL 5 buildings + ALL 5 1m Tuanzis frame cleanly!
    placements = [
        ("B_MushroomCottage", (-6.9,  0.5, 0.0),  14),
        ("B_LumberCamp",      (-3.5, -0.2, 0.0),   7),
        ("B_TownPlaza",       ( 0.1,  0.3, 0.0),   0),
        ("B_CozyBakery",      ( 3.7, -0.2, 0.0),  -7),
        ("B_WheatFarm",       ( 7.3,  0.5, 0.0), -14),
    ]
    obj_map = {n: o for n, o, _ in built_objs}
    for name, loc, yaw in placements:
        o = obj_map[name]
        o.location = loc
        o.rotation_euler = (0.0, 0.0, math.radians(yaw))

    # Place real 1.0m v1.4 Tuanzis right beside doorways for exact 1:1 visual scale audit!
    tuanzi_spots = [
        (-6.6, -1.25, -10),  # In front of Mushroom Cottage door
        (-3.3, -1.75,   8),  # Beside Lumber Camp chopping stump
        ( 0.1, -1.85,   0),  # Front steps of Town Plaza
        ( 4.1, -1.75, -12),  # In front of Cozy Bakery door & pastry shelf
        ( 7.2, -1.75,  10),  # Entrance of Wheat Farm
    ]
    for tx, ty, tyaw in tuanzi_spots:
        append_tuanzi_reference((tx, ty, 0.0), tyaw)

    aim_camera(cam_obj, (0.2, -23.5, 7.6), (0.2, 0.1, 1.15), lens=44.0)
    lineup = render_to_numpy(1920, 780, tmp_path)
    save_sheet_png(lineup, os.path.join(PREVIEW_DIR, "Preview_Buildings_ScaleLineup.png"))

    if os.path.exists(tmp_path):
        os.remove(tmp_path)

    print(f"[Done] Art_Pack1 Buildings ({VERSION}) built, exported, and verified!")


if __name__ == "__main__":
    main()
