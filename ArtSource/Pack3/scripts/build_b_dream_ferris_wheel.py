"""
Art_Pack3 Building 5 (5★ Endgame Wonder) — B_DreamFerrisWheel
「团团梦想摩天轮 & 庆典钟楼」 (8x8 = 16.0m x 16.0m, 3 Construction Stages + Lv4 Grand Illumination x A/B/C/D = 16 FBXs)
for 《唐唐笨笨团团镇》.

Hierarchical multi-mesh FBX for smooth zero-wobble runtime rotation in Unity:
  Root Empty: B_DreamFerrisWheel_Lv{lv}_{var} (origin (0,0,0), grounded z >= 0, bounds strictly <= 15.96m x 15.96m)
    ├── BaseStructure   (Octagonal star celebration plaza, twin A-frame towers, Celebration Bell Tower, clock, banners)
    └── WheelRotor      (Lv2/Lv3/Lv4: Pivot at EXACT wheel hub (-1.25, 0.35, 8.35) in Blender! Rotates smoothly around local Y in Blender -> local Z in Unity!)
         ├── Gondola_00 .. Gondola_11 (Lv3/Lv4: 12 pastel candy cabins, each pivoted at its top hanger hinge so Unity counter-rotates them upright!)

3-Stage Wonder Progression (plus Lv4 Grand Festival Edition):
  - Lv1 (Stage 1 — 地基与塔基脚手架): Grand octagonal star plaza, heavy twin foundation plinths,
    clocktower stone masonry base, timber construction scaffolding, crane jib & material crates (~5.2m).
  - Lv2 (Stage 2 — 支架钟楼与轮框): Completed twin towering A-frame legs, rising Celebration Bell Tower
    with clock face, central axle hub & skeletal double steel wheel rim + 12 spokes (WheelRotor present!) (~14.5m).
  - Lv3 (Stage 3 — 完整梦想摩天轮 & 庆典钟楼): Full majestic wonder! Illuminated double rim with glowing
    festoon bulbs (WindowGlow + FairyGlow), golden star hub emblem, 12 colorful candy gondolas hanging around
    the rim, ornate Bell Tower with glowing clock dial, golden bell & spire, flower archways (~15.2m).
  - Lv4 (Grand Festival Edition): Full Stage 3 + golden plaza fireworks launchers, twin celebration banner
    columns & extra fairy light garlands for Endless Sandbox prestige!

Run via:
  D:/blender/blender.exe --background --python-exit-code 1 --python ArtSource/Pack3/scripts/build_b_dream_ferris_wheel.py
"""
import os
import sys
import math
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack3_common import (  # noqa: E402
    VERSION,
    Pack3Builder,
    clear_scene,
    sync_pack3_palette_texture,
    export_pack3_hierarchy_fbx,
    save_pack3_blend,
    audit_hierarchy,
    render_pack3_4views,
)

THEMES = {
    "A": {"plaza": "plaza_cream", "tower_wall": "cream_wall", "roof": "awning_red", "frame": "white_clean",
          "accent": "gold_bell", "rim": "sakura_pink", "arch": "rose_red"},
    "B": {"plaza": "stone_light", "tower_wall": "wall_mint", "roof": "postman_blue", "frame": "white_clean",
          "accent": "gold_bell", "rim": "candy_mint", "arch": "sky_pastel"},
    "C": {"plaza": "plaza_cream", "tower_wall": "wall_peach", "roof": "lavender_purple", "frame": "cream_wall",
          "accent": "copper_warm", "rim": "lavender_purple", "arch": "sakura_deep"},
    "D": {"plaza": "stone_warm", "tower_wall": "butter_wall", "roof": "mushroom_teal", "frame": "white_clean",
          "accent": "gold_bell", "rim": "tulip_yellow", "arch": "tulip_coral"},
}

GONDOLA_COLORS = [
    "sakura_pink", "sky_pastel", "tulip_yellow", "candy_mint",
    "lavender_purple", "tulip_coral", "sakura_deep", "mushroom_teal",
    "mushroom_amber", "postman_blue", "awning_red", "sprout_green",
]

HUB_X = -1.25
HUB_Y = 0.35
HUB_Z = 8.25
WHEEL_R = 5.45


def build_base_structure(lv, th):
    """Builds the static plaza, A-frame support legs, scaffolding (Stage 1-2), and Celebration Bell Tower."""
    b = Pack3Builder("BaseStructure")

    # 1. Grand 8x8 Octagonal Celebration Plaza Terrace (<= 15.6m x 15.6m)
    b.add_rounded_box((15.4, 15.4, 0.14), loc=(0, 0, 0.07), bevel=0.06, segments=1, swatch="grass_bright")
    b.add_cylinder(7.45, 7.55, 0.34, segs=8, loc=(0, 0, 0.24), rot_deg=(0, 0, 22.5), bevel_caps=0.06, swatch="stone_warm")
    b.add_cylinder(6.65, 6.75, 0.22, segs=8, loc=(0, 0, 0.48), rot_deg=(0, 0, 22.5), bevel_caps=0.05, swatch=th["plaza"])
    z0 = 0.59

    # Grand front entrance staircase (-Y)
    for step_i, (sy, sh) in enumerate(((-6.85, 0.18), (-6.45, 0.34), (-6.05, 0.50))):
        b.add_rounded_box((4.4 - step_i * 0.25, 0.52, sh), loc=(0, sy, sh * 0.5 + 0.06),
                          bevel=0.04, swatch="stone_light")

    # Decorative stone perimeter balustrade posts & glowing plaza lanterns around front arc
    for ang_deg in (-145, -120, -60, -35, 35, 145):
        rad = math.radians(ang_deg)
        px, py = math.cos(rad) * 6.55, math.sin(rad) * 6.55
        b.add_cylinder(0.24, 0.20, 0.92, segs=10, loc=(px, py, z0 + 0.46), bevel_caps=0.04, swatch="stone_light")
        if lv >= 3:
            b.add_lantern_orb((px, py, z0 + 1.12), radius=0.20, cap_sw=th["accent"], glow_mat=1 if ang_deg < 0 else 2)

    # 2. Heavy Twin Pedestals for the Ferris Wheel A-Frames (centered around HUB_X, HUB_Y)
    for dy in (-1.95, 1.95):
        for dx in (-3.35, 3.35):
            b.add_rounded_box((1.35, 1.35, 1.05), loc=(HUB_X + dx, HUB_Y + dy, z0 + 0.52),
                              bevel=0.10, swatch="stone_mid")
            b.add_rounded_box((1.10, 1.10, 0.22), loc=(HUB_X + dx, HUB_Y + dy, z0 + 1.12),
                              bevel=0.04, swatch=th["accent"])

    # Boarding platform under wheel with twin staircases
    b.add_rounded_box((4.85, 3.25, 0.92), loc=(HUB_X, HUB_Y, z0 + 0.46), bevel=0.08, swatch="wood_light")
    b.add_rounded_box((3.2, 0.88, 0.45), loc=(HUB_X, HUB_Y - 1.95, z0 + 0.22), bevel=0.04, swatch="wood_mid")

    # 3. Celebration Bell Tower (Right Side: tx = +4.85, ty = +0.55)
    tx, ty = 4.85, 0.55
    tw = 2.65
    if lv == 1:
        # STAGE 1: Foundation masonry + timber scaffolding + builder's crane + material crates!
        b.add_rounded_box((tw + 0.35, tw + 0.35, 2.35), loc=(tx, ty, z0 + 1.17), bevel=0.10, swatch="stone_mid")
        # Timber scaffolding poles & crossbeams around Bell Tower base and Wheel pedestals
        for sx in (-1.65, 1.65):
            for sy in (-1.65, 1.65):
                b.add_cylinder(0.08, 0.08, 4.2, segs=8, loc=(tx + sx, ty + sy, z0 + 2.1), swatch="wood_mid")
        for sz in (1.4, 2.8, 3.9):
            b.add_rounded_box((3.45, 0.12, 0.14), loc=(tx, ty - 1.65, z0 + sz), bevel=0.02, swatch="wood_light")
            b.add_rounded_box((3.45, 0.12, 0.14), loc=(tx, ty + 1.65, z0 + sz), bevel=0.02, swatch="wood_light")
        # Stub A-frame base legs rising to ~3.4m + wooden construction hoist jib
        for dy in (-1.85, 1.85):
            for dx in (-3.25, 3.25):
                b.add_capsule((HUB_X + dx, HUB_Y + dy, z0 + 1.10),
                              (HUB_X + dx * 0.58, HUB_Y + dy * 0.72, z0 + 3.65),
                              0.26, 0.22, segs=10, swatch=th["frame"])
        # Construction crates, steel rim segments on ground & glowing work lanterns
        b.add_rounded_box((1.35, 1.15, 0.95), loc=(-1.2, -3.45, z0 + 0.48), bevel=0.06, swatch="wood_light")
        b.add_rounded_box((1.10, 0.95, 0.80), loc=(0.45, -3.65, z0 + 0.40), rot_deg=(0, 0, 14),
                          bevel=0.05, swatch="straw_hat")
        b.add_torus(1.25, 0.14, major_segs=18, minor_segs=6, loc=(-3.55, -3.15, z0 + 0.16), swatch=th["rim"])
        # Mini wooden construction crane mast
        b.add_cylinder(0.14, 0.12, 4.85, segs=10, loc=(tx - 1.85, ty - 1.85, z0 + 2.42), swatch="hardhat_yellow")
        b.add_capsule((tx - 1.85, ty - 1.85, z0 + 4.55), (tx + 1.25, ty - 0.55, z0 + 5.45),
                      0.11, 0.08, segs=8, swatch="hardhat_yellow")
        b.add_lantern_orb((tx - 1.85, ty - 1.85, z0 + 4.95), radius=0.18, glow_mat=1)
    else:
        # STAGE 2 / 3 / 4: Full Monumental A-Frame Support Legs reaching up to Hub (HUB_X, HUB_Y, HUB_Z)!
        for dy in (-1.90, 1.90):
            hub_y = HUB_Y + (dy * 0.56)
            for dx in (-3.30, 3.30):
                b.add_capsule((HUB_X + dx, HUB_Y + dy, z0 + 1.08),
                              (HUB_X, hub_y, HUB_Z),
                              0.28, 0.21, segs=12, swatch=th["frame"])
            # Horizontal cross-brace bar
            b.add_capsule((HUB_X - 1.75, HUB_Y + dy * 0.80, z0 + 4.10),
                          (HUB_X + 1.75, HUB_Y + dy * 0.80, z0 + 4.10),
                          0.14, 0.14, segs=8, swatch=th["accent"])
        # Central hub bearing housing & axle shaft (static sleeve)
        b.add_cylinder(0.68, 0.68, 2.55, segs=16, loc=(HUB_X, HUB_Y, HUB_Z),
                       rot_deg=(90, 0, 0), bevel_caps=0.08, swatch=th["accent"])

        # CELEBRATION BELL TOWER (Tall, fairy-tale landmark beside the Ferris Wheel!)
        tower_h = 6.85 if lv == 2 else 8.45
        b.add_rounded_box((tw + 0.35, tw + 0.35, 1.55), loc=(tx, ty, z0 + 0.77), bevel=0.10, swatch="stone_mid")
        b.add_rounded_box((tw, tw, tower_h), loc=(tx, ty, z0 + tower_h * 0.5), bevel=0.14,
                          swatch=th["tower_wall"], taper_top=0.92)
        # Corner pilasters
        for cx in (-tw * 0.46, tw * 0.46):
            for cy in (-tw * 0.46, tw * 0.46):
                b.add_cylinder(0.14, 0.12, tower_h, segs=10, loc=(tx + cx, ty + cy, z0 + tower_h * 0.5),
                               swatch="stone_light")
        # Tower arched entrance & tall glowing windows
        b.add_arched_window((tx, ty - tw * 0.5 - 0.04, z0 + 1.25), width=1.22, height=1.82,
                            frame_sw="wood_dark", glow_mat=1)
        b.add_arched_window((tx, ty - tw * 0.48 - 0.04, z0 + 3.65), width=0.95, height=1.42,
                            frame_sw=th["accent"], glow_mat=1)

        # Glowing Golden Celebration Clock Face on front (-Y) & side (+X)!
        clock_z = z0 + tower_h - 1.35
        for c_loc, c_rot in (((tx, ty - tw * 0.47 - 0.06, clock_z), (90, 0, 0)),
                             ((tx + tw * 0.47 + 0.06, ty, clock_z), (0, 90, 0))):
            b.add_torus(0.76, 0.11, major_segs=20, minor_segs=6, loc=c_loc, rot_deg=c_rot, swatch=th["accent"])
            b.add_cylinder(0.68, 0.68, 0.12, segs=20, loc=c_loc, rot_deg=c_rot, swatch="window_glow", mat_index=1)
            # Clock hands
            if c_rot[0] == 90:
                b.add_rounded_box((0.08, 0.06, 0.44), loc=(c_loc[0], c_loc[1] - 0.08, c_loc[2] + 0.16), swatch="iron_dark")
                b.add_rounded_box((0.36, 0.06, 0.07), loc=(c_loc[0] + 0.14, c_loc[1] - 0.08, c_loc[2]), swatch="iron_dark")

        if lv == 2:
            # Stage 2 still has upper scaffolding around unfinished belfry top
            for sx in (-1.35, 1.35):
                for sy in (-1.35, 1.35):
                    b.add_cylinder(0.07, 0.07, 2.4, segs=8, loc=(tx + sx, ty + sy, z0 + tower_h + 1.1), swatch="wood_mid")
            b.add_rounded_box((2.9, 0.12, 0.12), loc=(tx, ty - 1.35, z0 + tower_h + 1.9), swatch="wood_light")
        else:
            # Stage 3 & 4: Complete Open Belfry, Golden Celebration Bell & Pointed Fairytale Spire!
            bz = z0 + tower_h
            b.add_rounded_box((tw + 0.32, tw + 0.32, 0.34), loc=(tx, ty, bz + 0.16), bevel=0.06, swatch="stone_light")
            for cx in (-0.88, 0.88):
                for cy in (-0.88, 0.88):
                    b.add_cylinder(0.14, 0.12, 1.75, segs=10, loc=(tx + cx, ty + cy, bz + 1.18), swatch=th["frame"])
            # Hanging Golden Celebration Bell!
            prof_bell = [(0.0, 0.0), (0.52, 0.0), (0.44, 0.25), (0.32, 0.68), (0.18, 0.92), (0.0, 0.98)]
            b.add_lathe(prof_bell, segs=18, loc=(tx, ty, bz + 0.68), swatch="gold_bell")
            b.add_sphere(0.14, loc=(tx, ty, bz + 0.62), u_segs=8, v_segs=6, swatch="copper_warm")
            # Pointed fairy-tale spire roof + glowing star finial (reaches ~14.4m!)
            spire_z = bz + 2.02
            prof_spire = [
                (0.0, 0.0), (1.72, 0.0), (1.62, 0.25), (1.05, 1.25),
                (0.42, 2.45), (0.14, 3.25), (0.0, 3.55),
            ]
            b.add_lathe(prof_spire, segs=16, loc=(tx, ty, spire_z), swatch=th["roof"])
            b.add_sphere(0.28, loc=(tx, ty, spire_z + 3.72), u_segs=12, v_segs=8, swatch="fairy_glow", mat_index=2)

    if lv >= 3:
        # Grand Semicircular Floral Welcome Archway (open walkway, zero bottom ring!) & festive string lights!
        ay = -5.15
        for ax in (-2.35, 2.35):
            b.add_cylinder(0.24, 0.20, 2.75, segs=10, loc=(ax, ay, z0 + 1.37), swatch=th["frame"])
            b.add_cylinder(0.32, 0.30, 0.34, segs=10, loc=(ax, ay, z0 + 0.17), swatch="stone_light")
            b.add_flower_tuft((ax, ay, z0 + 0.38), scale=1.05, flower_sw=th["arch"], leaf_sw="clover_green")
        # True upper-semicircle floral arch (12 smooth arched segments from 0 to 180 deg)
        arch_segs = 12
        arch_z0 = z0 + 2.68
        prev_pt = (2.35, ay, arch_z0)
        for s_i in range(1, arch_segs + 1):
            a = math.radians(180.0 * s_i / arch_segs)
            cur_pt = (math.cos(a) * 2.35, ay, arch_z0 + math.sin(a) * 1.55)
            b.add_capsule(prev_pt, cur_pt, 0.21, 0.21, segs=8, swatch=th["arch"])
            prev_pt = cur_pt
        # Golden star emblem at arch crown + glowing fairy bulbs along upper arch
        b.add_sphere(0.30, loc=(0, ay - 0.12, arch_z0 + 1.65), u_segs=10, v_segs=8, swatch=th["accent"])
        b.add_sphere(0.18, loc=(0, ay - 0.28, arch_z0 + 1.65), u_segs=8, v_segs=6, swatch="fairy_glow", mat_index=2)
        for i in range(7):
            a = math.radians(18.0 + i * 24.0)
            b.add_sphere(0.11, loc=(math.cos(a) * 2.35, ay - 0.16, arch_z0 + math.sin(a) * 1.55),
                         u_segs=8, v_segs=6, swatch="fairy_glow" if i % 2 == 0 else "window_glow",
                         mat_index=2 if i % 2 == 0 else 1)
        # Draped festival lights connecting Bell Tower to Welcome Arch & left plaza!
        b.add_festoon_lights((tx - 1.15, ty - 1.15, z0 + 3.45), (2.35, ay, z0 + 2.72), count=7, sag=0.45)
        b.add_festoon_lights((-5.25, -2.55, z0 + 2.65), (-2.35, ay, z0 + 2.72), count=6, sag=0.38)
        b.add_cylinder(0.10, 0.12, 2.65, segs=8, loc=(-5.25, -2.55, z0 + 1.32), swatch="iron_dark")
        b.add_lantern_orb((-5.25, -2.55, z0 + 2.75), radius=0.18, glow_mat=2)

    if lv >= 4:
        # Lv4 Grand Illumination Edition: Twin Fireworks Mortar Pedestals & extra blooming trees!
        for fx in (-4.85, 4.85):
            b.add_cylinder(0.58, 0.48, 0.85, segs=12, loc=(fx, -4.45, z0 + 0.42), bevel_caps=0.05, swatch=th["accent"])
            b.add_sphere(0.28, loc=(fx, -4.45, z0 + 1.05), u_segs=10, v_segs=8, swatch="fairy_glow", mat_index=2)
        b.add_garden_tree((-5.55, 3.85, z0), trunk_h=1.85, canopy_r=1.05, leaf_sw="sakura_pink", leaf_sw2="sakura_deep")

    return b.build_object(ground_to_zero=False)


def build_wheel_rotor(lv, th):
    """Builds WheelRotor mesh centered at its OWN local origin (0,0,0) = Hub (HUB_X, HUB_Y, HUB_Z)."""
    b = Pack3Builder("WheelRotor")
    R = WHEEL_R

    # Twin concentric outer structural rims + inner spoke ring (Wheel in X-Z plane!)
    for ry in (-0.68, 0.68):
        b.add_torus(R, 0.14, major_segs=36, minor_segs=8, loc=(0, ry, 0), rot_deg=(90, 0, 0), swatch=th["rim"])
        b.add_torus(R * 0.72, 0.085, major_segs=32, minor_segs=6, loc=(0, ry, 0), rot_deg=(90, 0, 0), swatch=th["frame"])

    # 12 radial spokes + cross-bars + glowing festival lights (Stage 3/4!)
    for i in range(12):
        ang = 2.0 * math.pi * i / 12.0
        px, pz = math.cos(ang) * R, math.sin(ang) * R
        for ry in (-0.68, 0.68):
            b.add_capsule((0, ry, 0), (px, ry, pz), 0.055, 0.048, segs=6, swatch=th["frame"])
        # Horizontal gondola hanger axle connecting front & back rims
        b.add_capsule((px, -0.68, pz), (px, 0.68, pz), 0.062, 0.062, segs=6, swatch=th["accent"])

        if lv >= 3:
            # Glowing festoon rim bulbs & mid-spoke fairy orbs!
            m_idx = 2 if (i % 2 == 0) else 1
            sw = "fairy_glow" if m_idx == 2 else "window_glow"
            b.add_sphere(0.16, loc=(px, -0.82, pz), u_segs=8, v_segs=6, swatch=sw, mat_index=m_idx)
            b.add_sphere(0.14, loc=(px,  0.82, pz), u_segs=8, v_segs=6, swatch=sw, mat_index=m_idx)
            # Mid-rim light between spokes
            ang_mid = ang + math.pi / 12.0
            mx, mz = math.cos(ang_mid) * R, math.sin(ang_mid) * R
            b.add_sphere(0.13, loc=(mx, -0.80, mz), u_segs=8, v_segs=6,
                         swatch="window_glow" if m_idx == 2 else "fairy_glow",
                         mat_index=1 if m_idx == 2 else 2)
            # Inner ring star sparkles
            ix, iz = math.cos(ang) * R * 0.72, math.sin(ang) * R * 0.72
            b.add_sphere(0.11, loc=(ix, -0.78, iz), u_segs=8, v_segs=6, swatch="window_glow", mat_index=1)

    # Ornate Center Hub Star Medallion facing front (-Y) and back (+Y)
    b.add_cylinder(0.95, 0.95, 1.55, segs=18, loc=(0, 0, 0), rot_deg=(90, 0, 0), bevel_caps=0.08, swatch=th["accent"])
    if lv >= 3:
        for sy in (-0.82, 0.82):
            b.add_sphere((0.68, 0.22, 0.68), loc=(0, sy, 0), u_segs=14, v_segs=8, swatch="fairy_glow", mat_index=2)
            for k in range(6):
                a = 2.0 * math.pi * k / 6.0
                b.add_sphere((0.26, 0.14, 0.26), loc=(math.cos(a) * 0.68, sy, math.sin(a) * 0.68),
                             u_segs=8, v_segs=6, swatch="window_glow", mat_index=1)

    obj = b.build_object(ground_to_zero=False)
    obj.location = (HUB_X, HUB_Y, HUB_Z)
    return obj


def build_gondola(index, body_sw, accent_sw):
    """Single pastel candy gondola pivoted at its TOP HANGER HINGE (0,0,0) so it hangs downward & counter-rotates cleanly!"""
    b = Pack3Builder(f"Gondola_{index:02d}")
    # Hanger arm hanging down from hinge (0,0,0) to cabin roof (z = -0.35)
    b.add_capsule((0, 0, 0), (0, 0, -0.36), 0.048, 0.048, segs=6, swatch="iron_dark")
    # Cute scalloped candy cap roof
    b.add_sphere((0.62, 0.56, 0.26), loc=(0, 0, -0.44), u_segs=14, v_segs=8, swatch="white_clean")
    b.add_sphere(0.10, loc=(0, 0, -0.22), u_segs=8, v_segs=6, swatch=accent_sw)
    # Glowing panoramic cabin glass middle section
    b.add_cylinder(0.52, 0.56, 0.52, segs=14, loc=(0, 0, -0.76), bevel_caps=0.04, swatch="window_glow", mat_index=1)
    # 4 corner mullions around cabin glass
    for a_deg in (45, 135, 225, 315):
        rad = math.radians(a_deg)
        b.add_capsule((math.cos(rad) * 0.54, math.sin(rad) * 0.54, -0.50),
                      (math.cos(rad) * 0.56, math.sin(rad) * 0.56, -1.02), 0.032, 0.032, segs=6, swatch="white_clean")
    # Plump rounded pastel candy gondola basket below
    b.add_sphere((0.60, 0.54, 0.44), loc=(0, 0, -1.16), u_segs=14, v_segs=10, swatch=body_sw)
    b.add_torus(0.58, 0.048, major_segs=16, minor_segs=6, loc=(0, 0, -0.98), swatch=accent_sw)
    return b.build_object(ground_to_zero=False)


def build_ferris_wheel_variant(lv, var):
    stem = f"B_DreamFerrisWheel_Lv{lv}_{var}"
    th = THEMES[var]

    root = bpy.data.objects.new(stem, None)
    bpy.context.collection.objects.link(root)

    base = build_base_structure(lv, th)
    base.name = "BaseStructure"
    base.parent = root

    if lv >= 2:
        rotor = build_wheel_rotor(lv, th)
        rotor.name = "WheelRotor"
        rotor.parent = root
        rotor.location = (HUB_X, HUB_Y, HUB_Z)

        if lv >= 3:
            for i in range(12):
                ang = 2.0 * math.pi * i / 12.0
                g_sw = GONDOLA_COLORS[(i + ("ABCD".index(var) * 2)) % len(GONDOLA_COLORS)]
                gon = build_gondola(i, g_sw, th["accent"])
                gon.name = f"Gondola_{i:02d}"
                gon.parent = rotor
                gon.location = (math.cos(ang) * WHEEL_R, 0.0, math.sin(ang) * WHEEL_R)

    return root


def main():
    print(f"=== Art_Pack3 B_DreamFerrisWheel (8x8 Wonder, 3 Stages + Lv4 x A-D = 16 FBXs, {VERSION}) ===")
    clear_scene()
    sync_pack3_palette_texture()

    preview_entries = []
    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            root = build_ferris_wheel_variant(lv, var)
            info = audit_hierarchy(root, max_width=15.96, max_depth=15.96)
            export_pack3_hierarchy_fbx(root, root.name, "Buildings")
            if var == "A":
                preview_entries.append((root, 26.0 if lv >= 2 else 22.0, 6.2 if lv >= 2 else 2.8))
            if var == "A":
                print(f"  {root.name}: size=({info['dx']:.2f},{info['dy']:.2f},{info['dz']:.2f})m tris={info['tris']}")

    save_pack3_blend("Pack3_B_DreamFerrisWheel.blend")
    render_pack3_4views(preview_entries, "Preview_B_DreamFerrisWheel_Stages_Day.png", cell=460, night_mode=False)
    render_pack3_4views([preview_entries[2], preview_entries[3]], "Preview_B_DreamFerrisWheel_Night.png", cell=480, night_mode=True)
    print("[Done] B_DreamFerrisWheel 16 hierarchical FBXs complete!")


if __name__ == "__main__":
    main()
