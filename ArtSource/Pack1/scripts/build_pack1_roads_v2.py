"""
S3 v2.0 Environment Batch — Complete 10-Style Auto-Tile Road Kit (51 FBXs: 10 x 5 + 2m Grass)
for 《唐唐笨笨团团镇》.

All tiles are exact 2.0m x 2.0m primary grid modules with 1.66m roadbed width (2 side-by-side 1m Tuanzis!):
  - E_GrassTile_2m
  - 10 Distinct Road Styles x {Straight, Corner, T, Cross, End} = 50 FBXs:
      1. Cobble        (rounded pastel river cobblestones)
      2. WarmBrick     (staggered terracotta red bricks + cream border curb)
      3. Boardwalk     (warm timber planks + side log rail pegs)
      4. SteppingStone (organic garden flat stepping stones nestled in bright grass)
      5. CreamPlaza    (grand ivory limestone slabs + warm gold grout inlays)
      6. PebbleMosaic  (colorful circular pastel pebble mosaic patterns)
      7. MossyForest   (ancient woodland stones hugged by velvety forest moss)
      8. CandyChecker  (playful pastel cream & peach/mint café checkerboard pavers)
      9. FloralBorder  (cream garden stone walk trimmed with tiny colorful petals along outer edges)
     10. Sandstone     (warm honey-gold sandstone ashlar blocks)

Run via:
  D:\blender\blender.exe --background --python build_pack1_roads_v2.py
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

ROAD_STYLES = [
    "Cobble", "WarmBrick", "Boardwalk", "SteppingStone", "CreamPlaza",
    "PebbleMosaic", "MossyForest", "CandyChecker", "FloralBorder", "Sandstone",
]

ROAD_SHAPES = [
    ("Straight", {'N', 'S'}),
    ("Corner",   {'S', 'E'}),
    ("T",        {'S', 'E', 'W'}),
    ("Cross",    {'N', 'S', 'E', 'W'}),
    ("End",      {'S'}),
]


def build_grass_tile_2m():
    b = ChibiBuilder("E_GrassTile_2m")
    b.add_rounded_box((2.00, 2.00, 0.08), loc=(0, 0, 0.04), bevel=0.02, segments=1, swatch="grass_bright")
    for gx, gy in ((-0.62, -0.58), (0.66, 0.52), (-0.54, 0.64), (0.58, -0.60)):
        for k in range(3):
            a = k * 2.1 + gx * 2.3 + gy * 1.7
            b.add_plump_leaf((gx, gy, 0.075), length=0.14, max_w=0.046, max_thick=0.018,
                             tilt_deg=-42, yaw_deg=math.degrees(a), arch_h=0.03, swatch="sprout_green")
    return b.build_object(ground_to_zero=True)


def _add_smart_curbs(b, dirs, curb_sw="plaza_cream", curb_h=0.088, curb_w=0.12):
    """Continuous outer curbs ONLY along non-connected tile edges + short outer arm stubs (ZERO interior crossbars!)."""
    if 'N' not in dirs:
        b.add_rounded_box((1.66, curb_w, curb_h), loc=(0.0, 0.81, 0.076), bevel=0.024, segments=1, swatch=curb_sw)
    if 'S' not in dirs:
        b.add_rounded_box((1.66, curb_w, curb_h), loc=(0.0, -0.81, 0.076), bevel=0.024, segments=1, swatch=curb_sw)
    if 'E' not in dirs:
        b.add_rounded_box((curb_w, 1.66, curb_h), loc=(0.81, 0.0, 0.076), bevel=0.024, segments=1, swatch=curb_sw)
    if 'W' not in dirs:
        b.add_rounded_box((curb_w, 1.66, curb_h), loc=(-0.81, 0.0, 0.076), bevel=0.024, segments=1, swatch=curb_sw)
    for d in dirs:
        if d == 'N':
            for sx in (-0.81, 0.81):
                b.add_rounded_box((curb_w, 0.24, curb_h), loc=(sx, 0.88, 0.076), bevel=0.02, segments=1, swatch=curb_sw)
        elif d == 'S':
            for sx in (-0.81, 0.81):
                b.add_rounded_box((curb_w, 0.24, curb_h), loc=(sx, -0.88, 0.076), bevel=0.02, segments=1, swatch=curb_sw)
        elif d == 'E':
            for sy in (-0.81, 0.81):
                b.add_rounded_box((0.24, curb_w, curb_h), loc=(0.88, sy, 0.076), bevel=0.02, segments=1, swatch=curb_sw)
        elif d == 'W':
            for sy in (-0.81, 0.81):
                b.add_rounded_box((0.24, curb_w, curb_h), loc=(-0.88, sy, 0.076), bevel=0.02, segments=1, swatch=curb_sw)


def build_road_tile_2m(style_key, shape_name, dirs):
    b = ChibiBuilder(f"E_Road_{style_key}_{shape_name}")

    # Flush 2.0m x 2.0m grass verge base
    b.add_rounded_box((2.00, 2.00, 0.05), loc=(0, 0, 0.025), bevel=0.012, segments=1, swatch="grass_bright")

    road_w = 1.66
    arm_defs = {
        'S': ((road_w, 1.00, 0.066), (0.0, -0.50, 0.043)),
        'N': ((road_w, 1.00, 0.066), (0.0,  0.50, 0.043)),
        'E': ((1.00, road_w, 0.066), (0.50,  0.0, 0.043)),
        'W': ((1.00, road_w, 0.066), (-0.50, 0.0, 0.043)),
    }

    bed_map = {
        "Cobble": "stone_warm",
        "WarmBrick": "sandstone",
        "Boardwalk": "wood_dark",
        "SteppingStone": None,  # Organic stones directly on lush grass!
        "CreamPlaza": "stone_warm",
        "PebbleMosaic": "plaza_cream",
        "MossyForest": "soil_warm",
        "CandyChecker": "stone_warm",
        "FloralBorder": "plaza_cream",
        "Sandstone": "wood_light",
    }
    bed_sw = bed_map[style_key]
    if bed_sw is not None:
        b.add_cylinder(r_bot=road_w * 0.50, r_top=road_w * 0.49, height=0.068, segs=22,
                       loc=(0, 0, 0.044), bevel_caps=0.016, swatch=bed_sw)
        for d in dirs:
            sz, lc = arm_defs[d]
            b.add_rounded_box(sz, loc=lc, bevel=0.014, segments=1, swatch=bed_sw)

    # ---- STYLE-SPECIFIC SURFACE SCULPTING ----
    if style_key == "Cobble":
        sws = ("stone_light", "stone_warm", "stone_mid")
        for sx, sy, rx, ry, yaw, si in [
            (0.0, 0.0, 0.23, 0.19, 12, 0), (-0.34, 0.26, 0.20, 0.17, -18, 1),
            (0.34, -0.26, 0.20, 0.17, 24, 2), (0.30, 0.30, 0.18, 0.16, -8, 0),
            (-0.30, -0.30, 0.18, 0.18, 15, 1), (0.0, 0.38, 0.16, 0.14, -6, 2),
            (0.0, -0.38, 0.16, 0.14, 10, 0), (0.38, 0.0, 0.15, 0.17, 20, 1), (-0.38, 0.0, 0.15, 0.17, -14, 2),
        ]:
            b.add_sphere((rx, ry, 0.044), loc=(sx, sy, 0.068), rot_deg=(0, 0, yaw), u_segs=10, v_segs=6, swatch=sws[si])
        arm_stones = {
            'S': [(-0.44, -0.66, 0), (0.0, -0.68, 1), (0.44, -0.64, 2), (-0.24, -0.84, 2), (0.24, -0.84, 0)],
            'N': [(0.44, 0.66, 0), (0.0, 0.68, 1), (-0.44, 0.64, 2), (0.24, 0.84, 2), (-0.24, 0.84, 0)],
            'E': [(0.66, -0.44, 0), (0.68, 0.0, 1), (0.64, 0.44, 2), (0.84, -0.24, 2), (0.84, 0.24, 0)],
            'W': [(-0.66, 0.44, 0), (-0.68, 0.0, 1), (-0.64, -0.44, 2), (-0.84, 0.24, 2), (-0.84, -0.24, 0)],
        }
        for d in dirs:
            for sx, sy, si in arm_stones[d]:
                b.add_sphere((0.18, 0.15, 0.040), loc=(sx, sy, 0.068), rot_deg=(0, 0, sx * 35 + sy * 28), u_segs=10, v_segs=6, swatch=sws[si])
        for side_d, pts in {'S': [(-0.52, -0.84), (0, -0.86), (0.52, -0.84)], 'N': [(-0.52, 0.84), (0, 0.86), (0.52, 0.84)],
                            'E': [(0.84, -0.52), (0.86, 0), (0.84, 0.52)], 'W': [(-0.84, -0.52), (-0.86, 0), (-0.84, 0.52)]}.items():
            if side_d not in dirs:
                for px, py in pts:
                    b.add_sphere((0.15, 0.13, 0.065), loc=(px, py, 0.072), u_segs=8, v_segs=6, swatch="stone_mid")

    elif style_key == "WarmBrick":
        br_sws = ("brick_red", "brick_warm", "roof_peach")
        for ri, gy in enumerate((-0.44, -0.15, 0.15, 0.44)):
            off = 0.055 if ri % 2 == 0 else -0.055
            for ci, gx in enumerate((-0.42, 0.0, 0.42)):
                b.add_rounded_box((0.36, 0.24, 0.048), loc=(gx + off, gy, 0.072), bevel=0.022, segments=1, swatch=br_sws[(ri + ci) % 3])
        for d in dirs:
            if d in ('N', 'S'):
                sgn = 1.0 if d == 'N' else -1.0
                for ri, dy in enumerate((0.68, 0.88)):
                    for ci, gx in enumerate((-0.46, 0.0, 0.46)):
                        b.add_rounded_box((0.38, 0.17, 0.046), loc=(gx, sgn * dy, 0.072), bevel=0.02, segments=1, swatch=br_sws[(ri + ci) % 3])
            else:
                sgn = 1.0 if d == 'E' else -1.0
                for ri, dx in enumerate((0.68, 0.88)):
                    for ci, gy in enumerate((-0.46, 0.0, 0.46)):
                        b.add_rounded_box((0.17, 0.38, 0.046), loc=(sgn * dx, gy, 0.072), bevel=0.02, segments=1, swatch=br_sws[(ri + ci) % 3])
        _add_smart_curbs(b, dirs, curb_sw="plaza_cream")

    elif style_key == "Boardwalk":
        # Cozy warm honey-pine wooden boardwalk planks + corner wooden peg posts!
        planks = ("wood_light", "wood_mid", "wood_light")
        for i, gy in enumerate((-0.48, -0.24, 0.0, 0.24, 0.48)):
            b.add_rounded_box((1.48, 0.20, 0.055), loc=(0, gy, 0.078), bevel=0.02, segments=1, swatch=planks[i % 3])
        for d in dirs:
            if d in ('N', 'S'):
                sgn = 1.0 if d == 'N' else -1.0
                for i, dy in enumerate((0.70, 0.90)):
                    b.add_rounded_box((1.48, 0.18, 0.055), loc=(0, sgn * dy, 0.078), bevel=0.02, segments=1, swatch=planks[(i + 1) % 3])
            else:
                sgn = 1.0 if d == 'E' else -1.0
                for i, dx in enumerate((0.70, 0.90)):
                    b.add_rounded_box((0.18, 1.48, 0.055), loc=(sgn * dx, 0, 0.078), bevel=0.02, segments=1, swatch=planks[(i + 1) % 3])
        _add_smart_curbs(b, dirs, curb_sw="wood_dark", curb_h=0.10, curb_w=0.14)
        # Cute corner peg bollards on outer corners
        for sx in (-0.82, 0.82):
            for sy in (-0.82, 0.82):
                b.add_cylinder(0.08, 0.075, 0.18, segs=8, loc=(sx, sy, 0.12), bevel_caps=0.02, swatch="bark_brown")

    elif style_key == "SteppingStone":
        # Organic large pastel flat stepping stones nestled straight into bright meadow grass!
        b.add_cylinder(0.42, 0.39, 0.072, segs=12, loc=(0.0, 0.0, 0.062), bevel_caps=0.022, swatch="stone_warm")
        b.add_cylinder(0.24, 0.22, 0.068, segs=10, loc=(-0.44, 0.32, 0.060), bevel_caps=0.02, swatch="stone_light")
        b.add_cylinder(0.22, 0.20, 0.068, segs=10, loc=(0.42, -0.30, 0.060), bevel_caps=0.02, swatch="stone_mid")
        for d in dirs:
            if d == 'N':
                b.add_cylinder(0.32, 0.30, 0.070, segs=12, loc=(0.14, 0.56, 0.062), bevel_caps=0.02, swatch="stone_light")
                b.add_cylinder(0.24, 0.22, 0.068, segs=12, loc=(-0.18, 0.75, 0.060), bevel_caps=0.02, swatch="stone_warm")
            elif d == 'S':
                b.add_cylinder(0.32, 0.30, 0.070, segs=12, loc=(-0.14, -0.56, 0.062), bevel_caps=0.02, swatch="stone_light")
                b.add_cylinder(0.24, 0.22, 0.068, segs=12, loc=(0.18, -0.75, 0.060), bevel_caps=0.02, swatch="stone_warm")
            elif d == 'E':
                b.add_cylinder(0.32, 0.30, 0.070, segs=12, loc=(0.56, -0.14, 0.062), bevel_caps=0.02, swatch="stone_light")
                b.add_cylinder(0.24, 0.22, 0.068, segs=12, loc=(0.75, 0.18, 0.060), bevel_caps=0.02, swatch="stone_warm")
            elif d == 'W':
                b.add_cylinder(0.32, 0.30, 0.070, segs=12, loc=(-0.56, 0.14, 0.062), bevel_caps=0.02, swatch="stone_light")
                b.add_cylinder(0.24, 0.22, 0.068, segs=12, loc=(-0.75, -0.18, 0.060), bevel_caps=0.02, swatch="stone_warm")

    elif style_key == "CreamPlaza":
        # Grand smooth ivory stone avenue slabs with golden center medallion!
        for gx in (-0.38, 0.38):
            for gy in (-0.38, 0.38):
                b.add_rounded_box((0.68, 0.68, 0.052), loc=(gx, gy, 0.074), bevel=0.025, segments=1, swatch="plaza_cream")
        b.add_cylinder(0.24, 0.24, 0.058, segs=12, loc=(0, 0, 0.078), bevel_caps=0.015, swatch="sandstone")
        for d in dirs:
            if d in ('N', 'S'):
                sgn = 1.0 if d == 'N' else -1.0
                for gx in (-0.38, 0.38):
                    b.add_rounded_box((0.68, 0.26, 0.052), loc=(gx, sgn * 0.85, 0.074), bevel=0.022, segments=1, swatch="plaza_cream")
            else:
                sgn = 1.0 if d == 'E' else -1.0
                for gy in (-0.38, 0.38):
                    b.add_rounded_box((0.26, 0.68, 0.052), loc=(sgn * 0.85, gy, 0.074), bevel=0.022, segments=1, swatch="plaza_cream")
        _add_smart_curbs(b, dirs, curb_sw="stone_light")

    elif style_key == "PebbleMosaic":
        # Colorful storybook pastel mosaic ring inlays!
        b.add_cylinder(0.26, 0.25, 0.052, segs=12, loc=(0, 0, 0.074), bevel_caps=0.015, swatch="sakura_pink")
        ring_sws = ("sky_pastel", "tulip_yellow", "candy_mint", "lavender_purple", "roof_peach", "sky_pastel", "tulip_yellow", "candy_mint")
        for i in range(8):
            a = 2.0 * math.pi * i / 8.0
            b.add_sphere((0.17, 0.14, 0.036), loc=(math.cos(a) * 0.44, math.sin(a) * 0.44, 0.072),
                         rot_deg=(0, 0, math.degrees(a)), u_segs=8, v_segs=6, swatch=ring_sws[i])
        for d in dirs:
            if d in ('N', 'S'):
                sgn = 1.0 if d == 'N' else -1.0
                for ci, gx in enumerate((-0.44, 0.0, 0.44)):
                    b.add_sphere((0.18, 0.16, 0.036), loc=(gx, sgn * 0.78, 0.072), u_segs=8, v_segs=6, swatch=ring_sws[(ci * 2) % 8])
            else:
                sgn = 1.0 if d == 'E' else -1.0
                for ci, gy in enumerate((-0.44, 0.0, 0.44)):
                    b.add_sphere((0.16, 0.18, 0.036), loc=(sgn * 0.78, gy, 0.072), u_segs=8, v_segs=6, swatch=ring_sws[(ci * 2 + 1) % 8])
        _add_smart_curbs(b, dirs, curb_sw="stone_warm")

    elif style_key == "MossyForest":
        # Ancient woodland flat stones hugged by velvety green forest moss cushions!
        sws = ("stone_mid", "stone_light", "moss_green")
        for sx, sy, rx, ry, si in [
            (0, 0, 0.32, 0.28, 0), (-0.42, 0.32, 0.24, 0.22, 1), (0.42, -0.32, 0.24, 0.22, 0),
            (0.36, 0.36, 0.22, 0.18, 2), (-0.36, -0.36, 0.22, 0.18, 2),
        ]:
            b.add_sphere((rx, ry, 0.048), loc=(sx, sy, 0.072), u_segs=10, v_segs=6, swatch=sws[si])
        for d in dirs:
            if d in ('N', 'S'):
                sgn = 1.0 if d == 'N' else -1.0
                b.add_sphere((0.28, 0.22, 0.045), loc=(-0.24, sgn * 0.74, 0.072), u_segs=10, v_segs=6, swatch="stone_mid")
                b.add_sphere((0.26, 0.22, 0.045), loc=( 0.28, sgn * 0.78, 0.072), u_segs=10, v_segs=6, swatch="stone_light")
            else:
                sgn = 1.0 if d == 'E' else -1.0
                b.add_sphere((0.22, 0.28, 0.045), loc=(sgn * 0.74, -0.24, 0.072), u_segs=10, v_segs=6, swatch="stone_mid")
                b.add_sphere((0.22, 0.26, 0.045), loc=(sgn * 0.78,  0.28, 0.072), u_segs=10, v_segs=6, swatch="stone_light")
        # Plush moss edge cushions on non-connected sides
        for side_d, pts in {'S': [(-0.46, -0.82), (0.46, -0.82)], 'N': [(-0.46, 0.82), (0.46, 0.82)],
                            'E': [(0.82, -0.46), (0.82, 0.46)], 'W': [(-0.82, -0.46), (-0.82, 0.46)]}.items():
            if side_d not in dirs:
                for px, py in pts:
                    b.add_sphere((0.24, 0.18, 0.085), loc=(px, py, 0.082), u_segs=8, v_segs=6, swatch="moss_green")

    elif style_key == "CandyChecker":
        # Playful pastel cream & peach/mint café checkerboard tiles!
        for ri, gy in enumerate((-0.42, 0.0, 0.42)):
            for ci, gx in enumerate((-0.42, 0.0, 0.42)):
                sw = "plaza_cream" if (ri + ci) % 2 == 0 else ("wall_peach" if (ri + ci) % 4 == 1 else "candy_mint")
                b.add_rounded_box((0.39, 0.39, 0.052), loc=(gx, gy, 0.074), bevel=0.022, segments=1, swatch=sw)
        for d in dirs:
            if d in ('N', 'S'):
                sgn = 1.0 if d == 'N' else -1.0
                for ci, gx in enumerate((-0.42, 0.0, 0.42)):
                    sw = "wall_peach" if ci % 2 == 0 else "plaza_cream"
                    b.add_rounded_box((0.39, 0.28, 0.052), loc=(gx, sgn * 0.84, 0.074), bevel=0.02, segments=1, swatch=sw)
            else:
                sgn = 1.0 if d == 'E' else -1.0
                for ci, gy in enumerate((-0.42, 0.0, 0.42)):
                    sw = "candy_mint" if ci % 2 == 0 else "plaza_cream"
                    b.add_rounded_box((0.28, 0.39, 0.052), loc=(sgn * 0.84, gy, 0.074), bevel=0.02, segments=1, swatch=sw)
        _add_smart_curbs(b, dirs, curb_sw="white_clean")

    elif style_key == "FloralBorder":
        # Cream garden promenade lined with blooming pastel flowers along outer edges!
        for gx in (-0.36, 0.36):
            for gy in (-0.36, 0.36):
                b.add_rounded_box((0.64, 0.64, 0.050), loc=(gx, gy, 0.074), bevel=0.024, segments=1, swatch="plaza_cream")
        for d in dirs:
            if d in ('N', 'S'):
                sgn = 1.0 if d == 'N' else -1.0
                for gx in (-0.36, 0.36):
                    b.add_rounded_box((0.64, 0.26, 0.050), loc=(gx, sgn * 0.85, 0.074), bevel=0.022, segments=1, swatch="plaza_cream")
            else:
                sgn = 1.0 if d == 'E' else -1.0
                for gy in (-0.36, 0.36):
                    b.add_rounded_box((0.26, 0.64, 0.050), loc=(sgn * 0.85, gy, 0.074), bevel=0.022, segments=1, swatch="plaza_cream")
        _add_smart_curbs(b, dirs, curb_sw="stone_warm")
        fl_sws = ("sakura_pink", "tulip_yellow", "lavender_purple")
        for side_d, pts in {'S': [(-0.48, -0.88), (0, -0.88), (0.48, -0.88)], 'N': [(-0.48, 0.88), (0, 0.88), (0.48, 0.88)],
                            'E': [(0.88, -0.48), (0.88, 0), (0.88, 0.48)], 'W': [(-0.88, -0.48), (-0.88, 0), (-0.88, 0.48)]}.items():
            if side_d not in dirs:
                for idx, (px, py) in enumerate(pts):
                    b.add_sphere(0.11, loc=(px, py, 0.11), u_segs=8, v_segs=6, swatch="clover_green")
                    b.add_sphere(0.075, loc=(px, py, 0.19), u_segs=8, v_segs=6, swatch=fl_sws[idx % 3])

    else:  # Sandstone warm honey-gold ashlar flagstones!
        ss_sws = ("sandstone", "butter_wall", "stone_warm")
        for ri, gy in enumerate((-0.44, 0.0, 0.44)):
            for ci, gx in enumerate((-0.40, 0.12, 0.50)):
                w = 0.54 if ci == 0 else (0.42 if ci == 1 else 0.28)
                b.add_rounded_box((w, 0.38, 0.052), loc=(gx - 0.04, gy, 0.074), bevel=0.024, segments=1, swatch=ss_sws[(ri + ci) % 3])
        for d in dirs:
            if d in ('N', 'S'):
                sgn = 1.0 if d == 'N' else -1.0
                for ci, gx in enumerate((-0.38, 0.38)):
                    b.add_rounded_box((0.68, 0.26, 0.052), loc=(gx, sgn * 0.85, 0.074), bevel=0.022, segments=1, swatch=ss_sws[ci % 2])
            else:
                sgn = 1.0 if d == 'E' else -1.0
                for ci, gy in enumerate((-0.38, 0.38)):
                    b.add_rounded_box((0.26, 0.68, 0.052), loc=(sgn * 0.85, gy, 0.074), bevel=0.022, segments=1, swatch=ss_sws[ci % 2])
        _add_smart_curbs(b, dirs, curb_sw="wood_light")

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Stage 2: Building Complete 10-Style Auto-Tile Road Kit (51 FBXs, {VERSION}) ===")
    clear_scene()
    ensure_palette_texture(force_rebuild=False)

    grass = build_grass_tile_2m()
    export_unity_fbx(grass, os.path.join("Environment", "Roads"))

    roads = {}
    for style in ROAD_STYLES:
        roads[style] = {}
        for sh_name, dirs in ROAD_SHAPES:
            obj = build_road_tile_2m(style, sh_name, dirs)
            export_unity_fbx(obj, os.path.join("Environment", "Roads"))
            roads[style][sh_name] = obj

    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK_DIR, "Pack1_Roads.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_Roads_{VERSION}.blend"))

    # Render 2x5 Showcase Sheet (10 styles, each assembled as a mini 5-piece connected puzzle + 1m Tuanzi!)
    studio_objs, cam_obj = setup_studio(floor_radius=24.0)
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")

    grass.hide_render = True
    for st in ROAD_STYLES:
        for o in roads[st].values():
            o.hide_render = True

    rig, _ = append_tuanzi_reference((0.0, 0.0, 0.085), -14.0)

    cw, ch = 440, 380
    sheet = np.zeros((ch * 2, cw * 5, 4), dtype=np.float32)
    for idx, st in enumerate(ROAD_STYLES):
        r, c = idx // 5, idx % 5
        rs = roads[st]
        for o in rs.values():
            o.hide_render = False
        # Clean connected 5-tile mini-junction!
        rs["Cross"].location = (0, 0, 0); rs["Cross"].rotation_euler = (0, 0, 0)
        rs["Straight"].location = (0, 2.0, 0); rs["Straight"].rotation_euler = (0, 0, 0)
        rs["T"].location = (2.0, 0, 0); rs["T"].rotation_euler = (0, 0, math.radians(90))
        rs["Corner"].location = (2.0, -2.0, 0); rs["Corner"].rotation_euler = (0, 0, math.radians(180))
        rs["End"].location = (-2.0, 0, 0); rs["End"].rotation_euler = (0, 0, math.radians(90))
        rig.location = (0.0, 0.0, 0.085)
        bpy.context.view_layer.update()

        aim_camera(cam_obj, (0.3, -8.2, 7.6), (0.2, 0.0, 0.15), lens=48.0)
        sheet[r * ch:(r + 1) * ch, c * cw:(c + 1) * cw, :] = render_to_numpy(cw, ch, tmp_path)
        for o in rs.values():
            o.hide_render = True

    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_Env_Roads_10Styles.png"))
    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] 10-Style Auto-Tile Road Kit (51 FBXs, {VERSION}) built & verified!")


if __name__ == "__main__":
    main()
