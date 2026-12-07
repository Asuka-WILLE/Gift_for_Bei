"""
S3 v2.0 Environment Batch — Complete 10 Street Lamps & Night Lighting Kit (10 FBXs)
for 《唐唐笨笨团团镇》.

All 10 lamps use night-ready emissive material slots (M_Pack1_WindowGlow or M_Pack1_FairyGlow):
  1. E_Lamp_IronVintage   (curved wrought-iron shepherd hook + warm lantern + flower pot)
  2. E_Lamp_MushroomGlow  (whimsical double-cap fairy mushroom lamp + mint glow)
  3. E_Lamp_DoublePlaza   (symmetrical grand double-arm plaza lamppost)
  4. E_Lamp_WoodLantern   (cozy oak timber post with roofed shoji/wooden lantern)
  5. E_Lamp_GardenBollard (chunky carved stone pathway bollard with warm crystal dome)
  6. E_Lamp_TuanziSprout  (adorable Tuanzi-sprout leaf-crowned glowing globe lamp!)
  7. E_Lamp_FestivalArch  (2.3m-wide twin timber posts with warm glowing string lights arching a 2m road!)
  8. E_Lamp_FireflyJar    (curved rustic woodland branch hanging 2 magical mint firefly jars!)
  9. E_Lamp_BellVintage   (antique copper bell-domed storybook town lamp)
 10. E_Lamp_SakuraBranch  (curved cherry-blossom branch lamppost with pink blooms & floral lantern!)

Renders BOTH Day and Night 2x5 catalog sheets so every glowing fixture is verified!

Run via:
  D:\blender\blender.exe --background --python build_pack1_lamps_v2.py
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


def build_lamp_01_iron_vintage():
    b = ChibiBuilder("E_Lamp_IronVintage")
    b.add_cylinder(0.32, 0.28, 0.22, segs=8, loc=(0, 0, 0.11), bevel_caps=0.04, swatch="stone_light")
    b.add_cylinder(0.22, 0.15, 0.48, segs=12, loc=(0, 0, 0.44), bevel_caps=0.03, swatch="iron_dark")
    b.add_torus(0.18, 0.042, major_segs=16, minor_segs=6, loc=(0, 0, 0.68), swatch="copper_warm")
    b.add_cylinder(0.085, 0.062, 2.05, segs=12, loc=(0, 0, 1.70), bevel_caps=0.02, swatch="iron_dark")
    b.add_bezier_tube((0, 0, 2.66), (0, -0.20, 3.22), (0, -0.58, 2.74), 0.056, 0.042, steps=10, segs=10, swatch="iron_dark")
    b.add_bezier_tube((0, -0.04, 2.28), (0, -0.34, 2.48), (0, -0.26, 2.78), 0.032, 0.026, steps=8, segs=8, swatch="copper_warm")
    b.add_hanging_lantern((0, -0.58, 2.74), chain_len=0.14, scale=1.35, glow_idx=1, metal_sw="iron_dark")
    b.add_bezier_tube((0, 0.04, 1.98), (0, 0.30, 2.16), (0, 0.36, 1.95), 0.030, 0.026, steps=6, segs=8, swatch="iron_dark")
    b.add_cylinder(0.11, 0.16, 0.18, segs=12, loc=(0, 0.36, 1.82), bevel_caps=0.02, swatch="brick_warm")
    b.add_flower_tuft((0, 0.36, 1.88), scale=0.85, flower_sw="sakura_pink", num_blooms=4)
    return b.build_object(ground_to_zero=True)


def build_lamp_02_mushroom_glow():
    b = ChibiBuilder("E_Lamp_MushroomGlow")
    b.add_cylinder(0.38, 0.34, 0.18, segs=14, loc=(0, 0, 0.09), bevel_caps=0.05, swatch="stone_mid")
    b.add_flower_tuft((-0.24, -0.22, 0.12), scale=0.72, flower_sw="tulip_yellow", leaf_sw="moss_green", num_blooms=3)
    b.add_curved_tube([(0, 0, 0.14), (0.08, -0.05, 0.85), (0.14, -0.10, 1.60), (0.04, -0.14, 2.28)],
                      [0.16, 0.12, 0.095, 0.085], segs=14, swatch="cream_wall")
    b.add_sphere((0.34, 0.34, 0.25), loc=(0.04, -0.14, 2.24), u_segs=16, v_segs=10, swatch="fairy_glow", mat_index=2)
    cap_prof = [(0, 2.34, 0), (0.58, 2.30, 0.08), (0.64, 2.40, 0.09), (0.50, 2.60, 0.06), (0.24, 2.78, 0.02), (0, 2.85, 0)]
    b.add_scalloped_lathe(cap_prof, lobes=7, segs_per_lobe=4, loc=(0.04, -0.14, 0), swatch="mushroom_teal")
    for i in range(6):
        a = 2.0 * math.pi * i / 6.0
        b.add_sphere((0.09, 0.09, 0.045), loc=(0.04 + math.cos(a) * 0.45, -0.14 + math.sin(a) * 0.45, 2.56),
                     rot_deg=(38, 0, math.degrees(a) + 90), u_segs=10, v_segs=6, swatch="white_clean")
    b.add_curved_tube([(-0.08, 0.02, 0.16), (-0.34, -0.12, 0.72), (-0.42, -0.18, 1.18)],
                      [0.10, 0.075, 0.06], segs=12, swatch="cream_wall")
    b.add_sphere((0.20, 0.20, 0.15), loc=(-0.42, -0.18, 1.16), u_segs=12, v_segs=8, swatch="fairy_glow", mat_index=2)
    b.add_lathe([(0, 1.22), (0.36, 1.18), (0.38, 1.26), (0.24, 1.42), (0, 1.48)], segs=16, loc=(-0.42, -0.18, 0), swatch="mushroom_berry")
    return b.build_object(ground_to_zero=True)


def build_lamp_03_double_plaza():
    b = ChibiBuilder("E_Lamp_DoublePlaza")
    b.add_cylinder(0.38, 0.32, 0.28, segs=12, loc=(0, 0, 0.14), bevel_caps=0.05, swatch="stone_warm")
    b.add_cylinder(0.24, 0.16, 0.56, segs=14, loc=(0, 0, 0.54), bevel_caps=0.04, swatch="iron_dark")
    b.add_cylinder(0.095, 0.075, 2.25, segs=12, loc=(0, 0, 1.92), bevel_caps=0.02, swatch="iron_dark")
    b.add_sphere(0.14, loc=(0, 0, 3.16), u_segs=10, v_segs=8, swatch="gold_bell")
    for side in (-1.0, 1.0):
        b.add_bezier_tube((0, 0, 2.75), (side * 0.45, 0, 3.35), (side * 0.76, 0, 2.88), 0.055, 0.042, steps=10, segs=8, swatch="iron_dark")
        b.add_hanging_lantern((side * 0.76, 0, 2.88), chain_len=0.14, scale=1.22, glow_idx=1, metal_sw="iron_dark")
    b.add_torus(0.14, 0.036, major_segs=16, minor_segs=6, loc=(0, 0, 2.65), swatch="gold_bell")
    return b.build_object(ground_to_zero=True)


def build_lamp_04_wood_lantern():
    b = ChibiBuilder("E_Lamp_WoodLantern")
    b.add_rounded_box((0.52, 0.52, 0.24), loc=(0, 0, 0.12), bevel=0.05, swatch="stone_light")
    b.add_rounded_box((0.22, 0.22, 2.38), loc=(0, 0, 1.38), bevel=0.04, swatch="wood_mid")
    # Horizontal timber gallows arm
    b.add_rounded_box((0.18, 0.92, 0.18), loc=(0, -0.30, 2.48), bevel=0.04, swatch="wood_dark")
    b.add_capsule((0, -0.06, 1.96), (0, -0.45, 2.42), 0.055, 0.055, segs=8, swatch="wood_mid")
    # Cute pitched shingle mini-roof atop post
    b.add_rounded_box((0.62, 0.46, 0.10), loc=(0, -0.18, 2.72), rot_deg=(24, 0, 0), bevel=0.03, swatch="roof_caramel")
    b.add_rounded_box((0.62, 0.46, 0.10), loc=(0,  0.18, 2.72), rot_deg=(-24, 0, 0), bevel=0.03, swatch="roof_caramel")
    # Cozy warm square shoji wooden lantern hanging at y=-0.62
    b.add_capsule((0, -0.62, 2.45), (0, -0.62, 2.24), 0.025, 0.025, segs=6, swatch="wood_dark")
    b.add_rounded_box((0.46, 0.46, 0.10), loc=(0, -0.62, 2.22), bevel=0.03, swatch="roof_caramel")
    b.add_rounded_box((0.32, 0.32, 0.42), loc=(0, -0.62, 1.96), bevel=0.03, swatch="window_glow", mat_index=1)
    b.add_rounded_box((0.40, 0.40, 0.08), loc=(0, -0.62, 1.72), bevel=0.02, swatch="wood_dark")
    return b.build_object(ground_to_zero=True)


def build_lamp_05_garden_bollard():
    b = ChibiBuilder("E_Lamp_GardenBollard")
    b.add_cylinder(0.36, 0.32, 0.26, segs=8, loc=(0, 0, 0.13), bevel_caps=0.05, swatch="stone_mid")
    b.add_cylinder(0.26, 0.24, 0.62, segs=8, loc=(0, 0, 0.54), bevel_caps=0.04, swatch="stone_light")
    # Glowing lantern chamber framed by 4 little stone corner pillars
    b.add_cylinder(0.18, 0.18, 0.36, segs=12, loc=(0, 0, 1.00), swatch="window_glow", mat_index=1)
    for i in range(4):
        a = i * math.pi * 0.5 + math.pi * 0.25
        b.add_capsule((math.cos(a) * 0.21, math.sin(a) * 0.21, 0.80),
                      (math.cos(a) * 0.21, math.sin(a) * 0.21, 1.22), 0.038, 0.038, segs=6, swatch="stone_warm")
    # Pagoda-rounded stone cap
    b.add_cylinder(0.38, 0.12, 0.26, segs=8, loc=(0, 0, 1.32), bevel_caps=0.04, swatch="stone_warm")
    b.add_sphere(0.10, loc=(0, 0, 1.48), u_segs=10, v_segs=8, swatch="gold_bell")
    return b.build_object(ground_to_zero=True)


def build_lamp_06_tuanzi_sprout():
    """Adorable iconic Tuanzi-themed glowing mochi-orb lamppost with twin green sprout leaves on top!"""
    b = ChibiBuilder("E_Lamp_TuanziSprout")
    b.add_cylinder(0.32, 0.26, 0.22, segs=16, loc=(0, 0, 0.11), bevel_caps=0.05, swatch="stone_warm")
    b.add_cylinder(0.11, 0.085, 2.05, segs=14, loc=(0, 0, 1.22), bevel_caps=0.03, swatch="white_clean")
    b.add_torus(0.14, 0.04, major_segs=16, minor_segs=6, loc=(0, 0, 2.22), swatch="sprout_green")
    # Glowing round mochi lantern globe!
    b.add_sphere((0.36, 0.34, 0.31), loc=(0, 0, 2.52), u_segs=18, v_segs=12, swatch="window_glow", mat_index=1)
    # Iconic twin plump Tuanzi sprout leaves crowning the lamp globe!
    b.add_capsule((0, 0, 2.78), (0, 0, 2.94), 0.036, 0.028, segs=10, swatch="sprout_green")
    b.add_plump_leaf((0, 0, 2.93), length=0.36, max_w=0.14, max_thick=0.055, tilt_deg=-24, yaw_deg=-12, arch_h=0.08, swatch="sprout_green")
    b.add_plump_leaf((0, 0, 2.93), length=0.31, max_w=0.12, max_thick=0.048, tilt_deg=-34, yaw_deg=168, arch_h=0.07, swatch="sprout_green")
    return b.build_object(ground_to_zero=True)


def build_lamp_07_festival_arch():
    """2.35m-wide festival string-light timber archway spanning a full 2.0m road!"""
    b = ChibiBuilder("E_Lamp_FestivalArch")
    for side in (-1.0, 1.0):
        px = side * 1.12
        b.add_cylinder(0.24, 0.20, 0.30, segs=12, loc=(px, 0, 0.15), bevel_caps=0.04, swatch="stone_light")
        b.add_cylinder(0.10, 0.085, 2.85, segs=12, loc=(px, 0, 1.65), bevel_caps=0.03, swatch="wood_mid")
        b.add_sphere(0.14, loc=(px, 0, 3.16), u_segs=10, v_segs=8, swatch="gold_bell")
    # Draping festival string cable curving gently across the street
    b.add_bezier_tube((-1.12, 0, 2.95), (0, 0, 2.45), (1.12, 0, 2.95), 0.026, 0.026, steps=14, segs=8, swatch="iron_dark")
    b.add_bezier_tube((-1.12, 0, 3.05), (0, 0, 3.45), (1.12, 0, 3.05), 0.026, 0.026, steps=14, segs=8, swatch="iron_dark")
    # 7 glowing warm lantern orbs dangling along the festoon!
    for i, t in enumerate(np.linspace(0.14, 0.86, 7)):
        mt = 1.0 - t
        lx = (-1.12) * mt * mt + 1.12 * t * t
        lz = 2.95 * mt * mt + 2.45 * 2 * mt * t + 2.95 * t * t
        glow_idx = 1 if i % 2 == 0 else 2
        glow_sw = "window_glow" if glow_idx == 1 else "fairy_glow"
        b.add_sphere(0.135, loc=(lx, 0, lz - 0.15), u_segs=10, v_segs=8, swatch=glow_sw, mat_index=glow_idx)
        # Cute little colorful triangular bunting pennants on upper wire
        uz = 3.05 * mt * mt + 3.45 * 2 * mt * t + 3.05 * t * t
        b.add_rounded_box((0.18, 0.04, 0.24), loc=(lx, 0, uz - 0.14), bevel=0.01,
                          swatch=("awning_red", "tulip_yellow", "sky_pastel", "sakura_pink")[i % 4])
    return b.build_object(ground_to_zero=True)


def build_lamp_08_firefly_jar():
    """Rustic twisted woodland branch lamppost hanging 2 glowing mint firefly mason jars!"""
    b = ChibiBuilder("E_Lamp_FireflyJar")
    b.add_cylinder(0.36, 0.30, 0.22, segs=12, loc=(0, 0, 0.11), bevel_caps=0.05, swatch="moss_green")
    b.add_curved_tube([(0, 0, 0.16), (-0.08, 0.06, 0.95), (0.06, -0.05, 1.85), (0.02, -0.45, 2.55)],
                      [0.16, 0.12, 0.095, 0.06], segs=12, swatch="bark_brown")
    # Side secondary twig
    b.add_curved_tube([(0.04, -0.02, 1.65), (0.36, -0.18, 2.02), (0.48, -0.24, 1.92)],
                      [0.075, 0.055, 0.04], segs=10, swatch="bark_brown")
    # Two hanging magical firefly glass jars!
    for jx, jy, jz, sc in [(0.02, -0.45, 2.52, 1.0), (0.48, -0.24, 1.90, 0.80)]:
        b.add_capsule((jx, jy, jz), (jx, jy, jz - 0.18 * sc), 0.018, 0.018, segs=6, swatch="straw_hat")
        b.add_cylinder(0.11 * sc, 0.11 * sc, 0.08 * sc, segs=10, loc=(jx, jy, jz - 0.22 * sc), swatch="copper_warm")
        b.add_cylinder(0.18 * sc, 0.17 * sc, 0.34 * sc, segs=12, loc=(jx, jy, jz - 0.42 * sc), bevel_caps=0.04,
                       swatch="fairy_glow", mat_index=2)
    b.add_plump_leaf((0.06, -0.06, 1.95), length=0.28, max_w=0.10, max_thick=0.035, tilt_deg=-15, yaw_deg=140, swatch="sprout_green")
    return b.build_object(ground_to_zero=True)


def build_lamp_09_bell_vintage():
    """Antique copper bell-domed storybook town lamp with twin ornate scrolls."""
    b = ChibiBuilder("E_Lamp_BellVintage")
    b.add_cylinder(0.32, 0.26, 0.24, segs=12, loc=(0, 0, 0.12), bevel_caps=0.04, swatch="stone_warm")
    b.add_cylinder(0.20, 0.13, 0.52, segs=12, loc=(0, 0, 0.48), bevel_caps=0.03, swatch="copper_warm")
    b.add_cylinder(0.085, 0.068, 1.95, segs=12, loc=(0, 0, 1.70), swatch="copper_warm")
    b.add_bezier_tube((0, 0, 2.62), (0, -0.24, 3.16), (0, -0.56, 2.74), 0.055, 0.045, steps=10, segs=10, swatch="copper_warm")
    # Flared antique bell shade + warm glowing drop bulb
    bell = [(0, 2.76), (0.34, 2.46), (0.36, 2.40), (0.24, 2.52), (0.14, 2.70), (0, 2.78)]
    b.add_lathe(bell, segs=18, loc=(0, -0.56, 0), swatch="copper_warm")
    b.add_sphere(0.19, loc=(0, -0.56, 2.38), u_segs=12, v_segs=8, swatch="window_glow", mat_index=1)
    return b.build_object(ground_to_zero=True)


def build_lamp_10_sakura_branch():
    """Graceful sakura blossom branch lamppost crowned in pink flower clouds + glowing paper lantern!"""
    b = ChibiBuilder("E_Lamp_SakuraBranch")
    b.add_cylinder(0.34, 0.28, 0.22, segs=14, loc=(0, 0, 0.11), bevel_caps=0.05, swatch="stone_warm")
    b.add_curved_tube([(0, 0, 0.18), (0.12, 0.04, 1.05), (0.04, -0.10, 2.05), (-0.12, -0.55, 2.68)],
                      [0.14, 0.11, 0.085, 0.055], segs=12, swatch="wood_dark")
    b.add_curved_tube([(0.06, -0.04, 1.95), (0.48, 0.12, 2.55)], [0.075, 0.045], segs=10, swatch="wood_dark")
    # Sakura blossom puffs crowning the upper branches
    for loc, r, sw in [((0.46, 0.12, 2.65), 0.34, "sakura_pink"), ((0.18, 0.05, 2.78), 0.28, "sakura_deep"),
                       ((-0.08, -0.35, 2.82), 0.30, "sakura_pink")]:
        b.add_sphere(r, loc=loc, u_segs=12, v_segs=8, swatch=sw)
    # Round warm paper blossom lantern hanging from branch tip!
    b.add_capsule((-0.12, -0.55, 2.66), (-0.12, -0.55, 2.48), 0.018, 0.018, segs=6, swatch="iron_dark")
    b.add_sphere((0.23, 0.23, 0.28), loc=(-0.12, -0.55, 2.24), u_segs=14, v_segs=10, swatch="window_glow", mat_index=1)
    b.add_cylinder(0.14, 0.14, 0.06, segs=12, loc=(-0.12, -0.55, 2.50), swatch="sakura_deep")
    b.add_cylinder(0.12, 0.12, 0.06, segs=12, loc=(-0.12, -0.55, 1.98), swatch="sakura_deep")
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Stage 2: Building Complete 10 Street Lamps Kit ({VERSION}) ===")
    clear_scene()
    ensure_palette_texture(force_rebuild=False)

    fns = [
        build_lamp_01_iron_vintage, build_lamp_02_mushroom_glow, build_lamp_03_double_plaza,
        build_lamp_04_wood_lantern, build_lamp_05_garden_bollard, build_lamp_06_tuanzi_sprout,
        build_lamp_07_festival_arch, build_lamp_08_firefly_jar, build_lamp_09_bell_vintage,
        build_lamp_10_sakura_branch,
    ]
    objs = []
    for fn in fns:
        o = fn()
        export_unity_fbx(o, os.path.join("Environment", "Lamps"))
        objs.append(o)

    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK_DIR, "Pack1_Lamps.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_Lamps_{VERSION}.blend"))

    # Render Day & Night 2x5 Showcase Sheets!
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")
    for night_mode, fname in [(False, "Preview_Env_Lamps_10Day.png"), (True, "Preview_Env_Lamps_10Night.png")]:
        studio_objs, cam_obj = setup_studio(floor_radius=18.0, night_mode=night_mode)
        rig, t_objs = append_tuanzi_reference((0.78, -0.15, 0.0), -18.0)
        for o in objs:
            o.hide_render = True
        cw, ch = 400, 420
        sheet = np.zeros((ch * 2, cw * 5, 4), dtype=np.float32)
        for idx, o in enumerate(objs):
            r, c = idx // 5, idx % 5
            o.hide_render = False
            rig.location = (0.0, -0.35, 0.0) if "FestivalArch" in o.name else (0.85, -0.25, 0.0)
            bpy.context.view_layer.update()
            dist = 7.4 if "FestivalArch" in o.name else 6.4
            tz = 1.55 if "Bollard" not in o.name else 0.85
            aim_camera(cam_obj, (dist * 0.48, -dist * 0.88, tz + 1.4), (0.0, 0.0, tz), lens=50.0)
            sheet[r * ch:(r + 1) * ch, c * cw:(c + 1) * cw, :] = render_to_numpy(cw, ch, tmp_path)
            o.hide_render = True
        save_sheet_png(sheet, os.path.join(PREVIEW_DIR, fname))
        for so in studio_objs + t_objs:
            if so.name in bpy.data.objects:
                bpy.data.objects.remove(so, do_unlink=True)

    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    print(f"[Done] 10 Street Lamps ({VERSION}) built & verified Day/Night!")


if __name__ == "__main__":
    main()
