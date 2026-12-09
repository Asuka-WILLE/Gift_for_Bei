"""
Art_Pack3 Building 1 — B_GardenVilla (4★ Luxury Storybook Garden Manor, 4x4 = 8.0m x 8.0m, 16 variants)
for 《唐唐笨笨团团镇》.

Distinct silhouette & zero-homogenization design:
  - Asymmetric L-shaped luxury garden manor with curved 2-story BAY TURRET on front-left,
    sunlit wrap-around stone garden terrace, rose-covered white lattice PERGOLA & tiny garden pond
    on front-right, sloped European hip/gable roofs with cute dormers, warm brick chimney & balcony!
  - Lv1: Single-story manor wing + octagonal turret + rose trellis garden patio (~4.8m)
  - Lv2: + second story wing + upper Juliette balcony + garden pond & pergola (~5.8m)
  - Lv3: + spire turret roof + dormer windows + string fairy lights & lush blossom tree (~6.8m)
  - Lv4: + grand manor conservatory side bay + ornate cupola finial + golden garden lanterns (~7.6m)
  - Footprint strictly centered <= 7.96m x 7.96m, grounded min_z >= -0.02m, 3 shared materials only.

Run via:
  D:/blender/blender.exe --background --python-exit-code 1 --python ArtSource/Pack3/scripts/build_b_garden_villa.py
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
    export_pack3_fbx,
    save_pack3_blend,
    audit_mesh_object,
    render_pack3_4views,
)

THEMES = {
    "A": {"wall": "cream_wall",  "roof": "roof_peach",  "trim": "white_clean", "stone": "stone_warm",
          "flower": "rose_red",  "tree": "sakura_pink", "tree2": "sakura_deep", "awning": "awning_red"},
    "B": {"wall": "plaza_cream", "roof": "lavender_purple", "trim": "white_clean", "stone": "stone_light",
          "flower": "lavender_purple", "tree": "sakura_pink", "tree2": "lavender_purple", "awning": "postman_blue"},
    "C": {"wall": "wall_mint",   "roof": "roof_sage",   "trim": "cream_wall",  "stone": "stone_warm",
          "flower": "tulip_yellow", "tree": "pine_tip", "tree2": "pine_mid", "awning": "candy_mint"},
    "D": {"wall": "wall_peach",  "roof": "roof_slate",  "trim": "white_clean", "stone": "sandstone",
          "flower": "tulip_coral", "tree": "sakura_pink", "tree2": "tulip_coral", "awning": "sakura_pink"},
}


def build_garden_villa(lv, var):
    name = f"B_GardenVilla_Lv{lv}_{var}"
    th = THEMES[var]
    b = Pack3Builder(name)

    # 1. Lush 4x4 courtyard pad with stone garden patio & hedge border (strictly <= 7.86m)
    z0 = b.add_plot_base(4, 4, lv, grass_margin=0.22, terrace_sw=th["stone"], accent_sw="plaza_cream")
    # Decorative curved garden hedge walls on back & sides
    for hx in (-3.45, 3.45):
        b.add_rounded_box((0.46, 5.4, 0.56), loc=(hx, 0.45, 0.34), bevel=0.14, swatch="hedge_dark")
    b.add_rounded_box((6.8, 0.46, 0.58), loc=(0.0, 3.45, 0.35), bevel=0.14, swatch="hedge_dark")

    # 2. Main luxury manor wing (back-center-right)
    w_main, d_main = 4.65, 3.10
    h_main = 2.35 if lv == 1 else (3.55 if lv == 2 else 3.95)
    mx, my = 0.55, 1.15
    b.add_chibi_wing((mx, my, z0), (w_main, d_main, h_main),
                     wall_sw=th["wall"], roof_sw=th["roof"], roof_style="hip" if lv >= 2 else "gable",
                     trim_sw=th["trim"], base_sw=th["stone"])

    # Front grand arched entrance door with warm stone portico & steps
    b.add_rounded_box((1.58, 0.52, 2.05), loc=(0.15, my - d_main * 0.5 - 0.14, z0 + 1.02),
                      bevel=0.08, swatch=th["trim"])
    b.add_arched_window((0.15, my - d_main * 0.5 - 0.38, z0 + 1.06), width=1.18, height=1.68,
                        frame_sw="wood_dark", glow_mat=1)
    b.add_rounded_box((1.92, 0.92, 0.18), loc=(0.15, my - d_main * 0.5 - 0.52, z0 + 2.15),
                      bevel=0.05, swatch=th["roof"])
    for px in (-0.72, 1.02):
        b.add_cylinder(0.085, 0.095, 2.08, segs=10, loc=(px, my - d_main * 0.5 - 0.78, z0 + 1.04),
                       swatch=th["trim"])
        b.add_lantern_orb((px, my - d_main * 0.5 - 0.86, z0 + 1.72), radius=0.12)

    # Tall windows & flower boxes on main manor facade
    b.add_tall_shop_window((1.92, my - d_main * 0.5 - 0.04, z0 + 1.25), width=1.22, height=1.28,
                           frame_sw=th["trim"], sill_sw="wood_light")
    b.add_flower_tuft((1.92, my - d_main * 0.5 - 0.28, z0 + 0.62), scale=0.68, flower_sw=th["flower"])

    if lv >= 2:
        # Upper floor balcony & glowing French doors!
        bz = z0 + 2.38
        b.add_rounded_box((2.55, 0.96, 0.16), loc=(1.10, my - d_main * 0.5 - 0.42, bz),
                          bevel=0.04, swatch=th["trim"])
        for rx in (-0.08, 0.50, 1.10, 1.70, 2.28):
            b.add_cylinder(0.042, 0.042, 0.58, segs=8, loc=(rx, my - d_main * 0.5 - 0.84, bz + 0.34),
                           swatch=th["trim"])
        b.add_rounded_box((2.52, 0.09, 0.08), loc=(1.10, my - d_main * 0.5 - 0.84, bz + 0.64),
                          bevel=0.025, swatch=th["trim"])
        b.add_arched_window((0.62, my - d_main * 0.5 - 0.04, bz + 0.76), width=0.92, height=1.24,
                            frame_sw=th["trim"])
        b.add_arched_window((1.75, my - d_main * 0.5 - 0.04, bz + 0.76), width=0.92, height=1.24,
                            frame_sw=th["trim"])

    # 3. Signature Front-Left Cylindrical Bay Turret (gives unmistakably luxurious villa silhouette!)
    tx, ty = -2.05, 0.45
    turret_r = 1.28
    turret_h = 3.15 + (lv - 1) * 0.72
    b.add_cylinder(turret_r + 0.12, turret_r + 0.10, 0.42, segs=18, loc=(tx, ty, z0 + 0.21),
                   bevel_caps=0.06, swatch=th["stone"])
    b.add_cylinder(turret_r, turret_r * 0.97, turret_h, segs=18, loc=(tx, ty, z0 + turret_h * 0.5),
                   bevel_caps=0.06, swatch=th["wall"])
    # Decorative cornice band
    b.add_torus(turret_r + 0.04, 0.08, major_segs=18, minor_segs=6, loc=(tx, ty, z0 + turret_h - 0.08),
                swatch=th["trim"])
    # Conical fairy-tale turret roof + golden finial
    roof_h = 1.65 + (lv - 1) * 0.24
    prof_cone = [
        (0.0, 0.0), (turret_r + 0.34, 0.0), (turret_r + 0.26, 0.22),
        (turret_r * 0.78, roof_h * 0.46), (turret_r * 0.32, roof_h * 0.82), (0.0, roof_h),
    ]
    b.add_lathe(prof_cone, segs=20, loc=(tx, ty, z0 + turret_h - 0.02), swatch=th["roof"])
    b.add_sphere(0.16, loc=(tx, ty, z0 + turret_h + roof_h + 0.08), u_segs=10, v_segs=8, swatch="gold_bell")

    # Arched turret windows around front/left
    for ang_deg in (-90, -142, -38):
        rad = math.radians(ang_deg)
        wx = tx + math.cos(rad) * (turret_r - 0.02)
        wy = ty + math.sin(rad) * (turret_r - 0.02)
        b.add_arched_window((wx, wy, z0 + 1.30), width=0.72, height=1.08,
                            rot_z_deg=ang_deg + 90.0, frame_sw=th["trim"])
        if lv >= 2:
            b.add_arched_window((wx, wy, z0 + 2.80), width=0.66, height=0.98,
                                rot_z_deg=ang_deg + 90.0, frame_sw=th["trim"])

    # 4. Cozy Warm Brick Chimney on back-right
    b.add_rounded_box((0.68, 0.68, h_main + 1.85), loc=(2.32, 2.15, z0 + (h_main + 1.85) * 0.5),
                      bevel=0.07, swatch="brick_warm")
    b.add_rounded_box((0.86, 0.86, 0.22), loc=(2.32, 2.15, z0 + h_main + 1.85),
                      bevel=0.04, swatch=th["stone"])

    # 5. Front-Right Garden Rose Pergola + Reflecting Pool (Lv2+) + Blossom Tree (Lv3+)
    px, py = 1.65, -2.02
    # Low stone pool rim & sparkling aqua water
    b.add_cylinder(1.08, 1.12, 0.28, segs=18, loc=(px, py, z0 + 0.10), bevel_caps=0.05, swatch=th["stone"])
    b.add_cylinder(0.88, 0.88, 0.14, segs=16, loc=(px, py, z0 + 0.18), swatch="water_clear")
    if lv >= 2:
        # Center tiny lotus fountain tier
        b.add_cylinder(0.24, 0.18, 0.58, segs=12, loc=(px, py, z0 + 0.42), swatch=th["trim"])
        b.add_sphere((0.34, 0.34, 0.14), loc=(px, py, z0 + 0.72), u_segs=12, v_segs=8, swatch="fairy_glow", mat_index=2)

    # White lattice garden pergola framing the front-left garden bench
    gx, gy = -2.05, -2.18
    for cx in (-0.95, 0.95):
        for cy in (-0.75, 0.75):
            b.add_cylinder(0.08, 0.08, 2.15, segs=8, loc=(gx + cx, gy + cy, z0 + 1.05), swatch=th["trim"])
    for cy in (-0.75, 0.0, 0.75):
        b.add_rounded_box((2.28, 0.12, 0.14), loc=(gx, gy + cy, z0 + 2.16), bevel=0.03, swatch=th["trim"])
    for cx in (-0.95, -0.32, 0.32, 0.95):
        b.add_rounded_box((0.12, 1.88, 0.12), loc=(gx + cx, gy, z0 + 2.24), bevel=0.03, swatch=th["trim"])
    # Climbing roses & garden bench under pergola
    for fx, fy in ((-0.75, -0.55), (0.75, -0.55), (0.0, 0.55)):
        b.add_flower_tuft((gx + fx, gy + fy, z0 + 2.30), scale=0.82, flower_sw=th["flower"], leaf_sw="clover_green")
    b.add_rounded_box((1.28, 0.46, 0.12), loc=(gx, gy + 0.10, z0 + 0.40), bevel=0.03, swatch="wood_light")
    b.add_rounded_box((1.28, 0.10, 0.42), loc=(gx, gy + 0.32, z0 + 0.62), bevel=0.03, swatch="wood_light")

    if lv >= 3:
        # Blooming garden tree + draped fairy lights across garden courtyard!
        b.add_garden_tree((-2.85, -1.05, z0), trunk_h=1.55, canopy_r=0.82,
                          leaf_sw=th["tree"], leaf_sw2=th["tree2"], lean=(0.25, -0.10))
        b.add_festoon_lights((gx + 0.95, gy - 0.75, z0 + 2.12), (px + 0.85, py - 0.55, z0 + 1.95),
                             count=6, sag=0.28)
        b.add_cylinder(0.065, 0.08, 2.0, segs=8, loc=(px + 0.85, py - 0.55, z0 + 1.0), swatch="iron_dark")
        b.add_lantern_orb((px + 0.85, py - 0.55, z0 + 2.08), radius=0.15, glow_mat=1)

    if lv >= 4:
        # Grand dormer gable + glowing garden cupola skylight on main roof!
        dz = z0 + h_main + 0.58
        b.add_rounded_box((1.45, 1.12, 1.05), loc=(mx, my - 0.75, dz), bevel=0.08, swatch=th["wall"])
        b.add_rounded_box((1.66, 1.25, 0.38), loc=(mx, my - 0.75, dz + 0.68), bevel=0.08,
                          swatch=th["roof"], taper_top=0.18)
        b.add_arched_window((mx, my - 1.32, dz), width=0.86, height=0.78, frame_sw=th["trim"], glow_mat=2)

    # Front flowering border bushes along courtyard edge
    for bx in (-3.05, -0.82, 2.95):
        b.add_flower_tuft((bx, -3.28, 0.14), scale=0.85, flower_sw=th["flower"], leaf_sw="clover_green")

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Art_Pack3 B_GardenVilla (16 variants, {VERSION}) ===")
    clear_scene()
    sync_pack3_palette_texture()

    all_objs = []
    preview_entries = []
    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = build_garden_villa(lv, var)
            info = audit_mesh_object(obj, max_width=7.96, max_depth=7.96)
            export_pack3_fbx(obj, "Buildings")
            all_objs.append(obj)
            if var == "A":
                preview_entries.append((obj, 13.5, 2.6 + lv * 0.35))
            if lv == 4:
                print(f"  {obj.name}: size=({info['dx']:.2f},{info['dy']:.2f},{info['dz']:.2f})m tris={info['tris']}")

    save_pack3_blend("Pack3_B_GardenVilla.blend")
    render_pack3_4views(preview_entries, "Preview_B_GardenVilla_4Views.png")
    print("[Done] B_GardenVilla 16 variants complete!")


if __name__ == "__main__":
    main()
