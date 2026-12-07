"""
Art_Pack1 v2.1 — 4 Animal & Farm Habitat StreetProps
(E_Prop_ChickenCoop, E_Prop_PetHouse, E_Prop_BirdhousePost, E_Prop_WaterTrough)
Exports to UnityExport/Pack1/Environment/StreetProps/*.fbx and renders a studio QA sheet.
"""
import os
import sys
import math
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack1_common import (
    ChibiBuilder,
    PREVIEW_DIR,
    clear_scene,
    ensure_palette_texture,
    export_unity_fbx,
    append_tuanzi_reference,
    setup_studio,
    aim_camera,
    render_to_numpy,
    save_sheet_png,
)


def build_prop_11_chicken_coop():
    """Elevated miniature wooden Chicken Coop with straw nest, eggs & slatted ramp (2x2m sub-grid)."""
    b = ChibiBuilder("E_Prop_ChickenCoop")
    # 4 sturdy oak legs
    for sx in (-0.52, 0.52):
        for sy in (-0.42, 0.42):
            b.add_rounded_box((0.12, 0.12, 0.38), loc=(sx, sy, 0.19), bevel=0.02, swatch="wood_mid")
    # Main honey-wood coop box + pitched gable infill (tucked cleanly under ridge)
    b.add_rounded_box((1.18, 0.98, 0.72), loc=(0, 0, 0.72), bevel=0.04, swatch="wood_light")
    b.add_rounded_box((0.66, 0.96, 0.36), loc=(0, 0, 1.05), rot_deg=(0, 45, 0), bevel=0.02, swatch="wood_light")
    # Pitched cozy red shingle roof (2 sloped slabs + ridge beam)
    for s in (-1, 1):
        b.add_rounded_box((0.82, 1.18, 0.11), loc=(s * 0.34, 0, 1.24),
                          rot_deg=(0, s * 28, 0), bevel=0.03, swatch="roof_caramel")
    b.add_cylinder(0.065, 0.065, 1.20, segs=12, loc=(0, 0, 1.41), rot_deg=(90, 0, 0), bevel_caps=0.02, swatch="wood_dark")
    # Dark arched entrance doorway + wooden slatted ramp down to ground!
    b.add_rounded_box((0.38, 0.08, 0.44), loc=(-0.10, -0.49, 0.64), bevel=0.02, swatch="wood_dark")
    b.add_rounded_box((0.46, 0.06, 0.08), loc=(-0.10, -0.50, 0.87), bevel=0.02, swatch="cream_wall")
    b.add_rounded_box((0.36, 0.78, 0.06), loc=(-0.10, -0.78, 0.21), rot_deg=(28, 0, 0), bevel=0.015, swatch="wood_mid")
    for k in range(4):
        t = k / 3.0
        b.add_rounded_box((0.34, 0.05, 0.035), loc=(-0.10, -0.56 - t * 0.45, 0.36 - t * 0.24),
                          rot_deg=(28, 0, 0), bevel=0.008, swatch="wood_light")
    # Side open nesting box with golden straw & 3 plump white eggs!
    b.add_rounded_box((0.34, 0.62, 0.28), loc=(0.72, 0.02, 0.56), bevel=0.025, swatch="wood_mid")
    b.add_sphere((0.15, 0.25, 0.08), loc=(0.72, 0.02, 0.68), u_segs=12, v_segs=8, swatch="wheat_gold")
    for ey in (-0.11, 0.02, 0.14):
        b.add_sphere((0.052, 0.048, 0.065), loc=(0.73, ey, 0.74), u_segs=10, v_segs=8, swatch="white_clean")
    return b.build_object(ground_to_zero=True)


def build_prop_12_pet_house():
    """Cozy red-roofed Pet House with bone crest and pastel blue food bowl (2x2m sub-grid)."""
    b = ChibiBuilder("E_Prop_PetHouse")
    # Wooden deck base
    b.add_rounded_box((1.36, 1.24, 0.10), loc=(0, 0, 0.05), bevel=0.025, swatch="wood_mid")
    # Cream cottage walls + solid triangular roof gable infill (tucked cleanly under ridge)
    b.add_rounded_box((1.08, 1.02, 0.68), loc=(0, 0.04, 0.44), bevel=0.04, swatch="cream_wall")
    b.add_rounded_box((0.64, 1.00, 0.36), loc=(0, 0.04, 0.78), rot_deg=(0, 45, 0), bevel=0.02, swatch="cream_wall")
    # Corner wood trim posts
    for sx in (-0.52, 0.52):
        for sy in (-0.45, 0.53):
            b.add_rounded_box((0.10, 0.10, 0.70), loc=(sx, sy, 0.45), bevel=0.02, swatch="wood_light")
    # Bright strawberry-red pitched roof
    for s in (-1, 1):
        b.add_rounded_box((0.80, 1.26, 0.12), loc=(s * 0.34, 0.04, 0.96),
                          rot_deg=(0, s * 32, 0), bevel=0.03, swatch="mushroom_red")
    b.add_cylinder(0.065, 0.065, 1.28, segs=12, loc=(0, 0.04, 1.15), rot_deg=(90, 0, 0), bevel_caps=0.02, swatch="white_clean")
    # Warm dark entrance opening + cute white bone emblem above!
    b.add_rounded_box((0.46, 0.10, 0.48), loc=(0, -0.46, 0.34), bevel=0.03, swatch="wood_dark")
    b.add_cylinder(0.23, 0.23, 0.10, segs=16, loc=(0, -0.46, 0.55), rot_deg=(90, 0, 0), bevel_caps=0.02, swatch="wood_dark")
    # Bone badge
    b.add_capsule((-0.11, -0.50, 0.88), (0.11, -0.50, 0.88), 0.030, 0.030, segs=8, swatch="white_clean")
    for sx in (-0.12, 0.12):
        for sz in (0.855, 0.905):
            b.add_sphere(0.032, loc=(sx, -0.50, sz), u_segs=8, v_segs=6, swatch="white_clean")
    # Cute pastel sky-blue food bowl filled with golden kibble beside door!
    b.add_cylinder(0.18, 0.14, 0.11, segs=16, loc=(0.48, -0.44, 0.15), bevel_caps=0.02, swatch="sky_pastel")
    b.add_sphere((0.12, 0.12, 0.045), loc=(0.48, -0.44, 0.20), u_segs=10, v_segs=8, swatch="bread_crust")
    return b.build_object(ground_to_zero=True)


def build_prop_13_birdhouse_post():
    """Tall garden pastel Birdhouse Post with peach roof, perch & flower tuft (1x1m sub-grid)."""
    b = ChibiBuilder("E_Prop_BirdhousePost")
    # Grassy floral stone base
    b.add_cylinder(0.26, 0.22, 0.12, segs=14, loc=(0, 0, 0.06), bevel_caps=0.03, swatch="stone_light")
    b.add_sphere((0.10, 0.10, 0.07), loc=(-0.18, -0.10, 0.11), u_segs=10, v_segs=8, swatch="clover_green")
    b.add_sphere(0.048, loc=(-0.21, -0.13, 0.16), u_segs=8, v_segs=6, swatch="sakura_pink")
    # Cream painted wooden post
    b.add_cylinder(0.072, 0.062, 1.52, segs=12, loc=(0, 0, 0.84), bevel_caps=0.02, swatch="cream_wall")
    b.add_rounded_box((0.46, 0.46, 0.07), loc=(0, 0, 1.58), bevel=0.02, swatch="wood_light")
    # Miniature pastel mint bird cottage
    b.add_rounded_box((0.40, 0.38, 0.42), loc=(0, 0, 1.82), bevel=0.03, swatch="wall_mint")
    for s in (-1, 1):
        b.add_rounded_box((0.34, 0.50, 0.075), loc=(s * 0.14, 0, 2.09),
                          rot_deg=(0, s * 34, 0), bevel=0.02, swatch="roof_peach")
    b.add_sphere(0.055, loc=(0, 0, 2.22), u_segs=10, v_segs=8, swatch="gold_bell")
    # Round entrance hole + wooden perch peg
    b.add_cylinder(0.072, 0.072, 0.06, segs=14, loc=(0, -0.185, 1.85), rot_deg=(90, 0, 0), bevel_caps=0.01, swatch="wood_dark")
    b.add_cylinder(0.018, 0.016, 0.14, segs=8, loc=(0, -0.24, 1.74), rot_deg=(90, 0, 0), bevel_caps=0.006, swatch="wood_mid")
    return b.build_object(ground_to_zero=True)


def build_prop_14_water_trough():
    """Chunky oak Farm Water Trough with sparkling aqua water & golden hay bale (2x1m sub-grid)."""
    b = ChibiBuilder("E_Prop_WaterTrough")
    # Sturdy timber legs
    for sx in (-0.62, 0.32):
        b.add_rounded_box((0.14, 0.68, 0.22), loc=(sx, 0, 0.11), bevel=0.025, swatch="wood_dark")
    # Main trough basin walls (hollow look via rim + recessed water plane)
    b.add_rounded_box((1.24, 0.72, 0.46), loc=(-0.15, 0, 0.42), bevel=0.04, swatch="wood_mid")
    # Iron corner straps
    for sx in (-0.64, 0.34):
        b.add_rounded_box((0.06, 0.75, 0.40), loc=(sx, 0, 0.42), bevel=0.015, swatch="iron_dark")
    # Sparkling pastel water surface sitting neatly in top rim
    b.add_rounded_box((1.06, 0.54, 0.08), loc=(-0.15, 0, 0.635), bevel=0.02, swatch="water_clear")
    b.add_sphere((0.14, 0.08, 0.02), loc=(-0.38, -0.06, 0.675), u_segs=10, v_segs=6, swatch="white_clean")
    # Mini golden hay bale resting snugly at right end!
    b.add_rounded_box((0.46, 0.56, 0.44), loc=(0.66, 0.02, 0.22), rot_deg=(0, 0, 8), bevel=0.06, swatch="wheat_gold")
    for sy in (-0.14, 0.14):
        b.add_rounded_box((0.48, 0.04, 0.46), loc=(0.66, 0.02 + sy, 0.22), rot_deg=(0, 0, 8), bevel=0.01, swatch="awning_red")
    return b.build_object(ground_to_zero=True)


def main():
    ensure_palette_texture()
    clear_scene()

    props = [
        build_prop_11_chicken_coop(),
        build_prop_12_pet_house(),
        build_prop_13_birdhouse_post(),
        build_prop_14_water_trough(),
    ]
    for obj in props:
        export_unity_fbx(obj, os.path.join("Environment", "StreetProps"))

    # Studio QA Sheet with 1.0m Tuanzi scale reference
    xs = (-3.1, -1.05, 0.80, 2.45)
    for obj, x in zip(props, xs):
        obj.location = (x, 0.0, 0.0)
        obj.rotation_euler = (0.0, 0.0, math.radians(-18.0))
    rig, t_objs = append_tuanzi_reference(location=(4.05, 0.0, 0.0), rot_z_deg=-20.0)

    studio_objs, cam = setup_studio(floor_radius=18.0, floor_color=(0.62, 0.86, 0.58, 1.0))
    aim_camera(cam, (0.45, -10.8, 4.4), (0.45, 0.0, 0.85), lens=44.0)

    tmp_png = os.path.join(PREVIEW_DIR, "_tmp_habitats_render.png")
    img_arr = render_to_numpy(1440, 680, tmp_png)
    save_sheet_png(img_arr, os.path.join(PREVIEW_DIR, "Preview_Pack1_AnimalHabitats_4.png"))
    if os.path.exists(tmp_png):
        os.remove(tmp_png)

    print("[Pack1 Habitats] Exported 4/4 animal habitat prop FBXs successfully!")


if __name__ == "__main__":
    main()
