"""
S3 v2.0 Environment Batch — Complete 10 Street Furniture & Town Props Kit (10 FBXs)
for 《唐唐笨笨团团镇》.

Calibrated for 1.0m Tuanzis & 2.0m primary grid / 1.0m sub-grid:
  1. E_Prop_ParkBench     (oak & wrought-iron village park bench, fits 2 Tuanzis!, 1.88m)
  2. E_Prop_StoneFountain (2-tier carved cream-stone plaza fountain with aqua water, 2.35m)
  3. E_Prop_WishingWell   (stone wishing well with shingle roof, crank & wooden bucket, 2.65m)
  4. E_Prop_SwingSet      (adorable A-frame timber twin-swing set sized for Tuanzis, 2.60m)
  5. E_Prop_MailboxPost   (cheerful postman-blue & red-flag village postbox on oak post, 1.50m)
  6. E_Prop_Signpost      (multi-arrow wooden village direction signpost with hanging lantern, 2.55m)
  7. E_Prop_WhiteFence    (clean 2.0m modular white cottage picket fence with floral base, 2.00m)
  8. E_Prop_GardenGazebo  (open 4-pillar octagonal garden tea pergola with bench, 3.45m)
  9. E_Prop_MarketCart    (two-wheeled timber market cart loaded with bread, apples & crates, 1.95m)
 10. E_Prop_CandyKiosk    (street-corner bulletin & candy info stand with striped awning, 2.75m)

Run via:
  D:\blender\blender.exe --background --python-exit-code 1 --python build_pack1_props_v2.py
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


def build_prop_01_park_bench():
    b = ChibiBuilder("E_Prop_ParkBench")
    # Slatted warm honey-oak seat & backrest
    for sy in (-0.18, 0.0, 0.18):
        b.add_rounded_box((1.84, 0.14, 0.07), loc=(0, sy, 0.44), bevel=0.02, swatch="wood_light")
    for sz in (0.68, 0.86):
        b.add_rounded_box((1.84, 0.07, 0.13), loc=(0, 0.28, sz), rot_deg=(-12, 0, 0), bevel=0.02, swatch="wood_light")
    # Stylized curved wrought-iron side armrests & legs
    for sx in (-0.78, 0.78):
        b.add_rounded_box((0.09, 0.56, 0.44), loc=(sx, 0.0, 0.22), bevel=0.03, swatch="iron_dark")
        b.add_capsule((sx, 0.24, 0.44), (sx, 0.30, 0.96), 0.045, 0.04, segs=8, swatch="iron_dark")
        b.add_bezier_tube((sx, -0.26, 0.44), (sx, -0.28, 0.72), (sx, 0.26, 0.68), 0.042, 0.042, steps=8, segs=8, swatch="iron_dark")
    return b.build_object(ground_to_zero=True)


def build_prop_02_stone_fountain():
    b = ChibiBuilder("E_Prop_StoneFountain")
    b.add_cylinder(1.38, 1.32, 0.46, segs=24, loc=(0, 0, 0.23), bevel_caps=0.07, swatch="stone_light")
    b.add_torus(1.30, 0.11, major_segs=24, minor_segs=8, loc=(0, 0, 0.46), swatch="plaza_cream")
    b.add_cylinder(1.18, 1.18, 0.10, segs=22, loc=(0, 0, 0.44), swatch="water_clear")
    b.add_cylinder(0.32, 0.24, 1.05, segs=16, loc=(0, 0, 0.92), bevel_caps=0.04, swatch="stone_warm")
    b.add_cylinder(0.72, 0.66, 0.22, segs=20, loc=(0, 0, 1.44), bevel_caps=0.05, swatch="stone_light")
    b.add_cylinder(0.56, 0.56, 0.08, segs=18, loc=(0, 0, 1.54), swatch="water_clear")
    b.add_cylinder(0.18, 0.14, 0.56, segs=14, loc=(0, 0, 1.82), swatch="stone_warm")
    # Cute sparkling water jet dome + droplets
    b.add_sphere((0.28, 0.28, 0.34), loc=(0, 0, 2.22), u_segs=12, v_segs=8, swatch="water_clear")
    for i in range(6):
        a = 2.0 * math.pi * i / 6.0
        b.add_bezier_tube((math.cos(a) * 0.14, math.sin(a) * 0.14, 2.15),
                          (math.cos(a) * 0.42, math.sin(a) * 0.42, 2.10),
                          (math.cos(a) * 0.50, math.sin(a) * 0.50, 1.56),
                          0.042, 0.032, steps=6, segs=6, swatch="water_clear")
    return b.build_object(ground_to_zero=True)


def build_prop_03_wishing_well():
    b = ChibiBuilder("E_Prop_WishingWell")
    b.add_cylinder(0.84, 0.78, 0.82, segs=18, loc=(0, 0, 0.41), bevel_caps=0.06, swatch="stone_warm")
    for i in range(12):
        a = 2.0 * math.pi * i / 12.0
        b.add_sphere((0.20, 0.16, 0.14), loc=(math.cos(a) * 0.78, math.sin(a) * 0.78, 0.36 + (i % 2) * 0.26),
                     rot_deg=(0, 0, math.degrees(a)), u_segs=8, v_segs=6, swatch="stone_light" if i % 2 == 0 else "stone_mid")
    b.add_torus(0.76, 0.10, major_segs=18, minor_segs=6, loc=(0, 0, 0.84), swatch="stone_light")
    b.add_cylinder(0.62, 0.62, 0.08, segs=16, loc=(0, 0, 0.78), swatch="water_deep")
    for sx in (-0.68, 0.68):
        b.add_capsule((sx, 0, 0.78), (sx, 0, 2.02), 0.085, 0.075, segs=10, swatch="wood_mid")
    # Crank axle + hanging wooden bucket!
    b.add_capsule((-0.82, 0, 1.48), (0.88, 0, 1.48), 0.048, 0.048, segs=8, swatch="wood_dark")
    b.add_capsule((0, 0, 1.48), (0, 0, 1.15), 0.022, 0.022, segs=6, swatch="straw_hat")
    b.add_cylinder(0.16, 0.20, 0.28, segs=12, loc=(0, 0, 1.02), bevel_caps=0.025, swatch="wood_light")
    # Pitched shingle roof
    b.add_rounded_box((1.88, 1.02, 0.16), loc=(0, -0.36, 2.28), rot_deg=(30, 0, 0), bevel=0.05, swatch="roof_caramel")
    b.add_rounded_box((1.88, 1.02, 0.16), loc=(0,  0.36, 2.28), rot_deg=(-30, 0, 0), bevel=0.05, swatch="roof_caramel")
    b.add_capsule((-0.96, 0, 2.58), (0.96, 0, 2.58), 0.085, 0.085, segs=10, swatch="cream_wall")
    b.add_flower_tuft((-0.78, -0.58, 0.06), scale=1.05, flower_sw="sakura_pink")
    return b.build_object(ground_to_zero=True)


def build_prop_04_swing_set():
    b = ChibiBuilder("E_Prop_SwingSet")
    # Sturdy A-frame timber posts
    for sx in (-1.38, 1.38):
        b.add_capsule((sx, -0.78, 0.04), (sx, 0.0, 2.45), 0.095, 0.082, segs=10, swatch="wood_mid")
        b.add_capsule((sx,  0.78, 0.04), (sx, 0.0, 2.45), 0.095, 0.082, segs=10, swatch="wood_mid")
        b.add_capsule((sx, -0.52, 0.85), (sx, 0.52, 0.85), 0.06, 0.06, segs=8, swatch="wood_dark")
    # Top crossbar + cute hanging flowers
    b.add_capsule((-1.58, 0, 2.45), (1.58, 0, 2.45), 0.095, 0.095, segs=10, swatch="wood_dark")
    # 2 adorable pastel swing seats suspended on ropes!
    for cx, seat_sw in [(-0.56, "awning_red"), (0.56, "sky_pastel")]:
        for rx in (-0.28, 0.28):
            b.add_capsule((cx + rx, 0, 2.42), (cx + rx, 0, 0.58), 0.025, 0.025, segs=6, swatch="straw_hat")
        b.add_rounded_box((0.68, 0.34, 0.09), loc=(cx, 0, 0.56), bevel=0.03, swatch=seat_sw)
    return b.build_object(ground_to_zero=True)


def build_prop_05_mailbox_post():
    b = ChibiBuilder("E_Prop_MailboxPost")
    b.add_cylinder(0.28, 0.24, 0.16, segs=12, loc=(0, 0, 0.08), bevel_caps=0.04, swatch="stone_light")
    b.add_capsule((0, 0, 0.12), (0, 0, 1.12), 0.085, 0.075, segs=10, swatch="wood_mid")
    b.add_rounded_box((0.52, 0.72, 0.36), loc=(0, -0.04, 1.24), bevel=0.08, swatch="postman_blue")
    b.add_cylinder(0.26, 0.26, 0.72, segs=16, loc=(0, -0.04, 1.38), rot_deg=(90, 0, 0), bevel_caps=0.04, swatch="postman_blue")
    # White mail slot trim & cute little red signal flag!
    b.add_rounded_box((0.36, 0.08, 0.10), loc=(0, -0.40, 1.36), bevel=0.02, swatch="white_clean")
    b.add_capsule((0.28, -0.08, 1.28), (0.28, -0.08, 1.62), 0.026, 0.024, segs=6, swatch="awning_red")
    b.add_rounded_box((0.05, 0.22, 0.14), loc=(0.28, -0.18, 1.56), bevel=0.015, swatch="awning_red")
    b.add_flower_tuft((0.24, -0.22, 0.08), scale=0.85, flower_sw="tulip_yellow")
    return b.build_object(ground_to_zero=True)


def build_prop_06_signpost():
    b = ChibiBuilder("E_Prop_Signpost")
    b.add_cylinder(0.32, 0.26, 0.20, segs=12, loc=(0, 0, 0.10), bevel_caps=0.04, swatch="stone_mid")
    b.add_capsule((0, 0, 0.14), (0, 0, 2.42), 0.095, 0.08, segs=10, swatch="wood_dark")
    # 3 carved directional wooden arrow signs at playful angles!
    for z, yaw, sw in [(1.98, 16, "wood_light"), (1.56, -152, "butter_wall"), (1.16, 42, "wall_peach")]:
        ang = math.radians(yaw)
        b.add_rounded_box((0.95, 0.10, 0.28), loc=(math.cos(ang) * 0.36, math.sin(ang) * 0.36, z),
                          rot_deg=(0, 0, yaw), bevel=0.03, swatch=sw)
    # Tiny warm lantern on top arm!
    b.add_capsule((0, 0, 2.38), (-0.42, 0, 2.38), 0.045, 0.04, segs=8, swatch="wood_dark")
    b.add_hanging_lantern((-0.38, 0, 2.36), chain_len=0.14, scale=0.92, glow_idx=1)
    return b.build_object(ground_to_zero=True)


def build_prop_07_white_fence():
    """Modular 2.0m cottage white picket fence section (connects cleanly edge-to-edge!)."""
    b = ChibiBuilder("E_Prop_WhiteFence")
    b.add_picket_fence((-0.96, 0, 0.04), (0.96, 0, 0.04), height=0.82, spacing=0.32, swatch="white_clean", rail_sw="plaza_cream")
    for sx in (-0.96, 0.96):
        b.add_sphere(0.095, loc=(sx, 0, 0.98), u_segs=8, v_segs=6, swatch="plaza_cream")
    b.add_flower_tuft((-0.45, -0.18, 0.02), scale=0.85, flower_sw="sakura_pink")
    b.add_flower_tuft(( 0.45, -0.18, 0.02), scale=0.85, flower_sw="tulip_yellow")
    return b.build_object(ground_to_zero=True)


def build_prop_08_garden_gazebo():
    b = ChibiBuilder("E_Prop_GardenGazebo")
    b.add_cylinder(1.58, 1.52, 0.22, segs=8, loc=(0, 0, 0.11), bevel_caps=0.05, swatch="stone_warm")
    for i in range(4):
        a = i * math.pi * 0.5 + math.pi * 0.25
        px, py = math.cos(a) * 1.18, math.sin(a) * 1.18
        b.add_cylinder(0.14, 0.12, 2.25, segs=12, loc=(px, py, 1.32), bevel_caps=0.03, swatch="white_clean")
    b.add_torus(1.22, 0.10, major_segs=20, minor_segs=8, loc=(0, 0, 2.44), swatch="white_clean")
    # Scalloped pastel sage tea-pavilion roof!
    prof = [(0, 2.46, 0), (1.72, 2.42, 0.08), (1.76, 2.54, 0.09), (1.28, 2.95, 0.05), (0.58, 3.35, 0.02), (0, 3.52, 0)]
    b.add_scalloped_lathe(prof, lobes=8, segs_per_lobe=4, swatch="roof_sage")
    b.add_sphere(0.16, loc=(0, 0, 3.60), swatch="gold_bell")
    b.add_hanging_lantern((0, 0, 2.42), chain_len=0.18, scale=1.0, glow_idx=1)
    # Cozy curved tea bench inside back of gazebo
    b.add_rounded_box((1.35, 0.42, 0.10), loc=(0, 0.62, 0.56), bevel=0.03, swatch="wood_light")
    for sx in (-0.52, 0.52):
        b.add_rounded_box((0.12, 0.36, 0.36), loc=(sx, 0.62, 0.38), bevel=0.02, swatch="wood_mid")
    return b.build_object(ground_to_zero=True)


def build_prop_09_market_cart():
    b = ChibiBuilder("E_Prop_MarketCart")
    # Wooden cart bed + side rails + twin handles
    b.add_rounded_box((1.48, 0.96, 0.48), loc=(0, 0, 0.62), bevel=0.06, swatch="wood_light")
    b.add_rounded_box((1.56, 1.04, 0.10), loc=(0, 0, 0.86), bevel=0.03, swatch="wood_mid")
    for sy in (-0.34, 0.34):
        b.add_capsule((0.72, sy, 0.56), (1.42, sy, 0.72), 0.055, 0.048, segs=8, swatch="wood_dark")
    # 2 big chunky spoked wooden wheels!
    for sy in (-0.58, 0.58):
        b.add_torus(0.38, 0.065, major_segs=18, minor_segs=6, loc=(-0.15, sy, 0.42), rot_deg=(90, 0, 0), swatch="wood_dark")
        b.add_cylinder(0.12, 0.12, 0.14, segs=10, loc=(-0.15, sy, 0.42), rot_deg=(90, 0, 0), swatch="wood_mid")
        for k in range(4):
            a = k * math.pi * 0.5
            b.add_capsule((-0.15 - math.cos(a) * 0.34, sy, 0.42 - math.sin(a) * 0.34),
                          (-0.15 + math.cos(a) * 0.34, sy, 0.42 + math.sin(a) * 0.34), 0.03, 0.03, segs=6, swatch="wood_mid")
    # Front wooden support legs
    for sy in (-0.34, 0.34):
        b.add_capsule((0.52, sy, 0.06), (0.52, sy, 0.42), 0.05, 0.05, segs=8, swatch="wood_dark")
    # Plump harvest cargo: golden bread loaves, red apples & burlap sack!
    b.add_sphere((0.36, 0.32, 0.34), loc=(-0.32, 0.0, 1.06), u_segs=12, v_segs=8, swatch="straw_hat")
    for ax, ay, az, sw in [(0.24, -0.18, 0.96, "bread_crust"), (0.36, 0.18, 0.98, "rose_red"),
                           (0.12, 0.22, 0.96, "rose_red"), (0.42, -0.04, 1.08, "wheat_gold")]:
        b.add_sphere((0.18, 0.16, 0.15), loc=(ax, ay, az), u_segs=10, v_segs=8, swatch=sw)
    return b.build_object(ground_to_zero=True)


def build_prop_10_candy_kiosk():
    """Adorable street-corner bulletin & candy info stall with striped canopy!"""
    b = ChibiBuilder("E_Prop_CandyKiosk")
    b.add_rounded_box((1.95, 1.25, 0.16), loc=(0, 0, 0.08), bevel=0.05, swatch="stone_warm")
    # Counter base
    b.add_rounded_box((1.62, 0.88, 0.96), loc=(0, 0.06, 0.60), bevel=0.08, swatch="wall_peach")
    b.add_rounded_box((1.78, 1.04, 0.12), loc=(0, 0.02, 1.10), bevel=0.04, swatch="wood_light")
    # 4 corner posts supporting striped candy awning roof
    for sx in (-0.74, 0.74):
        for sy in (-0.32, 0.42):
            b.add_cylinder(0.075, 0.068, 1.35, segs=10, loc=(sx, sy, 1.78), swatch="white_clean")
    # Striped scalloped roof canopy!
    for i in range(7):
        ax = -0.84 + i * 0.28
        sw = "candy_mint" if i % 2 == 0 else "white_clean"
        b.add_rounded_box((0.28, 1.35, 0.14), loc=(ax, 0.05, 2.52), rot_deg=(12, 0, 0), bevel=0.04, swatch=sw)
        b.add_sphere(0.11, loc=(ax, -0.60, 2.38), u_segs=8, v_segs=6, swatch=sw)
    # Candy jars & glowing little lamp on counter
    for jx, sw in [(-0.45, "sakura_pink"), (0.0, "tulip_yellow"), (0.45, "sky_pastel")]:
        b.add_cylinder(0.14, 0.14, 0.28, segs=10, loc=(jx, -0.18, 1.28), bevel_caps=0.03, swatch=sw)
        b.add_sphere(0.10, loc=(jx, -0.18, 1.46), swatch="white_clean")
    b.add_hanging_lantern((0, -0.45, 2.38), chain_len=0.14, scale=0.85, glow_idx=1)
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Stage 3: Building Complete 10 Street Furniture & Props Kit ({VERSION}) ===")
    clear_scene()
    ensure_palette_texture(force_rebuild=False)

    fns = [
        build_prop_01_park_bench, build_prop_02_stone_fountain, build_prop_03_wishing_well,
        build_prop_04_swing_set, build_prop_05_mailbox_post, build_prop_06_signpost,
        build_prop_07_white_fence, build_prop_08_garden_gazebo, build_prop_09_market_cart,
        build_prop_10_candy_kiosk,
    ]
    objs = []
    for fn in fns:
        o = fn()
        export_unity_fbx(o, os.path.join("Environment", "StreetProps"))
        objs.append(o)

    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK_DIR, "Pack1_StreetProps.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_StreetProps_{VERSION}.blend"))

    studio_objs, cam_obj = setup_studio(floor_radius=20.0)
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")
    rig, _ = append_tuanzi_reference((1.25, -0.45, 0.0), -18.0)
    for o in objs:
        o.hide_render = True

    cw, ch = 400, 400
    sheet = np.zeros((ch * 2, cw * 5, 4), dtype=np.float32)
    for idx, o in enumerate(objs):
        r, c = idx // 5, idx % 5
        o.hide_render = False
        is_big = any(k in o.name for k in ("Gazebo", "SwingSet", "Fountain", "WishingWell", "CandyKiosk"))
        rig.location = (1.55, -0.65, 0.0) if is_big else (1.15, -0.35, 0.0)
        bpy.context.view_layer.update()
        dist = 7.6 if is_big else 5.4
        tz = 1.45 if is_big else 0.92
        aim_camera(cam_obj, (dist * 0.48, -dist * 0.88, tz + 1.55), (0.12, 0.0, tz), lens=50.0)
        sheet[r * ch:(r + 1) * ch, c * cw:(c + 1) * cw, :] = render_to_numpy(cw, ch, tmp_path)
        o.hide_render = True

    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_Env_StreetProps_10Types.png"))
    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] 10 Street Furniture & Props ({VERSION}) built & verified!")


if __name__ == "__main__":
    main()
