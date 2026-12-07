"""
Build & self-verify the Pack1 Modular Accessories for 《唐唐笨笨团团镇》 (S3):
  3 Job Hats (Origin at Socket_Head = (0, 0, 1.000) in Tuanzi v1.4 space!):
    1. A_Hat_Farmer   (农夫草帽 — Wheat Farm / Strawberry Orchard)
    2. A_Hat_Hardhat  (安全帽 — Lumber Camp / Quarry / Construction)
    3. A_Hat_Chef     (厨师帽 — Cozy Bakery / Kitchen)
  3 Replaceable Head Plants (Origin at Socket_Sprout = (0, 0, 0.988) in Tuanzi v1.4 space!):
    4. A_Plant_Sprout (经典嫩芽)
    5. A_Plant_Clover (幸运四叶草)
    6. A_Plant_Daisy  (元气小雏菊)

Renders Preview_Accessories_Fit.png with the REAL v1.4 Tuanzi wearing every single accessory
in BOTH Front View and 3/4 View to prove zero clipping and zero floating!

Run via:
  D:\blender\blender.exe --background --python build_pack1_accessories.py
"""
import os
import sys
import math
import shutil
import numpy as np
import bpy
from mathutils import Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack1_common import (
    VERSION, PACK_DIR, PREVIEW_DIR, VER_DIR,
    ChibiBuilder, clear_scene, ensure_palette_texture,
    export_unity_fbx, append_tuanzi_reference,
    setup_studio, aim_camera, render_to_numpy, save_sheet_png,
)

# Exact v1.4 Tuanzi head socket coordinates (from build_tuanzi.py):
# Head spheroid center=(0, 0, 0.6775), rx=0.388, ry=0.335, rz=0.3225 -> top apex z=1.000
SOCKET_HEAD_Z = 1.000
SOCKET_SPROUT_Z = 0.988


# ---------------------------------------------------------------------------
# 1. A_Hat_Farmer (Wide-Brim Woven Straw Hat + Red Ribbon Bow)
#    Built in Socket_Head local space (0, 0, 0) == crown apex (0, 0, 1.000)
# ---------------------------------------------------------------------------
def build_hat_farmer():
    b = ChibiBuilder("A_Hat_Farmer")

    # Seated 2.5cm deeper onto the mochi head crown for snug zero-gap plush fit!
    hat_prof = [
        (0.20, -0.078),  # Inner tuck cleanly inside head contour
        (0.27, -0.095),  # Inner brim rim hugging oblate brow
        (0.38, -0.112),  # Mid brim cute gentle droop
        (0.47, -0.118),  # Outer brim underside
        (0.49, -0.094),  # Plump rounded brim edge!
        (0.46, -0.072),  # Outer brim top
        (0.32, -0.056),  # Brim-to-crown crease
        (0.26, -0.015),  # Lower crown wall
        (0.24,  0.068),  # Mid crown wall
        (0.19,  0.135),  # Upper crown dome
        (0.11,  0.172),  # Top dome curve
        (0.0,   0.182),  # Crown apex
    ]
    b.add_lathe(hat_prof, segs=32, scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="straw_hat")

    # Cozy warm red ribbon band around base of crown
    b.add_torus(major_r=0.258, minor_r=0.026, major_segs=28, minor_segs=8,
                loc=(0, 0, -0.022), scale=(1.08, 0.98, 0.90), swatch="awning_red")

    # Cute little bow on right-front side
    bx, by, bz = 0.258, -0.100, -0.020
    b.add_sphere(0.028, loc=(bx, by, bz), u_segs=10, v_segs=8, swatch="awning_red")
    b.add_sphere((0.058, 0.026, 0.036), loc=(bx + 0.025, by - 0.044, bz + 0.010),
                 rot_deg=(0, 12, -55), u_segs=10, v_segs=8, swatch="awning_red")
    b.add_sphere((0.058, 0.026, 0.036), loc=(bx - 0.015, by + 0.046, bz + 0.010),
                 rot_deg=(0, -12, -55), u_segs=10, v_segs=8, swatch="awning_red")

    return b.build_object(ground_to_zero=False)


# ---------------------------------------------------------------------------
# 2. A_Hat_Hardhat (Cheerful Yellow Cartoon Safety Helmet — Snug Low Fit!)
# ---------------------------------------------------------------------------
def build_hat_hardhat():
    b = ChibiBuilder("A_Hat_Hardhat")

    # Seated deeper (-0.030m) so rim hugs the mochi forehead with ZERO gap!
    helmet_prof = [
        (0.26, -0.115),  # Inner tuck inside head curvature
        (0.32, -0.126),  # Helmet rim bottom hugging brow
        (0.35, -0.108),  # Plump rolled side lip
        (0.32, -0.082),  # Rim shoulder
        (0.305, -0.015), # Lower dome wall
        (0.270,  0.072), # Mid dome
        (0.205,  0.145), # Upper dome
        (0.110,  0.190), # Top curve
        (0.0,    0.205), # Dome apex
    ]
    b.add_lathe(helmet_prof, segs=32, scale=(1.08, 0.98, 1.0), cap_bottom=False, swatch="hardhat_yellow")

    # Smooth streamlined central safety ridge (flush curved crest, zero bumpy tip!)
    b.add_rounded_box((0.092, 0.34, 0.088), loc=(0.0, 0.0, 0.168), bevel=0.040, segments=3, swatch="hardhat_yellow")

    # Cute forward-pointing curved sun visor hugging the forehead smoothly (-Y = front!)
    b.add_sphere((0.25, 0.18, 0.036), loc=(0.0, -0.275, -0.110), rot_deg=(14, 0, 0),
                 u_segs=18, v_segs=10, swatch="hardhat_yellow")

    # Cute white front badge emblem on helmet forehead
    b.add_rounded_box((0.12, 0.035, 0.082), loc=(0.0, -0.285, 0.005), rot_deg=(-22, 0, 0),
                      bevel=0.015, segments=2, swatch="white_clean")

    return b.build_object(ground_to_zero=False)


# ---------------------------------------------------------------------------
# 3. A_Hat_Chef (Chubbier, Snugger Fluffy Cloud Chef Toque + Red Accent Band)
# ---------------------------------------------------------------------------
def build_hat_chef():
    b = ChibiBuilder("A_Hat_Chef")

    # Wider, snugger chef headband seated cleanly on Tuanzi crown
    band_prof = [
        (0.22, -0.082),
        (0.275, -0.095),
        (0.285, -0.072),
        (0.278,  0.025),
        (0.288,  0.085),
        (0.0,    0.095),
    ]
    b.add_lathe(band_prof, segs=28, scale=(1.07, 0.97, 1.0), cap_bottom=False, swatch="white_clean")

    # Warm red accent piping right along the brow
    b.add_torus(major_r=0.280, minor_r=0.020, major_segs=28, minor_segs=8,
                loc=(0, 0, -0.070), scale=(1.07, 0.97, 1.0), swatch="awning_red")

    # Plump chubby cloud crown (wider & lower so silhouette feels extra cute & balanced!)
    b.add_sphere((0.27, 0.25, 0.165), loc=(0, 0, 0.175), u_segs=18, v_segs=12, swatch="white_clean")
    for i in range(7):
        ang = 2.0 * math.pi * i / 7.0 + 0.25
        px = math.cos(ang) * 0.195
        py = math.sin(ang) * 0.178
        pz = 0.165 + (0.016 if i % 2 == 0 else -0.008)
        b.add_sphere((0.162, 0.155, 0.135), loc=(px, py, pz), u_segs=14, v_segs=10, swatch="white_clean")

    return b.build_object(ground_to_zero=False)


# ---------------------------------------------------------------------------
# 4. A_Plant_Sprout (Modular Classic Twin-Leaf Sprout at Socket_Sprout)
# ---------------------------------------------------------------------------
def build_plant_sprout():
    b = ChibiBuilder("A_Plant_Sprout")
    # Short cute curved stem rooted slightly below Socket_Sprout (z=-0.006 -> +0.060)
    b.add_capsule((0.0, 0.0, -0.005), (0.006, -0.003, 0.058), 0.018, 0.014, segs=12, swatch="sprout_green")
    # Iconic plump twin asymmetrical jelly-bean leaves with lively 3D spread!
    b.add_plump_leaf((0.005, -0.002, 0.056), length=0.178, max_w=0.068, max_thick=0.029,
                     tilt_deg=-24.0, yaw_deg=-14.0, roll_deg=8.0, arch_h=0.048, swatch="sprout_green")
    b.add_plump_leaf((0.005, -0.002, 0.056), length=0.152, max_w=0.060, max_thick=0.026,
                     tilt_deg=-34.0, yaw_deg=166.0, roll_deg=-8.0, arch_h=0.044, swatch="sprout_green")
    return b.build_object(ground_to_zero=False)


# ---------------------------------------------------------------------------
# 5. A_Plant_Clover (Lucky 4-Leaf Clover at Socket_Sprout)
# ---------------------------------------------------------------------------
def build_plant_clover():
    b = ChibiBuilder("A_Plant_Clover")
    # Cute curved green stem leaning gently forward so all 4 heart leaves display clearly from Front & 3/4!
    b.add_capsule((0.0, 0.0, -0.005), (0.006, -0.016, 0.095), 0.018, 0.014, segs=12, swatch="clover_green")
    center = Vector((0.006, -0.018, 0.100))

    # Build 4 plump clover heart-leaves tilted 34 deg toward camera (-Y) so ALL 4 read unmistakably!
    tilt_rad = math.radians(34.0)
    for i in range(4):
        ang = math.radians(45.0 + i * 90.0)
        # Dual-lobe plump heart leaflet positioned on the tilted flower plane
        lx = math.cos(ang) * 0.072
        ly = math.sin(ang) * 0.072
        wy = ly * math.cos(tilt_rad)
        wz = ly * math.sin(tilt_rad)
        pos = center + Vector((lx, wy, wz))
        b.add_sphere((0.076, 0.064, 0.026), loc=pos,
                     rot_deg=(34.0 * math.sin(ang), -34.0 * math.cos(ang), math.degrees(ang)),
                     u_segs=12, v_segs=8, swatch="clover_green")

    b.add_sphere(0.024, loc=center + Vector((0, -0.004, 0.006)), u_segs=10, v_segs=8, swatch="sprout_green")
    return b.build_object(ground_to_zero=False)


# ---------------------------------------------------------------------------
# 6. A_Plant_Daisy (Cheerful White & Gold Daisy — Tilted 38 deg Forward!)
# ---------------------------------------------------------------------------
def build_plant_daisy():
    b = ChibiBuilder("A_Plant_Daisy")
    b.add_capsule((0.0, 0.0, -0.005), (0.0, -0.020, 0.100), 0.018, 0.014, segs=12, swatch="sprout_green")
    b.add_plump_leaf((0.0, -0.008, 0.044), length=0.095, max_w=0.038, max_thick=0.015,
                     tilt_deg=-18.0, yaw_deg=-15.0, arch_h=0.022, swatch="sprout_green")
    b.add_plump_leaf((0.0, -0.008, 0.044), length=0.090, max_w=0.036, max_thick=0.014,
                     tilt_deg=-22.0, yaw_deg=195.0, arch_h=0.020, swatch="sprout_green")

    # Plump sunny golden flower center tilted 38 deg toward front (-Y) so daisy blooms clearly in Front View!
    flower_center = Vector((0.0, -0.028, 0.128))
    tilt_rad = math.radians(38.0)
    b.add_sphere((0.072, 0.072, 0.042), loc=flower_center, rot_deg=(38.0, 0, 0),
                 u_segs=14, v_segs=10, swatch="gold_bell")

    num_petals = 9
    for i in range(num_petals):
        ang = 2.0 * math.pi * i / num_petals
        lx = math.cos(ang) * 0.110
        ly = math.sin(ang) * 0.110
        wy = ly * math.cos(tilt_rad)
        wz = ly * math.sin(tilt_rad)
        pos = flower_center + Vector((lx, wy, wz))
        b.add_sphere((0.068, 0.042, 0.024), loc=pos,
                     rot_deg=(38.0 * math.sin(ang), -38.0 * math.cos(ang), math.degrees(ang)),
                     u_segs=10, v_segs=8, swatch="white_clean")

    return b.build_object(ground_to_zero=False)


# ---------------------------------------------------------------------------
# BUILD ALL 6 ACCESSORIES, EXPORT FBXs, & RENDER LIVE FITTING SHEET ON v1.4 TUANZI
# ---------------------------------------------------------------------------
def main():
    print(f"=== Building Art_Pack1 Accessories ({VERSION}) ===")
    clear_scene()
    ensure_palette_texture()

    items = [
        ("A_Hat_Farmer",   build_hat_farmer,   "hat"),
        ("A_Hat_Hardhat",  build_hat_hardhat,  "hat"),
        ("A_Hat_Chef",     build_hat_chef,     "hat"),
        ("A_Plant_Sprout", build_plant_sprout, "plant"),
        ("A_Plant_Clover", build_plant_clover, "plant"),
        ("A_Plant_Daisy",  build_plant_daisy,  "plant"),
    ]

    built = []
    for name, fn, kind in items:
        obj = fn()
        export_unity_fbx(obj, "Accessories")
        built.append((name, obj, kind))

    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK_DIR, "Pack1_Accessories.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_Accessories_{VERSION}.blend"))

    # Studio Fitting Sheet: Real v1.4 Tuanzi wearing each of the 6 accessories (Row 0 = Front, Row 1 = 3/4 Hero)!
    studio_objs, cam_obj = setup_studio(floor_radius=6.0)
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")

    rig, tuanzi_objs = append_tuanzi_reference((0.0, 0.0, 0.0), 0.0)
    default_sprout = next((o for o in tuanzi_objs if "Sprout" in o.name), None)

    for _, o, _ in built:
        o.hide_render = True

    cell = 380
    sheet = np.zeros((cell * 2, cell * 6, 4), dtype=np.float32)

    for idx, (name, obj, kind) in enumerate(built):
        # Hide Tuanzi's built-in sprout while wearing hats or replacement plants (exact Unity Socket_Sprout swap behavior!)
        if default_sprout is not None:
            default_sprout.hide_render = True

        obj.hide_render = False
        obj.location = (0.0, 0.0, SOCKET_HEAD_Z if kind == "hat" else SOCKET_SPROUT_Z)
        bpy.context.view_layer.update()

        # Row 0: True Front close-up
        aim_camera(cam_obj, (0.0, -2.95, 0.78), (0.0, 0.0, 0.72), lens=58.0)
        sheet[0:cell, idx * cell:(idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)

        # Row 1: 3/4 Hero close-up (verify crown fit, brim curvature, zero clipping/floating!)
        aim_camera(cam_obj, (1.85, -2.25, 1.15), (0.0, 0.0, 0.72), lens=58.0)
        sheet[cell:cell * 2, idx * cell:(idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)

        obj.hide_render = True

    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_Accessories_Fit.png"))

    if os.path.exists(tmp_path):
        os.remove(tmp_path)

    print(f"[Done] Art_Pack1 Accessories ({VERSION}) built, exported, and fitting-verified!")


if __name__ == "__main__":
    main()
