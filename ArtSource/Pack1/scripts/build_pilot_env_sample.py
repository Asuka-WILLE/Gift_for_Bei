"""
Stage 0 Pilot Calibration — 2m-Scale Environment & Street Corner Sample Kit
for 《唐唐笨笨团团镇》 S3 v2.0.

Includes representative 2m-grid assets so the user can validate road width, tree height,
lamp height & night glow, and flower richness right alongside 1.0m Tuanzis and 6x6m buildings:
  - Grass Tile: E_GrassTile_2m (2.0m x 2.0m)
  - 2 Full Auto-Tile Road Styles (5 tiles each, 2.0m x 2.0m, 1.72m roadbed -> 10 FBXs):
      1. E_Road_Cobble_{Straight, Corner, T, Cross, End}
      2. E_Road_WarmBrick_{Straight, Corner, T, Cross, End}
  - 2 Street Lamps (~2.7 - 3.1m tall, 1m sub-grid, night emissive):
      1. E_Lamp_IronVintage   (curved wrought-iron shepherd hook + warm lantern + flower pot)
      2. E_Lamp_MushroomGlow  (whimsical fairy twin-cap mushroom lamp + mint fairy glow)
  - 2 Trees (~5.0 - 5.5m tall):
      1. E_Tree_PineTall      (4-tier sculpted scalloped chibi pine tree, 5.4m)
      2. E_Tree_SakuraBloom   (dreamy cherry-blossom cloud canopy tree, 5.0m)
  - 2 Flowers / Floral Structures:
      1. E_Flower_TulipBed    (lush colorful tulip garden planter, 1.0m sub-grid)
      2. E_Flower_Archway     (2.2m-wide floral trellis arch spanning a 2m road!)

Also renders Preview_Pilot_TownDiorama_DayNight.png combining Lv1/Lv3/Lv4 Mushroom Cottages,
the 2m roads, lamps, trees, flowers, and 5 real 1.0m Tuanzis in both Day and Night lighting!

Run via:
  D:\blender\blender.exe --background --python build_pilot_env_sample.py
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
# 1. 2.0m x 2.0m MODULAR GRASS & AUTO-TILE ROADS (1.70m roadbed!)
# ---------------------------------------------------------------------------
def build_grass_tile_2m():
    b = ChibiBuilder("E_GrassTile_2m")
    b.add_rounded_box((2.00, 2.00, 0.08), loc=(0, 0, 0.04), bevel=0.02, segments=1, swatch="grass_bright")
    # 4 cute tiny grass/clover sprigs distributed naturally
    for gx, gy in ((-0.62, -0.58), (0.66, 0.52), (-0.54, 0.64), (0.58, -0.60)):
        for k in range(3):
            a = k * 2.1 + gx * 2.3 + gy * 1.7
            b.add_plump_leaf((gx, gy, 0.075), length=0.14, max_w=0.046, max_thick=0.018,
                             tilt_deg=-42, yaw_deg=math.degrees(a), arch_h=0.03, swatch="sprout_green")
    return b.build_object(ground_to_zero=True)


def build_road_tile_2m(style_key, shape_name, dirs):
    """
    Build a seamless 2.0m x 2.0m modular road tile connecting `dirs` subset of {'N','S','E','W'}.
    Roadbed width = 1.66m (easily fits 2 side-by-side 1.0m Tuanzis!).
    """
    b = ChibiBuilder(f"E_Road_{style_key}_{shape_name}")

    # Flush 2.0m x 2.0m grass verge base
    b.add_rounded_box((2.00, 2.00, 0.05), loc=(0, 0, 0.025), bevel=0.012, segments=1, swatch="grass_bright")

    road_w = 1.66
    bed_sw = "stone_warm" if style_key == "Cobble" else "sandstone"

    # Central junction pad + active directional arms cleanly reaching +/- 1.00m tile edges
    b.add_cylinder(r_bot=road_w * 0.50, r_top=road_w * 0.49, height=0.068, segs=22,
                   loc=(0, 0, 0.044), bevel_caps=0.016, swatch=bed_sw)
    arm_defs = {
        'S': ((road_w, 1.00, 0.066), (0.0, -0.50, 0.043)),
        'N': ((road_w, 1.00, 0.066), (0.0,  0.50, 0.043)),
        'E': ((1.00, road_w, 0.066), (0.50,  0.0, 0.043)),
        'W': ((1.00, road_w, 0.066), (-0.50, 0.0, 0.043)),
    }
    for d in dirs:
        sz, lc = arm_defs[d]
        b.add_rounded_box(sz, loc=lc, bevel=0.014, segments=1, swatch=bed_sw)

    if style_key == "Cobble":
        # Raised pastel river-cobblestones across center + active arms (strictly inside +/- 0.96m)
        sws = ("stone_light", "stone_warm", "stone_mid")
        center_stones = [
            ( 0.00,  0.00, 0.23, 0.19,  12, 0),
            (-0.34,  0.26, 0.20, 0.17, -18, 1),
            ( 0.34, -0.26, 0.20, 0.17,  24, 2),
            ( 0.30,  0.30, 0.18, 0.16,  -8, 0),
            (-0.30, -0.30, 0.18, 0.18,  15, 1),
            ( 0.00,  0.38, 0.16, 0.14,  -6, 2),
            ( 0.00, -0.38, 0.16, 0.14,  10, 0),
            ( 0.38,  0.00, 0.15, 0.17,  20, 1),
            (-0.38,  0.00, 0.15, 0.17, -14, 2),
        ]
        for sx, sy, rx, ry, yaw, si in center_stones:
            b.add_sphere((rx, ry, 0.044), loc=(sx, sy, 0.068), rot_deg=(0, 0, yaw),
                         u_segs=10, v_segs=6, swatch=sws[si])

        arm_stones = {
            'S': [(-0.44, -0.66, 0), (0.00, -0.68, 1), (0.44, -0.64, 2),
                  (-0.24, -0.84, 2), (0.24, -0.84, 0)],
            'N': [(0.44,  0.66, 0), (0.00,  0.68, 1), (-0.44,  0.64, 2),
                  (0.24,  0.84, 2), (-0.24,  0.84, 0)],
            'E': [(0.66, -0.44, 0), (0.68,  0.00, 1), (0.64,  0.44, 2),
                  (0.84, -0.24, 2), (0.84,  0.24, 0)],
            'W': [(-0.66,  0.44, 0), (-0.68,  0.00, 1), (-0.64, -0.44, 2),
                  (-0.84,  0.24, 2), (-0.84, -0.24, 0)],
        }
        for d in dirs:
            for sx, sy, si in arm_stones[d]:
                b.add_sphere((0.18, 0.15, 0.040), loc=(sx, sy, 0.068),
                             rot_deg=(0, 0, sx * 35 + sy * 28), u_segs=10, v_segs=6, swatch=sws[si])

        # Cute rounded curb pebbles along non-connected edges
        for side_d, pts in {
            'S': [(-0.52, -0.84), (0.0, -0.86), (0.52, -0.84)],
            'N': [(-0.52,  0.84), (0.0,  0.86), (0.52,  0.84)],
            'E': [( 0.84, -0.52), (0.86,  0.0), (0.84,  0.52)],
            'W': [(-0.84, -0.52), (-0.86, 0.0), (-0.84,  0.52)],
        }.items():
            if side_d not in dirs:
                for px, py in pts:
                    b.add_sphere((0.15, 0.13, 0.065), loc=(px, py, 0.072), u_segs=8, v_segs=6, swatch="stone_mid")

    else:  # WarmBrick staggered terracotta pavers + smart non-crossing cream curb borders!
        br_sws = ("brick_red", "brick_warm", "roof_peach")
        # Central brick grid
        for row_i, gy in enumerate((-0.44, -0.15, 0.15, 0.44)):
            off = 0.11 if row_i % 2 == 0 else -0.11
            for col_i, gx in enumerate((-0.42, 0.0, 0.42)):
                px = gx + off * 0.5
                b.add_rounded_box((0.36, 0.24, 0.048), loc=(px, gy, 0.072),
                                  bevel=0.022, segments=1, swatch=br_sws[(row_i + col_i) % 3])
        # Arm brick rows
        for d in dirs:
            if d in ('N', 'S'):
                sgn = 1.0 if d == 'N' else -1.0
                for ri, dy in enumerate((0.68, 0.88)):
                    for ci, gx in enumerate((-0.46, 0.0, 0.46)):
                        b.add_rounded_box((0.38, 0.17, 0.046), loc=(gx, sgn * dy, 0.072),
                                          bevel=0.02, segments=1, swatch=br_sws[(ri + ci) % 3])
            else:
                sgn = 1.0 if d == 'E' else -1.0
                for ri, dx in enumerate((0.68, 0.88)):
                    for ci, gy in enumerate((-0.46, 0.0, 0.46)):
                        b.add_rounded_box((0.17, 0.38, 0.046), loc=(sgn * dx, gy, 0.072),
                                          bevel=0.02, segments=1, swatch=br_sws[(ri + ci) % 3])

        # Smart continuous outer curbs ONLY along non-connected tile borders + corner stubs!
        # Full border edge if that side has NO road exit:
        if 'N' not in dirs:
            b.add_rounded_box((1.66, 0.12, 0.088), loc=(0.0, 0.81, 0.076), bevel=0.025, segments=1, swatch="plaza_cream")
        if 'S' not in dirs:
            b.add_rounded_box((1.66, 0.12, 0.088), loc=(0.0, -0.81, 0.076), bevel=0.025, segments=1, swatch="plaza_cream")
        if 'E' not in dirs:
            b.add_rounded_box((0.12, 1.66, 0.088), loc=(0.81, 0.0, 0.076), bevel=0.025, segments=1, swatch="plaza_cream")
        if 'W' not in dirs:
            b.add_rounded_box((0.12, 1.66, 0.088), loc=(-0.81, 0.0, 0.076), bevel=0.025, segments=1, swatch="plaza_cream")
        # Short edge stubs along each active arm from +/-0.78 to +/-1.00 (never crossing interior!)
        for d in dirs:
            if d == 'N':
                for sx in (-0.81, 0.81):
                    b.add_rounded_box((0.12, 0.24, 0.088), loc=(sx, 0.88, 0.076), bevel=0.02, segments=1, swatch="plaza_cream")
            elif d == 'S':
                for sx in (-0.81, 0.81):
                    b.add_rounded_box((0.12, 0.24, 0.088), loc=(sx, -0.88, 0.076), bevel=0.02, segments=1, swatch="plaza_cream")
            elif d == 'E':
                for sy in (-0.81, 0.81):
                    b.add_rounded_box((0.24, 0.12, 0.088), loc=(0.88, sy, 0.076), bevel=0.02, segments=1, swatch="plaza_cream")
            elif d == 'W':
                for sy in (-0.81, 0.81):
                    b.add_rounded_box((0.24, 0.12, 0.088), loc=(-0.88, sy, 0.076), bevel=0.02, segments=1, swatch="plaza_cream")

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# 2. TWO SAMPLE STREET LAMPS (~2.7m - 3.1m tall, 1m sub-grid, night-ready!)
# ---------------------------------------------------------------------------
def build_lamp_iron_vintage():
    b = ChibiBuilder("E_Lamp_IronVintage")
    # Chunky octagonal stone & wrought-iron pedestal base
    b.add_cylinder(0.32, 0.28, 0.22, segs=8, loc=(0, 0, 0.11), bevel_caps=0.04, swatch="stone_light")
    b.add_cylinder(0.22, 0.15, 0.48, segs=12, loc=(0, 0, 0.44), bevel_caps=0.03, swatch="iron_dark")
    b.add_torus(0.18, 0.042, major_segs=16, minor_segs=6, loc=(0, 0, 0.68), swatch="copper_warm")
    # Tall graceful tapered pole
    b.add_cylinder(0.085, 0.062, 2.05, segs=12, loc=(0, 0, 1.70), bevel_caps=0.02, swatch="iron_dark")
    # Curved wrought-iron shepherd's hook arm sweeping forward (-Y)
    b.add_bezier_tube((0.0, 0.0, 2.66), (0.0, -0.20, 3.22), (0.0, -0.58, 2.74),
                      0.056, 0.042, steps=10, segs=10, swatch="iron_dark")
    # Decorative side curl scroll
    b.add_bezier_tube((0.0, -0.04, 2.28), (0.0, -0.34, 2.48), (0.0, -0.26, 2.78),
                      0.032, 0.026, steps=8, segs=8, swatch="copper_warm")
    # Hanging warm glowing vintage glass lantern!
    b.add_hanging_lantern((0.0, -0.58, 2.74), chain_len=0.14, scale=1.35, glow_idx=1, metal_sw="iron_dark")
    # Cute hanging flower pot on opposite side (+Y)
    b.add_bezier_tube((0.0, 0.04, 1.98), (0.0, 0.30, 2.16), (0.0, 0.36, 1.95),
                      0.030, 0.026, steps=6, segs=8, swatch="iron_dark")
    b.add_cylinder(0.11, 0.16, 0.18, segs=12, loc=(0.0, 0.36, 1.82), bevel_caps=0.02, swatch="brick_warm")
    b.add_flower_tuft((0.0, 0.36, 1.88), scale=0.85, flower_sw="sakura_pink", num_blooms=4)
    return b.build_object(ground_to_zero=True)


def build_lamp_mushroom_glow():
    b = ChibiBuilder("E_Lamp_MushroomGlow")
    # Mossy forest rock base pad
    b.add_cylinder(0.38, 0.34, 0.18, segs=14, loc=(0, 0, 0.09), bevel_caps=0.05, swatch="stone_mid")
    b.add_flower_tuft((-0.24, -0.22, 0.12), scale=0.72, flower_sw="tulip_yellow", leaf_sw="moss_green", num_blooms=3)
    # Main tall gracefully curving organic mushroom lamp stem (~2.65m tall!)
    b.add_curved_tube([
        (0.0, 0.0, 0.14),
        (0.08, -0.05, 0.85),
        (0.14, -0.10, 1.60),
        (0.04, -0.14, 2.28),
    ], [0.16, 0.12, 0.095, 0.085], segs=14, swatch="cream_wall")
    # Glowing magical mint-aqua gill lantern globe under cap!
    b.add_sphere((0.34, 0.34, 0.25), loc=(0.04, -0.14, 2.24), u_segs=16, v_segs=10,
                 swatch="fairy_glow", mat_index=2)
    # Scalloped teal fairy mushroom cap crowning the lamp
    cap_prof = [
        (0.0,  2.34, 0.00),
        (0.58, 2.30, 0.08),
        (0.64, 2.40, 0.09),
        (0.50, 2.60, 0.06),
        (0.24, 2.78, 0.02),
        (0.0,  2.85, 0.00),
    ]
    b.add_scalloped_lathe(cap_prof, lobes=7, segs_per_lobe=4, loc=(0.04, -0.14, 0.0), swatch="mushroom_teal")
    # Polka dots on lamp cap
    for i in range(6):
        a = 2.0 * math.pi * i / 6.0
        b.add_sphere((0.09, 0.09, 0.045), loc=(0.04 + math.cos(a) * 0.45, -0.14 + math.sin(a) * 0.45, 2.56),
                     rot_deg=(38, 0, math.degrees(a) + 90), u_segs=10, v_segs=6, swatch="white_clean")
    # Second smaller baby companion mushroom lamp branching low to the side!
    b.add_curved_tube([
        (-0.08, 0.02, 0.16),
        (-0.34, -0.12, 0.72),
        (-0.42, -0.18, 1.18),
    ], [0.10, 0.075, 0.06], segs=12, swatch="cream_wall")
    b.add_sphere((0.20, 0.20, 0.15), loc=(-0.42, -0.18, 1.16), u_segs=12, v_segs=8,
                 swatch="fairy_glow", mat_index=2)
    baby_prof = [(0.0, 1.22), (0.36, 1.18), (0.38, 1.26), (0.24, 1.42), (0.0, 1.48)]
    b.add_lathe(baby_prof, segs=16, loc=(-0.42, -0.18, 0.0), swatch="mushroom_berry")
    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# 3. TWO SAMPLE TREES (~5.0m - 5.5m tall for 6x6m buildings!)
# ---------------------------------------------------------------------------
def build_tree_pine_tall():
    b = ChibiBuilder("E_Tree_PineTall")
    # Sturdy flared cartoon trunk + exposed roots
    trunk_prof = [
        (0.58, 0.00),
        (0.42, 0.28),
        (0.32, 0.95),
        (0.25, 1.80),
        (0.0,  2.05),
    ]
    b.add_lathe(trunk_prof, segs=18, swatch="bark_brown")
    for i in range(4):
        a = i * math.pi * 0.5 + 0.4
        b.add_capsule((math.cos(a) * 0.30, math.sin(a) * 0.30, 0.22),
                      (math.cos(a) * 0.68, math.sin(a) * 0.68, 0.06), 0.16, 0.08, segs=8, swatch="bark_brown")

    # 4 lush continuous sculpted scalloped pine tiers reaching 5.45m!
    tiers = [
        (1.30, 1.92, 1.48, "pine_deep", 9),
        (2.38, 1.56, 1.32, "pine_mid",  8),
        (3.36, 1.18, 1.18, "pine_mid",  7),
        (4.22, 0.78, 1.04, "pine_tip",  6),
    ]
    for z0, rad, h, sw, lobes in tiers:
        prof_w = [
            (0.0,        z0 + 0.06 * h, 0.00),
            (rad * 0.88, z0 + 0.00 * h, 0.09),
            (rad * 1.02, z0 + 0.18 * h, 0.11),
            (rad * 0.84, z0 + 0.46 * h, 0.07),
            (rad * 0.50, z0 + 0.76 * h, 0.03),
            (rad * 0.18, z0 + 0.94 * h, 0.00),
            (0.0,        z0 + 1.00 * h, 0.00),
        ]
        b.add_scalloped_lathe(prof_w, lobes=lobes, segs_per_lobe=5, phase_rad=z0 * 0.45, swatch=sw)

    # Sunny top bud puff
    b.add_sphere(0.22, loc=(0, 0, 5.32), u_segs=12, v_segs=8, swatch="sprout_green")
    return b.build_object(ground_to_zero=True)


def build_tree_sakura_bloom():
    b = ChibiBuilder("E_Tree_SakuraBloom")
    # Graceful curved warm-cocoa trunk + two main Y-fork branches!
    b.add_curved_tube([
        (0.0, 0.0, 0.0),
        (0.14, -0.06, 0.85),
        (0.22, -0.04, 1.75),
        (0.08, 0.04, 2.55),
    ], [0.46, 0.34, 0.28, 0.24], segs=14, swatch="bark_brown")
    # Left & right spreading branches
    b.add_curved_tube([(0.14, -0.04, 1.95), (-0.52, -0.22, 2.55), (-0.92, -0.30, 3.05)],
                      [0.20, 0.15, 0.10], segs=10, swatch="bark_brown")
    b.add_curved_tube([(0.16, 0.02, 2.05), (0.78, 0.18, 2.65), (1.12, 0.22, 3.10)],
                      [0.20, 0.15, 0.10], segs=10, swatch="bark_brown")
    # Flared roots
    for i in range(4):
        a = i * math.pi * 0.5 + 0.2
        b.add_capsule((math.cos(a) * 0.26, math.sin(a) * 0.26, 0.22),
                      (math.cos(a) * 0.64, math.sin(a) * 0.64, 0.06), 0.15, 0.08, segs=8, swatch="bark_brown")

    # Plump fluffy cloud-like sakura blossom canopy (~5.0m tall, ~4.2m wide!)
    clouds = [
        (( 0.05,  0.00, 3.85), (1.42, 1.32, 1.05), "sakura_pink"),
        ((-1.05, -0.35, 3.25), (1.02, 0.96, 0.82), "sakura_deep"),
        (( 1.12,  0.22, 3.35), (1.05, 0.98, 0.84), "sakura_pink"),
        (( 0.02, -0.82, 3.30), (0.98, 0.92, 0.78), "sakura_pink"),
        ((-0.25,  0.86, 3.45), (0.96, 0.92, 0.80), "sakura_deep"),
        (( 0.35, -0.15, 4.52), (0.86, 0.82, 0.65), "sakura_pink"),
        ((-0.55,  0.18, 4.30), (0.78, 0.74, 0.60), "sakura_deep"),
    ]
    for loc, rad, sw in clouds:
        b.add_sphere(rad, loc=loc, u_segs=16, v_segs=12, swatch=sw)

    # Scattered fallen pink petals around tree roots
    for px, py in ((-0.75, -0.58), (0.82, -0.45), (0.35, 0.78), (-0.52, 0.62), (0.12, -0.92)):
        b.add_sphere((0.12, 0.09, 0.025), loc=(px, py, 0.025), rot_deg=(0, 0, px * 90), u_segs=8, v_segs=4, swatch="sakura_pink")

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# 4. TWO SAMPLE FLOWERS / FLORAL STRUCTURES
# ---------------------------------------------------------------------------
def build_flower_tulip_bed():
    """Lush 1.0m sub-grid wooden-bordered tulip flower planter (0.95 x 0.95m)."""
    b = ChibiBuilder("E_Flower_TulipBed")
    # Cozy timber log planter frame + rich soil
    b.add_rounded_box((0.96, 0.96, 0.24), loc=(0, 0, 0.12), bevel=0.05, swatch="wood_mid")
    b.add_rounded_box((0.82, 0.82, 0.20), loc=(0, 0, 0.16), bevel=0.04, swatch="soil_warm")
    # Corner cute oak posts
    for sx in (-0.43, 0.43):
        for sy in (-0.43, 0.43):
            b.add_capsule((sx, sy, 0.04), (sx, sy, 0.30), 0.058, 0.054, segs=8, swatch="wood_dark")

    # 9 plump sculpted colorful tulips with leafy stalks!
    tulip_colors = ("tulip_coral", "tulip_yellow", "sakura_deep")
    idx = 0
    for gx in (-0.26, 0.0, 0.26):
        for gy in (-0.26, 0.0, 0.26):
            jx = gx + math.sin(idx * 2.1) * 0.04
            jy = gy + math.cos(idx * 1.7) * 0.04
            h = 0.36 + (idx % 3) * 0.08
            b.add_capsule((jx, jy, 0.22), (jx, jy, 0.22 + h), 0.024, 0.018, segs=8, swatch="sprout_green")
            # Pair of plump leaves
            b.add_plump_leaf((jx, jy, 0.26), length=0.22, max_w=0.065, max_thick=0.020,
                             tilt_deg=-32, yaw_deg=idx * 65, arch_h=0.04, swatch="clover_green")
            b.add_plump_leaf((jx, jy, 0.26), length=0.20, max_w=0.060, max_thick=0.018,
                             tilt_deg=-38, yaw_deg=idx * 65 + 170, arch_h=0.03, swatch="clover_green")
            # Tulip cup blossom (lathe!)
            cup = [(0.0, 0.0), (0.075, 0.03), (0.098, 0.10), (0.082, 0.19), (0.052, 0.20), (0.0, 0.13)]
            b.add_lathe(cup, segs=12, loc=(jx, jy, 0.20 + h), swatch=tulip_colors[idx % 3])
            idx += 1
    return b.build_object(ground_to_zero=True)


def build_flower_archway():
    """Romantic 2.25m-wide floral archway that cleanly spans a 2.0m road (tall ~2.85m clearance!)."""
    b = ChibiBuilder("E_Flower_Archway")
    # Stone pillar bases flanking the 2m road at x = +/- 1.05m
    for side in (-1.0, 1.0):
        px = side * 1.05
        b.add_rounded_box((0.44, 0.56, 0.36), loc=(px, 0, 0.18), bevel=0.06, swatch="stone_light")
        # Twin wooden lattice posts on each side
        for py in (-0.16, 0.16):
            b.add_capsule((px, py, 0.30), (px, py, 2.05), 0.065, 0.058, segs=10, swatch="white_clean")
        # Cross ladder rungs
        for rz in (0.75, 1.18, 1.62):
            b.add_capsule((px, -0.16, rz), (px, 0.16, rz), 0.035, 0.035, segs=8, swatch="white_clean")
        # Blooming base planter tufts
        b.add_flower_tuft((px, -0.26, 0.32), scale=0.95, flower_sw="rose_red", num_blooms=4)

    # Twin sweeping overhead arch ribs
    for py in (-0.16, 0.16):
        b.add_bezier_tube((-1.05, py, 2.02), (0.0, py, 3.22), (1.05, py, 2.02),
                          0.062, 0.062, steps=14, segs=10, swatch="white_clean")
    # Overhead pergola cross-slats
    for t in (0.14, 0.28, 0.42, 0.58, 0.72, 0.86):
        mt = 1.0 - t
        ax = (-1.05) * mt * mt + 1.05 * t * t
        az = 2.02 * mt * mt + 3.22 * 2 * mt * t + 2.02 * t * t
        b.add_capsule((ax, -0.24, az), (ax, 0.24, az), 0.036, 0.036, segs=8, swatch="white_clean")

    # Lush climbing vines & rose/sakura/yellow flower clusters draping the arch!
    bloom_sws = ("sakura_pink", "rose_red", "white_clean", "tulip_yellow")
    for k, t in enumerate(np.linspace(0.08, 0.92, 11)):
        mt = 1.0 - t
        ax = (-1.05) * mt * mt + 1.05 * t * t
        az = 2.02 * mt * mt + 3.22 * 2 * mt * t + 2.02 * t * t
        ay = 0.18 if k % 2 == 0 else -0.18
        b.add_sphere((0.24, 0.22, 0.18), loc=(ax, ay, az + 0.06), u_segs=10, v_segs=8, swatch="clover_green")
        b.add_sphere(0.11, loc=(ax + 0.06, ay - 0.08, az + 0.15), u_segs=8, v_segs=6, swatch=bloom_sws[k % 4])
        b.add_sphere(0.095, loc=(ax - 0.07, ay + 0.07, az + 0.14), u_segs=8, v_segs=6, swatch=bloom_sws[(k + 2) % 4])

    # Tiny warm fairy lantern dangling from center peak of archway!
    b.add_hanging_lantern((0.0, 0.0, 2.60), chain_len=0.14, scale=0.88, glow_idx=1, metal_sw="copper_warm")
    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# BUILD ALL PILOT ENV ASSETS, EXPORT FBXs, & RENDER CATALOG + DAY/NIGHT DIORAMA
# ---------------------------------------------------------------------------
def main():
    print(f"=== Stage 0 Pilot: Building 2m Environment Sample Kit ({VERSION}) ===")
    clear_scene()
    ensure_palette_texture(force_rebuild=False)

    grass = build_grass_tile_2m()
    export_unity_fbx(grass, os.path.join("Environment", "Roads"))

    road_shapes = [
        ("Straight", {'N', 'S'}),
        ("Corner",   {'S', 'E'}),
        ("T",        {'S', 'E', 'W'}),
        ("Cross",    {'N', 'S', 'E', 'W'}),
        ("End",      {'S'}),
    ]
    roads = {}
    for style in ("Cobble", "WarmBrick"):
        roads[style] = {}
        for sh_name, dirs in road_shapes:
            obj = build_road_tile_2m(style, sh_name, dirs)
            export_unity_fbx(obj, os.path.join("Environment", "Roads"))
            roads[style][sh_name] = obj

    lamp_iron = build_lamp_iron_vintage()
    lamp_mush = build_lamp_mushroom_glow()
    export_unity_fbx(lamp_iron, os.path.join("Environment", "Lamps"))
    export_unity_fbx(lamp_mush, os.path.join("Environment", "Lamps"))

    tree_pine = build_tree_pine_tall()
    tree_sakura = build_tree_sakura_bloom()
    export_unity_fbx(tree_pine, os.path.join("Environment", "Greenery"))
    export_unity_fbx(tree_sakura, os.path.join("Environment", "Greenery"))

    fl_tulip = build_flower_tulip_bed()
    fl_arch = build_flower_archway()
    export_unity_fbx(fl_tulip, os.path.join("Environment", "Flowers"))
    export_unity_fbx(fl_arch, os.path.join("Environment", "Flowers"))

    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK_DIR, "Pack1_Pilot_EnvSample.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_Pilot_EnvSample_{VERSION}.blend"))

    # -----------------------------------------------------------------------
    # 1) CATALOG PREVIEW OF 2m ENV PILOT KIT WITH 1.0m TUANZIS!
    # -----------------------------------------------------------------------
    studio_objs, cam_obj = setup_studio(floor_radius=24.0)
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")

    # Left puzzle: 2m Cobble road seamlessly connected
    roads["Cobble"]["End"].location = (-4.0, -2.0, 0.0)
    roads["Cobble"]["End"].rotation_euler = (0, 0, math.radians(90))
    roads["Cobble"]["Corner"].location = (-2.0, -2.0, 0.0)
    roads["Cobble"]["Corner"].rotation_euler = (0, 0, math.radians(180))
    roads["Cobble"]["T"].location = (-2.0, 0.0, 0.0)
    roads["Cobble"]["T"].rotation_euler = (0, 0, math.radians(-90))
    roads["Cobble"]["Straight"].location = (-2.0, 2.0, 0.0)
    roads["Cobble"]["Cross"].location = (0.0, 0.0, 0.0)

    # Right puzzle: 2m WarmBrick road seamlessly connected
    roads["WarmBrick"]["Straight"].location = (2.0, 0.0, 0.0)
    roads["WarmBrick"]["Straight"].rotation_euler = (0, 0, math.radians(90))
    roads["WarmBrick"]["Corner"].location = (4.0, 0.0, 0.0)
    roads["WarmBrick"]["Corner"].rotation_euler = (0, 0, math.radians(-90))
    roads["WarmBrick"]["T"].location = (4.0, -2.0, 0.0)
    roads["WarmBrick"]["T"].rotation_euler = (0, 0, math.radians(90))
    roads["WarmBrick"]["End"].location = (4.0, -4.0, 0.0)
    roads["WarmBrick"]["End"].rotation_euler = (0, 0, math.radians(180))
    roads["WarmBrick"]["Cross"].location = (2.0, -4.0, 0.0)

    grass.location = (0.0, -2.0, 0.0)
    lamp_iron.location = (-0.85, -1.25, 0.0)
    lamp_mush.location = (2.65, -1.25, 0.0)
    tree_pine.location = (-4.8, 2.4, 0.0)
    tree_sakura.location = (4.6, 2.5, 0.0)
    fl_tulip.location = (0.25, -2.15, 0.0)
    fl_arch.location = (-2.0, 1.0, 0.0)

    # Place TWO 1.0m Tuanzis side-by-side on the 2m road to prove comfortable 2-lane width!
    append_tuanzi_reference((-0.38, 0.0, 0.075), -12)
    append_tuanzi_reference(( 0.40, -0.10, 0.075), 14)
    append_tuanzi_reference(( 2.00, 0.0, 0.075), -5)

    cell_w, cell_h = 920, 640
    sheet = np.zeros((cell_h, cell_w * 2, 4), dtype=np.float32)
    aim_camera(cam_obj, (0.4, -15.2, 8.2), (0.0, 0.0, 1.45), lens=46.0)
    sheet[:, 0:cell_w, :] = render_to_numpy(cell_w, cell_h, tmp_path)
    aim_camera(cam_obj, (-9.2, -12.6, 5.4), (0.2, 0.2, 1.55), lens=46.0)
    sheet[:, cell_w:cell_w * 2, :] = render_to_numpy(cell_w, cell_h, tmp_path)
    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_Pilot_EnvKit_Catalog.png"))

    # -----------------------------------------------------------------------
    # 2) REAL MINIATURE TOWN STREET CORNER DIORAMA (DAY + NIGHT GLOW!)
    #    Loads Lv1_A, Lv3_A, Lv4_C Mushroom Cottages + 2m Roads + Lamps + Trees + 5 Tuanzis!
    # -----------------------------------------------------------------------
    cottage_blend = os.path.join(PACK_DIR, "Pack1_Pilot_MushroomCottage.blend")
    if os.path.exists(cottage_blend):
        clear_scene()
        with bpy.data.libraries.load(cottage_blend, link=False) as (df, dt):
            dt.objects = [n for n in df.objects if n in (
                "B_MushroomCottage_Lv1_A",
                "B_MushroomCottage_Lv3_A",
                "B_MushroomCottage_Lv4_C",
            )]
        cottages = {}
        for o in dt.objects:
            if o is not None:
                bpy.context.scene.collection.objects.link(o)
                cottages[o.name] = o

        # Rebuild env props in diorama scene
        c_str = build_road_tile_2m("Cobble", "Straight", {'N', 'S'})
        c_cor = build_road_tile_2m("Cobble", "Corner", {'S', 'E'})
        c_t   = build_road_tile_2m("Cobble", "T", {'S', 'E', 'W'})
        b_str = build_road_tile_2m("WarmBrick", "Straight", {'N', 'S'})
        l_iron = build_lamp_iron_vintage()
        l_mush = build_lamp_mushroom_glow()
        t_pine = build_tree_pine_tall()
        t_sak = build_tree_sakura_bloom()
        f_tul = build_flower_tulip_bed()
        f_arc = build_flower_archway()

        def dup(obj, loc, rot_z=0.0):
            o2 = obj.copy()
            o2.data = obj.data
            bpy.context.scene.collection.objects.link(o2)
            o2.location = loc
            o2.rotation_euler = (0, 0, math.radians(rot_z))
            return o2

        # 3 cottages lined up along a cozy 2.0m-wide village boulevard!
        cottages["B_MushroomCottage_Lv1_A"].location = (-7.0, 4.0, 0.0)
        cottages["B_MushroomCottage_Lv3_A"].location = ( 0.0, 4.0, 0.0)
        cottages["B_MushroomCottage_Lv4_C"].location = ( 7.0, 4.0, 0.0)

        # Horizontal 2m boulevard at y = 0.0 from x = -10 to +10 (Cobble + Brick plaza center)
        c_str.location = (-8.0, 0.0, 0.0); c_str.rotation_euler = (0, 0, math.radians(90))
        dup(c_str, (-6.0, 0.0, 0.0), 90)
        dup(c_str, (-4.0, 0.0, 0.0), 90)
        dup(c_str, (-2.0, 0.0, 0.0), 90)
        c_t.location = (0.0, 0.0, 0.0)
        b_str.location = (0.0, -2.0, 0.0)
        dup(b_str, (0.0, -4.0, 0.0), 0)
        dup(c_str, (2.0, 0.0, 0.0), 90)
        dup(c_str, (4.0, 0.0, 0.0), 90)
        dup(c_str, (6.0, 0.0, 0.0), 90)
        c_cor.location = (8.0, 0.0, 0.0); c_cor.rotation_euler = (0, 0, math.radians(-90))

        # Street lamps along boulevard (clean spacing with zero archway overlap!)
        l_iron.location = (-3.4, -1.45, 0.0); l_iron.rotation_euler = (0, 0, math.radians(180))
        dup(l_iron, (3.4, -1.45, 0.0), 180)
        l_mush.location = (1.85, -1.75, 0.0)
        dup(l_mush, (-1.85, -1.75, 0.0), 35)

        # Trees framing the village street
        t_pine.location = (-10.8, 3.6, 0.0)
        dup(t_pine, (11.2, 4.2, 0.0), 45)
        t_sak.location = (-3.6, 4.5, 0.0)
        dup(t_sak, (10.6, -1.2, 0.0), -30)

        # Flowers & Flower Archway cleanly framing the south brick approach!
        f_arc.location = (0.0, -3.55, 0.0)
        f_tul.location = (-5.2, -1.45, 0.0)
        dup(f_tul, (5.2, -1.45, 0.0), 90)
        dup(f_tul, (-1.85, -3.55, 0.0), 0)
        dup(f_tul, (1.85, -3.55, 0.0), 0)

        # 5 real 1.0m Tuanzis strolling & chatting on the 2m street!
        append_tuanzi_reference((-0.42, -0.12, 0.075), -18)
        append_tuanzi_reference(( 0.44,  0.10, 0.075),  24)
        append_tuanzi_reference((-6.60,  0.00, 0.075),  -8)
        append_tuanzi_reference(( 6.40,  0.05, 0.075),  12)
        append_tuanzi_reference(( 0.05, -2.55, 0.075),   0)

        # Render DAY (left) & NIGHT (right) side-by-side!
        dw, dh = 960, 620
        diorama_sheet = np.zeros((dh, dw * 2, 4), dtype=np.float32)

        # Day lighting
        day_objs, cam_d = setup_studio(floor_radius=35.0, night_mode=False)
        aim_camera(cam_d, (0.0, -21.5, 11.8), (0.0, 2.0, 1.8), lens=42.0)
        diorama_sheet[:, 0:dw, :] = render_to_numpy(dw, dh, tmp_path)

        # Switch to Night lighting + real warm/fairy point lamps casting cozy pools of light!
        for o in day_objs:
            bpy.data.objects.remove(o, do_unlink=True)
        night_objs, cam_n = setup_studio(floor_radius=35.0, night_mode=True)
        for lp_pos, lp_col, lp_en in [
            ((-3.4, -0.85, 2.45), (1.0, 0.80, 0.42), 260),
            (( 3.4, -0.85, 2.45), (1.0, 0.80, 0.42), 260),
            (( 1.85, -1.85, 2.15), (0.55, 0.98, 0.86), 210),
            ((-1.85, -1.85, 2.15), (0.55, 0.98, 0.86), 210),
            (( 0.0, -3.55, 2.35), (1.0, 0.84, 0.48), 180),
            ((-7.0,  1.2, 2.1),   (1.0, 0.82, 0.44), 160),
            (( 0.0,  1.2, 2.3),   (1.0, 0.82, 0.44), 190),
            (( 7.0,  1.2, 2.3),   (0.60, 0.96, 0.86), 190),
        ]:
            ld = bpy.data.lights.new("_NightLampPt", type='POINT')
            ld.energy = lp_en
            ld.color = lp_col
            ld.shadow_soft_size = 0.45
            lo = bpy.data.objects.new("_NightLampPt", ld)
            bpy.context.scene.collection.objects.link(lo)
            lo.location = lp_pos
        aim_camera(cam_n, (0.0, -21.5, 11.8), (0.0, 2.0, 1.8), lens=42.0)
        diorama_sheet[:, dw:dw * 2, :] = render_to_numpy(dw, dh, tmp_path)

        save_sheet_png(diorama_sheet, os.path.join(PREVIEW_DIR, "Preview_Pilot_TownDiorama_DayNight.png"))

    if os.path.exists(tmp_path):
        os.remove(tmp_path)

    print(f"[Done] Stage 0 Environment Pilot & Day/Night Town Diorama ({VERSION}) complete!")


if __name__ == "__main__":
    main()
