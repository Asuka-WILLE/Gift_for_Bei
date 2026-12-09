"""
Art_Pack3 Building 3 — B_OnsenBathhouse (4★ Open-Air Hot Spring Ryokan & Cypress Bath Pool, 5x4 = 10.0m x 8.0m, 16 variants)
for 《唐唐笨笨团团镇》.

Distinct silhouette & zero-homogenization design:
  - Footprint: 5x4 primary cells = 10.0m (X) x 8.0m (Y), strictly centered <= 9.96m x 7.96m!
  - LEFT HALF (x in [-4.5, -0.3]): Warm Japanese-chibi hinoki timber ryokan bathhouse pavilion with
    layered upturned irimoya tiled roof, glowing shoji screens (WindowGlow), warm red/sakura noren
    entrance curtain, hanging red/gold paper lanterns, and wooden porch deck.
  - RIGHT HALF (x in [0.25, 4.45]): UNOBSTRUCTED OPEN-AIR HOT SPRING POOL!
      * Raised timber/river-stone bath rim around a big sparkling turquoise-aqua water pool
        (center at Blender x=+2.30, y=-0.35, inner pool ~3.2m x 3.6m, water surface z = 0.68m!).
      * Rock waterfall & bamboo water spout (shishi-odoshi) on the back-right pool edge pouring
        glistening water into the bath!
      * Arching Japanese maple / sakura blossom tree shading the back-right rocks (kept high & back
        so all 4 Tuanzi bath seats remain 100% clearly visible from the oblique 35° diorama camera!).
      * Cute wooden hinoki bath buckets, stools & stone lanterns beside the pool.
      * 4 Clear Bathing Seat Coordinates (Blender local, ground z=0 -> Unity local with meshYawOffset=180°):
          Blender: (1.55, -1.05, 0.22), (3.05, -1.05, 0.22), (1.55, 0.35, 0.22), (3.05, 0.35, 0.22)
          -> Water surface is at z=0.68m, so a 1.0m Tuanzi placed at y=0.18..0.24m sits neck-deep in
             steaming turquoise water with its cute (^▽^) face & folded OnsenTowel beaming above!

Run via:
  D:/blender/blender.exe --background --python-exit-code 1 --python ArtSource/Pack3/scripts/build_b_onsen_bathhouse.py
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
    "A": {"wood": "wood_light", "beam": "wood_dark", "wall": "cream_wall", "roof": "roof_slate",
          "noren": "postman_blue", "tree": "sakura_pink", "tree2": "sakura_deep", "stone": "stone_mid"},
    "B": {"wood": "wood_mid", "beam": "wood_dark", "wall": "butter_wall", "roof": "iron_dark",
          "noren": "awning_red", "tree": "maple_orange", "tree2": "maple_red", "stone": "stone_mid"},
    "C": {"wood": "wood_light", "beam": "wood_mid", "wall": "wall_mint", "roof": "roof_sage",
          "noren": "roof_sage", "tree": "pine_tip", "tree2": "pine_mid", "stone": "stone_light"},
    "D": {"wood": "wood_light", "beam": "iron_dark", "wall": "plaza_cream", "roof": "merchant_velvet",
          "noren": "merchant_velvet", "tree": "sakura_pink", "tree2": "lavender_purple", "stone": "stone_warm"},
}


def add_japanese_roof(b, loc, sx, sy, h, roof_sw, trim_sw="wood_dark"):
    """Curved wide-eave irimoya hip-and-gable Japanese tiled roof."""
    x, y, z = loc
    # Lower flared hip skirt
    b.add_rounded_box((sx + 0.95, sy + 0.95, h * 0.56), loc=(x, y, z + h * 0.28),
                      bevel=0.14, swatch=roof_sw, taper_top=0.58)
    # Upper gable crown
    b.add_rounded_box((sx * 0.68, sy * 0.62, h * 0.62), loc=(x, y, z + h * 0.72),
                      bevel=0.12, swatch=roof_sw, taper_top=0.16)
    # Decorative ridge beam with upturned gold end caps
    b.add_capsule((x - sx * 0.38, y, z + h * 1.04), (x + sx * 0.38, y, z + h * 1.04),
                  0.11, 0.11, segs=10, swatch=trim_sw)
    for ex in (-sx * 0.40, sx * 0.40):
        b.add_sphere((0.14, 0.14, 0.18), loc=(x + ex, y, z + h * 1.12), u_segs=8, v_segs=6, swatch="gold_bell")


def add_stone_lantern(b, loc, scale=1.0):
    """Traditional Japanese stone toro garden lantern with warm inner glow."""
    x, y, z = loc
    s = scale
    b.add_cylinder(0.28 * s, 0.22 * s, 0.22 * s, segs=8, loc=(x, y, z + 0.11 * s), swatch="stone_mid")
    b.add_cylinder(0.13 * s, 0.11 * s, 0.56 * s, segs=8, loc=(x, y, z + 0.48 * s), swatch="stone_light")
    b.add_rounded_box((0.38 * s, 0.38 * s, 0.10 * s), loc=(x, y, z + 0.80 * s), bevel=0.025, swatch="stone_mid")
    b.add_rounded_box((0.26 * s, 0.26 * s, 0.32 * s), loc=(x, y, z + 1.00 * s), bevel=0.03,
                      swatch="window_glow", mat_index=1)
    b.add_rounded_box((0.52 * s, 0.52 * s, 0.20 * s), loc=(x, y, z + 1.24 * s), bevel=0.05,
                      swatch="stone_mid", taper_top=0.22)
    b.add_sphere(0.08 * s, loc=(x, y, z + 1.38 * s), u_segs=8, v_segs=6, swatch="stone_light")


def build_onsen_bathhouse(lv, var):
    name = f"B_OnsenBathhouse_Lv{lv}_{var}"
    th = THEMES[var]
    b = Pack3Builder(name)

    # 1. Grounded 5x4 courtyard base (9.76m x 7.76m <= 9.96m x 7.96m)
    z0 = b.add_plot_base(5, 4, lv, grass_margin=0.22, terrace_sw="stone_warm", accent_sw="wood_light", has_steps=False)
    # Front stone stepping-stone path leading to ryokan porch & bath garden
    for sx in (-2.4, -1.6, -0.8, 0.2):
        b.add_cylinder(0.36, 0.38, 0.10, segs=12, loc=(sx, -3.12, 0.11), bevel_caps=0.03, swatch="stone_light")

    # 2. LEFT PAVILION: Cozy Hinoki Wood Ryokan Inn (x in [-4.35, -0.45], y in [-2.35, 2.55])
    px, py = -2.40, 0.25
    pw, pd = 3.65, 4.35
    ph = 2.35 if lv == 1 else (3.35 if lv == 2 else 3.75)

    # Raised wooden veranda deck (engawa)
    b.add_rounded_box((pw + 0.55, pd + 0.55, 0.26), loc=(px, py, z0 + 0.13), bevel=0.06, swatch=th["wood"])
    # Main ground-floor pavilion walls with timber framing
    b.add_rounded_box((pw, pd, 2.25), loc=(px, py, z0 + 0.26 + 1.125), bevel=0.10, swatch=th["wall"])
    for cx in (-pw * 0.48, pw * 0.48):
        for cy in (-pd * 0.48, 0.0, pd * 0.48):
            b.add_rounded_box((0.18, 0.18, 2.30), loc=(px + cx, py + cy, z0 + 0.26 + 1.15),
                              bevel=0.03, swatch=th["beam"])

    # Glowing shoji sliding doors & traditional split NOREN curtain at front (-Y)
    fy = py - pd * 0.5
    b.add_tall_shop_window((px, fy - 0.04, z0 + 1.28), width=1.85, height=1.68, frame_sw=th["beam"])
    # 4-panel noren curtain hanging in front of entrance
    for i in range(4):
        nx = px - 0.66 + i * 0.44
        b.add_rounded_box((0.36, 0.07, 0.62), loc=(nx, fy - 0.24, z0 + 1.88), bevel=0.02, swatch=th["noren"])
        b.add_sphere(0.08, loc=(nx, fy - 0.28, z0 + 1.88), u_segs=8, v_segs=6, swatch="white_clean")
    # Warm glowing red/gold entrance lanterns
    for lx in (px - 1.35, px + 1.35):
        b.add_lantern_orb((lx, fy - 0.35, z0 + 1.98), radius=0.19, cap_sw="iron_dark", glow_mat=1)
    # Glowing shoji windows facing the open-air bath (+X)
    b.add_tall_shop_window((px + pw * 0.5 + 0.04, py - 0.65, z0 + 1.28), width=1.55, height=1.42,
                           rot_z_deg=90, frame_sw=th["beam"])
    b.add_tall_shop_window((px + pw * 0.5 + 0.04, py + 0.95, z0 + 1.28), width=1.35, height=1.42,
                           rot_z_deg=90, frame_sw=th["beam"])

    # Roof & optional upper 2nd floor ryokan story (Lv2+)
    if lv == 1:
        add_japanese_roof(b, (px, py, z0 + 2.48), pw, pd, 1.48, th["roof"], th["beam"])
    else:
        # Lower eaves skirt
        b.add_rounded_box((pw + 0.85, pd + 0.85, 0.24), loc=(px, py, z0 + 2.52), bevel=0.07,
                          swatch=th["roof"], taper_top=0.82)
        # Upper 2nd floor tea/rest room
        uw, ud, uh = pw * 0.78, pd * 0.76, ph - 2.25
        b.add_rounded_box((uw, ud, uh), loc=(px, py + 0.15, z0 + 2.58 + uh * 0.5), bevel=0.08, swatch=th["wall"])
        b.add_tall_shop_window((px, py + 0.15 - ud * 0.5 - 0.04, z0 + 2.58 + uh * 0.5),
                               width=1.45, height=uh * 0.66, frame_sw=th["beam"])
        b.add_tall_shop_window((px + uw * 0.5 + 0.04, py + 0.15, z0 + 2.58 + uh * 0.5),
                               width=1.45, height=uh * 0.66, rot_z_deg=90, frame_sw=th["beam"])
        add_japanese_roof(b, (px, py + 0.15, z0 + 2.56 + uh), uw, ud, 1.55 + (lv - 2) * 0.18, th["roof"], th["beam"])

    # 3. RIGHT HALF: UNOBSTRUCTED OPEN-AIR CYPRESS & BOULDER HOT SPRING BATH POOL!
    # Pool center (2.30, -0.35), outer ~3.95m x 4.45m, water surface z = 0.68m
    bx, by = 2.30, -0.35
    pool_w, pool_d = 3.72, 4.10
    rim_h = 0.66
    # Hinoki wooden bath deck around pool
    b.add_rounded_box((pool_w + 0.78, pool_d + 0.78, 0.18), loc=(bx, by, z0 + 0.09), bevel=0.05, swatch=th["wood"])
    # 4 thick curved cypress timber walls enclosing the sunken hot spring basin
    wall_t = 0.36
    b.add_rounded_box((pool_w, wall_t, rim_h), loc=(bx, by - pool_d * 0.5 + wall_t * 0.5, z0 + rim_h * 0.5),
                      bevel=0.07, swatch=th["wood"])
    b.add_rounded_box((pool_w, wall_t, rim_h), loc=(bx, by + pool_d * 0.5 - wall_t * 0.5, z0 + rim_h * 0.5),
                      bevel=0.07, swatch=th["wood"])
    b.add_rounded_box((wall_t, pool_d - wall_t, rim_h), loc=(bx - pool_w * 0.5 + wall_t * 0.5, by, z0 + rim_h * 0.5),
                      bevel=0.07, swatch=th["wood"])
    b.add_rounded_box((wall_t, pool_d - wall_t, rim_h), loc=(bx + pool_w * 0.5 - wall_t * 0.5, by, z0 + rim_h * 0.5),
                      bevel=0.07, swatch=th["wood"])
    # Pool floor (submerged darker aqua stone) & sparkling turquoise hot-spring water surface at z=0.68m!
    b.add_rounded_box((pool_w - 0.58, pool_d - 0.58, 0.16), loc=(bx, by, z0 + 0.12), bevel=0.03, swatch="water_deep")
    b.add_rounded_box((pool_w - 0.62, pool_d - 0.62, 0.10), loc=(bx, by, 0.65), bevel=0.02, swatch="water_clear")
    # Floating pale yuzu fruits & subtle foam ripple rings on water surface!
    for yx, yy in ((bx - 0.15, by - 0.25), (bx + 0.52, by + 0.85), (bx - 0.65, by + 0.92)):
        b.add_sphere(0.09, loc=(yx, yy, 0.71), u_segs=8, v_segs=6, swatch="tulip_yellow")

    # Natural smooth river boulders along back & right edge of hot spring
    rocks = [
        (bx + 1.55, by + 1.75, 0.62, 0.68, 0.56, 0.52),
        (bx + 0.65, by + 2.05, 0.58, 0.72, 0.54, 0.48),
        (bx - 0.55, by + 2.02, 0.54, 0.62, 0.50, 0.44),
        (bx + 1.82, by + 0.78, 0.48, 0.52, 0.58, 0.40),
        (bx + 1.85, by - 1.55, 0.42, 0.48, 0.46, 0.34),
    ]
    for rx, ry, rz, sx, sy, sz in rocks:
        b.add_sphere((sx, sy, sz), loc=(rx, ry, z0 + rz * 0.65), u_segs=10, v_segs=8, swatch=th["stone"])

    # Iconic Bamboo Water Spout (Shishi-odoshi) pouring sparkling hot spring water into back of pool!
    b.add_cylinder(0.08, 0.08, 1.35, segs=10, loc=(bx + 0.35, by + 2.05, z0 + 0.72), swatch="sprout_green")
    b.add_capsule((bx + 0.35, by + 2.10, z0 + 1.24), (bx + 0.35, by + 1.35, z0 + 1.06),
                  0.075, 0.068, segs=10, swatch="sprout_green")
    # Sparkling falling water stream + white splash foam!
    b.add_capsule((bx + 0.35, by + 1.32, z0 + 1.02), (bx + 0.35, by + 1.25, 0.68),
                  0.055, 0.085, segs=8, swatch="fairy_glow", mat_index=2)
    b.add_torus(0.24, 0.045, major_segs=14, minor_segs=6, loc=(bx + 0.35, by + 1.25, 0.70), swatch="white_clean")

    # Cute wooden bath buckets & hinoki bathing stools along front deck
    for kx, ky in ((bx - 1.52, by - 2.25), (bx + 1.22, by - 2.28)):
        b.add_cylinder(0.18, 0.21, 0.22, segs=12, loc=(kx, ky, z0 + 0.28), bevel_caps=0.02, swatch="wood_light")
        b.add_torus(0.20, 0.018, major_segs=12, minor_segs=6, loc=(kx, ky, z0 + 0.32), swatch="copper_warm")
    # Bamboo privacy fence behind the bath garden (back +Y & right +X only — front stays wide open!)
    for i in range(11):
        fx = 0.05 + i * 0.43
        b.add_cylinder(0.06, 0.06, 1.78, segs=8, loc=(fx, 3.25, z0 + 0.89), swatch="straw_hat")
    b.add_rounded_box((4.65, 0.10, 0.12), loc=(2.25, 3.25, z0 + 1.48), bevel=0.02, swatch="wood_mid")
    b.add_rounded_box((4.65, 0.10, 0.12), loc=(2.25, 3.25, z0 + 0.58), bevel=0.02, swatch="wood_mid")

    # Stone Japanese garden lantern beside front-right of pool
    add_stone_lantern(b, (4.02, -2.52, z0), scale=0.92)

    if lv >= 2:
        # Scenic arching Japanese blossom/maple tree behind back-right rocks (frames the pool without blocking view!)
        b.add_garden_tree((3.72, 2.38, z0 + 0.15), trunk_h=2.15, canopy_r=1.08,
                          leaf_sw=th["tree"], leaf_sw2=th["tree2"], lean=(-0.55, -0.45))

    if lv >= 3:
        # Traditional wooden torii-style entry archway & extra warm festoon lanterns over bath deck
        b.add_cylinder(0.12, 0.12, 2.45, segs=10, loc=(0.25, -2.75, z0 + 1.22), swatch=th["beam"])
        b.add_cylinder(0.12, 0.12, 2.45, segs=10, loc=(4.22, -2.75, z0 + 1.22), swatch=th["beam"])
        b.add_festoon_lights((0.25, -2.75, z0 + 2.38), (4.22, -2.75, z0 + 2.38), count=6, sag=0.25)

    if lv >= 4:
        # Grand golden bathhouse crest lantern on upper roof + bamboo steam pavilion corner pergola
        b.add_lantern_orb((px, py - pd * 0.35, z0 + ph + 0.95), radius=0.24, cap_sw="gold_bell", glow_mat=2)
        add_stone_lantern(b, (-0.12, 2.72, z0), scale=0.88)

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Art_Pack3 B_OnsenBathhouse (5x4, 16 variants, {VERSION}) ===")
    clear_scene()
    sync_pack3_palette_texture()

    preview_entries = []
    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = build_onsen_bathhouse(lv, var)
            info = audit_mesh_object(obj, max_width=9.96, max_depth=7.96)
            export_pack3_fbx(obj, "Buildings")
            if var == "A":
                preview_entries.append((obj, 15.0, 2.4 + lv * 0.25))
            if lv == 4:
                print(f"  {obj.name}: size=({info['dx']:.2f},{info['dy']:.2f},{info['dz']:.2f})m tris={info['tris']}")

    save_pack3_blend("Pack3_B_OnsenBathhouse.blend")
    render_pack3_4views(preview_entries, "Preview_B_OnsenBathhouse_4Views.png")
    print("[Done] B_OnsenBathhouse 16 variants complete!")


if __name__ == "__main__":
    main()
