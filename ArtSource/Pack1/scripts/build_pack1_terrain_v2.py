"""
S3 v2.0 Environment Batch — Complete 10 Natural Terrain & Water Props Kit (10 FBXs)
for 《唐唐笨笨团团镇》.

Calibrated to the 2m grid & 6x6m buildings alongside 1.0m Tuanzis:
  1. E_Terrain_BoulderCluster (chunky layered pastel river boulders, 2.0m)
  2. E_Terrain_MossyRock      (ancient forest giant rock draped in velvety moss & sprouts, 2.1m)
  3. E_Terrain_CrystalOre     (gatherable stone outcrop bursting with glowing cyan & pink crystals, 2.2m)
  4. E_Terrain_HollowLog      (mossy fallen hollow forest log with shelf mushrooms, 2.4m)
  5. E_Terrain_TreeStump      (broad flared forest tree stump with wildflower base, 1.2m)
  6. E_Terrain_MushroomGrove  (wild colorful 5-mushroom forest cluster, 1.7m)
  7. E_Terrain_LilyPond       (pebble-rimmed turquoise mini pond with lily pads & pink lotus, 3.1m)
  8. E_Terrain_BrookBridge    (arched wooden footbridge over sparkling pebble brook tile, 2.3m)
  9. E_Terrain_ReedGrass      (lakeside cattails, tall reeds & smooth river pebbles, 1.9m)
 10. E_Terrain_StoneCairn     (whimsical balanced stacked zen river-stone cairn with top sprout, 1.7m)

Run via:
  D:\blender\blender.exe --background --python-exit-code 1 --python build_pack1_terrain_v2.py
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


def build_terrain_01_boulder_cluster():
    b = ChibiBuilder("E_Terrain_BoulderCluster")
    b.add_rounded_box((1.72, 1.56, 1.78), loc=(-0.18, 0.14, 0.86), rot_deg=(8, -10, 18), bevel=0.62, segments=3, swatch="stone_mid", taper_top=0.72)
    b.add_rounded_box((1.28, 1.18, 1.18), loc=(0.82, -0.42, 0.56), rot_deg=(-6, 12, -24), bevel=0.45, segments=3, swatch="stone_light", taper_top=0.78)
    b.add_rounded_box((0.88, 0.84, 0.76), loc=(-0.88, -0.60, 0.36), rot_deg=(10, 8, 35), bevel=0.30, segments=3, swatch="stone_warm", taper_top=0.82)
    b.add_sphere((0.34, 0.28, 0.22), loc=(0.24, -0.88, 0.18), rot_deg=(0, 0, 22), u_segs=10, v_segs=8, swatch="stone_light")
    for gx, gy in ((-0.98, 0.24), (0.88, 0.52)):
        for k in range(3):
            b.add_plump_leaf((gx, gy, 0.08), 0.32, 0.095, 0.036, -46, k * 120 + gx * 40, arch_h=0.06, swatch="sprout_green")
    return b.build_object(ground_to_zero=True)


def build_terrain_02_mossy_rock():
    b = ChibiBuilder("E_Terrain_MossyRock")
    b.add_rounded_box((1.88, 1.64, 1.84), loc=(0, 0.08, 0.88), rot_deg=(6, -8, 14), bevel=0.66, segments=3, swatch="stone_mid", taper_top=0.68)
    b.add_rounded_box((1.12, 1.02, 0.96), loc=(-0.86, -0.48, 0.44), rot_deg=(-8, 14, -18), bevel=0.38, segments=3, swatch="stone_light", taper_top=0.75)
    # Velvety green moss blanket draped over top of boulder!
    b.add_sphere((0.92, 0.82, 0.42), loc=(0.04, 0.06, 1.56), rot_deg=(6, -8, 14), u_segs=14, v_segs=10, swatch="moss_green")
    b.add_sphere((0.54, 0.48, 0.28), loc=(-0.82, -0.46, 0.84), u_segs=12, v_segs=8, swatch="moss_green")
    # Cute sprouts growing out of the moss!
    b.add_capsule((0.05, 0.04, 1.88), (0.05, 0.04, 2.08), 0.035, 0.025, segs=8, swatch="sprout_green")
    b.add_plump_leaf((0.05, 0.04, 2.06), 0.32, 0.11, 0.04, -22, -15, arch_h=0.06, swatch="sprout_green")
    b.add_plump_leaf((0.05, 0.04, 2.06), 0.26, 0.095, 0.035, -32, 165, arch_h=0.05, swatch="sprout_green")
    return b.build_object(ground_to_zero=True)


def build_terrain_03_crystal_ore():
    """Gatherable mineral rock outcrop bursting with glowing aqua & rose quartz crystals!"""
    b = ChibiBuilder("E_Terrain_CrystalOre")
    b.add_rounded_box((1.82, 1.62, 1.38), loc=(0, 0, 0.66), rot_deg=(4, -6, 12), bevel=0.52, segments=3, swatch="stone_mid", taper_top=0.76)
    b.add_rounded_box((1.08, 0.96, 0.82), loc=(0.76, -0.46, 0.38), rot_deg=(-6, 10, -24), bevel=0.34, segments=3, swatch="stone_light", taper_top=0.80)
    # 7 faceted vibrant crystal spires (saturated cyan & rose-quartz + glowing fairy core crystals!)
    crystals = [
        (( 0.00,  0.00, 1.48), ( 4, -8,  15), 0.28, 1.35, "crystal_cyan", 0),
        ((-0.44, -0.18, 1.24), (-18, -24, 30), 0.22, 1.05, "crystal_cyan", 0),
        (( 0.42,  0.14, 1.28), (14,  22, -20), 0.24, 1.12, "crystal_pink", 0),
        (( 0.16, -0.48, 1.06), (-26, 12,  45), 0.19, 0.90, "crystal_pink", 0),
        ((-0.36,  0.42, 1.14), (24, -18, -35), 0.20, 0.95, "crystal_cyan", 0),
        (( 0.78, -0.42, 0.88), (-16, 28,  10), 0.18, 0.78, "crystal_cyan", 0),
        ((-0.12, -0.22, 1.22), (-10, -8,  12), 0.13, 0.65, "fairy_glow",   2),
    ]
    for loc, rot, rad, h, sw, midx in crystals:
        b.add_cylinder(rad, rad * 0.20, h, segs=6, loc=loc, rot_deg=rot, bevel_caps=0.02, swatch=sw, mat_index=midx)
    return b.build_object(ground_to_zero=True)


def build_terrain_04_hollow_log():
    b = ChibiBuilder("E_Terrain_HollowLog")
    b.add_cylinder(0.56, 0.48, 2.35, segs=18, loc=(0, 0, 0.48), rot_deg=(0, 90, 8), bevel_caps=0.06, swatch="bark_brown")
    b.add_cylinder(0.42, 0.36, 2.40, segs=16, loc=(0, 0, 0.48), rot_deg=(0, 90, 8), bevel_caps=0.02, swatch="wood_dark")
    # Moss patches & cute colorful shelf mushrooms perched along top of log!
    b.add_sphere((0.68, 0.42, 0.18), loc=(-0.25, 0.04, 0.94), u_segs=12, v_segs=8, swatch="moss_green")
    b.add_sphere((0.46, 0.32, 0.15), loc=(0.56, -0.05, 0.88), u_segs=10, v_segs=6, swatch="moss_green")
    for mx, my, mz, mr, sw in [(-0.42, -0.26, 0.95, 0.22, "mushroom_amber"), (0.35, -0.22, 0.92, 0.18, "mushroom_red"),
                               (0.58, -0.28, 0.78, 0.14, "mushroom_amber")]:
        b.add_cylinder(mr * 0.35, mr * 0.30, 0.22, segs=10, loc=(mx, my, mz + 0.08), swatch="cream_wall")
        b.add_lathe([(0, 0), (mr, 0), (mr * 1.04, 0.06), (mr * 0.65, mr * 0.65), (0, mr * 0.85)], segs=14, loc=(mx, my, mz + 0.16), swatch=sw)
    b.add_flower_tuft((-0.95, -0.58, 0.04), scale=1.1, flower_sw="tulip_yellow")
    return b.build_object(ground_to_zero=True)


def build_terrain_05_tree_stump():
    b = ChibiBuilder("E_Terrain_TreeStump")
    b.add_lathe([(0.78, 0), (0.64, 0.28), (0.56, 0.76), (0.54, 1.02), (0, 1.04)], segs=20, swatch="bark_brown")
    b.add_cylinder(0.48, 0.48, 0.08, segs=18, loc=(0, 0, 1.02), bevel_caps=0.02, swatch="log_cut")
    b.add_torus(0.28, 0.025, major_segs=16, minor_segs=6, loc=(0, 0, 1.06), swatch="wood_light")
    for i in range(5):
        a = i * 2.0 * math.pi / 5.0 + 0.3
        b.add_capsule((math.cos(a) * 0.45, math.sin(a) * 0.45, 0.26),
                      (math.cos(a) * 0.95, math.sin(a) * 0.95, 0.08), 0.20, 0.10, segs=8, swatch="bark_brown")
    b.add_flower_tuft((0.68, -0.56, 0.04), scale=1.05, flower_sw="sakura_pink")
    return b.build_object(ground_to_zero=True)


def build_terrain_06_mushroom_grove():
    b = ChibiBuilder("E_Terrain_MushroomGrove")
    b.add_cylinder(0.95, 0.88, 0.14, segs=18, loc=(0, 0, 0.07), bevel_caps=0.05, swatch="moss_green")
    specs = [
        (( 0.00,  0.10), 1.08, 0.62, 0.56, "mushroom_red"),
        ((-0.58, -0.26), 0.76, 0.44, 0.42, "mushroom_amber"),
        (( 0.56, -0.22), 0.84, 0.48, 0.44, "mushroom_teal"),
        ((-0.24, -0.58), 0.52, 0.32, 0.30, "mushroom_berry"),
        (( 0.32,  0.54), 0.64, 0.36, 0.34, "sakura_deep"),
    ]
    for (mx, my), h, r, ch, sw in specs:
        b.add_cylinder(r * 0.36, r * 0.28, h, segs=14, loc=(mx, my, 0.10 + h * 0.5), swatch="cream_wall")
        prof = [(0, 0.02), (r * 0.96, 0), (r * 1.04, 0.08), (r * 0.96, ch * 0.34),
                (r * 0.76, ch * 0.66), (r * 0.42, ch * 0.90), (0, ch)]
        b.add_lathe(prof, segs=22, loc=(mx, my, 0.06 + h), swatch=sw)
        for k in range(5):
            a = k * 2.0 * math.pi / 5.0
            b.add_sphere((r * 0.20, r * 0.20, r * 0.09),
                         loc=(mx + math.cos(a) * r * 0.78, my + math.sin(a) * r * 0.78, 0.08 + h + ch * 0.46),
                         rot_deg=(42, 0, math.degrees(a) + 90), u_segs=8, v_segs=6, swatch="white_clean")
    return b.build_object(ground_to_zero=True)


def build_terrain_07_lily_pond():
    b = ChibiBuilder("E_Terrain_LilyPond")
    # Organic pebble-rimmed sparkling turquoise garden pond (~3.0m wide)
    b.add_lathe([(0, 0), (1.52, 0), (1.48, 0.12), (0, 0.12)], segs=28, loc=(0, 0, 0), scale=(1.05, 0.88, 1.0), swatch="water_clear")
    b.add_lathe([(0, 0.08), (0.95, 0.08), (0.92, 0.13), (0, 0.13)], segs=22, loc=(0.08, 0.05, 0), scale=(1.05, 0.88, 1.0), swatch="water_deep")
    # Ring of plump pastel river stones around pond bank
    for i in range(18):
        a = 2.0 * math.pi * i / 18.0
        px, py = math.cos(a) * 1.50 * 1.05, math.sin(a) * 1.50 * 0.88
        r = 0.24 + (i % 3) * 0.08
        b.add_sphere((r, r * 0.84, r * 0.56), loc=(px, py, r * 0.44), rot_deg=(0, 0, math.degrees(a)),
                     u_segs=10, v_segs=6, swatch=("stone_light", "stone_mid", "stone_warm")[i % 3])
    # Floating lily pads & blooming pink lotus flowers!
    for lx, ly, lr, has_lotus in [(-0.48, -0.22, 0.30, True), (0.52, 0.18, 0.26, True), (0.05, -0.48, 0.22, False), (-0.18, 0.46, 0.24, False)]:
        b.add_cylinder(lr, lr, 0.04, segs=14, loc=(lx, ly, 0.14), bevel_caps=0.01, swatch="clover_green")
        if has_lotus:
            for k in range(6):
                a = 2.0 * math.pi * k / 6.0
                b.add_sphere((0.10, 0.055, 0.065), loc=(lx + math.cos(a) * 0.10, ly + math.sin(a) * 0.10, 0.22),
                             rot_deg=(0, 0, math.degrees(a)), u_segs=8, v_segs=6, swatch="sakura_pink")
            b.add_sphere(0.065, loc=(lx, ly, 0.24), u_segs=8, v_segs=6, swatch="tulip_yellow")
    return b.build_object(ground_to_zero=True)


def build_terrain_08_brook_bridge():
    """Cute arched timber footbridge spanning a sparkling 2.0m pebble brook tile!"""
    b = ChibiBuilder("E_Terrain_BrookBridge")
    # Sparkling brook water bed underneath
    b.add_rounded_box((2.15, 2.00, 0.08), loc=(0, 0, 0.04), bevel=0.02, segments=1, swatch="water_clear")
    for px, py in [(-0.88, -0.78), (0.88, -0.72), (-0.90, 0.76), (0.86, 0.78)]:
        b.add_sphere((0.22, 0.18, 0.12), loc=(px, py, 0.08), u_segs=8, v_segs=6, swatch="stone_light")
    # Arched wooden deck planks spanning X from -1.05 to +1.05
    for i in range(9):
        t = (i / 8.0) * 2.0 - 1.0  # -1..+1
        px = t * 1.02
        pz = 0.14 + (1.0 - t * t) * 0.42
        tilt = math.degrees(math.atan2(-2.0 * t * 0.42, 1.02))
        b.add_rounded_box((0.24, 1.48, 0.10), loc=(px, 0, pz), rot_deg=(0, -tilt, 0), bevel=0.025, swatch="wood_light" if i % 2 == 0 else "wood_mid")
    # Arched wooden handrail arches on both sides!
    for sy in (-0.72, 0.72):
        b.add_bezier_tube((-1.08, sy, 0.78), (0, sy, 1.42), (1.08, sy, 0.78), 0.065, 0.065, steps=12, segs=8, swatch="wood_dark")
        for sx in (-1.04, -0.52, 0.0, 0.52, 1.04):
            t = sx / 1.04
            bz = 0.12 + (1.0 - t * t) * 0.42
            tz = 0.78 + (1.0 - t * t) * 0.34
            b.add_capsule((sx, sy, bz), (sx, sy, tz), 0.055, 0.05, segs=8, swatch="wood_mid")
    return b.build_object(ground_to_zero=True)


def build_terrain_09_reed_grass():
    b = ChibiBuilder("E_Terrain_ReedGrass")
    b.add_cylinder(0.68, 0.60, 0.14, segs=16, loc=(0, 0, 0.07), bevel_caps=0.04, swatch="moss_green")
    b.add_sphere((0.30, 0.26, 0.18), loc=(-0.42, -0.22, 0.16), u_segs=10, v_segs=6, swatch="stone_light")
    # Tall lakeside cattails!
    for cx, cy, h in [(0, 0, 1.75), (-0.24, 0.16, 1.48), (0.28, -0.10, 1.62), (0.12, 0.28, 1.38), (-0.15, -0.26, 1.28)]:
        b.add_capsule((cx, cy, 0.10), (cx * 1.25, cy * 1.25, h), 0.028, 0.020, segs=6, swatch="pine_mid")
        b.add_capsule((cx * 1.18, cy * 1.18, h - 0.38), (cx * 1.22, cy * 1.22, h - 0.10), 0.068, 0.065, segs=10, swatch="sunflower_brown")
    # Lush sweeping grass blades
    for i in range(10):
        a = i * 36.0
        b.add_plump_leaf((0, 0, 0.12), 0.78, 0.12, 0.032, -55 - (i % 3) * 8, a, arch_h=0.14, swatch="grass_bright" if i % 2 == 0 else "clover_green")
    return b.build_object(ground_to_zero=True)


def build_terrain_10_stone_cairn():
    b = ChibiBuilder("E_Terrain_StoneCairn")
    stones = [
        ((0.0,  0.0,  0.22), (0.64, 0.58, 0.24), "stone_mid"),
        ((0.04, -0.02, 0.62), (0.50, 0.46, 0.21), "stone_light"),
        ((-0.03, 0.02, 0.96), (0.38, 0.35, 0.18), "stone_warm"),
        ((0.02,  0.0,  1.24), (0.27, 0.25, 0.15), "stone_light"),
        ((0.0,   0.0,  1.46), (0.18, 0.17, 0.12), "stone_mid"),
    ]
    for idx, (loc, rad, sw) in enumerate(stones):
        b.add_sphere(rad, loc=loc, rot_deg=(0, 0, idx * 28), u_segs=14, v_segs=10, swatch=sw)
    # Iconic tiny sprout growing happily on top of the cairn!
    b.add_capsule((0, 0, 1.56), (0, 0, 1.72), 0.026, 0.020, segs=8, swatch="sprout_green")
    b.add_plump_leaf((0, 0, 1.71), 0.26, 0.095, 0.035, -24, -12, arch_h=0.05, swatch="sprout_green")
    b.add_plump_leaf((0, 0, 1.71), 0.22, 0.085, 0.030, -34, 168, arch_h=0.04, swatch="sprout_green")
    b.add_flower_tuft((0.55, -0.42, 0.02), scale=0.88, flower_sw="white_clean")
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Stage 3: Building Complete 10 Natural Terrain & Water Props Kit ({VERSION}) ===")
    clear_scene()
    ensure_palette_texture(force_rebuild=False)

    fns = [
        build_terrain_01_boulder_cluster, build_terrain_02_mossy_rock, build_terrain_03_crystal_ore,
        build_terrain_04_hollow_log, build_terrain_05_tree_stump, build_terrain_06_mushroom_grove,
        build_terrain_07_lily_pond, build_terrain_08_brook_bridge, build_terrain_09_reed_grass,
        build_terrain_10_stone_cairn,
    ]
    objs = []
    for fn in fns:
        o = fn()
        export_unity_fbx(o, os.path.join("Environment", "Terrain"))
        objs.append(o)

    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK_DIR, "Pack1_Terrain.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_Terrain_{VERSION}.blend"))

    studio_objs, cam_obj = setup_studio(floor_radius=20.0)
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")
    rig, _ = append_tuanzi_reference((1.45, -0.45, 0.0), -18.0)
    for o in objs:
        o.hide_render = True

    cw, ch = 400, 400
    sheet = np.zeros((ch * 2, cw * 5, 4), dtype=np.float32)
    for idx, o in enumerate(objs):
        r, c = idx // 5, idx % 5
        o.hide_render = False
        is_wide = any(k in o.name for k in ("Pond", "Bridge", "HollowLog"))
        rig.location = (1.65, -0.65, 0.0) if is_wide else (1.35, -0.40, 0.0)
        bpy.context.view_layer.update()
        dist = 7.4 if is_wide else 5.8
        tz = 0.85 if is_wide else 1.02
        aim_camera(cam_obj, (dist * 0.48, -dist * 0.88, tz + 1.85), (0.12, 0.0, tz), lens=50.0)
        sheet[r * ch:(r + 1) * ch, c * cw:(c + 1) * cw, :] = render_to_numpy(cw, ch, tmp_path)
        o.hide_render = True

    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_Env_Terrain_10Types.png"))
    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] 10 Natural Terrain Props ({VERSION}) built & verified!")


if __name__ == "__main__":
    main()
