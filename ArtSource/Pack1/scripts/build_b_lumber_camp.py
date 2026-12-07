"""
S3 v2.0 Buildings Batch — B_LumberCamp Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 6.0m x 6.0m (3x3 primary 2m grid cells; geometry strictly <= 5.95m)
  - Doorway / Work-bench scale: Calibrated for 1.0m Tuanzi
  - Progression:
      Lv1: Rustic open timber lean-to shelter + chopping stump + cartoon axe + log stack (~3.6 - 4.1m)
      Lv2: Expanded timber workshop pavilion + sawbuck + stacked planks + hanging lantern + fence (~4.3 - 4.9m)
      Lv3: Enclosed cozy log cabin workshop + covered sawmill porch + loft + wood crane/chimney (~5.1 - 5.8m)
      Lv4: Grand fairytale lumber mill + 2nd-floor timber gallery + waterwheel / log-hoist crane + glowing lanterns (~6.0 - 6.8m)
  - Variants A / B / C / D:
      A: Caramel Shingle Classic Timber Mill (warm caramel roof, classic chopping yard & crane)
      B: Forest Pine Cabin Mill (mossy sage-green roof, A-frame/gable cabin, pine log piles)
      C: River Slate Watermill Lumber Yard (blue-slate roof, charming side timber waterwheel & trough!)
      D: Sunset Birch Craft Workshop (warm peach-terracotta roof, twin-gable craft loft & lumber cart!)

Run via:
  D:\blender\blender.exe --background --python build_b_lumber_camp.py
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
    "A": {"roof": "roof_caramel", "roof2": "wood_mid",     "wall": "wood_light", "trim": "wood_dark",  "accent": "awning_red",    "yard": "soil_warm"},
    "B": {"roof": "roof_sage",    "roof2": "pine_deep",    "wall": "cream_wall", "trim": "wood_mid",   "accent": "sprout_green",  "yard": "soil_warm"},
    "C": {"roof": "roof_slate",   "roof2": "stone_mid",    "wall": "wood_light", "trim": "wood_dark",  "accent": "sky_pastel",    "yard": "stone_warm"},
    "D": {"roof": "roof_peach",   "roof2": "roof_caramel", "wall": "butter_wall","trim": "wood_mid",   "accent": "wheat_gold",    "yard": "soil_warm"},
}


def add_log_stack(b, loc, rows=3, length=1.35, radius=0.17, rot_z_deg=0.0):
    """Stacked plump fresh-cut timber log pyramid with creamy cut ends & wooden rack stakes."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)
    step_x = radius * 2.15
    step_z = radius * 1.78
    for r in range(rows):
        cnt = rows - r
        z = radius + r * step_z
        for i in range(cnt):
            x = (i - (cnt - 1) * 0.5) * step_x
            b.add_cylinder(radius, radius, length, segs=12, loc=wpos((x, 0, z)),
                           rot_deg=(90, 0, rot_z_deg), bevel_caps=0.025, swatch="bark_brown")
            b.add_cylinder(radius * 0.78, radius * 0.78, length + 0.04, segs=10, loc=wpos((x, 0, z)),
                           rot_deg=(90, 0, rot_z_deg), bevel_caps=0.01, swatch="log_cut")
    # Side rack stakes
    half_w = (rows * 0.5) * step_x + 0.06
    h_stake = rows * step_z + 0.16
    for sx in (-half_w, half_w):
        for sy in (-length * 0.34, length * 0.34):
            b.add_capsule(wpos((sx, sy, 0.0)), wpos((sx, sy, h_stake)), 0.055, 0.048, segs=8, swatch="wood_dark")


def add_chopping_stump_axe(b, loc, scale=1.0):
    """Hero chopping stump with chunky cartoon axe wedged playfully on top!"""
    x, y, z = loc
    b.add_cylinder(0.46 * scale, 0.38 * scale, 0.62 * scale, segs=16,
                   loc=(x, y, z + 0.31 * scale), bevel_caps=0.05, swatch="bark_brown")
    b.add_cylinder(0.35 * scale, 0.35 * scale, 0.05 * scale, segs=14,
                   loc=(x, y, z + 0.62 * scale), bevel_caps=0.015, swatch="log_cut")
    # Cartoon axe blade + handle
    b.add_rounded_box((0.36 * scale, 0.09 * scale, 0.28 * scale),
                      loc=(x + 0.06 * scale, y - 0.02, z + 0.74 * scale),
                      rot_deg=(0, -24, 15), bevel=0.03, swatch="metal_soft")
    b.add_capsule((x + 0.12 * scale, y - 0.02, z + 0.74 * scale),
                  (x + 0.56 * scale, y - 0.16 * scale, z + 1.38 * scale),
                  0.05 * scale, 0.056 * scale, segs=10, swatch="wood_light")


def add_sawhorse(b, loc, rot_z_deg=0.0):
    """Timber sawbuck holding a freshly sawn plank/log."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)
    for sx in (-0.48, 0.48):
        b.add_capsule(wpos((sx, -0.32, 0.0)), wpos((sx, 0.22, 0.72)), 0.055, 0.05, segs=8, swatch="wood_mid")
        b.add_capsule(wpos((sx,  0.32, 0.0)), wpos((sx, -0.22, 0.72)), 0.055, 0.05, segs=8, swatch="wood_mid")
    b.add_capsule(wpos((-0.56, 0, 0.42)), wpos((0.56, 0, 0.42)), 0.045, 0.045, segs=8, swatch="wood_dark")
    # Resting log on sawhorse
    b.add_cylinder(0.16, 0.16, 1.48, segs=12, loc=wpos((0, 0, 0.72)),
                   rot_deg=(0, 90, rot_z_deg), bevel_caps=0.025, swatch="bark_brown")
    b.add_cylinder(0.13, 0.13, 1.52, segs=10, loc=wpos((0, 0, 0.72)),
                   rot_deg=(0, 90, rot_z_deg), bevel_caps=0.01, swatch="log_cut")


def add_waterwheel(b, loc, radius=1.05, width=0.42, rot_z_deg=0.0):
    """Charming stylized wooden mill waterwheel + splash water trough!"""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)
    # Stone water trough underneath
    b.add_rounded_box((width + 0.36, radius * 2.15, 0.42), loc=wpos((0, 0, 0.21)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.06, swatch="stone_mid")
    b.add_rounded_box((width + 0.14, radius * 1.92, 0.12), loc=wpos((0, 0, 0.40)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.03, swatch="water_clear")
    cz = radius + 0.28
    # Twin wooden rims
    for sx in (-width * 0.42, width * 0.42):
        b.add_torus(major_r=radius, minor_r=0.085, major_segs=20, minor_segs=6,
                    loc=wpos((sx, 0, cz)), rot_deg=(0, 90, rot_z_deg), swatch="wood_dark")
    # Hub & paddles
    b.add_cylinder(0.20, 0.20, width + 0.32, segs=12, loc=wpos((0, 0, cz)),
                   rot_deg=(0, 90, rot_z_deg), bevel_caps=0.03, swatch="wood_mid")
    for i in range(8):
        ang = 2.0 * math.pi * i / 8.0
        dy, dz = math.cos(ang) * radius, math.sin(ang) * radius
        b.add_capsule(wpos((0, 0, cz)), wpos((0, dy, cz + dz)), 0.055, 0.05, segs=8, swatch="wood_mid")
        b.add_rounded_box((width, 0.24, 0.07), loc=wpos((0, dy, cz + dz)),
                          rot_deg=(math.degrees(ang), 0, rot_z_deg), bevel=0.02, swatch="wood_light")


def add_log_crane(b, loc, height=2.65, boom_len=1.55, rot_z_deg=0.0):
    """Cute wooden timber hoist crane with suspended log bundle."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)
    b.add_cylinder(0.16, 0.13, height, segs=12, loc=wpos((0, 0, height * 0.5)), bevel_caps=0.03, swatch="wood_dark")
    b.add_capsule(wpos((0, 0, height - 0.12)), wpos((0, -boom_len, height + 0.35)), 0.09, 0.075, segs=10, swatch="wood_mid")
    b.add_capsule(wpos((0, 0, height * 0.55)), wpos((0, -boom_len * 0.65, height + 0.14)), 0.065, 0.06, segs=8, swatch="wood_mid")
    # Rope & suspended single log
    tip = wpos((0, -boom_len * 0.92, height + 0.30))
    hang_z = height - 0.85
    b.add_capsule(tip, (tip[0], tip[1], hang_z), 0.025, 0.025, segs=6, swatch="straw_hat")
    b.add_cylinder(0.16, 0.16, 1.15, segs=12, loc=(tip[0], tip[1], hang_z - 0.12),
                   rot_deg=(0, 90, rot_z_deg), bevel_caps=0.025, swatch="bark_brown")


def add_pitched_cabin(b, loc, size_xyz, roof_sw, wall_sw="wood_light", trim_sw="wood_dark",
                      rot_z_deg=0.0, ridge_along_x=True, roof_overhang=0.45):
    """Chunky timber cabin box with beveled corner posts & solid pitched toy roof."""
    sx, sy, sz = size_xyz
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((sx, sy, sz), loc=wpos((0, 0, sz * 0.5)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.10, swatch=wall_sw, taper_top=0.96)
    # Corner oak posts
    for cx in (-sx * 0.47, sx * 0.47):
        for cy in (-sy * 0.47, sy * 0.47):
            b.add_cylinder(0.12, 0.11, sz + 0.06, segs=10, loc=wpos((cx, cy, sz * 0.5)),
                           bevel_caps=0.03, swatch=trim_sw)
    # Roof geometry
    if ridge_along_x:
        slope_w = sy * 0.56 + roof_overhang * 0.65
        rise = sy * 0.36
        ang = math.degrees(math.atan2(rise, sy * 0.5))
        # Gable infill
        b.add_rounded_box((sx * 0.95, sy * 0.94, rise * 1.15), loc=wpos((0, 0, sz + rise * 0.45)),
                          rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch=wall_sw, taper_top=0.08)
        b.add_rounded_box((sx + roof_overhang * 1.3, slope_w, 0.24),
                          loc=wpos((0, -sy * 0.27, sz + rise * 0.55)),
                          rot_deg=(ang, 0, rot_z_deg), bevel=0.07, swatch=roof_sw)
        b.add_rounded_box((sx + roof_overhang * 1.3, slope_w, 0.24),
                          loc=wpos((0,  sy * 0.27, sz + rise * 0.55)),
                          rot_deg=(-ang, 0, rot_z_deg), bevel=0.07, swatch=roof_sw)
        b.add_capsule(wpos((-sx * 0.5 - roof_overhang * 0.6, 0, sz + rise * 1.05)),
                      wpos(( sx * 0.5 + roof_overhang * 0.6, 0, sz + rise * 1.05)),
                      0.11, 0.11, segs=10, swatch="cream_wall")
        return sz + rise * 1.05
    else:
        slope_w = sx * 0.56 + roof_overhang * 0.65
        rise = sx * 0.36
        ang = math.degrees(math.atan2(rise, sx * 0.5))
        b.add_rounded_box((sx * 0.94, sy * 0.95, rise * 1.15), loc=wpos((0, 0, sz + rise * 0.45)),
                          rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch=wall_sw, taper_top=0.08)
        b.add_rounded_box((slope_w, sy + roof_overhang * 1.3, 0.24),
                          loc=wpos((-sx * 0.27, 0, sz + rise * 0.55)),
                          rot_deg=(0, -ang, rot_z_deg), bevel=0.07, swatch=roof_sw)
        b.add_rounded_box((slope_w, sy + roof_overhang * 1.3, 0.24),
                          loc=wpos(( sx * 0.27, 0, sz + rise * 0.55)),
                          rot_deg=(0,  ang, rot_z_deg), bevel=0.07, swatch=roof_sw)
        b.add_capsule(wpos((0, -sy * 0.5 - roof_overhang * 0.6, sz + rise * 1.05)),
                      wpos((0,  sy * 0.5 + roof_overhang * 0.6, sz + rise * 1.05)),
                      0.11, 0.11, segs=10, swatch="cream_wall")
        return sz + rise * 1.05


def add_lumber_yard_base(b, lv, th):
    """6x6m grounded yard base escalating from simple dirt patch to timber-decked stone mill yard."""
    pad_sz = 5.55 + (lv - 1) * 0.08
    b.add_rounded_box((pad_sz, pad_sz, 0.10), loc=(0, 0, 0.05), bevel=0.04, segments=1, swatch="grass_bright")
    if lv == 1:
        b.add_rounded_box((4.85, 4.65, 0.12), loc=(0, 0.08, 0.09), bevel=0.06, swatch=th["yard"])
    elif lv == 2:
        b.add_rounded_box((5.15, 4.95, 0.16), loc=(0, 0.06, 0.11), bevel=0.06, swatch=th["yard"])
        b.add_rounded_box((4.40, 2.35, 0.10), loc=(0, 1.05, 0.19), bevel=0.04, swatch="wood_light")
    elif lv == 3:
        b.add_rounded_box((5.42, 5.20, 0.20), loc=(0, 0.06, 0.13), bevel=0.07, swatch="stone_warm")
        b.add_rounded_box((4.85, 4.55, 0.10), loc=(0, 0.10, 0.24), bevel=0.04, swatch=th["yard"])
    else:
        b.add_rounded_box((5.62, 5.45, 0.24), loc=(0, 0.04, 0.15), bevel=0.07, swatch="stone_warm")
        b.add_rounded_box((5.15, 4.90, 0.12), loc=(0, 0.06, 0.28), bevel=0.04, swatch="wood_light")
        b.add_rounded_box((1.95, 0.56, 0.18), loc=(0, -2.58, 0.13), bevel=0.05, swatch="stone_light")


# ---------------------------------------------------------------------------
# LEVEL 1: RUSTIC OPEN SHELTER + STUMP + LOGS (4 Distinct Variants)
# ---------------------------------------------------------------------------
def build_lumber_lv1(var):
    b = ChibiBuilder(f"B_LumberCamp_Lv1_{var}")
    th = THEMES[var]
    add_lumber_yard_base(b, 1, th)
    z0 = 0.14

    if var == "A":
        # Open pitched timber lean-to shelter at back + chopping stump (front-left) + log pyramid (front-right)
        b.add_rounded_box((4.20, 2.10, 0.14), loc=(0, 1.05, z0 + 0.07), bevel=0.04, swatch="wood_light")
        for px, py, ph in [(-1.85, 0.18, 2.35), (1.85, 0.18, 2.35), (-1.85, 1.92, 1.95), (1.85, 1.92, 1.95)]:
            b.add_cylinder(0.14, 0.12, ph, segs=12, loc=(px, py, z0 + 0.10 + ph * 0.5), bevel_caps=0.03, swatch=th["trim"])
        for i in range(5):
            ty = 0.05 + i * 0.48
            tz = 2.75 - i * 0.11
            b.add_rounded_box((4.45, 0.54, 0.14), loc=(0, ty, tz), rot_deg=(-13, 0, 0),
                              bevel=0.04, swatch=th["roof"] if i % 2 == 0 else th["roof2"])
        b.add_hanging_lantern((-1.42, 0.16, 2.55), chain_len=0.22, scale=1.05, glow_idx=1)
        add_chopping_stump_axe(b, (-1.15, -1.18, z0), scale=1.18)
        add_log_stack(b, (1.15, -1.05, z0), rows=3, length=1.45, radius=0.19)
        # Cute wooden timber signboard
        b.add_capsule((-2.15, -1.85, z0), (-2.15, -1.85, z0 + 1.35), 0.07, 0.06, segs=8, swatch="wood_dark")
        b.add_rounded_box((0.88, 0.12, 0.48), loc=(-2.10, -1.88, z0 + 1.15), rot_deg=(0, 0, 10), bevel=0.03, swatch="wood_light")

    elif var == "B":
        # Cozy A-frame pine tent-shed on left + sawhorse & tall stacked logs on right
        for sy in (-0.75, 1.65):
            b.add_capsule((-2.05, sy, z0), (-0.65, sy, 2.95), 0.12, 0.10, segs=10, swatch="wood_dark")
            b.add_capsule(( 0.75, sy, z0), (-0.65, sy, 2.95), 0.12, 0.10, segs=10, swatch="wood_dark")
        b.add_rounded_box((1.95, 2.85, 0.18), loc=(-1.40, 0.45, 1.62), rot_deg=(0, -54, 0), bevel=0.05, swatch=th["roof"])
        b.add_rounded_box((1.95, 2.85, 0.18), loc=( 0.10, 0.45, 1.62), rot_deg=(0,  54, 0), bevel=0.05, swatch=th["roof"])
        b.add_capsule((-0.65, -1.02, 2.95), (-0.65, 1.92, 2.95), 0.10, 0.10, segs=10, swatch="wood_mid")
        add_log_stack(b, (-0.65, 0.55, z0), rows=3, length=1.65, radius=0.18)
        add_chopping_stump_axe(b, (1.42, -1.10, z0), scale=1.18)
        add_sawhorse(b, (1.48, 0.95, z0), rot_z_deg=-15)
        b.add_hanging_lantern((-0.65, -0.92, 2.85), chain_len=0.25, scale=1.0, glow_idx=1)

    elif var == "C":
        # Corner L-shaped slate timber shelter + stone workbench + side water barrel
        add_pitched_cabin(b, (0.95, 0.95, z0), (2.55, 2.25, 1.95), roof_sw=th["roof"], wall_sw=th["wall"], trim_sw=th["trim"])
        b.add_arched_door((0.95, 0.95 - 1.12, z0), width=1.08, height=1.56, frame_sw="wood_mid", panel_sw="wood_dark", has_window=False)
        add_chopping_stump_axe(b, (-1.28, -1.15, z0), scale=1.18)
        add_log_stack(b, (-1.45, 0.85, z0), rows=3, length=1.45, radius=0.18, rot_z_deg=90)
        # Water barrel
        b.add_cylinder(0.34, 0.36, 0.72, segs=14, loc=(2.05, -1.15, z0 + 0.36), bevel_caps=0.04, swatch="wood_mid")
        b.add_cylinder(0.32, 0.32, 0.05, segs=14, loc=(2.05, -1.15, z0 + 0.70), swatch="water_clear")

    else:  # var == "D"
        # Centered arched-roof timber carport shed + flanked double log racks + bright tool bench
        for px in (-1.75, 1.75):
            for py in (-0.35, 1.75):
                b.add_cylinder(0.13, 0.12, 2.25, segs=12, loc=(px, py, z0 + 1.12), bevel_caps=0.03, swatch="wood_mid")
        # Curved barrel-vault wooden shingle roof!
        for k, ang_deg in enumerate((-36, -18, 0, 18, 36)):
            r = math.radians(ang_deg)
            rx = math.sin(r) * 2.15
            rz = 2.05 + math.cos(r) * 0.95
            b.add_rounded_box((0.98, 2.65, 0.16), loc=(rx, 0.70, rz), rot_deg=(0, ang_deg, 0),
                              bevel=0.04, swatch=th["roof"] if k % 2 == 0 else th["roof2"])
        add_sawhorse(b, (0.0, 0.75, z0), rot_z_deg=0)
        add_chopping_stump_axe(b, (-1.25, -1.35, z0), scale=1.15)
        add_log_stack(b, (1.25, -1.25, z0), rows=3, length=1.35, radius=0.18)
        b.add_hanging_lantern((0.0, -0.58, 2.95), chain_len=0.22, scale=1.0, glow_idx=1)

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# LEVEL 2: EXPANDED CABIN + SAWMILL PORCH + FENCED YARD (4 Distinct Variants)
# ---------------------------------------------------------------------------
def build_lumber_lv2(var):
    b = ChibiBuilder(f"B_LumberCamp_Lv2_{var}")
    th = THEMES[var]
    add_lumber_yard_base(b, 2, th)
    z0 = 0.18

    if var == "A":
        # Back cozy timber shed cabin + front extended open porch + chopping yard + picket fence
        add_pitched_cabin(b, (0.0, 0.95, z0), (3.85, 2.35, 2.15), roof_sw=th["roof"], wall_sw=th["wall"], trim_sw=th["trim"])
        b.add_arched_door((-0.55, 0.95 - 1.16, z0), width=1.12, height=1.62, frame_sw="wood_mid", panel_sw="wood_dark")
        b.add_round_window((0.95, 0.95 - 1.16, z0 + 1.12), radius=0.34, has_flowerbox=True, flower_sw="tulip_yellow")
        b.add_chimney((1.35, 1.35, 3.65), width=0.50, height=1.25, has_smoke_puff=True)
        add_chopping_stump_axe(b, (-1.45, -1.25, z0), scale=1.18)
        add_log_stack(b, (1.35, -1.15, z0), rows=4, length=1.45, radius=0.17)
        b.add_picket_fence((-2.58, -2.42, 0.08), (-0.95, -2.42, 0.08), swatch="wood_light")
        b.add_picket_fence((0.95, -2.42, 0.08), (2.58, -2.42, 0.08), swatch="wood_light")
        b.add_picket_fence((-2.58, -2.42, 0.08), (-2.58, 1.65, 0.08), swatch="wood_light")

    elif var == "B":
        # Pine-green Gable Cabin on left + open sawmill lean-to canopy on right!
        add_pitched_cabin(b, (-0.92, 0.55, z0), (2.65, 2.85, 2.25), roof_sw=th["roof"], wall_sw=th["wall"], trim_sw=th["trim"], ridge_along_x=False)
        b.add_arched_door((-0.92, 0.55 - 1.42, z0), width=1.12, height=1.62, has_awning=True, awning_sw=th["accent"])
        b.add_round_window((-0.92, 0.55 - 1.40, z0 + 2.52), radius=0.30)
        # Attached right sawmill canopy
        for py in (-0.65, 1.55):
            b.add_cylinder(0.13, 0.12, 2.25, segs=10, loc=(2.05, py, z0 + 1.12), swatch="wood_dark")
        b.add_rounded_box((2.15, 2.75, 0.18), loc=(1.35, 0.45, z0 + 2.45), rot_deg=(0, 18, 0), bevel=0.05, swatch=th["roof2"])
        add_sawhorse(b, (1.32, 0.55, z0), rot_z_deg=90)
        add_chopping_stump_axe(b, (1.38, -1.48, z0), scale=1.12)
        add_log_stack(b, (-1.45, -1.65, z0), rows=3, length=1.25, radius=0.16, rot_z_deg=90)
        b.add_chimney((-1.65, 1.15, 3.65), width=0.48, height=1.20)

    elif var == "C":
        # Slate Cabin + Side Mini Waterwheel on right + Front Timber Deck!
        add_pitched_cabin(b, (-0.42, 0.65, z0), (3.15, 2.65, 2.20), roof_sw=th["roof"], wall_sw=th["wall"], trim_sw=th["trim"])
        b.add_arched_door((-0.42, 0.65 - 1.32, z0), width=1.12, height=1.62)
        b.add_arched_window((-1.32, 0.65 - 1.30, z0 + 1.15), width=0.58, height=0.76)
        add_waterwheel(b, (1.55, 0.65, z0), radius=0.92, width=0.38)
        add_chopping_stump_axe(b, (-1.48, -1.48, z0), scale=1.12)
        add_log_stack(b, (0.95, -1.52, z0), rows=3, length=1.35, radius=0.17)
        b.add_hanging_lantern((-0.42, -0.92, 2.25), chain_len=0.20, scale=0.95)

    else:  # var == "D"
        # Warm Peach Craft Cabin + Front Timber Crane + Stacked Planks!
        add_pitched_cabin(b, (0.45, 0.72, z0), (3.25, 2.55, 2.20), roof_sw=th["roof"], wall_sw=th["wall"], trim_sw=th["trim"])
        b.add_arched_door((0.45, 0.72 - 1.26, z0), width=1.12, height=1.62)
        b.add_arched_window((1.45, 0.72 - 1.24, z0 + 1.12), width=0.60, height=0.78, has_flowerbox=True, flower_sw="tulip_coral")
        add_log_crane(b, (-1.85, -0.35, z0), height=2.65, boom_len=1.32, rot_z_deg=18)
        add_log_stack(b, (-1.55, -1.35, z0), rows=3, length=1.32, radius=0.17)
        add_chopping_stump_axe(b, (1.58, -1.45, z0), scale=1.10)
        b.add_chimney((1.35, 1.35, 3.62), width=0.50, height=1.22, has_smoke_puff=True)

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# LEVEL 3: TWO-STORY TIMBER WORKSHOP + CRANE / WATERMILL (4 Distinct Variants)
# ---------------------------------------------------------------------------
def build_lumber_lv3(var):
    b = ChibiBuilder(f"B_LumberCamp_Lv3_{var}")
    th = THEMES[var]
    add_lumber_yard_base(b, 3, th)
    z0 = 0.26

    if var == "A":
        # Two-story Classic Caramel Lumber Lodge + 2nd-Floor Overhang Loft + Front Crane!
        add_pitched_cabin(b, (0.0, 0.65, z0), (4.10, 2.65, 2.05), roof_sw=th["roof2"], wall_sw=th["wall"], trim_sw=th["trim"])
        # 2nd-story timber loft
        add_pitched_cabin(b, (-0.35, 0.65, z0 + 2.00), (2.95, 2.35, 1.65), roof_sw=th["roof"], wall_sw="cream_wall", trim_sw=th["trim"])
        b.add_arched_window((-0.35, 0.65 - 1.18, z0 + 2.85), width=0.72, height=0.86, has_shutters=True, shutter_sw="roof_sage")
        b.add_arched_door((-0.55, 0.65 - 1.32, z0), width=1.14, height=1.66)
        b.add_arched_window((1.05, 0.65 - 1.30, z0 + 1.12), width=0.68, height=0.84, has_flowerbox=True, flower_sw="tulip_yellow")
        b.add_chimney((1.48, 1.15, z0 + 4.35), width=0.54, height=1.55, has_smoke_puff=True)
        add_log_crane(b, (-1.95, -0.65, z0), height=3.05, boom_len=1.45, rot_z_deg=20)
        add_log_stack(b, (1.42, -1.42, z0), rows=4, length=1.45, radius=0.17)
        add_chopping_stump_axe(b, (-0.95, -1.58, z0), scale=1.15)
        b.add_picket_fence((-2.62, -2.52, 0.10), (-1.15, -2.52, 0.10), swatch="wood_light")
        b.add_picket_fence((1.15, -2.52, 0.10), (2.62, -2.52, 0.10), swatch="wood_light")

    elif var == "B":
        # Forest Pine Twin-Gable Mill + Covered Log Drying Shed + Tall Stone Chimney
        add_pitched_cabin(b, (-0.75, 0.62, z0), (2.95, 2.95, 3.25), roof_sw=th["roof"], wall_sw=th["wall"], trim_sw=th["trim"], ridge_along_x=False)
        add_pitched_cabin(b, (1.35, 0.72, z0), (2.05, 2.45, 2.05), roof_sw=th["roof2"], wall_sw="wood_light", trim_sw=th["trim"])
        b.add_arched_door((-0.75, 0.62 - 1.46, z0), width=1.14, height=1.66, has_awning=True, awning_sw=th["accent"])
        b.add_round_window((-0.75, 0.62 - 1.46, z0 + 2.55), radius=0.38, has_flowerbox=True, flower_sw="sakura_pink")
        b.add_arched_window((1.35, 0.72 - 1.22, z0 + 1.12), width=0.68, height=0.82)
        b.add_chimney((-1.65, 1.42, z0 + 4.45), width=0.56, height=1.55, has_smoke_puff=True)
        add_sawhorse(b, (1.35, -1.45, z0), rot_z_deg=-10)
        add_chopping_stump_axe(b, (-1.62, -1.55, z0), scale=1.15)
        add_log_stack(b, (-0.15, -1.72, z0), rows=3, length=1.25, radius=0.16, rot_z_deg=90)

    elif var == "C":
        # Slate Two-Story River Watermill + Giant Spinning Timber Wheel + Covered Porch!
        add_pitched_cabin(b, (-0.52, 0.58, z0), (3.25, 2.75, 3.35), roof_sw=th["roof"], wall_sw=th["wall"], trim_sw=th["trim"])
        b.add_arched_door((-0.52, 0.58 - 1.36, z0), width=1.14, height=1.66)
        b.add_arched_window((-0.52, 0.58 - 1.36, z0 + 2.65), width=0.76, height=0.88, has_shutters=True, shutter_sw="sky_pastel")
        b.add_round_window((-1.55, 0.58 - 1.34, z0 + 1.20), radius=0.34)
        # Hero side waterwheel!
        add_waterwheel(b, (1.58, 0.58, z0), radius=1.22, width=0.46)
        b.add_chimney((-1.55, 1.35, z0 + 4.45), width=0.54, height=1.45, has_smoke_puff=True)
        add_log_stack(b, (-1.55, -1.55, z0), rows=4, length=1.35, radius=0.16)
        add_chopping_stump_axe(b, (1.15, -1.58, z0), scale=1.15)
        b.add_hanging_lantern((-0.52, -1.05, z0 + 2.15), chain_len=0.22, scale=1.05)

    else:  # var == "D"
        # Sunset Peach Craft Mill + Cross-Gable Loft Tower + Loaded Timber Cart!
        add_pitched_cabin(b, (0.0, 0.65, z0), (4.25, 2.55, 2.25), roof_sw=th["roof"], wall_sw=th["wall"], trim_sw=th["trim"])
        # Central raised craft clock/bell loft
        add_pitched_cabin(b, (0.0, 0.65, z0 + 2.20), (2.15, 2.25, 1.75), roof_sw=th["roof2"], wall_sw="cream_wall", trim_sw=th["trim"], ridge_along_x=False)
        b.add_round_window((0.0, 0.65 - 1.12, z0 + 3.05), radius=0.38)
        b.add_arched_door((0.0, 0.65 - 1.26, z0), width=1.14, height=1.66)
        for sx in (-1.38, 1.38):
            b.add_arched_window((sx, 0.65 - 1.26, z0 + 1.15), width=0.62, height=0.80, has_flowerbox=True, flower_sw="tulip_coral")
        # Cute loaded wooden lumber cart in front-left!
        b.add_rounded_box((1.35, 0.85, 0.42), loc=(-1.42, -1.48, z0 + 0.46), bevel=0.05, swatch="wood_mid")
        for wx in (-1.85, -0.98):
            for wy in (-1.92, -1.04):
                b.add_cylinder(0.24, 0.24, 0.08, segs=12, loc=(wx, wy, z0 + 0.24), rot_deg=(90, 0, 0), swatch="wood_dark")
        add_log_stack(b, (-1.42, -1.48, z0 + 0.65), rows=2, length=0.78, radius=0.14, rot_z_deg=90)
        add_chopping_stump_axe(b, (1.42, -1.55, z0), scale=1.15)
        b.add_chimney((1.55, 1.35, z0 + 3.85), width=0.52, height=1.40, has_smoke_puff=True)

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# LEVEL 4: GRAND FAIRYTALE LUMBER MILL COMPLEX (4 Distinct Variants)
# ---------------------------------------------------------------------------
def build_lumber_lv4(var):
    b = ChibiBuilder(f"B_LumberCamp_Lv4_{var}")
    th = THEMES[var]
    add_lumber_yard_base(b, 4, th)
    z0 = 0.34

    if var == "A":
        # GRAND CARAMEL LUMBER HALL — 2.5-story Main Mill + Tall Timber Watchtower + Heavy Crane + Twin Lanterns!
        add_pitched_cabin(b, (-0.35, 0.55, z0), (3.85, 2.75, 2.45), roof_sw=th["roof"], wall_sw=th["wall"], trim_sw=th["trim"])
        add_pitched_cabin(b, (-0.35, 0.55, z0 + 2.40), (2.85, 2.25, 1.75), roof_sw=th["roof"], wall_sw="cream_wall", trim_sw=th["trim"])
        # Side wooden log tower on right
        b.add_rounded_box((1.35, 1.35, 4.95), loc=(1.88, 0.65, z0 + 2.48), bevel=0.10, swatch="wood_mid")
        b.add_cylinder(1.08, 0.08, 1.25, segs=4, loc=(1.88, 0.65, z0 + 5.55), rot_deg=(0, 0, 45), bevel_caps=0.04, swatch=th["roof"])
        b.add_sphere(0.16, loc=(1.88, 0.65, z0 + 6.24), swatch="gold_bell")
        b.add_round_window((1.88, -0.02, z0 + 3.85), radius=0.34)
        # Main front grand entrance & upper balcony
        b.add_arched_door((-0.35, 0.55 - 1.36, z0), width=1.18, height=1.72, has_awning=True, awning_sw=th["accent"])
        b.add_arched_window((-0.35, 0.55 - 1.12, z0 + 3.28), width=0.78, height=0.92, has_shutters=True, shutter_sw="roof_sage")
        b.add_rounded_box((1.85, 0.68, 0.14), loc=(-0.35, -0.88, z0 + 2.55), bevel=0.04, swatch="wood_dark")
        b.add_picket_fence((-1.18, -1.16, z0 + 2.60), (0.48, -1.16, z0 + 2.60), height=0.46, spacing=0.28, swatch="wood_light")
        add_log_crane(b, (-2.05, -0.95, z0), height=3.25, boom_len=1.45, rot_z_deg=25)
        add_log_stack(b, (1.42, -1.55, z0), rows=4, length=1.45, radius=0.17)
        add_chopping_stump_axe(b, (-0.95, -1.78, z0), scale=1.18)
        b.add_chimney((-1.65, 1.25, z0 + 4.95), width=0.58, height=1.65, has_smoke_puff=True)

    elif var == "B":
        # GRAND FOREST PINE TIMBER LODGE — Steep Alpine Chalet + Covered Saw Porch + Twin Water Barrels + Lantern Posts
        add_pitched_cabin(b, (0.0, 0.55, z0), (4.45, 2.85, 2.25), roof_sw=th["roof"], wall_sw=th["wall"], trim_sw=th["trim"])
        add_pitched_cabin(b, (0.0, 0.55, z0 + 2.15), (3.15, 2.55, 2.05), roof_sw=th["roof"], wall_sw="cream_wall", trim_sw=th["trim"], ridge_along_x=False)
        b.add_arched_door((0.0, 0.55 - 1.42, z0), width=1.18, height=1.72)
        b.add_arched_window((0.0, 0.55 - 1.28, z0 + 3.25), width=0.84, height=0.96, has_shutters=True, shutter_sw="roof_sage", has_flowerbox=True, flower_sw="tulip_yellow")
        for sx in (-1.48, 1.48):
            b.add_arched_window((sx, 0.55 - 1.42, z0 + 1.22), width=0.68, height=0.86, has_flowerbox=True, flower_sw="sakura_pink")
        # Front glowing timber lantern posts
        for sx in (-2.15, 2.15):
            b.add_capsule((sx, -2.18, z0), (sx, -2.18, z0 + 2.15), 0.09, 0.08, segs=8, swatch="wood_dark")
            b.add_hanging_lantern((sx, -2.02, z0 + 2.12), chain_len=0.16, scale=1.05)
        add_sawhorse(b, (1.42, -1.55, z0), rot_z_deg=-12)
        add_chopping_stump_axe(b, (-1.45, -1.58, z0), scale=1.18)
        b.add_chimney((1.65, 1.35, z0 + 5.15), width=0.58, height=1.65, has_smoke_puff=True)

    elif var == "C":
        # GRAND RIVER SLATE WATERMILL — Towering 3-tier Mill + Hero Double-Rim Waterwheel + Timber Crane!
        add_pitched_cabin(b, (-0.58, 0.52, z0), (3.35, 2.85, 2.35), roof_sw=th["roof"], wall_sw=th["wall"], trim_sw=th["trim"])
        add_pitched_cabin(b, (-0.58, 0.52, z0 + 2.30), (2.65, 2.45, 1.85), roof_sw=th["roof"], wall_sw="cream_wall", trim_sw=th["trim"])
        b.add_arched_door((-0.58, 0.52 - 1.42, z0), width=1.18, height=1.72, has_awning=True, awning_sw="sky_pastel")
        b.add_arched_window((-0.58, 0.52 - 1.22, z0 + 3.25), width=0.78, height=0.92, has_shutters=True, shutter_sw="roof_slate")
        b.add_round_window((-1.72, 0.52 - 1.40, z0 + 1.25), radius=0.35, has_flowerbox=True, flower_sw="lavender_purple")
        # Hero giant waterwheel on right!
        add_waterwheel(b, (1.62, 0.52, z0), radius=1.35, width=0.52)
        add_log_stack(b, (-1.65, -1.62, z0), rows=4, length=1.35, radius=0.17)
        add_chopping_stump_axe(b, (0.92, -1.68, z0), scale=1.18)
        b.add_chimney((-1.68, 1.25, z0 + 5.10), width=0.56, height=1.60, has_smoke_puff=True)
        b.add_flower_tuft((2.15, -1.85, z0), scale=1.4, flower_sw="sky_pastel")

    else:  # var == "D"
        # GRAND SUNSET WOODCRAFT GUILDHALL — Symmetrical Twin-Wing Workshop + Central Bell Cupola + Timber Cart & Logs!
        add_pitched_cabin(b, (0.0, 0.60, z0), (4.65, 2.65, 2.35), roof_sw=th["roof"], wall_sw=th["wall"], trim_sw=th["trim"])
        add_pitched_cabin(b, (0.0, 0.60, z0 + 2.30), (2.45, 2.35, 1.95), roof_sw=th["roof2"], wall_sw="cream_wall", trim_sw=th["trim"], ridge_along_x=False)
        # Mini golden cupola bell on ridge!
        b.add_cylinder(0.45, 0.45, 0.65, segs=8, loc=(0.0, 0.60, z0 + 5.15), swatch="wood_mid")
        b.add_cylinder(0.62, 0.06, 0.68, segs=8, loc=(0.0, 0.60, z0 + 5.82), swatch=th["roof"])
        b.add_sphere(0.16, loc=(0.0, 0.60, z0 + 6.22), swatch="gold_bell")
        b.add_arched_door((0.0, 0.60 - 1.32, z0), width=1.18, height=1.72)
        b.add_round_window((0.0, 0.60 - 1.18, z0 + 3.25), radius=0.40, has_flowerbox=True, flower_sw="tulip_coral")
        for sx in (-1.52, 1.52):
            b.add_arched_window((sx, 0.60 - 1.32, z0 + 1.22), width=0.68, height=0.86, has_shutters=True, shutter_sw="roof_caramel")
        add_log_stack(b, (-1.62, -1.55, z0), rows=4, length=1.35, radius=0.16)
        add_chopping_stump_axe(b, (1.55, -1.62, z0), scale=1.18)
        b.add_picket_fence((-2.65, -2.55, 0.12), (-1.08, -2.55, 0.12), swatch="wood_light")
        b.add_picket_fence((1.08, -2.55, 0.12), (2.65, -2.55, 0.12), swatch="wood_light")

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Stage 1: Building 16 B_LumberCamp Variants ({VERSION}) ===")
    clear_scene()
    ensure_palette_texture(force_rebuild=False)

    builders = {1: build_lumber_lv1, 2: build_lumber_lv2, 3: build_lumber_lv3, 4: build_lumber_lv4}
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
    blend_path = os.path.join(PACK_DIR, "Pack1_B_LumberCamp.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_B_LumberCamp_{VERSION}.blend"))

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
            rig.location = (0.75, -2.45 if lv <= 2 else -2.65, 0.10)
            bpy.context.view_layer.update()
            dist = 12.6 + (lv - 1) * 1.15
            tz = 1.85 + (lv - 1) * 0.45
            aim_camera(cam_obj, (dist * 0.56, -dist * 0.84, tz + 3.45), (0.0, 0.0, tz), lens=50.0)
            sheet[r_idx * cell:(r_idx + 1) * cell, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
            obj.hide_render = True
    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_B_LumberCamp_16Matrix.png"))

    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] 16 B_LumberCamp Variants ({VERSION}) built & verified!")


if __name__ == "__main__":
    main()
