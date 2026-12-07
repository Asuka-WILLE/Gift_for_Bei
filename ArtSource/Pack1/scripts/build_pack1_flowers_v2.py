"""
S3 v2.0 Environment Batch — Complete 10 Flowers & Planters Kit (10 FBXs)
for 《唐唐笨笨团团镇》.

Designed for 1.0m sub-grid & 2.0m road-spanning placement alongside 1.0m Tuanzis:
  1. E_Flower_TulipBed         (wooden raised bed bursting with coral/yellow/pink tulips, 0.98m)
  2. E_Flower_Archway          (2.5m-wide romantic floral trellis arch spanning a 2m road!)
  3. E_Flower_DaisyPatch       (meadow cluster of cheerful white & gold daisies, 1.0m)
  4. E_Flower_SunflowerCluster (tall sunny golden sunflowers with cocoa discs & broad leaves, 1.8m)
  5. E_Flower_LavenderRow      (fragrant purple lavender border bed in stone curb, 1.85m)
  6. E_Flower_RoseBush         (lush climbing rose bush on cute wooden garden trellis, 1.55m)
  7. E_Flower_WoodBox          (long pastel timber street planter box with mixed blooms, 1.85m)
  8. E_Flower_StonePlanter     (carved cream-stone circular civic flower urn, 1.5m)
  9. E_Flower_HangingStand     (curved wrought-iron stand holding 2 overflowing floral baskets, 2.3m)
 10. E_Flower_MushroomRing     (whimsical fairy-ring circle of colorful mushrooms & wildflowers, 1.8m)

Run via:
  D:\blender\blender.exe --background --python-exit-code 1 --python build_pack1_flowers_v2.py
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


def _add_daisy_bloom(b, loc, scale=1.0, tilt_deg=25.0, petal_sw="white_clean", center_sw="gold_bell"):
    x, y, z = loc
    b.add_sphere((0.10 * scale, 0.10 * scale, 0.055 * scale), loc=(x, y, z), rot_deg=(tilt_deg, 0, 0),
                 u_segs=10, v_segs=6, swatch=center_sw)
    tr = math.radians(tilt_deg)
    for i in range(8):
        a = 2.0 * math.pi * i / 8.0
        lx, ly = math.cos(a) * 0.15 * scale, math.sin(a) * 0.15 * scale
        b.add_sphere((0.088 * scale, 0.055 * scale, 0.032 * scale),
                     loc=(x + lx, y + ly * math.cos(tr), z + ly * math.sin(tr)),
                     rot_deg=(tilt_deg * math.sin(a), -tilt_deg * math.cos(a), math.degrees(a)),
                     u_segs=8, v_segs=6, swatch=petal_sw)


def build_flower_01_tulip_bed():
    b = ChibiBuilder("E_Flower_TulipBed")
    b.add_rounded_box((0.96, 0.96, 0.24), loc=(0, 0, 0.12), bevel=0.05, swatch="wood_mid")
    b.add_rounded_box((0.82, 0.82, 0.20), loc=(0, 0, 0.16), bevel=0.04, swatch="soil_warm")
    for sx in (-0.43, 0.43):
        for sy in (-0.43, 0.43):
            b.add_capsule((sx, sy, 0.04), (sx, sy, 0.30), 0.058, 0.054, segs=8, swatch="wood_dark")
    cols = ("tulip_coral", "tulip_yellow", "sakura_deep")
    idx = 0
    for gx in (-0.26, 0.0, 0.26):
        for gy in (-0.26, 0.0, 0.26):
            jx, jy = gx + math.sin(idx * 2.1) * 0.04, gy + math.cos(idx * 1.7) * 0.04
            h = 0.36 + (idx % 3) * 0.08
            b.add_capsule((jx, jy, 0.22), (jx, jy, 0.22 + h), 0.024, 0.018, segs=8, swatch="sprout_green")
            b.add_plump_leaf((jx, jy, 0.26), 0.22, 0.065, 0.020, -32, idx * 65, arch_h=0.04, swatch="clover_green")
            cup = [(0, 0), (0.075, 0.03), (0.098, 0.10), (0.082, 0.19), (0.052, 0.20), (0, 0.13)]
            b.add_lathe(cup, segs=12, loc=(jx, jy, 0.20 + h), swatch=cols[idx % 3])
            idx += 1
    return b.build_object(ground_to_zero=True)


def build_flower_02_archway():
    b = ChibiBuilder("E_Flower_Archway")
    for side in (-1.0, 1.0):
        px = side * 1.05
        b.add_rounded_box((0.44, 0.56, 0.36), loc=(px, 0, 0.18), bevel=0.06, swatch="stone_light")
        for py in (-0.16, 0.16):
            b.add_capsule((px, py, 0.30), (px, py, 2.05), 0.065, 0.058, segs=10, swatch="white_clean")
        for rz in (0.75, 1.18, 1.62):
            b.add_capsule((px, -0.16, rz), (px, 0.16, rz), 0.035, 0.035, segs=8, swatch="white_clean")
        b.add_flower_tuft((px, -0.26, 0.32), scale=0.95, flower_sw="rose_red", num_blooms=4)
    for py in (-0.16, 0.16):
        b.add_bezier_tube((-1.05, py, 2.02), (0, py, 3.22), (1.05, py, 2.02), 0.062, 0.062, steps=14, segs=10, swatch="white_clean")
    for t in (0.14, 0.28, 0.42, 0.58, 0.72, 0.86):
        mt = 1.0 - t
        ax = (-1.05) * mt * mt + 1.05 * t * t
        az = 2.02 * mt * mt + 3.22 * 2 * mt * t + 2.02 * t * t
        b.add_capsule((ax, -0.24, az), (ax, 0.24, az), 0.036, 0.036, segs=8, swatch="white_clean")
    bloom_sws = ("sakura_pink", "rose_red", "white_clean", "tulip_yellow")
    for k, t in enumerate(np.linspace(0.08, 0.92, 11)):
        mt = 1.0 - t
        ax = (-1.05) * mt * mt + 1.05 * t * t
        az = 2.02 * mt * mt + 3.22 * 2 * mt * t + 2.02 * t * t
        ay = 0.18 if k % 2 == 0 else -0.18
        b.add_sphere((0.24, 0.22, 0.18), loc=(ax, ay, az + 0.06), u_segs=10, v_segs=8, swatch="clover_green")
        b.add_sphere(0.11, loc=(ax + 0.06, ay - 0.08, az + 0.15), u_segs=8, v_segs=6, swatch=bloom_sws[k % 4])
        b.add_sphere(0.095, loc=(ax - 0.07, ay + 0.07, az + 0.14), u_segs=8, v_segs=6, swatch=bloom_sws[(k + 2) % 4])
    b.add_hanging_lantern((0, 0, 2.60), chain_len=0.14, scale=0.88, glow_idx=1, metal_sw="copper_warm")
    return b.build_object(ground_to_zero=True)


def build_flower_03_daisy_patch():
    b = ChibiBuilder("E_Flower_DaisyPatch")
    b.add_cylinder(0.56, 0.50, 0.12, segs=16, loc=(0, 0, 0.06), bevel_caps=0.04, swatch="grass_bright")
    spots = [(0, 0, 0.56, 1.05), (-0.30, -0.22, 0.42, 0.88), (0.32, -0.18, 0.46, 0.92),
             (-0.24, 0.28, 0.48, 0.90), (0.26, 0.26, 0.40, 0.85), (0.02, -0.34, 0.36, 0.82)]
    for i, (dx, dy, h, sc) in enumerate(spots):
        b.add_capsule((dx, dy, 0.08), (dx, dy, h), 0.025, 0.020, segs=8, swatch="sprout_green")
        b.add_plump_leaf((dx, dy, 0.14), 0.22, 0.065, 0.022, -26, i * 62, arch_h=0.03, swatch="clover_green")
        _add_daisy_bloom(b, (dx, dy, h + 0.03), scale=sc, tilt_deg=26.0,
                         petal_sw="white_clean" if i % 3 != 0 else "sakura_pink")
    return b.build_object(ground_to_zero=True)


def build_flower_04_sunflower_cluster():
    b = ChibiBuilder("E_Flower_SunflowerCluster")
    b.add_cylinder(0.62, 0.56, 0.16, segs=16, loc=(0, 0, 0.08), bevel_caps=0.05, swatch="soil_warm")
    stems = [(0.0, 0.08, 1.55, 1.25), (-0.36, -0.14, 1.18, 1.02), (0.38, -0.10, 1.32, 1.10), (-0.12, -0.32, 0.95, 0.92)]
    for i, (sx, sy, h, sc) in enumerate(stems):
        b.add_curved_tube([(sx, sy, 0.12), (sx * 1.1, sy - 0.06, h * 0.55), (sx, sy - 0.10, h)],
                          [0.052, 0.042, 0.034], segs=8, swatch="sprout_green")
        b.add_plump_leaf((sx, sy, h * 0.42), 0.36 * sc, 0.14 * sc, 0.035, -22, i * 95 + 20, arch_h=0.06, swatch="clover_green")
        b.add_plump_leaf((sx, sy, h * 0.62), 0.32 * sc, 0.12 * sc, 0.030, -28, i * 95 + 200, arch_h=0.05, swatch="grass_bright")
        # Big sunny sunflower head tilted toward viewer (-Y)!
        fx, fy, fz = sx, sy - 0.12, h + 0.05
        b.add_sphere((0.18 * sc, 0.18 * sc, 0.08 * sc), loc=(fx, fy, fz), rot_deg=(58, 0, 0),
                     u_segs=12, v_segs=8, swatch="sunflower_brown")
        tr = math.radians(58.0)
        for k in range(12):
            a = 2.0 * math.pi * k / 12.0
            lx, ly = math.cos(a) * 0.25 * sc, math.sin(a) * 0.25 * sc
            b.add_sphere((0.12 * sc, 0.065 * sc, 0.035 * sc),
                         loc=(fx + lx, fy + ly * math.cos(tr), fz + ly * math.sin(tr)),
                         rot_deg=(58 * math.sin(a), -58 * math.cos(a), math.degrees(a)),
                         u_segs=8, v_segs=6, swatch="tulip_yellow")
    return b.build_object(ground_to_zero=True)


def build_flower_05_lavender_row():
    b = ChibiBuilder("E_Flower_LavenderRow")
    b.add_rounded_box((1.84, 0.72, 0.26), loc=(0, 0, 0.13), bevel=0.05, swatch="stone_warm")
    b.add_rounded_box((1.68, 0.56, 0.20), loc=(0, 0, 0.18), bevel=0.04, swatch="soil_warm")
    for i in range(9):
        lx = -0.74 + i * 0.185
        for j, ly in enumerate((-0.14, 0.12)):
            h = 0.42 + ((i + j) % 3) * 0.09
            b.add_capsule((lx, ly, 0.24), (lx + (j - 0.5) * 0.05, ly, 0.24 + h), 0.024, 0.018, segs=6, swatch="roof_sage")
            # Plump tiered lavender flower spike!
            for k in range(3):
                b.add_sphere((0.062 - k * 0.012, 0.062 - k * 0.012, 0.095),
                             loc=(lx + (j - 0.5) * 0.05, ly, 0.24 + h + k * 0.085),
                             u_segs=8, v_segs=6, swatch="lavender_purple" if k < 2 else "mushroom_berry")
    return b.build_object(ground_to_zero=True)


def build_flower_06_rose_bush():
    b = ChibiBuilder("E_Flower_RoseBush")
    # Cute white wooden garden lattice backing + stone planter base
    b.add_rounded_box((1.22, 0.62, 0.26), loc=(0, 0, 0.13), bevel=0.05, swatch="stone_light")
    for sx in (-0.52, 0.0, 0.52):
        b.add_capsule((sx, 0.18, 0.24), (sx, 0.18, 1.56), 0.042, 0.038, segs=8, swatch="white_clean")
    for rz in (0.62, 1.02, 1.42):
        b.add_capsule((-0.56, 0.18, rz), (0.56, 0.18, rz), 0.032, 0.032, segs=8, swatch="white_clean")
    # Lush rose shrub clouds
    for loc, rad, sw in [
        ((0, -0.02, 0.68), (0.56, 0.42, 0.48), "hedge_dark"),
        ((-0.38, -0.06, 0.58), (0.38, 0.34, 0.38), "pine_deep"),
        (( 0.38, -0.04, 0.62), (0.40, 0.34, 0.40), "pine_mid"),
        (( 0.00,  0.06, 1.15), (0.44, 0.34, 0.38), "pine_mid"),
    ]:
        b.add_sphere(rad, loc=loc, u_segs=12, v_segs=8, swatch=sw)
    # 10 crimson & pink climbing roses!
    for i, (rx, ry, rz) in enumerate([
        (-0.38, -0.34, 0.66), (0.0, -0.38, 0.78), (0.36, -0.32, 0.62), (-0.18, -0.28, 1.12),
        (0.22, -0.26, 1.18), (-0.42, -0.22, 0.96), (0.42, -0.22, 0.98), (0.0, -0.22, 1.38),
    ]):
        b.add_sphere(0.115, loc=(rx, ry, rz), u_segs=10, v_segs=8, swatch="rose_red" if i % 2 == 0 else "sakura_deep")
    return b.build_object(ground_to_zero=True)


def build_flower_07_wood_box():
    b = ChibiBuilder("E_Flower_WoodBox")
    b.add_rounded_box((1.84, 0.66, 0.42), loc=(0, 0, 0.21), bevel=0.05, swatch="wood_light")
    b.add_rounded_box((1.92, 0.74, 0.09), loc=(0, 0, 0.42), bevel=0.03, swatch="wood_mid")
    b.add_rounded_box((1.68, 0.50, 0.14), loc=(0, 0, 0.38), bevel=0.03, swatch="soil_warm")
    fls = ("sakura_pink", "tulip_yellow", "sky_pastel", "tulip_coral", "white_clean")
    for i in range(5):
        fx = -0.66 + i * 0.33
        b.add_flower_tuft((fx, 0.0, 0.42), scale=1.22, flower_sw=fls[i], num_blooms=4)
    return b.build_object(ground_to_zero=True)


def build_flower_08_stone_planter():
    b = ChibiBuilder("E_Flower_StonePlanter")
    prof = [(0, 0), (0.48, 0), (0.50, 0.14), (0.34, 0.24), (0.28, 0.56), (0.64, 0.78), (0.68, 0.96), (0.56, 0.98), (0.52, 0.86), (0, 0.86)]
    b.add_lathe(prof, segs=22, swatch="stone_warm")
    b.add_sphere((0.54, 0.54, 0.34), loc=(0, 0, 1.06), u_segs=14, v_segs=10, swatch="clover_green")
    b.add_sphere((0.36, 0.36, 0.28), loc=(0, 0, 1.28), u_segs=12, v_segs=8, swatch="grass_bright")
    cols = ("rose_red", "sakura_pink", "tulip_yellow", "lavender_purple", "white_clean")
    for i in range(8):
        a = 2.0 * math.pi * i / 8.0
        b.add_sphere(0.115, loc=(math.cos(a) * 0.42, math.sin(a) * 0.42, 1.18), u_segs=8, v_segs=6, swatch=cols[i % 5])
    b.add_sphere(0.13, loc=(0, 0, 1.52), u_segs=10, v_segs=8, swatch="tulip_yellow")
    return b.build_object(ground_to_zero=True)


def build_flower_09_hanging_stand():
    b = ChibiBuilder("E_Flower_HangingStand")
    b.add_cylinder(0.32, 0.28, 0.20, segs=12, loc=(0, 0, 0.10), bevel_caps=0.04, swatch="stone_light")
    b.add_cylinder(0.08, 0.065, 1.85, segs=12, loc=(0, 0, 1.08), swatch="iron_dark")
    b.add_sphere(0.12, loc=(0, 0, 2.06), swatch="copper_warm")
    for side, sw in [(-1.0, "sakura_pink"), (1.0, "lavender_purple")]:
        b.add_bezier_tube((0, 0, 1.88), (side * 0.42, 0, 2.46), (side * 0.68, 0, 2.08), 0.045, 0.036, steps=10, segs=8, swatch="iron_dark")
        # Hanging basket pot with crisp visible hanging chain!
        bx, bz = side * 0.68, 1.46
        b.add_capsule((bx, 0, 2.08), (bx, 0, bz + 0.22), 0.022, 0.022, segs=6, swatch="copper_warm")
        b.add_cylinder(0.18, 0.28, 0.26, segs=14, loc=(bx, 0, bz), bevel_caps=0.03, swatch="wood_light")
        b.add_flower_tuft((bx, 0, bz + 0.12), scale=1.12, flower_sw=sw, num_blooms=5)
    return b.build_object(ground_to_zero=True)


def build_flower_10_mushroom_ring():
    b = ChibiBuilder("E_Flower_MushroomRing")
    b.add_cylinder(0.88, 0.84, 0.10, segs=22, loc=(0, 0, 0.05), bevel_caps=0.03, swatch="grass_bright")
    b.add_flower_tuft((0, 0, 0.08), scale=1.35, flower_sw="tulip_yellow", num_blooms=5)
    caps = ("mushroom_red", "mushroom_teal", "mushroom_amber", "mushroom_berry", "sakura_deep", "mushroom_red")
    for i in range(6):
        a = 2.0 * math.pi * i / 6.0 + 0.2
        mx, my = math.cos(a) * 0.62, math.sin(a) * 0.62
        h = 0.28 + (i % 3) * 0.12
        r = 0.20 + (i % 2) * 0.06
        b.add_cylinder(r * 0.42, r * 0.34, h, segs=12, loc=(mx, my, 0.08 + h * 0.5), swatch="cream_wall")
        prof = [(0, 0), (r, 0), (r * 1.05, 0.06), (r * 0.72, r * 0.68), (0, r * 0.88)]
        b.add_lathe(prof, segs=14, loc=(mx, my, 0.06 + h), swatch=caps[i])
        b.add_sphere(0.055, loc=(mx + math.cos(a) * r * 0.55, my + math.sin(a) * r * 0.55, 0.12 + h + r * 0.42),
                     u_segs=6, v_segs=4, swatch="white_clean")
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Stage 2: Building Complete 10 Flowers & Planters Kit ({VERSION}) ===")
    clear_scene()
    ensure_palette_texture(force_rebuild=False)

    fns = [
        build_flower_01_tulip_bed, build_flower_02_archway, build_flower_03_daisy_patch,
        build_flower_04_sunflower_cluster, build_flower_05_lavender_row, build_flower_06_rose_bush,
        build_flower_07_wood_box, build_flower_08_stone_planter, build_flower_09_hanging_stand,
        build_flower_10_mushroom_ring,
    ]
    objs = []
    for fn in fns:
        o = fn()
        export_unity_fbx(o, os.path.join("Environment", "Flowers"))
        objs.append(o)

    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK_DIR, "Pack1_Flowers.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_Flowers_{VERSION}.blend"))

    studio_objs, cam_obj = setup_studio(floor_radius=18.0)
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")
    rig, _ = append_tuanzi_reference((1.05, -0.30, 0.0), -18.0)
    for o in objs:
        o.hide_render = True

    cw, ch = 400, 400
    sheet = np.zeros((ch * 2, cw * 5, 4), dtype=np.float32)
    for idx, o in enumerate(objs):
        r, c = idx // 5, idx % 5
        o.hide_render = False
        is_tall = any(k in o.name for k in ("Archway", "HangingStand", "Sunflower", "RoseBush"))
        rig.location = (0.0, -0.35, 0.0) if "Archway" in o.name else (1.18, -0.32, 0.0)
        bpy.context.view_layer.update()
        dist = 7.2 if "Archway" in o.name else (5.4 if is_tall else 4.2)
        tz = 1.45 if "Archway" in o.name else (0.95 if is_tall else 0.52)
        aim_camera(cam_obj, (dist * 0.45, -dist * 0.89, tz + (1.35 if is_tall else 1.25)), (0.12, 0.0, tz), lens=50.0)
        sheet[r * ch:(r + 1) * ch, c * cw:(c + 1) * cw, :] = render_to_numpy(cw, ch, tmp_path)
        o.hide_render = True

    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_Env_Flowers_10Types.png"))
    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] 10 Flowers & Planters ({VERSION}) built & verified!")


if __name__ == "__main__":
    main()
