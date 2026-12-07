"""
Stage 0 Pilot Calibration — B_MushroomCottage Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》 S3 v2.0.

Specs:
  - Footprint: Fixed 6.0m x 6.0m (3x3 primary 2m grid cells; effective geometry <= 5.85m)
  - Doorway scale: Calibrated for 1.0m Tuanzi (door height ~1.58m - 1.72m, width ~1.08m - 1.16m)
  - Progression:
      Lv1: Cozy single-story starter mushroom hut + open stepping-stone yard (~3.9 - 4.4m tall)
      Lv2: Expanded cottage + timber porch / side annex / picket fence / mailbox (~4.6 - 5.2m tall)
      Lv3: Two-story storybook attic / dormer / twin-dome / side turret + courtyard (~5.4 - 6.1m tall)
      Lv4: Grand fairytale mushroom manor filling the 6x6m plot + terraces & night lamps (~6.2 - 7.1m tall)
  - Variants per level (A / B / C / D): Genuinely distinct 3D roofs, wings, porches, windows,
    yard props, and harmonious color themes (never simple recolors!).

Run via:
  D:\blender\blender.exe --background --python build_pilot_mushroom_cottage.py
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
# SHARED MUSHROOM ARCHITECTURE BUILDING BLOCKS
# ---------------------------------------------------------------------------
THEMES = {
    "A": {
        "cap": "mushroom_red", "spots": "white_clean", "wall": "cream_wall",
        "gill": "butter_wall", "trim": "wood_mid", "door": "wood_dark",
        "accent": "awning_red", "shutter": "roof_sage", "flower": "sakura_pink",
        "flower2": "tulip_yellow", "roof2": "roof_caramel", "fence": "white_clean",
    },
    "B": {
        "cap": "mushroom_amber", "spots": "butter_wall", "wall": "wall_peach",
        "gill": "cream_wall", "trim": "wood_mid", "door": "wood_dark",
        "accent": "roof_caramel", "shutter": "roof_slate", "flower": "tulip_yellow",
        "flower2": "tulip_coral", "roof2": "roof_peach", "fence": "wood_light",
    },
    "C": {
        "cap": "mushroom_teal", "spots": "white_clean", "wall": "wall_mint",
        "gill": "cream_wall", "trim": "wood_light", "door": "wood_mid",
        "accent": "candy_mint", "shutter": "roof_slate", "flower": "lavender_purple",
        "flower2": "white_clean", "roof2": "roof_slate", "fence": "white_clean",
    },
    "D": {
        "cap": "mushroom_berry", "spots": "sakura_pink", "wall": "cream_wall",
        "gill": "wall_peach", "trim": "wood_mid", "door": "wood_dark",
        "accent": "sakura_deep", "shutter": "lavender_purple", "flower": "sakura_deep",
        "flower2": "tulip_yellow", "roof2": "mushroom_berry", "fence": "wood_light",
    },
}


def add_yard_pad(b, level, theme, style="round"):
    """Build grounded 6x6m-safe courtyard pad (<= 5.76m) escalating in richness from Lv1 to Lv4."""
    if level == 1:
        # Soft grass plot pad + warm dirt/stone center circle
        b.add_rounded_box((5.55, 5.55, 0.09), loc=(0, 0, 0.045), bevel=0.04, segments=1, swatch="grass_bright")
        b.add_cylinder(r_bot=2.05, r_top=1.96, height=0.14, segs=24, loc=(0, 0.30, 0.09), bevel_caps=0.04, swatch="stone_warm")
        # Stepping stone front path
        for idx, (sx, sy, sr) in enumerate([(0.0, -1.65, 0.30), (-0.18, -2.18, 0.25), (0.14, -2.55, 0.22)]):
            b.add_cylinder(r_bot=sr, r_top=sr * 0.92, height=0.07, segs=12,
                           loc=(sx, sy, 0.095), bevel_caps=0.02,
                           swatch="stone_light" if idx % 2 == 0 else "stone_warm")
    elif level == 2:
        b.add_rounded_box((5.65, 5.65, 0.10), loc=(0, 0, 0.05), bevel=0.04, segments=1, swatch="grass_bright")
        if style == "rect":
            b.add_rounded_box((4.45, 4.15, 0.18), loc=(0, 0.28, 0.12), bevel=0.06, swatch="stone_warm")
        else:
            b.add_cylinder(r_bot=2.36, r_top=2.26, height=0.18, segs=26, loc=(0, 0.28, 0.12), bevel_caps=0.05, swatch="stone_warm")
        # Cobble rim & wider path
        for i in range(18):
            ang = 2.0 * math.pi * i / 18.0
            if -math.pi * 0.68 < ang < -math.pi * 0.32:
                continue
            cx, cy = math.cos(ang) * 2.30, 0.28 + math.sin(ang) * 2.30
            if abs(cx) < 2.65 and abs(cy) < 2.65:
                b.add_sphere((0.20, 0.17, 0.10), loc=(cx, cy, 0.12), rot_deg=(0, 0, math.degrees(ang)),
                             u_segs=10, v_segs=6, swatch="stone_light" if i % 2 == 0 else "stone_mid")
        for sx, sy, rx, ry in [(0.0, -1.95, 0.56, 0.32), (0.0, -2.45, 0.64, 0.30)]:
            b.add_rounded_box((rx * 2, ry * 2, 0.08), loc=(sx, sy, 0.10), bevel=0.03, swatch="stone_light")
    elif level == 3:
        b.add_rounded_box((5.72, 5.72, 0.10), loc=(0, 0, 0.05), bevel=0.04, segments=1, swatch="grass_bright")
        b.add_rounded_box((5.10, 4.65, 0.22), loc=(0, 0.24, 0.14), bevel=0.07, swatch="stone_warm")
        b.add_rounded_box((4.55, 4.10, 0.10), loc=(0, 0.24, 0.26), bevel=0.04, swatch="plaza_cream")
        # Front stone steps
        b.add_rounded_box((1.75, 0.58, 0.16), loc=(0, -2.26, 0.12), bevel=0.05, swatch="stone_light")
        b.add_rounded_box((1.55, 0.38, 0.10), loc=(0, -2.56, 0.09), bevel=0.04, swatch="stone_warm")
    else:  # Lv4 grand manor terrace
        b.add_rounded_box((5.78, 5.78, 0.12), loc=(0, 0, 0.06), bevel=0.05, segments=1, swatch="grass_bright")
        b.add_rounded_box((5.42, 5.10, 0.26), loc=(0, 0.16, 0.16), bevel=0.08, swatch="stone_warm")
        b.add_rounded_box((4.95, 4.60, 0.14), loc=(0, 0.16, 0.31), bevel=0.05, swatch="plaza_cream")
        # Grand tiered front stairs
        b.add_rounded_box((2.15, 0.62, 0.24), loc=(0, -2.40, 0.16), bevel=0.05, swatch="stone_light")
        b.add_rounded_box((1.88, 0.42, 0.14), loc=(0, -2.66, 0.10), bevel=0.04, swatch="stone_warm")
        # Stone balustrade bollards flanking grand entry
        for sx in (-1.12, 1.12):
            b.add_cylinder(r_bot=0.19, r_top=0.16, height=0.68, segs=12, loc=(sx, -2.42, 0.46),
                           bevel_caps=0.04, swatch="stone_light")
            b.add_sphere(0.16, loc=(sx, -2.42, 0.86), u_segs=10, v_segs=8, swatch="window_glow", mat_index=1)


def add_mushroom_cap(b, center_xy, z_base, radius, height, shape, cap_sw, spot_sw, gill_sw,
                     spot_count=9, rot_tilt=(0, 0, 0), clear_front_dormer=False):
    """
    Build one of 4 genuinely distinct 3D mushroom cap silhouettes + raised surface-fitted polka spots:
      - 'classic': plump rounded strawberry dome
      - 'pointed': tall whimsical witch-hat / fairy-cone mushroom cap with flared brim
      - 'scalloped': lush 8-lobe wavy fluted fairy cap
      - 'squat': wide pillowy cushion-dome cap with chunky rolled rim
    """
    cx, cy = center_xy

    if shape == "classic":
        prof = [
            (0.0,            z_base + 0.05),
            (radius * 0.65,  z_base),
            (radius * 0.96,  z_base - 0.04),
            (radius * 1.02,  z_base + height * 0.12),
            (radius * 0.98,  z_base + height * 0.34),
            (radius * 0.84,  z_base + height * 0.60),
            (radius * 0.58,  z_base + height * 0.82),
            (radius * 0.28,  z_base + height * 0.95),
            (0.0,            z_base + height),
        ]
        b.add_lathe(prof, segs=32, loc=(cx, cy, 0), rot_deg=rot_tilt, swatch=cap_sw)
        spot_rings = [(0.36, 0.94, 0.16, 44), (0.74, 0.64, 0.13, 24)]

    elif shape == "pointed":
        prof = [
            (0.0,            z_base + 0.04),
            (radius * 0.68,  z_base),
            (radius * 1.04,  z_base - 0.04),
            (radius * 1.06,  z_base + height * 0.08),
            (radius * 0.88,  z_base + height * 0.24),
            (radius * 0.66,  z_base + height * 0.48),
            (radius * 0.44,  z_base + height * 0.72),
            (radius * 0.22,  z_base + height * 0.90),
            (0.0,            z_base + height * 1.05),
        ]
        b.add_lathe(prof, segs=30, loc=(cx, cy, 0), rot_deg=rot_tilt, swatch=cap_sw)
        spot_rings = [(0.26, 0.82, 0.14, 52), (0.58, 0.54, 0.11, 46)]

    elif shape == "scalloped":
        prof_w = [
            (0.0,            z_base + 0.05, 0.00),
            (radius * 0.65,  z_base,        0.03),
            (radius * 0.98,  z_base - 0.03, 0.09),
            (radius * 1.04,  z_base + height * 0.14, 0.10),
            (radius * 0.94,  z_base + height * 0.38, 0.07),
            (radius * 0.74,  z_base + height * 0.66, 0.04),
            (radius * 0.44,  z_base + height * 0.88, 0.02),
            (0.0,            z_base + height,        0.00),
        ]
        b.add_scalloped_lathe(prof_w, lobes=8, segs_per_lobe=5, loc=(cx, cy, 0), rot_deg=rot_tilt, swatch=cap_sw)
        spot_rings = [(0.38, 0.93, 0.15, 44), (0.74, 0.62, 0.12, 24)]

    else:  # 'squat'
        prof = [
            (0.0,            z_base + 0.05),
            (radius * 0.68,  z_base),
            (radius * 1.00,  z_base - 0.06),
            (radius * 1.08,  z_base + height * 0.14),
            (radius * 1.04,  z_base + height * 0.40),
            (radius * 0.88,  z_base + height * 0.68),
            (radius * 0.56,  z_base + height * 0.90),
            (0.0,            z_base + height * 0.98),
        ]
        b.add_lathe(prof, segs=32, loc=(cx, cy, 0), rot_deg=rot_tilt, swatch=cap_sw)
        spot_rings = [(0.42, 1.01, 0.16, 48), (0.78, 0.70, 0.13, 22)]

    # Cream gills collar under rim
    b.add_torus(major_r=radius * 0.74, minor_r=radius * 0.10, major_segs=24, minor_segs=8,
                loc=(cx, cy, z_base + 0.02), scale=(1.0, 1.0, 0.65), swatch=gill_sw)

    # Raised crisp polka dots sitting on dome surface (skipping tilt math if zero)
    if spot_count > 0:
        n_low = max(4, int(round(spot_count * 0.68)))
        n_high = max(2, spot_count - n_low)
        for ring_idx, (h_frac, r_frac, sr_frac, tilt) in enumerate(spot_rings):
            cnt = n_low if ring_idx == 0 else n_high
            # Offset phase half-step when a front dormer sits at -90 deg so dots frame it cleanly!
            base_phase = -math.pi * 0.5 + (math.pi / cnt if (clear_front_dormer and ring_idx == 0) else 0.0)
            phase = base_phase + (0.35 if ring_idx == 1 else 0.0)
            for i in range(cnt):
                az = phase + 2.0 * math.pi * i / cnt
                # Skip any dot too close to front dormer azimuth (-pi/2)
                if clear_front_dormer and abs(((az + math.pi * 0.5 + math.pi) % (2 * math.pi)) - math.pi) < 0.42:
                    continue
                r_surf = radius * r_frac + 0.02
                sx = cx + math.cos(az) * r_surf
                sy = cy + math.sin(az) * r_surf
                sz = z_base + height * h_frac
                sr = radius * sr_frac * (0.92 + 0.16 * ((i + ring_idx) % 2))
                b.add_sphere((sr, sr, sr * 0.44), loc=(sx, sy, sz),
                             rot_deg=(tilt, 0, math.degrees(az) + 90),
                             u_segs=12, v_segs=8, swatch=spot_sw)


def add_stem_body(b, center_xy, z_bot, z_top, r_bot, r_mid, r_top, wall_sw, waist_factor=0.95):
    """Plump organic curved mushroom stem wall."""
    cx, cy = center_xy
    h = z_top - z_bot
    prof = [
        (r_bot,                  z_bot),
        (r_mid * 1.02,           z_bot + h * 0.25),
        (r_mid * waist_factor,   z_bot + h * 0.58),
        (r_top * 1.02,           z_bot + h * 0.84),
        (r_top,                  z_top),
        (0.0,                    z_top + 0.04),
    ]
    b.add_lathe(prof, segs=28, loc=(cx, cy, 0), swatch=wall_sw)


def add_dormer(b, loc, width=0.98, height=1.08, depth=1.05, rot_z_deg=0.0,
               wall_sw="cream_wall", roof_sw="roof_caramel", frame_sw="window_frame"):
    """Storybook attic dormer window poking out of a giant mushroom cap!"""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((width, depth, height * 0.72), loc=wpos((0, 0, height * 0.36)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.06, swatch=wall_sw)
    # Pitched cute shingle roof slabs
    b.add_rounded_box((width * 0.72, depth * 1.18, 0.14),
                      loc=wpos((-width * 0.30, -0.04, height * 0.84)),
                      rot_deg=(0, -34, rot_z_deg), bevel=0.04, swatch=roof_sw)
    b.add_rounded_box((width * 0.72, depth * 1.18, 0.14),
                      loc=wpos((width * 0.30, -0.04, height * 0.84)),
                      rot_deg=(0, 34, rot_z_deg), bevel=0.04, swatch=roof_sw)
    # Gable triangle infill + ridge cap
    b.add_rounded_box((width * 0.90, depth * 0.94, height * 0.42),
                      loc=wpos((0, 0.02, height * 0.78)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.04, swatch=wall_sw, taper_top=0.10)
    b.add_capsule(wpos((0, -depth * 0.60, height * 1.04)), wpos((0, depth * 0.56, height * 1.04)),
                  0.075, 0.075, segs=10, swatch="cream_wall")
    # Glowing dormer window on front
    b.add_round_window(wpos((0, -depth * 0.50, height * 0.46)), radius=width * 0.30,
                       rot_z_deg=rot_z_deg, frame_sw=frame_sw, has_mullions=True, has_flowerbox=False)


def add_porch(b, loc, width=1.85, depth=1.15, post_h=1.85, rot_z_deg=0.0,
              post_sw="wood_mid", roof_sw="roof_caramel", deck_sw="wood_light",
              has_lantern=True, glow_idx=1):
    """Welcoming timber front porch with wooden deck, posts, pitched mini-roof & hanging lantern."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    # Raised wood deck
    b.add_rounded_box((width + 0.18, depth, 0.18), loc=wpos((0, -depth * 0.45, 0.09)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.04, swatch=deck_sw)
    # 2 sturdy front posts
    for sx in (-width * 0.45, width * 0.45):
        b.add_cylinder(r_bot=0.11, r_top=0.095, height=post_h, segs=12,
                       loc=wpos((sx, -depth * 0.82, 0.16 + post_h * 0.5)), bevel_caps=0.025, swatch=post_sw)
        # Cute stone post plinth
        b.add_cylinder(r_bot=0.15, r_top=0.13, height=0.20, segs=12,
                       loc=wpos((sx, -depth * 0.82, 0.22)), bevel_caps=0.03, swatch="stone_light")
    # Cross lintel beam & side beams
    beam_z = 0.16 + post_h
    b.add_capsule(wpos((-width * 0.50, -depth * 0.82, beam_z)),
                  wpos((width * 0.50, -depth * 0.82, beam_z)), 0.085, 0.085, segs=10, swatch="wood_dark")
    # Sloped porch roof canopy
    b.add_rounded_box((width + 0.42, depth + 0.34, 0.16),
                      loc=wpos((0, -depth * 0.45, beam_z + 0.22)),
                      rot_deg=(20, 0, rot_z_deg), bevel=0.05, swatch=roof_sw)
    if has_lantern:
        b.add_hanging_lantern(wpos((width * 0.34, -depth * 0.84, beam_z)), chain_len=0.18, scale=0.92, glow_idx=glow_idx)


def add_garden_arch(b, loc, width=1.65, height=2.15, rot_z_deg=0.0, wood_sw="wood_light", flower_sw="sakura_pink"):
    """Charming curved wooden garden trellis arch draped in pastel blooms."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    hw = width * 0.5
    for sx in (-hw, hw):
        b.add_capsule(wpos((sx, 0, 0.06)), wpos((sx, 0, height * 0.72)), 0.08, 0.072, segs=10, swatch=wood_sw)
    b.add_bezier_tube(wpos((-hw, 0, height * 0.70)), wpos((0, 0, height + 0.42)), wpos((hw, 0, height * 0.70)),
                      0.075, 0.075, steps=10, segs=10, swatch=wood_sw)
    # Blooms climbing up arch
    for t in (0.18, 0.35, 0.50, 0.65, 0.82):
        mt = 1.0 - t
        p_lx = (-hw) * mt * mt + hw * t * t
        p_lz = height * 0.70 * mt * mt + (height + 0.42) * 2 * mt * t + height * 0.70 * t * t
        b.add_sphere(0.15, loc=wpos((p_lx, -0.04, p_lz + 0.05)), u_segs=8, v_segs=6, swatch="grass_bright")
        b.add_sphere(0.095, loc=wpos((p_lx, -0.10, p_lz + 0.11)), u_segs=8, v_segs=6, swatch=flower_sw)


def add_fairy_lamp_mini(b, loc, height=1.25, cap_sw="mushroom_teal", glow_idx=2):
    """Cute glowing mushroom garden lamp for Lv3/Lv4 courtyards."""
    x, y, z = loc
    b.add_curved_tube([(x, y, z), (x + 0.06, y - 0.04, z + height * 0.5), (x, y, z + height * 0.88)],
                      [0.08, 0.06, 0.05], segs=10, swatch="cream_wall")
    # Glowing gill core
    glow_sw = "fairy_glow" if glow_idx == 2 else "window_glow"
    b.add_sphere((0.18, 0.18, 0.14), loc=(x, y, z + height * 0.86), u_segs=12, v_segs=8,
                 swatch=glow_sw, mat_index=glow_idx)
    # Tiny mini mushroom cap on top
    prof = [(0.0, 0.02), (0.30, 0.0), (0.32, 0.06), (0.22, 0.18), (0.0, 0.25)]
    b.add_lathe(prof, segs=16, loc=(x, y, z + height * 0.90), swatch=cap_sw)


def add_yard_bench(b, loc, rot_z_deg=0.0, swatch="wood_light"):
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)
    b.add_rounded_box((0.96, 0.36, 0.09), loc=wpos((0, 0, 0.36)), rot_deg=(0, 0, rot_z_deg), bevel=0.025, swatch=swatch)
    b.add_rounded_box((0.96, 0.08, 0.30), loc=wpos((0, 0.15, 0.56)), rot_deg=(-10, 0, rot_z_deg), bevel=0.025, swatch=swatch)
    for sx in (-0.36, 0.36):
        b.add_rounded_box((0.10, 0.32, 0.34), loc=wpos((sx, 0, 0.18)), rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch="wood_dark")


def add_mailbox(b, loc, rot_z_deg=0.0, box_sw="awning_red"):
    x, y, z = loc
    b.add_capsule((x, y, z), (x, y, z + 0.82), 0.055, 0.05, segs=8, swatch="wood_dark")
    b.add_rounded_box((0.28, 0.42, 0.24), loc=(x, y, z + 0.90), rot_deg=(0, 0, rot_z_deg), bevel=0.06, swatch=box_sw)
    b.add_sphere(0.05, loc=(x + 0.16, y, z + 0.96), u_segs=8, v_segs=6, swatch="gold_bell")


# ---------------------------------------------------------------------------
# LEVEL 1: COZY STARTER MUSHROOM HUTS (4 Distinct Variants: Lv1_A..D)
# ---------------------------------------------------------------------------
def build_cottage_lv1(var):
    b = ChibiBuilder(f"B_MushroomCottage_Lv1_{var}")
    th = THEMES[var]
    add_yard_pad(b, 1, th)

    cx, cy = (0.0, 0.32)
    z0 = 0.14

    if var == "A":
        # Classic round red polka-dot starter mushroom + tilted brick chimney + log stool
        add_stem_body(b, (cx, cy), z0, 2.38, 1.56, 1.60, 1.38, th["wall"])
        add_mushroom_cap(b, (cx, cy), 2.28, radius=2.12, height=1.82, shape="classic",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=9)
        b.add_arched_door((cx, cy - 1.54, z0), width=1.10, height=1.60, frame_sw=th["trim"], panel_sw=th["door"])
        for side in (-1, 1):
            ang = math.radians(side * 58)
            wx, wy = cx + math.sin(ang) * 1.52, cy - math.cos(ang) * 1.52
            b.add_round_window((wx, wy, 1.28), radius=0.33, rot_z_deg=side * 58, has_flowerbox=True, flower_sw=th["flower"])
        b.add_chimney((1.12, 0.65, 3.68), width=0.46, height=1.12, rot_deg=(5, 14, 0), has_smoke_puff=True)
        # Cozy yard props: wood stump + stacked logs + flower tufts
        b.add_cylinder(0.28, 0.25, 0.38, segs=14, loc=(-1.75, -1.20, 0.26), swatch="bark_brown")
        b.add_cylinder(0.22, 0.22, 0.04, segs=12, loc=(-1.75, -1.20, 0.46), swatch="log_cut")
        b.add_flower_tuft((1.82, -1.25, 0.08), scale=1.25, flower_sw=th["flower"])
        b.add_flower_tuft((-1.95, 1.30, 0.08), scale=1.15, flower_sw=th["flower2"])

    elif var == "B":
        # Tall whimsical pointed amber witch-cap + side firewood lean-to shed on left
        add_stem_body(b, (0.28, 0.35), z0, 2.32, 1.50, 1.54, 1.30, th["wall"])
        add_mushroom_cap(b, (0.28, 0.35), 2.22, radius=2.05, height=2.18, shape="pointed",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=8)
        b.add_arched_door((0.28, 0.35 - 1.48, z0), width=1.10, height=1.60, frame_sw=th["trim"], panel_sw=th["door"],
                          has_awning=True, awning_sw=th["accent"])
        b.add_arched_window((0.28 + 1.40, 0.35 - 0.35, 1.24), width=0.62, height=0.78, rot_z_deg=76,
                            has_shutters=True, shutter_sw=th["shutter"])
        b.add_round_window((0.28 - 1.12, 0.35 - 0.98, 1.26), radius=0.30, rot_z_deg=-48)
        # Cute lean-to firewood shed on left
        b.add_rounded_box((1.15, 1.25, 1.22), loc=(-1.55, 0.42, 0.72), bevel=0.06, swatch="wood_light")
        b.add_rounded_box((1.38, 1.48, 0.15), loc=(-1.58, 0.42, 1.46), rot_deg=(0, -18, 0), bevel=0.04, swatch=th["roof2"])
        for lz in (0.30, 0.56):
            for lx in (-1.75, -1.42):
                b.add_cylinder(0.12, 0.12, 0.65, segs=10, loc=(lx, -0.35, lz), rot_deg=(90, 0, 0), swatch="bark_brown")
        b.add_chimney((1.15, 0.90, 3.65), width=0.44, height=1.08, rot_deg=(-4, 10, 0))
        add_yard_bench(b, (1.68, -1.55, 0.08), rot_z_deg=-26)

    elif var == "C":
        # Scalloped aqua-teal wavy cap + baby sprout mushroom beside door + round window trio
        add_stem_body(b, (-0.18, 0.36), z0, 2.36, 1.54, 1.58, 1.38, th["wall"])
        add_mushroom_cap(b, (-0.18, 0.36), 2.26, radius=2.16, height=1.84, shape="scalloped",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=8)
        b.add_arched_door((-0.18, 0.36 - 1.52, z0), width=1.10, height=1.60, frame_sw=th["trim"], panel_sw=th["door"])
        for side in (-1, 1):
            ang = math.radians(side * 64)
            b.add_round_window((-0.18 + math.sin(ang) * 1.52, 0.36 - math.cos(ang) * 1.52, 1.30),
                               radius=0.35, rot_z_deg=side * 64, has_flowerbox=True, flower_sw=th["flower"])
        # Cute baby glowing garden mushroom beside cottage on right!
        add_stem_body(b, (1.72, -0.30), 0.10, 0.92, 0.34, 0.30, 0.24, "cream_wall")
        add_mushroom_cap(b, (1.72, -0.30), 0.88, radius=0.68, height=0.58, shape="classic",
                         cap_sw="mushroom_teal", spot_sw="white_clean", gill_sw="fairy_glow", spot_count=5)
        b.add_chimney((-1.18, 0.78, 3.62), width=0.46, height=1.10, rot_deg=(-4, -14, 0))
        b.add_flower_tuft((-1.88, -1.42, 0.08), scale=1.35, flower_sw=th["flower"])
        b.add_flower_tuft((1.88, -1.55, 0.08), scale=1.25, flower_sw=th["flower2"])

    else:  # var == "D"
        # Plump squat berry-lavender main mushroom + miniature attached storage mushroom on left!
        add_stem_body(b, (0.36, 0.34), z0, 2.28, 1.56, 1.64, 1.42, th["wall"])
        add_mushroom_cap(b, (0.36, 0.34), 2.18, radius=2.14, height=1.74, shape="squat",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=10)
        # Attached twin baby mushroom storage nook on left!
        add_stem_body(b, (-1.45, 0.56), z0, 1.48, 0.82, 0.84, 0.72, th["wall"])
        add_mushroom_cap(b, (-1.45, 0.56), 1.42, radius=1.16, height=0.98, shape="classic",
                         cap_sw="sakura_deep", spot_sw="white_clean", gill_sw=th["gill"], spot_count=6)
        b.add_round_window((-1.45, 0.56 - 0.82, 0.88), radius=0.25, rot_z_deg=0)
        b.add_arched_door((0.36, 0.34 - 1.58, z0), width=1.12, height=1.60, frame_sw=th["trim"], panel_sw=th["door"])
        b.add_arched_window((0.36 + 1.48, 0.34 - 0.45, 1.24), width=0.62, height=0.76, rot_z_deg=72,
                            has_flowerbox=True, flower_sw=th["flower"])
        b.add_chimney((1.22, 0.92, 3.55), width=0.44, height=1.02, rot_deg=(-4, 12, 0), has_smoke_puff=True)
        b.add_flower_tuft((-1.75, -1.25, 0.08), scale=1.30, flower_sw=th["flower2"])

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# LEVEL 2: EXPANDED PORCH & FENCED COTTAGES (4 Distinct Variants: Lv2_A..D)
# ---------------------------------------------------------------------------
def build_cottage_lv2(var):
    b = ChibiBuilder(f"B_MushroomCottage_Lv2_{var}")
    th = THEMES[var]
    add_yard_pad(b, 2, th, style="rect" if var in ("B", "C") else "round")
    z0 = 0.18

    if var == "A":
        # Classic Red Front-Porch Cottage + White Picket Fence + Red Mailbox
        add_stem_body(b, (0.0, 0.42), z0, 2.75, 1.82, 1.86, 1.62, th["wall"])
        add_mushroom_cap(b, (0.0, 0.42), 2.64, radius=2.44, height=2.08, shape="classic",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=11)
        b.add_arched_door((0.0, 0.42 - 1.78, z0), width=1.14, height=1.66, frame_sw=th["trim"], panel_sw=th["door"])
        add_porch(b, (0.0, 0.42 - 1.74, z0), width=1.82, depth=1.08, post_h=1.82,
                  post_sw=th["trim"], roof_sw=th["roof2"])
        for side in (-1, 1):
            ang = math.radians(side * 66)
            b.add_arched_window((math.sin(ang) * 1.80, 0.42 - math.cos(ang) * 1.80, 1.44),
                                width=0.66, height=0.84, rot_z_deg=side * 66,
                                has_shutters=True, shutter_sw=th["shutter"],
                                has_flowerbox=True, flower_sw=th["flower"])
        b.add_chimney((1.35, 0.92, 4.35), width=0.52, height=1.35, rot_deg=(4, 13, 0), has_smoke_puff=True)
        # Front picket fence + mailbox
        b.add_picket_fence((-2.62, -2.56, 0.08), (-0.92, -2.56, 0.08), swatch=th["fence"])
        b.add_picket_fence((0.92, -2.56, 0.08), (2.62, -2.56, 0.08), swatch=th["fence"])
        b.add_picket_fence((-2.62, -2.56, 0.08), (-2.62, 0.25, 0.08), swatch=th["fence"])
        b.add_picket_fence((2.62, -2.56, 0.08), (2.62, 0.25, 0.08), swatch=th["fence"])
        add_mailbox(b, (1.28, -2.35, 0.08), rot_z_deg=-15, box_sw="awning_red")
        b.add_flower_tuft((-1.95, -2.10, 0.08), scale=1.35, flower_sw=th["flower"])
        b.add_flower_tuft((1.95, -2.10, 0.08), scale=1.35, flower_sw=th["flower2"])

    elif var == "B":
        # Pointed Amber Cottage + Attached Timber Sunroom/Workshop Wing on Right + Fence
        add_stem_body(b, (-0.52, 0.36), z0, 2.70, 1.72, 1.78, 1.52, th["wall"])
        add_mushroom_cap(b, (-0.52, 0.36), 2.58, radius=2.28, height=2.36, shape="pointed",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=10)
        # Attached timber sunroom annex on right!
        b.add_rounded_box((1.72, 1.88, 1.85), loc=(1.56, 0.45, z0 + 0.92), bevel=0.10, swatch="wood_light")
        b.add_rounded_box((2.05, 1.32, 0.18), loc=(1.56, -0.02, z0 + 2.16), rot_deg=(28, 0, 0), bevel=0.06, swatch=th["roof2"])
        b.add_rounded_box((2.05, 1.32, 0.18), loc=(1.56, 0.92, z0 + 2.16), rot_deg=(-28, 0, 0), bevel=0.06, swatch=th["roof2"])
        b.add_arched_window((1.56, -0.48, 1.24), width=0.86, height=0.92, rot_z_deg=0,
                            has_flowerbox=True, flower_sw=th["flower2"])
        b.add_arched_door((-0.52, 0.36 - 1.72, z0), width=1.14, height=1.66, frame_sw=th["trim"], panel_sw=th["door"],
                          has_awning=True, awning_sw=th["accent"])
        b.add_round_window((-0.52 - 1.56, 0.36 - 0.65, 1.46), radius=0.35, rot_z_deg=-68, has_flowerbox=True, flower_sw=th["flower"])
        b.add_chimney((-1.52, 1.05, 4.30), width=0.52, height=1.35, rot_deg=(-4, -10, 0), has_smoke_puff=True)
        add_yard_bench(b, (1.58, -1.78, 0.14), rot_z_deg=-12)
        b.add_picket_fence((-2.62, -2.55, 0.08), (-1.25, -2.55, 0.08), swatch="wood_light")
        b.add_picket_fence((0.55, -2.55, 0.08), (2.62, -2.55, 0.08), swatch="wood_light")
        b.add_flower_tuft((-2.15, -2.05, 0.08), scale=1.30, flower_sw=th["flower"])

    elif var == "C":
        # Scalloped Teal Cottage + Projecting Bay Window + Twin-Post Timber Deck + Fairy Lamp
        add_stem_body(b, (0.16, 0.20), z0, 2.72, 1.76, 1.80, 1.56, th["wall"])
        add_mushroom_cap(b, (0.16, 0.20), 2.62, radius=2.32, height=2.12, shape="scalloped",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=10)
        # Projecting hexagonal bay-window nook on front-left!
        b.add_cylinder(r_bot=0.70, r_top=0.70, height=1.68, segs=6, loc=(-1.38, -0.58, z0 + 0.84),
                       bevel_caps=0.05, swatch=th["wall"])
        b.add_cylinder(r_bot=0.86, r_top=0.10, height=0.68, segs=6, loc=(-1.38, -0.58, z0 + 1.98),
                       bevel_caps=0.03, swatch=th["roof2"])
        b.add_arched_window((-1.38, -1.26, 1.22), width=0.62, height=0.80, rot_z_deg=-15, has_flowerbox=True, flower_sw=th["flower"])
        b.add_arched_door((0.28, 0.20 - 1.74, z0), width=1.14, height=1.66, frame_sw=th["trim"], panel_sw=th["door"])
        add_porch(b, (0.28, 0.20 - 1.70, z0), width=1.68, depth=0.92, post_h=1.80,
                  post_sw="wood_light", roof_sw=th["roof2"], glow_idx=2)
        b.add_round_window((0.16 + 1.72, 0.20 - 0.25, 1.44), radius=0.36, rot_z_deg=82, has_flowerbox=True, flower_sw=th["flower2"])
        b.add_chimney((1.30, 0.92, 4.30), width=0.50, height=1.28, rot_deg=(4, 12, 0))
        add_fairy_lamp_mini(b, (-2.15, -2.15, 0.08), height=1.35, cap_sw="mushroom_teal", glow_idx=2)
        b.add_picket_fence((1.35, -2.55, 0.08), (2.62, -2.55, 0.08), swatch="white_clean")
        b.add_picket_fence((2.62, -2.55, 0.08), (2.62, 1.20, 0.08), swatch="white_clean")
        b.add_flower_tuft((2.05, -2.02, 0.08), scale=1.40, flower_sw=th["flower"])

    else:  # var == "D"
        # Interlocking Twin-Cap Berry Duplex + Wooden Fence + Garden Arch Gate
        add_stem_body(b, (0.54, 0.40), z0, 2.68, 1.66, 1.72, 1.50, th["wall"])
        add_mushroom_cap(b, (0.54, 0.40), 2.56, radius=2.24, height=1.96, shape="squat",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=10)
        # Connected secondary mushroom wing on front-left!
        add_stem_body(b, (-1.28, 0.16), z0, 2.02, 1.12, 1.16, 0.98, "wall_peach")
        add_mushroom_cap(b, (-1.28, 0.16), 1.94, radius=1.52, height=1.32, shape="classic",
                         cap_sw="sakura_deep", spot_sw="white_clean", gill_sw=th["gill"], spot_count=7)
        b.add_arched_door((0.44, 0.40 - 1.66, z0), width=1.14, height=1.66, frame_sw=th["trim"], panel_sw=th["door"])
        b.add_round_window((-1.28, 0.16 - 1.12, 1.18), radius=0.35, rot_z_deg=0, has_flowerbox=True, flower_sw=th["flower2"])
        b.add_arched_window((0.54 + 1.58, 0.40 - 0.35, 1.38), width=0.64, height=0.80, rot_z_deg=76, has_shutters=True, shutter_sw=th["shutter"])
        b.add_chimney((1.48, 1.05, 4.18), width=0.48, height=1.22, rot_deg=(-4, 12, 0), has_smoke_puff=True)
        add_garden_arch(b, (0.44, -2.42, 0.08), width=1.58, height=2.05, flower_sw="sakura_pink")
        b.add_picket_fence((-2.58, -2.42, 0.08), (-0.42, -2.42, 0.08), swatch="wood_light")
        b.add_picket_fence((1.30, -2.42, 0.08), (2.58, -2.42, 0.08), swatch="wood_light")
        add_yard_bench(b, (-1.75, -1.78, 0.08), rot_z_deg=18)

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# LEVEL 3: TWO-STORY STORYBOOK ATTIC / TURRET VILLAS (4 Distinct Variants)
# ---------------------------------------------------------------------------
def build_cottage_lv3(var):
    b = ChibiBuilder(f"B_MushroomCottage_Lv3_{var}")
    th = THEMES[var]
    add_yard_pad(b, 3, th)
    z0 = 0.28

    if var == "A":
        # Storybook Red Dormer Villa — Giant cap with 2nd-story attic dormer & timber balcony!
        add_stem_body(b, (0.0, 0.20), z0, 3.05, 1.92, 1.96, 1.72, th["wall"])
        add_mushroom_cap(b, (0.0, 0.20), 2.94, radius=2.50, height=2.45, shape="classic",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=12, clear_front_dormer=True)
        # 2nd-floor storybook attic dormer popping right out of the front mushroom slope!
        add_dormer(b, (0.0, -1.42, 3.52), width=1.18, height=1.22, depth=1.24,
                   wall_sw=th["wall"], roof_sw=th["roof2"])
        # Cozy timber balcony railing beneath dormer!
        b.add_rounded_box((1.58, 0.66, 0.14), loc=(0.0, -1.94, 3.42), bevel=0.04, swatch="wood_mid")
        b.add_picket_fence((-0.72, -2.20, 3.46), (0.72, -2.20, 3.46), height=0.46, spacing=0.28, swatch="white_clean")
        b.add_arched_door((0.0, 0.20 - 1.90, z0), width=1.16, height=1.70, frame_sw=th["trim"], panel_sw=th["door"])
        add_porch(b, (0.0, 0.20 - 1.86, z0), width=1.95, depth=0.98, post_h=1.88,
                  post_sw="wood_mid", roof_sw=th["roof2"])
        for side in (-1, 1):
            ang = math.radians(side * 66)
            b.add_arched_window((math.sin(ang) * 1.90, 0.20 - math.cos(ang) * 1.90, 1.56),
                                width=0.70, height=0.90, rot_z_deg=side * 66,
                                has_shutters=True, shutter_sw=th["shutter"],
                                has_flowerbox=True, flower_sw=th["flower"])
        # Tall chimney with smoke
        b.add_chimney((1.48, 0.82, 4.95), width=0.58, height=1.55, rot_deg=(4, 11, 0), has_smoke_puff=True)
        # Courtyard fence + garden lamps + flower planters
        b.add_picket_fence((-2.68, -2.62, 0.08), (-1.02, -2.62, 0.08), swatch="white_clean")
        b.add_picket_fence((1.02, -2.62, 0.08), (2.68, -2.62, 0.08), swatch="white_clean")
        b.add_picket_fence((-2.68, -2.62, 0.08), (-2.68, 2.35, 0.08), swatch="white_clean")
        b.add_picket_fence((2.68, -2.62, 0.08), (2.68, 2.35, 0.08), swatch="white_clean")
        add_fairy_lamp_mini(b, (-1.92, -2.08, 0.14), height=1.38, cap_sw="mushroom_red", glow_idx=1)
        add_mailbox(b, (1.58, -2.35, 0.10), box_sw="awning_red")
        b.add_flower_tuft((2.05, -2.00, 0.14), scale=1.45, flower_sw=th["flower2"])

    elif var == "B":
        # Stacked Double-Tier Amber Mushroom Tower (1st floor giant cap + 2nd floor loft + upper cap!)
        add_stem_body(b, (0.0, 0.18), z0, 2.65, 1.90, 1.96, 1.74, th["wall"])
        add_mushroom_cap(b, (0.0, 0.18), 2.54, radius=2.42, height=1.35, shape="squat",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=10)
        # 2nd-story cozy circular loft rising above 1st mushroom cap!
        add_stem_body(b, (0.0, 0.18), 3.45, 4.78, 1.24, 1.26, 1.12, "cream_wall")
        add_mushroom_cap(b, (0.0, 0.18), 4.68, radius=1.74, height=1.48, shape="pointed",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=7)
        # Upper loft round windows (front + sides)
        for deg in (0, -68, 68):
            r = math.radians(deg)
            b.add_round_window((math.sin(r) * 1.24, 0.18 - math.cos(r) * 1.24, 4.18),
                               radius=0.32, rot_z_deg=deg, has_flowerbox=(deg == 0), flower_sw=th["flower2"])
        # Wrap-around front porch & ground windows
        b.add_arched_door((0.0, 0.18 - 1.90, z0), width=1.16, height=1.70, frame_sw=th["trim"], panel_sw=th["door"],
                          has_awning=True, awning_sw=th["accent"])
        for side in (-1, 1):
            ang = math.radians(side * 58)
            b.add_arched_window((math.sin(ang) * 1.90, 0.18 - math.cos(ang) * 1.90, 1.50),
                                width=0.68, height=0.86, rot_z_deg=side * 58,
                                has_shutters=True, shutter_sw=th["shutter"], has_flowerbox=True, flower_sw=th["flower"])
        b.add_chimney((-1.50, 0.96, 4.45), width=0.52, height=1.45, rot_deg=(-4, -8, 0), has_smoke_puff=True)
        add_yard_bench(b, (-1.82, -1.96, 0.24), rot_z_deg=24)
        add_fairy_lamp_mini(b, (1.88, -1.98, 0.24), height=1.42, cap_sw="mushroom_amber", glow_idx=1)
        b.add_picket_fence((-2.68, -2.60, 0.08), (-1.05, -2.60, 0.08), swatch="wood_light")
        b.add_picket_fence((1.05, -2.60, 0.08), (2.68, -2.60, 0.08), swatch="wood_light")

    elif var == "C":
        # Scalloped Teal Manor + Tall Round Fairy Side-Tower (Right) + Blooming Sakura Treelet
        add_stem_body(b, (-0.36, 0.18), z0, 2.95, 1.76, 1.82, 1.60, th["wall"])
        add_mushroom_cap(b, (-0.36, 0.18), 2.84, radius=2.22, height=2.24, shape="scalloped",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=10)
        # Tall fairy round turret on right!
        tx, ty = 1.60, 0.24
        b.add_cylinder(r_bot=0.90, r_top=0.82, height=4.22, segs=22, loc=(tx, ty, z0 + 2.11),
                       bevel_caps=0.05, swatch="cream_wall")
        b.add_torus(major_r=0.88, minor_r=0.09, major_segs=20, minor_segs=8, loc=(tx, ty, z0 + 2.25), swatch="wood_light")
        add_mushroom_cap(b, (tx, ty), z0 + 4.10, radius=1.18, height=1.48, shape="pointed",
                         cap_sw=th["roof2"], spot_sw="white_clean", gill_sw=th["gill"], spot_count=0)
        b.add_sphere(0.14, loc=(tx, ty, z0 + 5.66), u_segs=10, v_segs=8, swatch="gold_bell")
        b.add_arched_window((tx, ty - 0.84, 3.46), width=0.58, height=0.82, rot_z_deg=0, has_flowerbox=True, flower_sw=th["flower"])
        b.add_round_window((tx, ty - 0.88, 1.56), radius=0.34, rot_z_deg=0)
        # Main door & porch
        b.add_arched_door((-0.36, 0.18 - 1.78, z0), width=1.16, height=1.70, frame_sw=th["trim"], panel_sw=th["door"])
        add_porch(b, (-0.36, 0.18 - 1.74, z0), width=1.78, depth=0.94, post_h=1.84,
                  post_sw="wood_light", roof_sw=th["roof2"], glow_idx=2)
        b.add_arched_window((-0.36 - 1.66, 0.18 - 0.56, 1.56), width=0.68, height=0.86, rot_z_deg=-70,
                            has_shutters=True, shutter_sw=th["shutter"], has_flowerbox=True, flower_sw=th["flower"])
        # Cute miniature sakura garden tree in front-right courtyard!
        b.add_cylinder(0.14, 0.10, 1.35, segs=10, loc=(1.92, -1.78, 0.88), swatch="bark_brown")
        for dx, dy, dz, rr in [(0, 0, 1.75, 0.56), (-0.30, -0.15, 1.56, 0.38), (0.28, 0.12, 1.58, 0.40)]:
            b.add_sphere(rr, loc=(1.92 + dx, -1.78 + dy, dz), u_segs=12, v_segs=8, swatch="sakura_pink")
        add_fairy_lamp_mini(b, (-2.12, -2.02, 0.24), height=1.42, cap_sw="mushroom_teal", glow_idx=2)

    else:  # var == "D"
        # Interlocking Berry-Sakura Twin-Dome Garden Villa + Connected Sky-Bridge + Flower Arch
        add_stem_body(b, (0.56, 0.28), z0, 3.05, 1.68, 1.74, 1.50, th["wall"])
        add_mushroom_cap(b, (0.56, 0.28), 2.94, radius=2.22, height=2.22, shape="classic",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=10, clear_front_dormer=True)
        add_dormer(b, (0.56, -1.10, 3.50), width=1.04, height=1.08, depth=1.12,
                   wall_sw=th["wall"], roof_sw="sakura_deep")
        # Tall left wing dome
        add_stem_body(b, (-1.34, 0.20), z0, 2.52, 1.12, 1.18, 1.00, "wall_peach")
        add_mushroom_cap(b, (-1.34, 0.20), 2.42, radius=1.36, height=1.52, shape="scalloped",
                         cap_sw="sakura_deep", spot_sw="white_clean", gill_sw=th["gill"], spot_count=8)
        b.add_arched_door((0.40, 0.28 - 1.68, z0), width=1.16, height=1.70, frame_sw=th["trim"], panel_sw=th["door"],
                          has_awning=True, awning_sw="sakura_deep")
        b.add_arched_window((-1.34, 0.20 - 1.14, 1.44), width=0.68, height=0.86, rot_z_deg=0,
                            has_shutters=True, shutter_sw="lavender_purple", has_flowerbox=True, flower_sw=th["flower2"])
        b.add_round_window((0.56 + 1.62, 0.28 - 0.30, 1.52), radius=0.36, rot_z_deg=80, has_flowerbox=True, flower_sw=th["flower"])
        b.add_chimney((1.52, 1.02, 4.78), width=0.52, height=1.35, rot_deg=(-4, 10, 0), has_smoke_puff=True)
        add_garden_arch(b, (0.0, -2.42, 0.14), width=1.78, height=2.24, flower_sw="sakura_pink")
        b.add_picket_fence((-2.68, -2.42, 0.10), (-0.98, -2.42, 0.10), swatch="white_clean")
        b.add_picket_fence((0.98, -2.42, 0.10), (2.68, -2.42, 0.10), swatch="white_clean")
        add_fairy_lamp_mini(b, (-1.95, -1.85, 0.26), height=1.38, cap_sw="mushroom_berry", glow_idx=2)
        add_fairy_lamp_mini(b, (1.95, -1.85, 0.26), height=1.38, cap_sw="sakura_deep", glow_idx=2)

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# LEVEL 4: GRAND FAIRYTALE MUSHROOM MANORS (4 Distinct Variants: Lv4_A..D)
# ---------------------------------------------------------------------------
def build_cottage_lv4(var):
    b = ChibiBuilder(f"B_MushroomCottage_Lv4_{var}")
    th = THEMES[var]
    add_yard_pad(b, 4, th)
    z0 = 0.36

    if var == "A":
        # GRAND RED FAIRY MANOR — Double-Tier Scalloped Red Manor + Grand Balcony + Sunroom Conservatory + Rose Planters
        add_stem_body(b, (-0.10, 0.16), z0, 3.12, 1.98, 2.04, 1.82, th["wall"])
        add_mushroom_cap(b, (-0.10, 0.16), 3.00, radius=2.42, height=1.52, shape="scalloped",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=12)
        # 2nd-floor storybook pavilion loft + top red crown cap + golden finial!
        add_stem_body(b, (-0.10, 0.16), 4.08, 5.45, 1.38, 1.40, 1.24, "cream_wall")
        add_mushroom_cap(b, (-0.10, 0.16), 5.34, radius=1.92, height=1.52, shape="classic",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=8)
        b.add_sphere(0.18, loc=(-0.10, 0.16, 6.94), u_segs=12, v_segs=8, swatch="gold_bell")
        # 2nd-floor grand arched windows + wrap front balcony!
        b.add_arched_window((-0.10, 0.16 - 1.38, 4.78), width=0.82, height=0.96, rot_z_deg=0,
                            has_shutters=True, shutter_sw=th["shutter"])
        for side in (-1, 1):
            b.add_round_window((-0.10 + side * 1.34, 0.16 - 0.15, 4.78), radius=0.34, rot_z_deg=side * 82)
        b.add_rounded_box((1.95, 0.74, 0.16), loc=(-0.10, -1.48, 4.18), bevel=0.04, swatch="wood_mid")
        b.add_picket_fence((-1.00, -1.78, 4.24), (0.80, -1.78, 4.24), height=0.48, spacing=0.28, swatch="white_clean")
        # Glowing glass conservatory side wing on right!
        b.add_cylinder(r_bot=0.86, r_top=0.86, height=1.88, segs=12, loc=(1.74, 0.24, z0 + 0.94), swatch="cream_wall")
        b.add_cylinder(r_bot=0.78, r_top=0.78, height=1.08, segs=12, loc=(1.74, 0.24, z0 + 1.10),
                       swatch="window_glow", mat_index=1)
        add_mushroom_cap(b, (1.74, 0.24), z0 + 1.82, radius=1.12, height=0.95, shape="classic",
                         cap_sw=th["cap"], spot_sw="white_clean", gill_sw=th["gill"], spot_count=6)
        # Main grand door & porch
        b.add_arched_door((-0.10, 0.16 - 1.98, z0), width=1.20, height=1.74, frame_sw=th["trim"], panel_sw=th["door"])
        add_porch(b, (-0.10, 0.16 - 1.94, z0), width=2.04, depth=0.92, post_h=1.94,
                  post_sw="wood_mid", roof_sw=th["roof2"])
        b.add_arched_window((-0.10 - 1.86, 0.16 - 0.56, 1.66), width=0.72, height=0.92, rot_z_deg=-72,
                            has_shutters=True, shutter_sw=th["shutter"], has_flowerbox=True, flower_sw="rose_red")
        # Twin chimneys
        b.add_chimney((-1.58, 1.04, 4.95), width=0.54, height=1.65, rot_deg=(-4, -8, 0), has_smoke_puff=True)
        # Lush stone planters & fairy lamps in front yard
        for sx in (-2.04, 2.04):
            b.add_cylinder(0.42, 0.48, 0.38, segs=14, loc=(sx, -1.96, 0.52), bevel_caps=0.04, swatch="stone_light")
            b.add_flower_tuft((sx, -1.96, 0.68), scale=1.55, flower_sw="rose_red", num_blooms=5)
        add_fairy_lamp_mini(b, (-2.34, -1.05, 0.36), height=1.55, cap_sw="mushroom_red", glow_idx=1)

    elif var == "B":
        # GOLDEN HONEY CHATEAU — Tall Asymmetric Bell-Turret (Left) + Grand Dormer + Curved Porch + Chimney
        add_stem_body(b, (0.30, 0.18), z0, 3.16, 1.90, 1.96, 1.72, th["wall"])
        add_mushroom_cap(b, (0.30, 0.18), 3.04, radius=2.40, height=2.55, shape="pointed",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=12, clear_front_dormer=True)
        add_dormer(b, (0.30, -1.26, 3.72), width=1.18, height=1.25, depth=1.22,
                   wall_sw="cream_wall", roof_sw=th["roof2"])
        # Towering storybook bell turret on left!
        tx, ty = -1.62, 0.22
        b.add_cylinder(r_bot=0.94, r_top=0.84, height=4.78, segs=22, loc=(tx, ty, z0 + 2.39),
                       bevel_caps=0.05, swatch="cream_wall")
        b.add_torus(major_r=0.92, minor_r=0.10, major_segs=20, minor_segs=8, loc=(tx, ty, z0 + 2.55), swatch="wood_mid")
        add_mushroom_cap(b, (tx, ty), z0 + 4.65, radius=1.22, height=1.68, shape="pointed",
                         cap_sw="roof_caramel", spot_sw="butter_wall", gill_sw="cream_wall", spot_count=6)
        b.add_sphere(0.16, loc=(tx, ty, z0 + 6.45), u_segs=10, v_segs=8, swatch="gold_bell")
        b.add_arched_window((tx, ty - 0.86, 3.92), width=0.60, height=0.88, rot_z_deg=0, has_shutters=True, shutter_sw="roof_slate")
        b.add_round_window((tx, ty - 0.90, 1.64), radius=0.36, rot_z_deg=0, has_flowerbox=True, flower_sw="tulip_yellow")
        # Grand front door & arched pergola porch
        b.add_arched_door((0.30, 0.18 - 1.90, z0), width=1.18, height=1.74, frame_sw=th["trim"], panel_sw=th["door"])
        add_porch(b, (0.30, 0.18 - 1.86, z0), width=2.00, depth=0.94, post_h=1.92,
                  post_sw="wood_mid", roof_sw="roof_caramel")
        b.add_arched_window((0.30 + 1.82, 0.18 - 0.45, 1.62), width=0.72, height=0.90, rot_z_deg=76,
                            has_shutters=True, shutter_sw="roof_slate", has_flowerbox=True, flower_sw="tulip_coral")
        b.add_chimney((1.72, 0.96, 5.15), width=0.58, height=1.65, rot_deg=(-3, 8, 0), has_smoke_puff=True)
        add_yard_bench(b, (-1.85, -1.85, 0.34), rot_z_deg=25)
        add_fairy_lamp_mini(b, (2.15, -1.90, 0.34), height=1.52, cap_sw="mushroom_amber", glow_idx=1)
        b.add_flower_tuft((-2.25, -1.35, 0.34), scale=1.45, flower_sw="tulip_yellow", num_blooms=5)

    elif var == "C":
        # ROYAL AQUA-TEAL BOTANICAL VILLA — Symmetrical Twin Side Wings + Central Glowing Clerestory Cupola + Mini Fountain!
        add_stem_body(b, (0.0, 0.22), z0, 3.05, 1.84, 1.88, 1.64, th["wall"])
        add_mushroom_cap(b, (0.0, 0.22), 2.94, radius=2.34, height=1.68, shape="scalloped",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=10)
        # Elevated glowing lantern clerestory cupola on top!
        b.add_cylinder(r_bot=1.08, r_top=1.04, height=1.18, segs=20, loc=(0.0, 0.22, 4.78), swatch="cream_wall")
        for i in range(6):
            ang = 2.0 * math.pi * i / 6.0 - math.pi * 0.5
            b.add_round_window((math.cos(ang) * 1.06, 0.22 + math.sin(ang) * 1.06, 4.92),
                               radius=0.25, rot_z_deg=math.degrees(ang) + 90, has_mullions=False)
        add_mushroom_cap(b, (0.0, 0.22), 5.30, radius=1.58, height=1.35, shape="scalloped",
                         cap_sw="mushroom_teal", spot_sw="white_clean", gill_sw="fairy_glow", spot_count=6)
        b.add_sphere(0.18, loc=(0.0, 0.22, 6.72), u_segs=12, v_segs=8, swatch="fairy_glow", mat_index=2)
        # Symmetrical twin mini-mushroom wings on left & right!
        for side in (-1.0, 1.0):
            wx, wy = side * 1.76, 0.20
            add_stem_body(b, (wx, wy), z0, 2.05, 0.84, 0.86, 0.74, "cream_wall")
            add_mushroom_cap(b, (wx, wy), 1.96, radius=1.08, height=1.02, shape="classic",
                             cap_sw="roof_slate", spot_sw="white_clean", gill_sw=th["gill"], spot_count=5)
            b.add_arched_window((wx, wy - 0.84, 1.38), width=0.56, height=0.76, rot_z_deg=0,
                                has_flowerbox=True, flower_sw=th["flower"])
        # Main front door & glowing archway
        b.add_arched_door((0.0, 0.22 - 1.82, z0), width=1.18, height=1.74, frame_sw=th["trim"], panel_sw=th["door"],
                          has_awning=True, awning_sw="candy_mint")
        # Adorable mini stone lily pond/fountain feature in front-left yard + glowing lamps!
        b.add_cylinder(0.66, 0.62, 0.30, segs=18, loc=(-1.84, -1.72, 0.48), bevel_caps=0.05, swatch="stone_light")
        b.add_cylinder(0.54, 0.54, 0.08, segs=16, loc=(-1.84, -1.72, 0.61), swatch="water_clear")
        b.add_cylinder(0.12, 0.09, 0.56, segs=12, loc=(-1.84, -1.72, 0.86), swatch="stone_warm")
        b.add_sphere(0.16, loc=(-1.84, -1.72, 1.18), u_segs=10, v_segs=8, swatch="water_clear")
        add_fairy_lamp_mini(b, (1.98, -1.85, 0.36), height=1.55, cap_sw="mushroom_teal", glow_idx=2)
        add_fairy_lamp_mini(b, (-2.24, -0.78, 0.36), height=1.42, cap_sw="mushroom_teal", glow_idx=2)

    else:  # var == "D"
        # DREAMY BERRY-SAKURA CASTLE COTTAGE — Triple-Cap Fairytale Manor + Fairy Spire + Flower Entrance Arch!
        add_stem_body(b, (0.24, 0.24), z0, 3.16, 1.86, 1.92, 1.68, th["wall"])
        add_mushroom_cap(b, (0.24, 0.24), 3.04, radius=2.40, height=2.24, shape="classic",
                         cap_sw=th["cap"], spot_sw=th["spots"], gill_sw=th["gill"], spot_count=12, clear_front_dormer=True)
        add_dormer(b, (0.24, -1.26, 3.68), width=1.14, height=1.18, depth=1.20,
                   wall_sw="wall_peach", roof_sw="sakura_deep")
        # Tall slender fairy spire turret on back-left!
        tx, ty = -1.56, 0.48
        b.add_cylinder(r_bot=0.88, r_top=0.78, height=4.95, segs=22, loc=(tx, ty, z0 + 2.48),
                       bevel_caps=0.05, swatch="wall_peach")
        add_mushroom_cap(b, (tx, ty), z0 + 4.82, radius=1.18, height=1.65, shape="pointed",
                         cap_sw="sakura_deep", spot_sw="white_clean", gill_sw=th["gill"], spot_count=6)
        b.add_sphere(0.16, loc=(tx, ty, z0 + 6.58), u_segs=10, v_segs=8, swatch="gold_bell")
        b.add_arched_window((tx, ty - 0.80, 4.02), width=0.56, height=0.84, rot_z_deg=0)
        # Cute front-left tea-nook mini mushroom wing!
        add_stem_body(b, (-1.56, -0.72), z0, 1.95, 0.82, 0.84, 0.72, "cream_wall")
        add_mushroom_cap(b, (-1.56, -0.72), 1.88, radius=1.08, height=1.02, shape="scalloped",
                         cap_sw="lavender_purple", spot_sw="white_clean", gill_sw=th["gill"], spot_count=6)
        b.add_round_window((-1.56, -0.72 - 0.82, 1.24), radius=0.32, rot_z_deg=0, has_flowerbox=True, flower_sw="sakura_pink")
        # Grand front door & striped candy porch
        b.add_arched_door((0.32, 0.24 - 1.88, z0), width=1.18, height=1.74, frame_sw=th["trim"], panel_sw=th["door"],
                          has_awning=True, awning_sw="sakura_deep")
        b.add_arched_window((0.24 + 1.78, 0.24 - 0.45, 1.58), width=0.70, height=0.88, rot_z_deg=76,
                            has_shutters=True, shutter_sw="lavender_purple", has_flowerbox=True, flower_sw="tulip_yellow")
        b.add_chimney((1.62, 1.04, 5.05), width=0.54, height=1.55, rot_deg=(-4, 10, 0), has_smoke_puff=True)
        # Grand floral entrance arch + glowing fairy lamps
        add_garden_arch(b, (0.0, -2.28, 0.34), width=1.95, height=2.36, flower_sw="sakura_deep")
        add_fairy_lamp_mini(b, (-2.12, -2.02, 0.34), height=1.48, cap_sw="mushroom_berry", glow_idx=2)
        add_fairy_lamp_mini(b, (2.12, -2.02, 0.34), height=1.48, cap_sw="sakura_deep", glow_idx=2)

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# MAIN: BUILD ALL 16 VARIANTS, VERIFY BOUNDS, EXPORT FBXs, RENDER SHEETS
# ---------------------------------------------------------------------------
def main():
    print(f"=== Stage 0 Pilot: Building 16 B_MushroomCottage Variants ({VERSION}) ===")
    clear_scene()
    ensure_palette_texture(force_rebuild=True)

    builders = {
        1: build_cottage_lv1,
        2: build_cottage_lv2,
        3: build_cottage_lv3,
        4: build_cottage_lv4,
    }

    grid_objs = {}  # (lv, var) -> obj
    all_objs = []
    max_x_span, max_y_span = 0.0, 0.0

    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = builders[lv](var)
            # Bounds verification inside 6.0m x 6.0m plot
            xs = [v.co.x for v in obj.data.vertices]
            ys = [v.co.y for v in obj.data.vertices]
            zs = [v.co.z for v in obj.data.vertices]
            dx, dy, dz = max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs)
            max_x_span = max(max_x_span, dx)
            max_y_span = max(max_y_span, dy)
            assert dx <= 6.02 and dy <= 6.02, f"{obj.name} exceeded 6m footprint: {dx:.2f}x{dy:.2f}m"
            export_unity_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    print(f"[Audit] All 16 Mushroom Cottages verified <= 6.0m! Max footprint: {max_x_span:.2f}m x {max_y_span:.2f}m")

    # Save master .blend
    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK_DIR, "Pack1_Pilot_MushroomCottage.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_Pilot_MushroomCottage_{VERSION}.blend"))

    # Studio Rendering
    studio_objs, cam_obj = setup_studio(floor_radius=32.0)
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")

    # 1) 4x4 FULL MATRIX SHEET (Rows = Lv1..Lv4, Cols = Var A..D, each with a 1.0m Tuanzi at doorstep!)
    for o in all_objs:
        o.hide_render = True

    rig, tuanzi_objs = append_tuanzi_reference((0.0, -2.75, 0.08), -10.0)

    cell = 440
    sheet = np.zeros((cell * 4, cell * 4, 4), dtype=np.float32)
    for r_idx, lv in enumerate((1, 2, 3, 4)):
        for c_idx, var in enumerate(("A", "B", "C", "D")):
            obj = grid_objs[(lv, var)]
            obj.hide_render = False
            obj.location = (0, 0, 0)
            # Position 1m Tuanzi right at front walkway so scale is IMMEDIATELY visible in every cell!
            tuanzi_y = -2.35 if lv == 1 else (-2.65 if lv <= 3 else -2.85)
            rig.location = (0.72, tuanzi_y, 0.10)
            bpy.context.view_layer.update()

            dist = 12.6 + (lv - 1) * 1.15
            tz = 1.95 + (lv - 1) * 0.45
            aim_camera(cam_obj, (dist * 0.56, -dist * 0.84, tz + 3.45), (0.0, 0.0, tz), lens=50.0)
            sheet[r_idx * cell:(r_idx + 1) * cell, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
            obj.hide_render = True

    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_Pilot_MushroomCottage_16Matrix.png"))

    # 2) 4-VIEW CLOSE-UP SHEET OF Lv1_A, Lv2_B, Lv3_C, Lv4_A (Front, 3/4, Side, Back) to verify 360-deg quality!
    for to in tuanzi_objs:
        to.hide_render = True
    hero_picks = [(1, "A"), (2, "B"), (3, "C"), (4, "A")]
    sheet_4v = np.zeros((cell * 4, cell * 4, 4), dtype=np.float32)
    for r_idx, (lv, var) in enumerate(hero_picks):
        obj = grid_objs[(lv, var)]
        obj.hide_render = False
        obj.location = (0, 0, 0)
        dist = 12.5 + (lv - 1) * 1.25
        tz = 2.0 + (lv - 1) * 0.45
        views = [
            (0.0,         -dist,        tz + 2.4),  # Front
            (dist * 0.65, -dist * 0.76, tz + 3.6),  # 3/4 Hero
            (dist,         0.0,         tz + 2.4),  # Side
            (0.0,          dist,        tz + 2.4),  # Back
        ]
        for c_idx, pos in enumerate(views):
            aim_camera(cam_obj, pos, (0.0, 0.0, tz), lens=52.0)
            sheet_4v[r_idx * cell:(r_idx + 1) * cell, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
        obj.hide_render = True

    save_sheet_png(sheet_4v, os.path.join(PREVIEW_DIR, "Preview_Pilot_MushroomCottage_4Views.png"))

    # 3) Lv1 -> Lv4 EVOLUTION LINEUP WITH REAL 1.0m TUANZIS STANDING AT EVERY DOORSTEP!
    for to in tuanzi_objs:
        to.hide_render = False
    lineup_picks = [(1, "A"), (2, "A"), (3, "A"), (4, "A")]
    xs_pos = [-10.5, -3.5, 3.5, 10.5]
    for idx, (lv, var) in enumerate(lineup_picks):
        obj = grid_objs[(lv, var)]
        obj.hide_render = False
        obj.location = (xs_pos[idx], 0.0, 0.0)
        obj.rotation_euler = (0.0, 0.0, math.radians((1.5 - idx) * 5.0))
        if idx == 0:
            rig.location = (xs_pos[idx] + 0.55, -2.55, 0.10)
            rig.rotation_euler = (0, 0, math.radians(-10))
        else:
            append_tuanzi_reference((xs_pos[idx] + 0.55, -2.75, 0.10), -10.0 + idx * 6.0)

    aim_camera(cam_obj, (0.0, -37.5, 10.6), (0.0, 0.2, 2.55), lens=45.0)
    lineup_img = render_to_numpy(1920, 780, tmp_path)
    save_sheet_png(lineup_img, os.path.join(PREVIEW_DIR, "Preview_Pilot_Lv1to4_ScaleLineup.png"))

    if os.path.exists(tmp_path):
        os.remove(tmp_path)

    print(f"[Done] Stage 0 Mushroom Cottage 16-Variant Pilot ({VERSION}) complete!")


if __name__ == "__main__":
    main()
