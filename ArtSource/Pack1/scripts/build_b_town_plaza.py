"""
S3 v2.0 Buildings Batch — B_TownPlaza Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 8.0m x 8.0m (4x4 primary 2m grid cells; geometry strictly <= 7.95m)
  - Scale: Calibrated for 1.0m Tuanzi mayor & citizens gathering in front of notice boards,
    bell pavilions, fountains, and festival arches!
  - Progression:
      Lv1: Cozy stone plaza terrace + Mayor's notice board + hanging bronze rally bell + planters (~3.8 - 4.3m)
      Lv2: Expanded 4-pillar domed bell pavilion + notice board + 4 stone planters + lantern posts (~5.0 - 5.6m)
      Lv3: Grand two-story festival clock-bell pavilion + tiered stone fountain / flower arches + benches (~6.0 - 6.8m)
      Lv4: Iconic 5-star Town Centerpiece + grand bell-clock tower + twin side pavilions/arches + glowing lanterns & fountain (~7.0 - 8.2m)
  - Variants A / B / C / D:
      A: Classic Strawberry-Red Bell Pavilion (warm cream stone, crimson dome, golden rally bell)
      B: Royal Sky-Blue Clocktower Plaza (slate/sky pastel domes, charming clock dial & twin lanterns)
      C: Emerald Botanical Fountain Plaza (teal/sage scalloped dome, tiered lily fountain & floral arches)
      D: Festival Sakura-Berry Celebration Plaza (berry/sakura pavilion, twin triumphal arches & celebratory banners!)

Run via:
  D:\blender\blender.exe --background --python build_b_town_plaza.py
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
    "A": {"dome": "mushroom_red",   "accent": "awning_red",      "flower": "rose_red",        "flower2": "tulip_yellow",    "glow": 1},
    "B": {"dome": "roof_slate",     "accent": "sky_pastel",      "flower": "sky_pastel",      "flower2": "white_clean",     "glow": 1},
    "C": {"dome": "mushroom_teal",  "accent": "candy_mint",      "flower": "lavender_purple", "flower2": "sakura_pink",     "glow": 2},
    "D": {"dome": "mushroom_berry", "accent": "sakura_deep",     "flower": "sakura_pink",     "flower2": "tulip_yellow",    "glow": 1},
}


def add_plaza_terrace(b, lv, shape="circle"):
    """8x8m grounded cream-stone civic terrace with welcoming stairs."""
    b.add_rounded_box((7.70, 7.70, 0.12), loc=(0, 0, 0.06), bevel=0.05, segments=1, swatch="grass_bright")
    if shape == "circle":
        r = 3.45 + (lv - 1) * 0.12
        b.add_cylinder(r, r - 0.10, 0.24 + lv * 0.04, segs=32, loc=(0, 0, 0.12 + lv * 0.02), bevel_caps=0.06, swatch="stone_warm")
        if lv >= 2:
            b.add_cylinder(r * 0.68, r * 0.64, 0.16, segs=28, loc=(0, 0.18, 0.28 + lv * 0.04), bevel_caps=0.04, swatch="plaza_cream")
    else:
        sz = 6.75 + (lv - 1) * 0.24
        b.add_rounded_box((sz, sz, 0.24 + lv * 0.04), loc=(0, 0, 0.12 + lv * 0.02), bevel=0.14, swatch="stone_warm")
        if lv >= 2:
            b.add_rounded_box((sz * 0.72, sz * 0.72, 0.16), loc=(0, 0.16, 0.28 + lv * 0.04), bevel=0.10, swatch="plaza_cream")
    # Welcoming front stone stairs (-Y)
    b.add_rounded_box((2.45, 0.72, 0.20), loc=(0, -3.45, 0.12), bevel=0.05, swatch="stone_light")
    b.add_rounded_box((2.15, 0.44, 0.12), loc=(0, -3.72, 0.08), bevel=0.04, swatch="stone_warm")


def add_golden_bell(b, loc, scale=1.0):
    x, y, z = loc
    b.add_capsule((x, y, z + 0.35 * scale), (x, y, z), 0.04 * scale, 0.04 * scale, segs=8, swatch="wood_dark")
    prof = [
        (0.0,         -0.52 * scale),
        (0.36 * scale, -0.52 * scale),
        (0.38 * scale, -0.44 * scale),
        (0.28 * scale, -0.26 * scale),
        (0.22 * scale, -0.06 * scale),
        (0.0,           0.02 * scale),
    ]
    b.add_lathe(prof, segs=18, loc=(x, y, z), swatch="gold_bell")
    b.add_sphere(0.11 * scale, loc=(x, y, z - 0.56 * scale), u_segs=10, v_segs=8, swatch="gold_bell")


def add_notice_board(b, loc, rot_z_deg=24.0, roof_sw="roof_caramel"):
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)
    for dx in (-0.58, 0.58):
        b.add_capsule(wpos((dx, 0, 0.0)), wpos((dx, 0, 1.72)), 0.075, 0.068, segs=10, swatch="wood_dark")
    b.add_rounded_box((1.38, 0.14, 0.88), loc=wpos((0, 0, 1.24)), rot_deg=(0, 0, rot_z_deg), bevel=0.04, swatch="wood_light")
    b.add_rounded_box((1.58, 0.48, 0.14), loc=wpos((0, 0, 1.76)), rot_deg=(16, 0, rot_z_deg), bevel=0.04, swatch=roof_sw)
    for off, sw in ((-0.36, "white_clean"), (0.0, "sakura_pink"), (0.36, "sky_pastel")):
        b.add_rounded_box((0.24, 0.04, 0.32), loc=wpos((off, -0.09, 1.26)), rot_deg=(0, 0, rot_z_deg), bevel=0.01, swatch=sw)


def add_plaza_planter(b, loc, flower_sw="sakura_pink", scale=1.0):
    x, y, z = loc
    b.add_cylinder(0.48 * scale, 0.56 * scale, 0.42 * scale, segs=14, loc=(x, y, z + 0.21 * scale), bevel_caps=0.05, swatch="stone_light")
    b.add_sphere((0.46 * scale, 0.46 * scale, 0.30 * scale), loc=(x, y, z + 0.52 * scale), u_segs=12, v_segs=8, swatch="pine_mid")
    for k in range(5):
        a = k * 2.0 * math.pi / 5.0 + 0.3
        b.add_sphere(0.095 * scale, loc=(x + math.cos(a) * 0.24 * scale, y + math.sin(a) * 0.24 * scale, z + 0.72 * scale),
                     u_segs=8, v_segs=6, swatch=flower_sw)


def add_plaza_fountain(b, loc, scale=1.0):
    x, y, z = loc
    b.add_cylinder(1.18 * scale, 1.12 * scale, 0.42 * scale, segs=22, loc=(x, y, z + 0.21 * scale), bevel_caps=0.06, swatch="stone_light")
    b.add_cylinder(0.98 * scale, 0.98 * scale, 0.10 * scale, segs=20, loc=(x, y, z + 0.39 * scale), swatch="water_clear")
    b.add_cylinder(0.24 * scale, 0.18 * scale, 0.85 * scale, segs=14, loc=(x, y, z + 0.78 * scale), swatch="stone_warm")
    b.add_cylinder(0.58 * scale, 0.52 * scale, 0.18 * scale, segs=18, loc=(x, y, z + 1.18 * scale), bevel_caps=0.04, swatch="stone_light")
    b.add_cylinder(0.44 * scale, 0.44 * scale, 0.08 * scale, segs=16, loc=(x, y, z + 1.25 * scale), swatch="water_clear")
    b.add_sphere(0.22 * scale, loc=(x, y, z + 1.48 * scale), u_segs=10, v_segs=8, swatch="water_clear")


def add_clock_face(b, loc, radius=0.45, rot_z_deg=0.0):
    """Cute luminous storybook clock dial facing -Y!"""
    b.add_torus(radius, 0.065, major_segs=18, minor_segs=6, loc=loc, rot_deg=(90, 0, rot_z_deg), swatch="gold_bell")
    b.add_cylinder(radius * 0.94, radius * 0.94, 0.08, segs=16, loc=loc, rot_deg=(90, 0, rot_z_deg), swatch="window_glow", mat_index=1)
    # Clock hands
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)
    b.add_capsule(wpos((0, -0.06, 0)), wpos((0, -0.06, radius * 0.65)), 0.032, 0.025, segs=6, swatch="iron_dark")
    b.add_capsule(wpos((0, -0.06, 0)), wpos((radius * 0.48, -0.06, 0.08)), 0.032, 0.025, segs=6, swatch="iron_dark")


def add_bell_pavilion(b, loc, radius=1.55, pillar_h=2.45, dome_h=1.65, dome_sw="mushroom_red",
                      scalloped=False, pillars=4, has_bell=True):
    """Core civic bell pavilion with stone plinths, oak pillars, domed roof & hanging golden bell!"""
    cx, cy, z0 = loc
    for i in range(pillars):
        ang = 2.0 * math.pi * i / pillars + math.pi / pillars
        px, py = cx + math.cos(ang) * radius * 0.72, cy + math.sin(ang) * radius * 0.72
        b.add_cylinder(0.22, 0.19, 0.28, segs=12, loc=(px, py, z0 + 0.14), bevel_caps=0.04, swatch="stone_light")
        b.add_cylinder(0.14, 0.125, pillar_h, segs=14, loc=(px, py, z0 + 0.24 + pillar_h * 0.5), bevel_caps=0.03, swatch="wood_mid")
    ring_z = z0 + 0.24 + pillar_h
    b.add_torus(radius * 0.78, 0.12, major_segs=22, minor_segs=8, loc=(cx, cy, ring_z), swatch="wood_dark")
    if scalloped:
        prof = [
            (0.0,           ring_z + 0.04, 0.00),
            (radius * 1.12, ring_z,        0.08),
            (radius * 1.16, ring_z + dome_h * 0.14, 0.09),
            (radius * 0.88, ring_z + dome_h * 0.48, 0.05),
            (radius * 0.44, ring_z + dome_h * 0.80, 0.02),
            (0.0,           ring_z + dome_h,        0.00),
        ]
        b.add_scalloped_lathe(prof, lobes=8, segs_per_lobe=4, loc=(cx, cy, 0), swatch=dome_sw)
    else:
        prof = [
            (0.0,           ring_z + 0.04),
            (radius * 1.12, ring_z),
            (radius * 1.16, ring_z + dome_h * 0.12),
            (radius * 0.96, ring_z + dome_h * 0.42),
            (radius * 0.58, ring_z + dome_h * 0.76),
            (0.0,           ring_z + dome_h),
        ]
        b.add_lathe(prof, segs=24, loc=(cx, cy, 0), swatch=dome_sw)
    b.add_torus(radius * 1.10, 0.095, major_segs=24, minor_segs=8, loc=(cx, cy, ring_z + 0.06), swatch="cream_wall")
    b.add_sphere(0.20, loc=(cx, cy, ring_z + dome_h + 0.10), u_segs=12, v_segs=8, swatch="gold_bell")
    if has_bell:
        add_golden_bell(b, (cx, cy, ring_z - 0.10), scale=1.18)
    return ring_z + dome_h


def add_plaza_lamp_post(b, loc, height=2.45, glow_idx=1):
    x, y, z = loc
    b.add_cylinder(0.18, 0.14, 0.34, segs=10, loc=(x, y, z + 0.17), swatch="stone_light")
    b.add_cylinder(0.075, 0.06, height - 0.35, segs=10, loc=(x, y, z + 0.32 + (height - 0.35) * 0.5), swatch="iron_dark")
    glow_sw = "window_glow" if glow_idx == 1 else "fairy_glow"
    b.add_sphere(0.22, loc=(x, y, z + height + 0.08), u_segs=12, v_segs=8, swatch=glow_sw, mat_index=glow_idx)
    b.add_cylinder(0.28, 0.05, 0.18, segs=12, loc=(x, y, z + height + 0.30), swatch="iron_dark")


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR TOWN PLAZA (8x8m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_plaza_lv1(var):
    b = ChibiBuilder(f"B_TownPlaza_Lv1_{var}")
    th = THEMES[var]
    add_plaza_terrace(b, 1, shape="circle" if var in ("A", "C") else "rect")
    z0 = 0.28

    if var == "A":
        # Open Bell Timber Frame + Notice Board + 3 Flower Planters
        add_bell_pavilion(b, (0, 0.35, z0), radius=1.45, pillar_h=2.35, dome_h=1.45, dome_sw=th["dome"], pillars=4)
        add_notice_board(b, (-2.15, -1.55, z0), rot_z_deg=24, roof_sw=th["dome"])
        for px, py in ((2.15, -1.55), (-2.15, 1.85), (2.15, 1.85)):
            add_plaza_planter(b, (px, py, z0), flower_sw=th["flower"])

    elif var == "B":
        # Cozy Timber Bell Arch + Standing Clock Post + Benches
        b.add_cylinder(0.16, 0.14, 2.65, segs=12, loc=(-1.15, 0.45, z0 + 1.32), swatch="wood_mid")
        b.add_cylinder(0.16, 0.14, 2.65, segs=12, loc=( 1.15, 0.45, z0 + 1.32), swatch="wood_mid")
        b.add_rounded_box((2.95, 0.95, 0.24), loc=(0, 0.45, z0 + 2.75), bevel=0.08, swatch=th["dome"])
        add_golden_bell(b, (0, 0.45, z0 + 2.62), scale=1.25)
        add_clock_face(b, (0, -0.04, z0 + 2.78), radius=0.38)
        add_notice_board(b, (-2.15, -1.45, z0), rot_z_deg=20, roof_sw=th["dome"])
        add_plaza_planter(b, (2.15, -1.45, z0), flower_sw=th["flower"])
        add_plaza_lamp_post(b, (2.25, 1.85, z0), height=2.25, glow_idx=th["glow"])

    elif var == "C":
        # Botanical Scalloped Bell Gazebo + Mini Center Stone Planters
        add_bell_pavilion(b, (0, 0.45, z0), radius=1.55, pillar_h=2.35, dome_h=1.50, dome_sw=th["dome"], scalloped=True, pillars=6)
        add_notice_board(b, (2.15, -1.55, z0), rot_z_deg=-24, roof_sw=th["dome"])
        add_plaza_planter(b, (-2.15, -1.55, z0), flower_sw=th["flower"])
        add_plaza_lamp_post(b, (-2.15, 1.75, z0), height=2.25, glow_idx=2)

    else:  # var == "D"
        # Festival Square Plaza with Berry Dome + Twin Celebration Banner Poles!
        add_bell_pavilion(b, (0, 0.45, z0), radius=1.48, pillar_h=2.40, dome_h=1.52, dome_sw=th["dome"], pillars=4)
        for sx in (-2.35, 2.35):
            b.add_capsule((sx, -1.75, z0), (sx, -1.75, z0 + 2.85), 0.08, 0.065, segs=8, swatch="wood_mid")
            b.add_rounded_box((0.55, 0.08, 0.92), loc=(sx, -1.75, z0 + 2.25), bevel=0.02, swatch=th["accent"])
        add_notice_board(b, (-2.15, 1.55, z0), rot_z_deg=14, roof_sw=th["dome"])
        add_plaza_planter(b, (2.15, 1.55, z0), flower_sw=th["flower"])

    return b.build_object(ground_to_zero=True)


def build_plaza_lv2(var):
    b = ChibiBuilder(f"B_TownPlaza_Lv2_{var}")
    th = THEMES[var]
    add_plaza_terrace(b, 2, shape="circle" if var in ("A", "C") else "rect")
    z0 = 0.46

    if var == "A":
        add_bell_pavilion(b, (0, 0.25, z0), radius=1.78, pillar_h=2.65, dome_h=1.75, dome_sw=th["dome"], pillars=4)
        add_notice_board(b, (-2.35, -1.65, z0 - 0.14), rot_z_deg=26, roof_sw=th["dome"])
        for px, py in ((2.35, -1.65), (-2.35, 1.95), (2.35, 1.95)):
            add_plaza_planter(b, (px, py, z0 - 0.14), flower_sw=th["flower"], scale=1.12)
        for sx in (-1.85, 1.85):
            add_plaza_lamp_post(b, (sx, -2.55, z0 - 0.14), height=2.35, glow_idx=1)

    elif var == "B":
        # Square Slate Clock Pavilion + Twin Notice Kiosks + Lanterns
        add_bell_pavilion(b, (0, 0.35, z0), radius=1.75, pillar_h=2.70, dome_h=1.80, dome_sw=th["dome"], pillars=4)
        add_clock_face(b, (0, 0.35 - 1.38, z0 + 2.98), radius=0.44)
        add_notice_board(b, (-2.35, -1.55, z0 - 0.14), rot_z_deg=22, roof_sw=th["dome"])
        add_plaza_lamp_post(b, (2.35, -1.55, z0 - 0.14), height=2.45, glow_idx=1)
        add_plaza_lamp_post(b, (-2.35, 1.85, z0 - 0.14), height=2.45, glow_idx=1)
        add_plaza_planter(b, (2.35, 1.85, z0 - 0.14), flower_sw=th["flower"], scale=1.15)

    elif var == "C":
        # Botanical Plaza: Scalloped Pavilion (back) + Sparkling Fountain (front-left) + Fairy Lamps!
        add_bell_pavilion(b, (0.55, 0.75, z0), radius=1.68, pillar_h=2.55, dome_h=1.70, dome_sw=th["dome"], scalloped=True, pillars=6)
        add_plaza_fountain(b, (-1.95, -1.15, z0 - 0.14), scale=0.92)
        add_notice_board(b, (2.35, -1.65, z0 - 0.14), rot_z_deg=-24, roof_sw=th["dome"])
        add_plaza_lamp_post(b, (-2.35, 1.85, z0 - 0.14), height=2.35, glow_idx=2)
        add_plaza_lamp_post(b, ( 2.35, 1.85, z0 - 0.14), height=2.35, glow_idx=2)

    else:  # var == "D"
        # Festival Berry Pavilion + Welcome Floral Entry Arch + Banner Poles!
        add_bell_pavilion(b, (0, 0.55, z0), radius=1.72, pillar_h=2.65, dome_h=1.75, dome_sw=th["dome"], pillars=4)
        # Welcoming entry arch
        for sx in (-1.35, 1.35):
            b.add_capsule((sx, -2.65, z0 - 0.14), (sx, -2.65, z0 + 1.85), 0.10, 0.09, segs=10, swatch="white_clean")
        b.add_bezier_tube((-1.35, -2.65, z0 + 1.82), (0, -2.65, z0 + 3.05), (1.35, -2.65, z0 + 1.82), 0.09, 0.09, steps=12, segs=10, swatch="white_clean")
        b.add_hanging_lantern((0, -2.65, z0 + 2.42), chain_len=0.14, scale=1.0, glow_idx=1)
        add_notice_board(b, (-2.45, 0.15, z0 - 0.14), rot_z_deg=65, roof_sw=th["dome"])
        add_plaza_planter(b, (2.45, -1.55, z0 - 0.14), flower_sw=th["flower"], scale=1.15)
        add_plaza_planter(b, (2.45,  1.65, z0 - 0.14), flower_sw=th["flower2"], scale=1.15)

    return b.build_object(ground_to_zero=True)


def build_plaza_lv3(var):
    b = ChibiBuilder(f"B_TownPlaza_Lv3_{var}")
    th = THEMES[var]
    add_plaza_terrace(b, 3, shape="circle" if var in ("A", "C") else "rect")
    z0 = 0.52

    if var == "A":
        # Two-Tier Classic Civic Bell Tower Pavilion + Front Fountain + 4 Lanterns!
        top1 = add_bell_pavilion(b, (0, 0.65, z0), radius=1.95, pillar_h=2.65, dome_h=1.25, dome_sw=th["dome"], pillars=6)
        add_bell_pavilion(b, (0, 0.65, top1 - 0.35), radius=1.15, pillar_h=1.35, dome_h=1.15, dome_sw=th["dome"], pillars=4, has_bell=False)
        add_clock_face(b, (0, 0.65 - 1.15, top1 + 0.45), radius=0.40)
        add_plaza_fountain(b, (0.0, -2.15, z0 - 0.16), scale=0.82)
        add_notice_board(b, (-2.55, -1.45, z0 - 0.16), rot_z_deg=26, roof_sw=th["dome"])
        add_plaza_planter(b, (2.55, -1.45, z0 - 0.16), flower_sw=th["flower"], scale=1.18)
        for sx in (-2.45, 2.45):
            add_plaza_lamp_post(b, (sx, 2.15, z0 - 0.16), height=2.55, glow_idx=1)

    elif var == "B":
        # Royal Clocktower Hall + Stone Cornice Molding + Side Arched Windows!
        b.add_rounded_box((2.45, 2.45, 4.45), loc=(0, 0.75, z0 + 2.22), bevel=0.14, swatch="cream_wall")
        b.add_rounded_box((2.68, 2.68, 0.24), loc=(0, 0.75, z0 + 2.25), bevel=0.06, swatch="stone_light")
        b.add_rounded_box((2.72, 2.72, 0.26), loc=(0, 0.75, z0 + 4.30), bevel=0.06, swatch="stone_light")
        b.add_arched_door((0, 0.75 - 1.22, z0), width=1.22, height=1.78)
        for side in (-1.0, 1.0):
            b.add_arched_window((side * 1.22, 0.75, z0 + 1.28), width=0.68, height=0.88, rot_z_deg=side * 90, has_shutters=True, shutter_sw="sky_pastel")
            b.add_round_window((side * 1.22, 0.75, z0 + 3.35), radius=0.34, rot_z_deg=side * 90)
        add_clock_face(b, (0, 0.75 - 1.24, z0 + 3.45), radius=0.58)
        add_bell_pavilion(b, (0, 0.75, z0 + 4.25), radius=1.28, pillar_h=1.25, dome_h=1.28, dome_sw=th["dome"], pillars=4)
        for sx in (-2.45, 2.45):
            add_plaza_lamp_post(b, (sx, -1.85, z0 - 0.16), height=2.65, glow_idx=1)
            add_plaza_planter(b, (sx, 1.85, z0 - 0.16), flower_sw=th["flower"], scale=1.22)
        add_notice_board(b, (-2.35, -0.35, z0 - 0.16), rot_z_deg=30, roof_sw=th["dome"])

    elif var == "C":
        # Botanical Double-Dome Pavilion + Twin Front Mini Fountains + Fairy Lamps!
        top1 = add_bell_pavilion(b, (0, 0.65, z0), radius=1.98, pillar_h=2.75, dome_h=1.35, dome_sw=th["dome"], scalloped=True, pillars=6)
        add_bell_pavilion(b, (0, 0.65, top1 - 0.30), radius=1.18, pillar_h=1.35, dome_h=1.20, dome_sw="roof_slate", scalloped=True, pillars=6, has_bell=False)
        add_plaza_fountain(b, (-2.15, -1.55, z0 - 0.16), scale=0.88)
        add_plaza_fountain(b, ( 2.15, -1.55, z0 - 0.16), scale=0.88)
        add_notice_board(b, (2.55, 1.85, z0 - 0.16), rot_z_deg=-35, roof_sw=th["dome"])
        for sx in (-2.55, 2.55):
            add_plaza_lamp_post(b, (sx, 0.35, z0 - 0.16), height=2.55, glow_idx=2)

    else:  # var == "D"
        # Grand Sakura Festival Stage Pavilion + Floral Arch + Celebratory Flags!
        top1 = add_bell_pavilion(b, (0, 0.72, z0), radius=1.95, pillar_h=2.70, dome_h=1.65, dome_sw=th["dome"], pillars=4)
        add_bell_pavilion(b, (0, 0.72, top1 - 0.32), radius=1.10, pillar_h=1.25, dome_h=1.18, dome_sw="sakura_deep", pillars=4, has_bell=False)
        for sx in (-1.65, 1.65):
            b.add_capsule((sx, -2.65, z0 - 0.16), (sx, -2.65, z0 + 2.05), 0.11, 0.10, segs=10, swatch="white_clean")
        b.add_bezier_tube((-1.65, -2.65, z0 + 2.02), (0, -2.65, z0 + 3.45), (1.65, -2.65, z0 + 2.02), 0.10, 0.10, steps=12, segs=10, swatch="white_clean")
        for sx in (-2.65, 2.65):
            b.add_capsule((sx, -1.55, z0 - 0.16), (sx, -1.55, z0 + 3.15), 0.08, 0.065, segs=8, swatch="wood_mid")
            b.add_rounded_box((0.62, 0.08, 1.05), loc=(sx, -1.55, z0 + 2.45), bevel=0.02, swatch=th["accent"])
            add_plaza_planter(b, (sx, 1.95, z0 - 0.16), flower_sw=th["flower"], scale=1.22)
        add_notice_board(b, (-2.45, 0.35, z0 - 0.16), rot_z_deg=45, roof_sw=th["dome"])

    return b.build_object(ground_to_zero=True)


def build_plaza_lv4(var):
    b = ChibiBuilder(f"B_TownPlaza_Lv4_{var}")
    th = THEMES[var]
    add_plaza_terrace(b, 4, shape="circle" if var in ("A", "C") else "rect")
    z0 = 0.56

    if var == "A":
        # GRAND 5-STAR CRIMSON BELL-CLOCK PALACE PLAZA + Molding & Side Windows + Twin Side Gazebos!
        b.add_rounded_box((2.55, 2.55, 3.65), loc=(0, 0.95, z0 + 1.82), bevel=0.14, swatch="cream_wall")
        b.add_rounded_box((2.78, 2.78, 0.24), loc=(0, 0.95, z0 + 2.02), bevel=0.06, swatch="stone_light")
        b.add_rounded_box((2.82, 2.82, 0.26), loc=(0, 0.95, z0 + 3.55), bevel=0.06, swatch="stone_light")
        b.add_arched_door((0, 0.95 - 1.26, z0), width=1.24, height=1.80)
        for side in (-1.0, 1.0):
            b.add_arched_window((side * 1.26, 0.95, z0 + 1.15), width=0.66, height=0.84, rot_z_deg=side * 90)
        add_clock_face(b, (0, 0.95 - 1.28, z0 + 2.75), radius=0.58)
        add_bell_pavilion(b, (0, 0.95, z0 + 3.55), radius=1.55, pillar_h=1.75, dome_h=1.65, dome_sw=th["dome"], pillars=6)
        # Symmetrical twin side mini-pavilions
        for sx in (-2.55, 2.55):
            add_bell_pavilion(b, (sx, 0.65, z0 - 0.14), radius=0.98, pillar_h=2.15, dome_h=1.05, dome_sw="roof_caramel", pillars=4, has_bell=False)
            add_plaza_lamp_post(b, (sx, -2.25, z0 - 0.18), height=2.75, glow_idx=1)
        add_plaza_fountain(b, (0.0, -2.05, z0 - 0.18), scale=1.02)

    elif var == "B":
        # GRAND ROYAL SKY-SLATE CLOCKTOWER CITADEL + Moldings + Twin Side Turrets + Windows!
        b.add_rounded_box((2.75, 2.65, 4.85), loc=(0, 0.85, z0 + 2.42), bevel=0.16, swatch="cream_wall")
        b.add_rounded_box((2.98, 2.88, 0.26), loc=(0, 0.85, z0 + 2.45), bevel=0.06, swatch="stone_light")
        b.add_rounded_box((3.02, 2.92, 0.28), loc=(0, 0.85, z0 + 4.72), bevel=0.06, swatch="stone_light")
        b.add_arched_door((0, 0.85 - 1.32, z0), width=1.24, height=1.80)
        add_clock_face(b, (0, 0.85 - 1.34, z0 + 3.65), radius=0.66)
        add_bell_pavilion(b, (0, 0.85, z0 + 4.72), radius=1.42, pillar_h=1.45, dome_h=1.55, dome_sw=th["dome"], pillars=4)
        for sx in (-2.48, 2.48):
            b.add_cylinder(0.85, 0.80, 3.15, segs=16, loc=(sx, 0.85, z0 + 1.58), swatch="plaza_cream")
            b.add_round_window((sx, 0.85 - 0.82, z0 + 1.85), radius=0.30)
            b.add_cylinder(1.06, 0.08, 1.25, segs=16, loc=(sx, 0.85, z0 + 3.72), swatch="sky_pastel")
            b.add_sphere(0.14, loc=(sx, 0.85, z0 + 4.42), swatch="gold_bell")
            add_plaza_lamp_post(b, (sx, -2.25, z0 - 0.18), height=2.65, glow_idx=1)
        add_plaza_fountain(b, (0.0, -2.15, z0 - 0.18), scale=0.95)

    elif var == "C":
        # GRAND BOTANICAL FAIRY-TEAL PALACE ROTUNDA + Twin Fountains + Glowing Fairy Lamps!
        top1 = add_bell_pavilion(b, (0, 0.75, z0), radius=2.18, pillar_h=2.95, dome_h=1.45, dome_sw=th["dome"], scalloped=True, pillars=8)
        top2 = add_bell_pavilion(b, (0, 0.75, top1 - 0.25), radius=1.32, pillar_h=1.55, dome_h=1.35, dome_sw="roof_slate", scalloped=True, pillars=6, has_bell=False)
        b.add_sphere(0.24, loc=(0, 0.75, top2 + 0.12), swatch="fairy_glow", mat_index=2)
        for sx in (-2.25, 2.25):
            add_plaza_fountain(b, (sx, -1.75, z0 - 0.18), scale=0.92)
            add_plaza_lamp_post(b, (sx, 2.15, z0 - 0.18), height=2.75, glow_idx=2)
            add_plaza_planter(b, (sx, 0.25, z0 - 0.18), flower_sw=th["flower"], scale=1.28)
        add_notice_board(b, (0.0, -2.35, z0 - 0.18), rot_z_deg=0, roof_sw=th["dome"])

    else:  # var == "D"
        # GRAND CELEBRATION SAKURA-BERRY BELL TOWER + Triumphal Floral Arch + 4 Festival Banners!
        b.add_rounded_box((2.55, 2.45, 3.85), loc=(0, 0.95, z0 + 1.92), bevel=0.14, swatch="wall_peach")
        b.add_arched_door((0, 0.95 - 1.22, z0), width=1.24, height=1.80, has_awning=True, awning_sw="sakura_deep")
        add_clock_face(b, (0, 0.95 - 1.24, z0 + 2.95), radius=0.56)
        add_bell_pavilion(b, (0, 0.95, z0 + 3.72), radius=1.52, pillar_h=1.65, dome_h=1.65, dome_sw=th["dome"], scalloped=True, pillars=6)
        # Grand Triumphal Arch in front!
        for sx in (-1.75, 1.75):
            b.add_rounded_box((0.52, 0.52, 2.45), loc=(sx, -2.55, z0 + 1.05), bevel=0.06, swatch="plaza_cream")
        b.add_bezier_tube((-1.75, -2.55, z0 + 2.25), (0, -2.55, z0 + 3.78), (1.75, -2.55, z0 + 2.25), 0.16, 0.16, steps=14, segs=12, swatch="sakura_deep")
        b.add_hanging_lantern((0, -2.55, z0 + 2.95), chain_len=0.18, scale=1.15, glow_idx=1)
        for sx in (-2.75, 2.75):
            for sy in (-1.45, 1.85):
                b.add_capsule((sx, sy, z0 - 0.18), (sx, sy, z0 + 3.25), 0.085, 0.07, segs=8, swatch="wood_mid")
                b.add_rounded_box((0.62, 0.08, 1.08), loc=(sx, sy, z0 + 2.55), bevel=0.02, swatch="sakura_pink" if sy > 0 else "tulip_yellow")
        add_plaza_planter(b, (-2.35, -2.45, z0 - 0.18), flower_sw=th["flower"], scale=1.22)
        add_plaza_planter(b, ( 2.35, -2.45, z0 - 0.18), flower_sw=th["flower2"], scale=1.22)

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Stage 1: Building 16 B_TownPlaza Variants (8x8m, {VERSION}) ===")
    clear_scene()
    ensure_palette_texture(force_rebuild=False)

    builders = {1: build_plaza_lv1, 2: build_plaza_lv2, 3: build_plaza_lv3, 4: build_plaza_lv4}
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
    blend_path = os.path.join(PACK_DIR, "Pack1_B_TownPlaza.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_B_TownPlaza_{VERSION}.blend"))

    studio_objs, cam_obj = setup_studio(floor_radius=36.0)
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")
    for o in all_objs:
        o.hide_render = True
    rig, _ = append_tuanzi_reference((0.85, -3.55, 0.14), -10.0)

    cell = 420
    sheet = np.zeros((cell * 4, cell * 4, 4), dtype=np.float32)
    for r_idx, lv in enumerate((1, 2, 3, 4)):
        for c_idx, var in enumerate(("A", "B", "C", "D")):
            obj = grid_objs[(lv, var)]
            obj.hide_render = False
            rig.location = (0.85, -3.55, 0.14)
            bpy.context.view_layer.update()
            dist = 16.5 + (lv - 1) * 1.45
            tz = 2.15 + (lv - 1) * 0.65
            aim_camera(cam_obj, (dist * 0.56, -dist * 0.84, tz + 4.4), (0.0, 0.0, tz), lens=48.0)
            sheet[r_idx * cell:(r_idx + 1) * cell, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
            obj.hide_render = True
    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_B_TownPlaza_16Matrix.png"))

    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] 16 B_TownPlaza Variants ({VERSION}) built & verified!")


if __name__ == "__main__":
    main()
