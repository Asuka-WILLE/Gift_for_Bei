"""
Art_Pack2 Batch 2 Building 3 — B_MilkTeaShop Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 8.0m x 6.0m (4x3 primary 2m grid cells; geometry strictly centered <= 7.96m x 5.96m)
  - Scale: Calibrated for 1.0m Tuanzi Patissiers (doorway ~1.64 - 1.76m)
  - Signature silhouette: GIANT BOBA MILK TEA CUP rooftop crown (chunky pastel cup with dark cocoa
    tapioca boba pearls, domed whipped-cream lid & giant diagonal striped boba straw!),
    wide glowing order-pickup window with boba cups on ledge, candy awnings & dessert patio!
  - Progression:
      Lv1: Cozy bubble-tea & dessert stand + giant rooftop boba cup + striped canopy + menu stand (~4.0 - 4.5m)
      Lv2: Expanded sweet parlor + side pastry kiosk + outdoor cafe umbrella seat + boba counter (~4.8 - 5.4m)
      Lv3: Two-story storybook boba tearoom + upper sweet balcony + glowing dessert windows (~5.8 - 6.5m)
      Lv4: Grand Fairytale Boba & Dessert Palace + twin sweet bay towers + giant boba crown + lanterns (~6.7 - 7.6m)
  - Variants A / B / C / D:
      A: Brown-Sugar Boba Milk Tea House (butter wall + caramel roof + classic milk-tea boba cup)
      B: Strawberry Cream Boba Parlor (blush wall + sakura dome + pink strawberry boba cup & berry garnish)
      C: Matcha Mint Bubble Tea Bar (mint wall + candy_mint roof + green matcha boba cup + corner turret)
      D: Taro Lavender Sweet Tearoom (cream wall + lavender dome + purple taro boba cup + pastel terrace)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_milk_tea_shop.py
"""
import os
import sys
import math
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack2_common import (  # noqa: E402
    VERSION,
    Pack2Builder,
    clear_scene,
    sync_pack2_palette_texture,
    export_pack2_fbx,
    save_pack2_blend,
    audit_mesh_object,
    render_16matrix_sheet,
)

THEMES = {
    "A": {"wall": "butter_wall", "roof": "roof_caramel",    "awning": "awning_red",      "tea": "butter_wall",     "straw": "awning_red",      "umbrella": "roof_peach",  "flower": "tulip_yellow"},
    "B": {"wall": "wall_peach",  "roof": "sakura_deep",     "awning": "sakura_pink",     "tea": "sakura_pink",     "straw": "rose_red",        "umbrella": "sakura_pink", "flower": "rose_red"},
    "C": {"wall": "wall_mint",   "roof": "candy_mint",      "awning": "candy_mint",      "tea": "sprout_green",    "straw": "roof_sage",       "umbrella": "candy_mint",  "flower": "tulip_yellow"},
    "D": {"wall": "cream_wall",  "roof": "lavender_purple", "awning": "lavender_purple", "tea": "lavender_purple", "straw": "sakura_deep",     "umbrella": "sky_pastel",  "flower": "sakura_pink"},
}


def add_giant_boba_cup_crown(b, loc, scale=1.0, tea_sw="butter_wall", straw_sw="awning_red"):
    """Iconic GIANT Chibi Boba Milk Tea Cup with dark cocoa pearls, cream dome lid & giant straw!"""
    x, y, z = loc
    s = scale
    # Tapered clear-pastel cup body
    b.add_cylinder(0.44 * s, 0.58 * s, 1.05 * s, segs=22, loc=(x, y, z + 0.52 * s), bevel_caps=0.05, swatch=tea_sw)
    # Cute dark cocoa tapioca boba pearls lining the lower cup rim!
    for i in range(9):
        a = 2.0 * math.pi * i / 9.0
        b.add_sphere(0.11 * s, loc=(x + math.cos(a) * 0.43 * s, y + math.sin(a) * 0.43 * s, z + 0.16 * s),
                     u_segs=8, v_segs=6, swatch="sunflower_brown")
    for i in range(7):
        a = 2.0 * math.pi * i / 7.0 + 0.35
        b.add_sphere(0.10 * s, loc=(x + math.cos(a) * 0.45 * s, y + math.sin(a) * 0.45 * s, z + 0.34 * s),
                     u_segs=8, v_segs=6, swatch="sunflower_brown")
    # Crisp cup rim collar + fluffy whipped-cream dome lid!
    b.add_torus(0.58 * s, 0.065 * s, major_segs=22, minor_segs=6, loc=(x, y, z + 1.04 * s), swatch="white_clean")
    b.add_sphere((0.56 * s, 0.56 * s, 0.38 * s), loc=(x, y, z + 1.12 * s), u_segs=18, v_segs=10, swatch="white_clean")
    # Cute cherry / berry garnish beside straw
    b.add_sphere(0.13 * s, loc=(x - 0.22 * s, y - 0.18 * s, z + 1.44 * s), u_segs=10, v_segs=8, swatch="rose_red")
    # Chunky giant diagonal boba straw poking joyfully out of the cream dome!
    b.add_capsule((x + 0.02 * s, y, z + 1.15 * s), (x + 0.38 * s, y - 0.10 * s, z + 1.98 * s),
                  0.105 * s, 0.105 * s, segs=12, swatch=straw_sw)
    b.add_torus(0.11 * s, 0.028 * s, major_segs=12, minor_segs=6, loc=(x + 0.22 * s, y - 0.05 * s, z + 1.62 * s),
                rot_deg=(6, -24, 0), swatch="white_clean")


def add_boba_pickup_window(b, loc, width=1.82, height=1.12, rot_z_deg=0.0, tea_sw="butter_wall"):
    """Warm glowing boba pickup counter with 3 mini boba milk teas lined up on the ledge!"""
    b.add_tall_shop_window(loc, width=width, height=height, rot_z_deg=rot_z_deg, frame_sw="wood_mid")

    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    for ox, sw in ((-width * 0.28, tea_sw), (0.0, "sakura_pink"), (width * 0.28, "candy_mint")):
        cz = -height * 0.52 + 0.14
        b.add_cylinder(0.065, 0.082, 0.16, segs=10, loc=wpos((ox, -0.18, cz)), bevel_caps=0.015, swatch=sw)
        b.add_sphere(0.075, loc=wpos((ox, -0.18, cz + 0.09)), u_segs=8, v_segs=6, swatch="white_clean")
        b.add_capsule(wpos((ox, -0.18, cz + 0.10)), wpos((ox + 0.04, -0.18, cz + 0.24)), 0.016, 0.016, segs=6, swatch="awning_red")


def add_dessert_menu_stand(b, loc, rot_z_deg=20.0, accent_sw="sakura_pink"):
    """Cute glowing pastel dessert & boba menu kiosk stand."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_cylinder(0.24, 0.20, 0.14, segs=10, loc=wpos((0, 0, 0.07)), swatch="stone_warm")
    b.add_capsule(wpos((0, 0, 0.10)), wpos((0, 0, 1.38)), 0.055, 0.048, segs=8, swatch="white_clean")
    b.add_rounded_box((0.68, 0.12, 0.62), loc=wpos((0, 0, 1.06)), rot_deg=(0, 0, rot_z_deg), bevel=0.04, swatch=accent_sw)
    b.add_rounded_box((0.52, 0.08, 0.46), loc=wpos((0, -0.05, 1.06)), rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch="window_glow", mat_index=1)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR MILK TEA SHOP (8x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_milktea_lv1(var):
    b = Pack2Builder(f"B_MilkTeaShop_Lv1_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 1, terrace_sw="stone_warm", has_steps=False)
    rstyle = {"A": "mansard", "B": "dome", "C": "hip", "D": "dome"}[var]

    top = b.add_chibi_wing((0.0, 0.42, z0), (4.65, 2.82, 2.22), th["wall"], th["roof"], rstyle, "wood_mid")
    add_giant_boba_cup_crown(b, (0.0, 0.42, top - 0.10), scale=0.88, tea_sw=th["tea"], straw_sw=th["straw"])
    b.add_arched_door((-1.25, 0.42 - 1.40, z0), width=1.12, height=1.64)
    add_boba_pickup_window(b, (0.72, 0.42 - 1.40, z0 + 1.15), width=1.82, height=1.08, tea_sw=th["tea"])
    b.add_striped_canopy((0.72, 0.42 - 1.46, z0 + 1.98), width=2.16, depth=0.80, sw_a=th["awning"])
    add_dessert_menu_stand(b, (-2.68, -1.42, z0), rot_z_deg=22, accent_sw=th["awning"])
    b.add_flower_tuft((2.75, -1.48, z0), scale=1.30, flower_sw=th["flower"], num_blooms=5)
    return b.build_object(ground_to_zero=True)


def build_milktea_lv2(var):
    b = Pack2Builder(f"B_MilkTeaShop_Lv2_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 2, terrace_sw="stone_warm")
    rstyle = {"A": "mansard", "B": "dome", "C": "hip", "D": "dome"}[var]

    if var in ("A", "C"):
        top = b.add_chibi_wing((-0.45, 0.45, z0), (4.65, 2.90, 2.40), th["wall"], th["roof"], rstyle, "wood_mid")
        add_giant_boba_cup_crown(b, (-0.45, 0.45, top - 0.10), scale=1.02, tea_sw=th["tea"], straw_sw=th["straw"])
        b.add_chibi_wing((2.52, 0.50, z0), (1.48, 2.02, 1.92), "cream_wall", th["awning"], "dome", "wood_mid")
        b.add_round_window((2.52, 0.50 - 1.00, z0 + 1.08), radius=0.32, has_flowerbox=True, flower_sw=th["flower"])
        b.add_arched_door((-1.48, 0.45 - 1.45, z0), width=1.16, height=1.68)
        add_boba_pickup_window(b, (0.48, 0.45 - 1.45, z0 + 1.18), width=1.82, height=1.10, tea_sw=th["tea"])
        b.add_striped_canopy((0.48, 0.45 - 1.51, z0 + 2.04), width=2.14, depth=0.84, sw_a=th["awning"])
    else:
        top = b.add_chibi_wing((0.45, 0.45, z0), (4.65, 2.90, 2.40), th["wall"], th["roof"], rstyle, "wood_mid")
        add_giant_boba_cup_crown(b, (0.45, 0.45, top - 0.12), scale=1.02, tea_sw=th["tea"], straw_sw=th["straw"])
        b.add_chibi_wing((-2.52, 0.50, z0), (1.48, 2.02, 1.92), "cream_wall", th["awning"], "dome", "wood_mid")
        b.add_round_window((-2.52, 0.50 - 1.00, z0 + 1.08), radius=0.32, has_flowerbox=True, flower_sw=th["flower"])
        b.add_arched_door((1.48, 0.45 - 1.45, z0), width=1.16, height=1.68)
        add_boba_pickup_window(b, (-0.48, 0.45 - 1.45, z0 + 1.18), width=1.82, height=1.10, tea_sw=th["tea"])
        b.add_striped_canopy((-0.48, 0.45 - 1.51, z0 + 2.04), width=2.14, depth=0.84, sw_a=th["awning"])

    b.add_cafe_umbrella_set((-2.45, -1.62, z0), umbrella_sw=th["umbrella"], scale=0.82)
    add_dessert_menu_stand(b, (2.68, -1.55, z0), rot_z_deg=-22, accent_sw=th["awning"])
    return b.build_object(ground_to_zero=True)


def build_milktea_lv3(var):
    b = Pack2Builder(f"B_MilkTeaShop_Lv3_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 3, terrace_sw="stone_warm")
    rstyle = {"A": "mansard", "B": "dome", "C": "hip", "D": "dome"}[var]

    b.add_chibi_wing((0.0, 0.45, z0), (5.25, 3.00, 2.28), th["wall"], th["roof"], "mansard", "wood_mid")
    top = b.add_chibi_wing((0.0, 0.45, z0 + 2.24), (4.05, 2.48, 1.72), "cream_wall", th["roof"], rstyle, "wood_mid")
    add_giant_boba_cup_crown(b, (0.0, 0.45, top - 0.10), scale=1.18, tea_sw=th["tea"], straw_sw=th["straw"])

    if var in ("A", "C"):
        b.add_arched_door((-1.42, 0.45 - 1.50, z0), width=1.18, height=1.72)
        add_boba_pickup_window(b, (0.72, 0.45 - 1.50, z0 + 1.18), width=2.14, height=1.14, tea_sw=th["tea"])
        b.add_striped_canopy((0.72, 0.45 - 1.56, z0 + 2.06), width=2.48, depth=0.88, sw_a=th["awning"])
    else:
        b.add_arched_door((0.0, 0.45 - 1.50, z0), width=1.18, height=1.72)
        for sx in (-1.62, 1.62):
            add_boba_pickup_window(b, (sx, 0.45 - 1.50, z0 + 1.18), width=1.28, height=1.06, tea_sw=th["tea"])
            b.add_striped_canopy((sx, 0.45 - 1.56, z0 + 2.04), width=1.54, depth=0.82, sw_a=th["awning"])

    for sx in (-1.12, 1.12):
        b.add_arched_window((sx, 0.45 - 1.24, z0 + 3.10), width=0.74, height=0.88,
                            has_flowerbox=True, flower_sw=th["flower"])
    b.add_cafe_umbrella_set((-2.52, -1.65, z0), umbrella_sw=th["umbrella"], scale=0.82)
    b.add_cafe_umbrella_set(( 2.52, -1.65, z0), umbrella_sw="wheat_gold" if var != "D" else "sakura_pink", scale=0.82)
    return b.build_object(ground_to_zero=True)


def build_milktea_lv4(var):
    b = Pack2Builder(f"B_MilkTeaShop_Lv4_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 4, terrace_sw="stone_warm")
    rstyle = {"A": "mansard", "B": "dome", "C": "hip", "D": "dome"}[var]

    # GRAND FAIRYTALE BOBA & DESSERT PALACE — 2-Story Palace + Twin Sweet Bay Towers + Giant Boba Cup!
    b.add_chibi_wing((0.0, 0.42, z0), (4.55, 3.05, 2.38), th["wall"], th["roof"], "mansard", "wood_mid")
    top = b.add_chibi_wing((0.0, 0.42, z0 + 2.34), (3.55, 2.50, 1.88), "cream_wall", th["roof"], rstyle, "wood_mid")
    add_giant_boba_cup_crown(b, (0.0, 0.42, top - 0.10), scale=1.36, tea_sw=th["tea"], straw_sw=th["straw"])

    for side in (-1.0, 1.0):
        tx = side * 2.82
        b.add_cylinder(0.84, 0.80, 4.25, segs=18, loc=(tx, 0.42, z0 + 2.12), swatch="cream_wall")
        b.add_cylinder(1.04, 0.08, 1.28, segs=18, loc=(tx, 0.42, z0 + 4.82), swatch=th["roof"])
        b.add_sphere(0.15, loc=(tx, 0.42, z0 + 5.52), swatch="rose_red")
        b.add_round_window((tx, 0.42 - 0.82, z0 + 3.25), radius=0.32, has_flowerbox=True, flower_sw=th["flower"])
        b.add_round_window((tx, 0.42 - 0.84, z0 + 1.40), radius=0.32)
        b.add_hanging_lantern((side * 1.48, -1.52, z0 + 2.15), chain_len=0.18, glow_idx=1)

    b.add_arched_door((-1.05, 0.42 - 1.52, z0), width=1.18, height=1.74)
    add_boba_pickup_window(b, (0.78, 0.42 - 1.52, z0 + 1.20), width=1.82, height=1.14, tea_sw=th["tea"])
    b.add_striped_canopy((0.78, 0.42 - 1.58, z0 + 2.10), width=2.14, depth=0.88, sw_a=th["awning"])
    for sx in (-0.95, 0.95):
        b.add_arched_window((sx, 0.42 - 1.25, z0 + 3.30), width=0.74, height=0.90,
                            has_flowerbox=True, flower_sw=th["flower"])
    b.add_cafe_umbrella_set((-2.52, -1.70, z0), umbrella_sw=th["umbrella"], scale=0.82)
    b.add_cafe_umbrella_set(( 2.52, -1.70, z0), umbrella_sw="sakura_pink" if var != "B" else "sky_pastel", scale=0.82)
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 2.3: Building 16 B_MilkTeaShop Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_milktea_lv1, 2: build_milktea_lv2, 3: build_milktea_lv3, 4: build_milktea_lv4}
    grid_objs = {}
    all_objs = []
    max_dx, max_dy = 0.0, 0.0

    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = builders[lv](var)
            info = audit_mesh_object(obj, max_width=7.96, max_depth=5.96)
            max_dx = max(max_dx, info["dx"])
            max_dy = max(max_dy, info["dy"])
            export_pack2_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    print(f"[Audit] All 16 B_MilkTeaShop verified <= 8x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_MilkTeaShop.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_MilkTeaShop_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.28 if lv == 1 else (-2.50 if lv <= 3 else -2.65),
        dist_fn=lambda lv: 15.2 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 2.0 + (lv - 1) * 0.52,
    )
    print(f"[Done] 16 B_MilkTeaShop Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
