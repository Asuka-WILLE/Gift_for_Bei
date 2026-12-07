"""
S3 v2.0 Environment Batch — Complete 10 Greenery (Trees & Bushes) Kit (10 FBXs)
for 《唐唐笨笨团团镇》.

Calibrated to the 6x6m/8x8m v2.0 buildings & 1.0m Tuanzi:
  1. E_Tree_PineTall      (4-tier sculpted scalloped chibi pine, 5.5m)
  2. E_Tree_SakuraBloom   (dreamy pink sakura blossom cloud tree, 5.2m)
  3. E_Tree_RoundOak      (chubby lush emerald oak cloud tree, 5.1m)
  4. E_Tree_AutumnMaple   (vibrant golden-orange & crimson autumn maple tree, 5.3m)
  5. E_Tree_AppleFruit    (cheerful orchard tree dotted with shiny red apples, 4.9m)
  6. E_Tree_CypressSlim   (tall slender storybook cypress spire, 5.8m)
  7. E_Tree_WeepingWillow (graceful arching willow with draping mint frond curtains, 5.3m)
  8. E_Bush_TrimmedHedge  (tidy 2.0m modular manicured garden hedge block, 1.95 x 0.90 x 1.15m)
  9. E_Bush_BerryShrub    (plump layered forest shrub dotted with bright pink/red berries, 1.4m)
 10. E_Bush_FernClover    (lush giant fairy fern & lucky four-leaf clover ground clump, 1.1m)

Run via:
  D:\blender\blender.exe --background --python-exit-code 1 --python build_pack1_greenery_v2.py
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


def _add_flared_roots(b, r_base=0.30, reach=0.68, count=4, swatch="bark_brown"):
    for i in range(count):
        a = i * 2.0 * math.pi / count + 0.3
        b.add_capsule((math.cos(a) * r_base, math.sin(a) * r_base, 0.22),
                      (math.cos(a) * reach, math.sin(a) * reach, 0.06), 0.16, 0.08, segs=8, swatch=swatch)


def build_greenery_01_pine_tall():
    b = ChibiBuilder("E_Tree_PineTall")
    b.add_lathe([(0.58, 0), (0.42, 0.28), (0.32, 0.95), (0.25, 1.80), (0, 2.05)], segs=18, swatch="bark_brown")
    _add_flared_roots(b)
    for z0, rad, h, sw, lobes in [
        (1.30, 1.92, 1.48, "pine_deep", 9),
        (2.38, 1.56, 1.32, "pine_mid",  8),
        (3.36, 1.18, 1.18, "pine_mid",  7),
        (4.22, 0.78, 1.04, "pine_tip",  6),
    ]:
        prof = [(0, z0 + 0.06 * h, 0), (rad * 0.88, z0, 0.09), (rad * 1.02, z0 + 0.18 * h, 0.11),
                (rad * 0.84, z0 + 0.46 * h, 0.07), (rad * 0.50, z0 + 0.76 * h, 0.03),
                (rad * 0.18, z0 + 0.94 * h, 0), (0, z0 + h, 0)]
        b.add_scalloped_lathe(prof, lobes=lobes, segs_per_lobe=5, phase_rad=z0 * 0.45, swatch=sw)
    b.add_sphere(0.22, loc=(0, 0, 5.32), u_segs=12, v_segs=8, swatch="sprout_green")
    return b.build_object(ground_to_zero=True)


def build_greenery_02_sakura_bloom():
    b = ChibiBuilder("E_Tree_SakuraBloom")
    b.add_curved_tube([(0, 0, 0), (0.14, -0.06, 0.85), (0.22, -0.04, 1.75), (0.08, 0.04, 2.55)],
                      [0.46, 0.34, 0.28, 0.24], segs=14, swatch="bark_brown")
    b.add_curved_tube([(0.14, -0.04, 1.95), (-0.52, -0.22, 2.55), (-0.92, -0.30, 3.05)], [0.20, 0.15, 0.10], segs=10, swatch="bark_brown")
    b.add_curved_tube([(0.16, 0.02, 2.05), (0.78, 0.18, 2.65), (1.12, 0.22, 3.10)], [0.20, 0.15, 0.10], segs=10, swatch="bark_brown")
    _add_flared_roots(b, reach=0.64)
    for loc, rad, sw in [
        (( 0.05,  0.00, 3.85), (1.42, 1.32, 1.05), "sakura_pink"),
        ((-1.05, -0.35, 3.25), (1.02, 0.96, 0.82), "sakura_deep"),
        (( 1.12,  0.22, 3.35), (1.05, 0.98, 0.84), "sakura_pink"),
        (( 0.02, -0.82, 3.30), (0.98, 0.92, 0.78), "sakura_pink"),
        ((-0.25,  0.86, 3.45), (0.96, 0.92, 0.80), "sakura_deep"),
        (( 0.35, -0.15, 4.52), (0.86, 0.82, 0.65), "sakura_pink"),
        ((-0.55,  0.18, 4.30), (0.78, 0.74, 0.60), "sakura_deep"),
    ]:
        b.add_sphere(rad, loc=loc, u_segs=16, v_segs=12, swatch=sw)
    for px, py in ((-0.75, -0.58), (0.82, -0.45), (0.35, 0.78), (-0.52, 0.62)):
        b.add_sphere((0.12, 0.09, 0.025), loc=(px, py, 0.025), rot_deg=(0, 0, px * 90), u_segs=8, v_segs=4, swatch="sakura_pink")
    return b.build_object(ground_to_zero=True)


def build_greenery_03_round_oak():
    b = ChibiBuilder("E_Tree_RoundOak")
    b.add_lathe([(0.62, 0), (0.45, 0.35), (0.36, 1.15), (0.32, 2.25), (0, 2.55)], segs=18, swatch="bark_brown")
    _add_flared_roots(b, reach=0.74, count=5)
    for loc, rad, sw in [
        (( 0.00,  0.00, 3.75), (1.58, 1.52, 1.25), "pine_mid"),
        ((-1.10, -0.42, 3.10), (1.05, 1.00, 0.88), "pine_deep"),
        (( 1.12, -0.25, 3.18), (1.08, 1.02, 0.90), "pine_mid"),
        (( 0.08, -1.02, 3.15), (1.02, 0.95, 0.84), "grass_bright"),
        ((-0.18,  1.05, 3.25), (1.05, 0.98, 0.88), "pine_deep"),
        (( 0.22, -0.10, 4.62), (0.98, 0.92, 0.72), "pine_tip"),
    ]:
        b.add_sphere(rad, loc=loc, u_segs=16, v_segs=12, swatch=sw)
    return b.build_object(ground_to_zero=True)


def build_greenery_04_autumn_maple():
    b = ChibiBuilder("E_Tree_AutumnMaple")
    b.add_curved_tube([(0, 0, 0), (-0.12, 0.04, 0.95), (-0.05, -0.06, 1.95), (0.04, 0.0, 2.75)],
                      [0.48, 0.35, 0.28, 0.22], segs=14, swatch="wood_dark")
    _add_flared_roots(b, reach=0.68, swatch="wood_dark")
    for loc, rad, sw in [
        (( 0.00,  0.00, 3.85), (1.48, 1.42, 1.15), "maple_orange"),
        ((-1.08, -0.35, 3.22), (1.02, 0.96, 0.82), "maple_red"),
        (( 1.06,  0.28, 3.30), (1.04, 0.98, 0.84), "maple_orange"),
        (( 0.05, -0.95, 3.28), (0.98, 0.92, 0.78), "maple_red"),
        ((-0.18,  0.96, 3.38), (0.98, 0.92, 0.80), "maple_orange"),
        (( 0.15, -0.10, 4.65), (0.88, 0.84, 0.68), "tulip_yellow"),
    ]:
        b.add_sphere(rad, loc=loc, u_segs=16, v_segs=12, swatch=sw)
    for px, py, sw in [(-0.82, -0.55, "maple_red"), (0.78, -0.48, "maple_orange"), (0.28, 0.82, "tulip_yellow")]:
        b.add_sphere((0.14, 0.10, 0.028), loc=(px, py, 0.028), rot_deg=(0, 0, px * 80), u_segs=8, v_segs=4, swatch=sw)
    return b.build_object(ground_to_zero=True)


def build_greenery_05_apple_fruit():
    b = ChibiBuilder("E_Tree_AppleFruit")
    b.add_lathe([(0.52, 0), (0.38, 0.32), (0.30, 1.05), (0.26, 2.05), (0, 2.35)], segs=16, swatch="bark_brown")
    _add_flared_roots(b, reach=0.62)
    for loc, rad, sw in [
        (( 0.00,  0.00, 3.55), (1.46, 1.42, 1.20), "grass_bright"),
        ((-0.96, -0.32, 2.98), (0.96, 0.92, 0.82), "clover_green"),
        (( 0.98,  0.22, 3.05), (0.98, 0.94, 0.84), "grass_bright"),
        (( 0.02, -0.88, 3.02), (0.92, 0.88, 0.78), "clover_green"),
        (( 0.12,  0.86, 3.12), (0.94, 0.90, 0.80), "pine_mid"),
    ]:
        b.add_sphere(rad, loc=loc, u_segs=16, v_segs=12, swatch=sw)
    # 12 juicy shiny red apples seated cleanly ON the outer canopy surface!
    apple_spots = [
        (-1.55, -0.58, 3.05), (-0.82, -1.42, 3.12), ( 0.08, -1.62, 3.02),
        ( 0.95, -1.28, 3.18), ( 1.62, -0.35, 3.10), ( 1.48,  0.65, 3.22),
        (-1.42,  0.55, 3.18), ( 0.22,  1.58, 3.15), (-0.52, -0.92, 4.05),
        ( 0.58, -0.85, 4.08), (-0.98,  0.15, 3.98), ( 0.85,  0.48, 4.02),
    ]
    for ax, ay, az in apple_spots:
        b.add_sphere(0.21, loc=(ax, ay, az), u_segs=10, v_segs=8, swatch="rose_red")
        b.add_plump_leaf((ax, ay, az + 0.18), 0.14, 0.055, 0.02, -18, ax * 90, arch_h=0.02, swatch="sprout_green")
    return b.build_object(ground_to_zero=True)


def build_greenery_06_cypress_slim():
    b = ChibiBuilder("E_Tree_CypressSlim")
    b.add_cylinder(0.32, 0.24, 1.15, segs=14, loc=(0, 0, 0.58), bevel_caps=0.04, swatch="bark_brown")
    prof = [
        (0.0,  0.95, 0.00),
        (0.72, 1.15, 0.07),
        (0.92, 1.85, 0.08),
        (0.86, 2.85, 0.07),
        (0.70, 3.95, 0.06),
        (0.44, 4.95, 0.04),
        (0.18, 5.55, 0.02),
        (0.0,  5.82, 0.00),
    ]
    b.add_scalloped_lathe(prof, lobes=7, segs_per_lobe=5, swatch="hedge_dark")
    b.add_sphere(0.16, loc=(0, 0, 5.82), u_segs=10, v_segs=8, swatch="pine_tip")
    return b.build_object(ground_to_zero=True)


def build_greenery_07_weeping_willow():
    b = ChibiBuilder("E_Tree_WeepingWillow")
    b.add_curved_tube([(0, 0, 0), (0.18, -0.08, 1.15), (0.28, -0.10, 2.25), (0.05, 0.0, 3.25)],
                      [0.54, 0.40, 0.32, 0.24], segs=14, swatch="bark_brown")
    _add_flared_roots(b, reach=0.72, count=5)
    # Lush rounded crown cap
    b.add_sphere((1.55, 1.50, 1.05), loc=(0.05, 0.0, 4.25), u_segs=16, v_segs=12, swatch="pine_tip")
    b.add_sphere((1.15, 1.10, 0.85), loc=(0.25, -0.15, 4.82), u_segs=14, v_segs=10, swatch="sprout_green")
    # 12 graceful draping weeping willow frond curtains hanging all around!
    for i in range(12):
        ang = 2.0 * math.pi * i / 12.0
        ca, sa = math.cos(ang), math.sin(ang)
        h_bot = 1.45 + (i % 3) * 0.35
        b.add_curved_tube([
            (ca * 0.95, sa * 0.95, 4.25),
            (ca * 1.55, sa * 1.55, 3.45),
            (ca * 1.68, sa * 1.68, 2.35),
            (ca * 1.62, sa * 1.62, h_bot),
        ], [0.24, 0.22, 0.17, 0.08], segs=8, swatch="grass_bright" if i % 2 == 0 else "pine_tip")
    return b.build_object(ground_to_zero=True)


def build_greenery_08_trimmed_hedge():
    """Tidy 2.0m modular manicured garden hedge block (1.96 x 0.90 x 1.18m) with cute stone curb!"""
    b = ChibiBuilder("E_Bush_TrimmedHedge")
    b.add_rounded_box((1.96, 0.92, 0.24), loc=(0, 0, 0.12), bevel=0.05, swatch="stone_light")
    b.add_rounded_box((1.88, 0.78, 0.96), loc=(0, 0, 0.68), bevel=0.22, segments=3, swatch="hedge_dark")
    # Soft top highlight trim puffs & tiny corner white blossoms
    for sx in (-0.62, 0.0, 0.62):
        b.add_sphere((0.36, 0.32, 0.16), loc=(sx, 0, 1.12), u_segs=10, v_segs=6, swatch="pine_mid")
    for sx, sy in ((-0.75, -0.34), (0.75, -0.34), (0.0, 0.34)):
        b.add_sphere(0.085, loc=(sx, sy, 0.92), u_segs=8, v_segs=6, swatch="white_clean")
    return b.build_object(ground_to_zero=True)


def build_greenery_09_berry_shrub():
    b = ChibiBuilder("E_Bush_BerryShrub")
    for loc, rad, sw in [
        (( 0.00,  0.00, 0.56), (0.74, 0.72, 0.58), "pine_mid"),
        ((-0.52, -0.20, 0.42), (0.48, 0.46, 0.42), "pine_deep"),
        (( 0.52,  0.18, 0.44), (0.50, 0.46, 0.44), "clover_green"),
        (( 0.08, -0.45, 0.38), (0.44, 0.42, 0.38), "grass_bright"),
        (( 0.00,  0.10, 0.92), (0.46, 0.44, 0.38), "pine_tip"),
    ]:
        b.add_sphere(rad, loc=loc, u_segs=14, v_segs=10, swatch=sw)
    for i in range(12):
        ang = 2.0 * math.pi * i / 12.0 + 0.2
        r = 0.74 if i % 2 == 0 else 0.52
        z = 0.52 if i % 2 == 0 else 0.96
        b.add_sphere(0.085, loc=(math.cos(ang) * r, math.sin(ang) * r, z),
                     u_segs=8, v_segs=6, swatch="rose_red" if i % 3 != 0 else "sakura_deep")
    return b.build_object(ground_to_zero=True)


def build_greenery_10_fern_clover():
    b = ChibiBuilder("E_Bush_FernClover")
    b.add_cylinder(0.45, 0.40, 0.14, segs=12, loc=(0, 0, 0.07), bevel_caps=0.04, swatch="moss_green")
    # 10 sweeping giant plump fairy fern fronds fanning radially!
    for i in range(10):
        ang = i * 36.0
        length = 0.82 if i % 2 == 0 else 0.64
        tilt = -26 if i % 2 == 0 else -44
        sw = "clover_green" if i % 2 == 0 else "sprout_green"
        b.add_plump_leaf((0, 0, 0.14), length=length, max_w=0.22, max_thick=0.055,
                         tilt_deg=tilt, yaw_deg=ang, arch_h=0.18, swatch=sw)
    # Lucky giant 4-leaf clover rising in center!
    b.add_capsule((0, 0, 0.12), (0, 0, 0.82), 0.045, 0.035, segs=8, swatch="sprout_green")
    for k in range(4):
        a = math.radians(45 + k * 90)
        b.add_sphere((0.22, 0.18, 0.065), loc=(math.cos(a) * 0.20, math.sin(a) * 0.20, 0.84),
                     rot_deg=(0, 0, math.degrees(a)), u_segs=10, v_segs=6, swatch="sprout_green")
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Stage 2: Building Complete 10 Greenery Kit ({VERSION}) ===")
    clear_scene()
    ensure_palette_texture(force_rebuild=False)

    fns = [
        build_greenery_01_pine_tall, build_greenery_02_sakura_bloom, build_greenery_03_round_oak,
        build_greenery_04_autumn_maple, build_greenery_05_apple_fruit, build_greenery_06_cypress_slim,
        build_greenery_07_weeping_willow, build_greenery_08_trimmed_hedge, build_greenery_09_berry_shrub,
        build_greenery_10_fern_clover,
    ]
    objs = []
    for fn in fns:
        o = fn()
        export_unity_fbx(o, os.path.join("Environment", "Greenery"))
        objs.append(o)

    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK_DIR, "Pack1_Greenery.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_Greenery_{VERSION}.blend"))

    studio_objs, cam_obj = setup_studio(floor_radius=24.0)
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")
    rig, _ = append_tuanzi_reference((1.55, -0.45, 0.0), -18.0)
    for o in objs:
        o.hide_render = True

    cw, ch = 400, 420
    sheet = np.zeros((ch * 2, cw * 5, 4), dtype=np.float32)
    for idx, o in enumerate(objs):
        r, c = idx // 5, idx % 5
        o.hide_render = False
        is_bush = "Bush" in o.name
        rig.location = (1.15, -0.35, 0.0) if is_bush else (1.75, -0.55, 0.0)
        bpy.context.view_layer.update()
        dist = 5.4 if is_bush else 12.2
        tz = 0.65 if is_bush else 2.55
        aim_camera(cam_obj, (dist * 0.45, -dist * 0.89, tz + (1.2 if is_bush else 2.2)), (0.15, 0.0, tz), lens=50.0)
        sheet[r * ch:(r + 1) * ch, c * cw:(c + 1) * cw, :] = render_to_numpy(cw, ch, tmp_path)
        o.hide_render = True

    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_Env_Greenery_10Types.png"))
    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] 10 Greenery Assets ({VERSION}) built & verified!")


if __name__ == "__main__":
    main()
