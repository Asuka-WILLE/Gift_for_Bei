"""
Art_Pack2 Batch 2 Building 2 — B_CraftWorkshop Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 8.0m x 6.0m (4x3 primary 2m grid cells; geometry strictly centered <= 7.96m x 5.96m)
  - Scale: Calibrated for 1.0m Tuanzi Artisans (doorway ~1.64 - 1.76m)
  - Signature silhouette: Giant playful rooftop craft landmarks (rainbow artist palette + paintbrush,
    giant yarn ball + knitting needles, glowing candle-lantern crown, ribbon-wrapped blind-box gift!),
    cozy artisan showcase windows, colorful outdoor craft display tables & scalloped awnings!
  - Progression:
      Lv1: Charming artisan cottage + outdoor craft shelf + signature rooftop craft emblem (~3.9 - 4.4m)
      Lv2: Expanded boutique workshop + scalloped awning + colorful display cart & flower boxes (~4.7 - 5.3m)
      Lv3: Two-story storybook craft studio + corner bay/balcony + glowing windows & giant roof emblem (~5.7 - 6.4m)
      Lv4: Grand Fairytale Artisan Atelier + twin craft display terraces + giant crown + warm lanterns (~6.6 - 7.5m)
  - Variants A / B / C / D:
      A: Lavender Painter & Palette Studio (cream wall + lavender roof + giant colorful palette & brush!)
      B: Sakura Yarn & Plushie House (blush wall + sakura dome + giant yarn ball & knitting needles!)
      C: Mint Candle & Ceramic Atelier (mint wall + candy_mint roof + giant glowing candle-jar crown!)
      D: Honey Blind-Box Gift Workshop (butter wall + caramel roof + giant ribbon-tied gift box crown!)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_craft_workshop.py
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
    "A": {"wall": "cream_wall",  "roof": "lavender_purple", "awning": "lavender_purple", "shutter": "sky_pastel",  "flower": "tulip_yellow"},
    "B": {"wall": "wall_peach",  "roof": "sakura_deep",     "awning": "sakura_pink",     "shutter": "candy_mint",  "flower": "rose_red"},
    "C": {"wall": "wall_mint",   "roof": "mushroom_teal",   "awning": "candy_mint",      "shutter": "roof_slate",  "flower": "tulip_coral"},
    "D": {"wall": "butter_wall", "roof": "roof_caramel",    "awning": "awning_red",      "shutter": "roof_sage",   "flower": "tulip_yellow"},
}


def add_palette_crown(b, loc, scale=1.0):
    """Giant wooden painter's palette with rainbow paint dabs & chunky paintbrush crowning Var A!"""
    x, y, z = loc
    s = scale
    b.add_sphere((0.86 * s, 0.14 * s, 0.70 * s), loc=(x, y, z + 0.62 * s),
                 rot_deg=(-10, 0, 0), u_segs=22, v_segs=12, swatch="wood_light")
    # 5 rainbow paint dabs on front face (-Y)
    dabs = [(-0.42, 0.22, "rose_red"), (-0.16, 0.42, "tulip_yellow"), (0.18, 0.40, "sky_pastel"),
            (0.44, 0.18, "sprout_green"), (0.36, -0.18, "lavender_purple")]
    for ox, oz, sw in dabs:
        b.add_sphere(0.13 * s, loc=(x + ox * s, y - 0.10 * s, z + (0.62 + oz) * s), u_segs=8, v_segs=6, swatch=sw)
    # Chunky slanted paintbrush tucked across palette
    b.add_capsule((x - 0.72 * s, y - 0.16 * s, z + 0.15 * s),
                  (x + 0.62 * s, y - 0.14 * s, z + 1.25 * s), 0.055 * s, 0.075 * s, segs=8, swatch="wood_dark")
    b.add_sphere((0.14 * s, 0.14 * s, 0.22 * s), loc=(x + 0.72 * s, y - 0.14 * s, z + 1.34 * s),
                 rot_deg=(0, -45, 0), u_segs=10, v_segs=8, swatch="sky_pastel")


def add_yarn_ball_crown(b, loc, scale=1.0, yarn_sw="sakura_pink"):
    """Giant fluffy yarn ball pierced by twin criss-cross wooden knitting needles for Var B!"""
    x, y, z = loc
    s = scale
    b.add_sphere(0.62 * s, loc=(x, y, z + 0.56 * s), u_segs=18, v_segs=12, swatch=yarn_sw)
    for rot in ((25, 18, 0), (-30, 40, 20), (55, -20, 45)):
        b.add_torus(0.60 * s, 0.075 * s, major_segs=18, minor_segs=6, loc=(x, y, z + 0.56 * s), rot_deg=rot, swatch="sakura_deep")
    # Twin knitting needles with gold pearl knobs!
    for sgn in (-1.0, 1.0):
        b.add_capsule((x - sgn * 0.72 * s, y, z + 0.18 * s),
                      (x + sgn * 0.78 * s, y, z + 1.12 * s), 0.042 * s, 0.042 * s, segs=8, swatch="wood_light")
        b.add_sphere(0.11 * s, loc=(x + sgn * 0.80 * s, y, z + 1.14 * s), u_segs=10, v_segs=8, swatch="gold_bell")


def add_candle_crown(b, loc, scale=1.0):
    """Giant cozy scented jar candle with warm glowing flame crowning Var C!"""
    x, y, z = loc
    s = scale
    b.add_cylinder(0.56 * s, 0.52 * s, 0.78 * s, segs=18, loc=(x, y, z + 0.39 * s), bevel_caps=0.06, swatch="candy_mint")
    b.add_torus(0.54 * s, 0.055 * s, major_segs=18, minor_segs=6, loc=(x, y, z + 0.42 * s), swatch="white_clean")
    b.add_cylinder(0.46 * s, 0.46 * s, 0.14 * s, segs=16, loc=(x, y, z + 0.78 * s), swatch="cream_wall")
    # Glowing teardrop candle flame!
    b.add_sphere((0.18 * s, 0.18 * s, 0.34 * s), loc=(x, y, z + 1.14 * s), u_segs=12, v_segs=8, swatch="window_glow", mat_index=1)


def add_gift_box_crown(b, loc, scale=1.0):
    """Giant ribbon-wrapped blind-box gift sculpture crowning Var D!"""
    x, y, z = loc
    s = scale
    b.add_rounded_box((1.05 * s, 1.05 * s, 0.92 * s), loc=(x, y, z + 0.46 * s), bevel=0.08 * s, swatch="wall_peach")
    b.add_rounded_box((1.16 * s, 1.16 * s, 0.24 * s), loc=(x, y, z + 0.92 * s), bevel=0.06 * s, swatch="awning_red")
    # Ribbon bands & fluffy bow on top
    b.add_rounded_box((1.12 * s, 0.20 * s, 0.98 * s), loc=(x, y, z + 0.50 * s), bevel=0.03 * s, swatch="gold_bell")
    b.add_rounded_box((0.20 * s, 1.12 * s, 0.98 * s), loc=(x, y, z + 0.50 * s), bevel=0.03 * s, swatch="gold_bell")
    for sgn in (-1.0, 1.0):
        b.add_sphere((0.28 * s, 0.18 * s, 0.20 * s), loc=(x + sgn * 0.24 * s, y, z + 1.14 * s),
                     rot_deg=(0, sgn * 22, 0), u_segs=10, v_segs=8, swatch="gold_bell")


def add_craft_display_shelf(b, loc, rot_z_deg=0.0):
    """Outdoor wooden craft showcase table displaying colorful yarn, candles & mini blind boxes!"""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((1.24, 0.58, 0.56), loc=wpos((0, 0, 0.28)), rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch="wood_light")
    b.add_rounded_box((1.34, 0.68, 0.10), loc=wpos((0, 0, 0.58)), rot_deg=(0, 0, rot_z_deg), bevel=0.03, swatch="cream_wall")
    # Colorful craft items atop table
    b.add_sphere(0.14, loc=wpos((-0.38, 0, 0.74)), u_segs=10, v_segs=8, swatch="sakura_pink")
    b.add_rounded_box((0.24, 0.24, 0.24), loc=wpos((0.0, 0, 0.74)), rot_deg=(0, 0, rot_z_deg + 14), bevel=0.03, swatch="sky_pastel")
    b.add_cylinder(0.10, 0.10, 0.22, segs=10, loc=wpos((0.38, 0, 0.72)), bevel_caps=0.02, swatch="window_glow", mat_index=1)


def add_craft_crown(b, var, loc, scale=1.0):
    if var == "A":
        add_palette_crown(b, loc, scale)
    elif var == "B":
        add_yarn_ball_crown(b, loc, scale)
    elif var == "C":
        add_candle_crown(b, loc, scale)
    else:
        add_gift_box_crown(b, loc, scale)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR CRAFT WORKSHOP (8x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_craft_lv1(var):
    b = Pack2Builder(f"B_CraftWorkshop_Lv1_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 1, terrace_sw="stone_warm", has_steps=False)
    rstyle = {"A": "gable", "B": "dome", "C": "mansard", "D": "hip"}[var]

    top = b.add_chibi_wing((0.0, 0.42, z0), (4.65, 2.82, 2.22), th["wall"], th["roof"], rstyle, "wood_mid")
    add_craft_crown(b, var, (0.0, 0.42, top - 0.10), scale=0.88)
    b.add_arched_door((-1.25, 0.42 - 1.40, z0), width=1.12, height=1.64)
    b.add_tall_shop_window((0.72, 0.42 - 1.40, z0 + 1.15), width=1.82, height=1.08, frame_sw="wood_mid")
    b.add_striped_canopy((0.72, 0.42 - 1.46, z0 + 1.98), width=2.14, depth=0.80, sw_a=th["awning"])
    add_craft_display_shelf(b, (-2.68, -1.38, z0), rot_z_deg=18)
    b.add_flower_tuft((2.75, -1.45, z0), scale=1.30, flower_sw=th["flower"], num_blooms=5)
    return b.build_object(ground_to_zero=True)


def build_craft_lv2(var):
    b = Pack2Builder(f"B_CraftWorkshop_Lv2_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 2, terrace_sw="stone_warm")
    rstyle = {"A": "gable", "B": "dome", "C": "mansard", "D": "hip"}[var]

    if var in ("A", "C"):
        top = b.add_chibi_wing((-0.42, 0.45, z0), (4.65, 2.90, 2.40), th["wall"], th["roof"], rstyle, "wood_mid")
        # Side cozy boutique annex on right
        b.add_chibi_wing((2.55, 0.52, z0), (1.48, 2.05, 1.92), "cream_wall", th["awning"], "hip", "wood_mid")
        b.add_round_window((2.55, 0.52 - 1.02, z0 + 1.08), radius=0.32, has_flowerbox=True, flower_sw=th["flower"])
        add_craft_crown(b, var, (-0.42, 0.45, top - 0.10), scale=1.00)
        b.add_arched_door((-1.45, 0.45 - 1.45, z0), width=1.16, height=1.68)
        b.add_tall_shop_window((0.48, 0.45 - 1.45, z0 + 1.18), width=1.82, height=1.10, frame_sw="wood_mid")
        b.add_striped_canopy((0.48, 0.45 - 1.51, z0 + 2.04), width=2.14, depth=0.84, sw_a=th["awning"])
    else:
        top = b.add_chibi_wing((0.42, 0.45, z0), (4.65, 2.90, 2.40), th["wall"], th["roof"], rstyle, "wood_mid")
        b.add_chibi_wing((-2.55, 0.52, z0), (1.48, 2.05, 1.92), "cream_wall", th["awning"], "dome", "wood_mid")
        b.add_round_window((-2.55, 0.52 - 1.02, z0 + 1.08), radius=0.32, has_flowerbox=True, flower_sw=th["flower"])
        add_craft_crown(b, var, (0.42, 0.45, top - 0.12), scale=1.02)
        b.add_arched_door((1.45, 0.45 - 1.45, z0), width=1.16, height=1.68)
        b.add_tall_shop_window((-0.48, 0.45 - 1.45, z0 + 1.18), width=1.82, height=1.10, frame_sw="wood_mid")
        b.add_striped_canopy((-0.48, 0.45 - 1.51, z0 + 2.04), width=2.14, depth=0.84, sw_a=th["awning"])

    add_craft_display_shelf(b, (-2.65, -1.55, z0), rot_z_deg=20)
    add_craft_display_shelf(b, ( 2.65, -1.55, z0), rot_z_deg=-20)
    return b.build_object(ground_to_zero=True)


def build_craft_lv3(var):
    b = Pack2Builder(f"B_CraftWorkshop_Lv3_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 3, terrace_sw="stone_warm")
    rstyle = {"A": "gable", "B": "dome", "C": "mansard", "D": "hip"}[var]

    b.add_chibi_wing((0.0, 0.45, z0), (5.25, 3.00, 2.28), th["wall"], th["roof"], "mansard", "wood_mid")
    top = b.add_chibi_wing((0.0, 0.45, z0 + 2.24), (4.05, 2.48, 1.74), "cream_wall", th["roof"], rstyle, "wood_mid")
    add_craft_crown(b, var, (0.0, 0.45, top - 0.10), scale=1.18)

    if var in ("A", "C"):
        b.add_arched_door((-1.42, 0.45 - 1.50, z0), width=1.18, height=1.72)
        b.add_tall_shop_window((0.72, 0.45 - 1.50, z0 + 1.18), width=2.12, height=1.14, frame_sw="wood_mid")
        b.add_striped_canopy((0.72, 0.45 - 1.56, z0 + 2.06), width=2.48, depth=0.88, sw_a=th["awning"])
    else:
        b.add_arched_door((0.0, 0.45 - 1.50, z0), width=1.18, height=1.72)
        for sx in (-1.62, 1.62):
            b.add_tall_shop_window((sx, 0.45 - 1.50, z0 + 1.18), width=1.28, height=1.06, frame_sw="wood_mid")
            b.add_striped_canopy((sx, 0.45 - 1.56, z0 + 2.04), width=1.54, depth=0.82, sw_a=th["awning"])

    for sx in (-1.15, 1.15):
        b.add_arched_window((sx, 0.45 - 1.24, z0 + 3.12), width=0.76, height=0.90,
                            has_shutters=True, shutter_sw=th["shutter"], has_flowerbox=True, flower_sw=th["flower"])
    add_craft_display_shelf(b, (-2.85, -1.62, z0), rot_z_deg=22)
    add_craft_display_shelf(b, ( 2.85, -1.62, z0), rot_z_deg=-22)
    return b.build_object(ground_to_zero=True)


def build_craft_lv4(var):
    b = Pack2Builder(f"B_CraftWorkshop_Lv4_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 3, 4, terrace_sw="stone_warm")
    rstyle = {"A": "gable", "B": "dome", "C": "mansard", "D": "hip"}[var]

    # GRAND ARTISAN ATELIER — 2-Story Main Hall + Symmetrical Twin Craft Bay Towers + Giant Crown!
    b.add_chibi_wing((0.0, 0.42, z0), (4.55, 3.05, 2.38), th["wall"], th["roof"], "mansard", "wood_mid")
    top = b.add_chibi_wing((0.0, 0.42, z0 + 2.34), (3.55, 2.50, 1.88), "cream_wall", th["roof"], rstyle, "wood_mid")
    add_craft_crown(b, var, (0.0, 0.42, top - 0.10), scale=1.34)

    for side in (-1.0, 1.0):
        tx = side * 2.82
        if var in ("B", "C"):
            b.add_cylinder(0.84, 0.80, 4.25, segs=18, loc=(tx, 0.42, z0 + 2.12), swatch="cream_wall")
            b.add_cylinder(1.04, 0.08, 1.32, segs=18, loc=(tx, 0.42, z0 + 4.85), swatch=th["roof"])
            b.add_sphere(0.14, loc=(tx, 0.42, z0 + 5.56), swatch="gold_bell")
            b.add_round_window((tx, 0.42 - 0.82, z0 + 3.25), radius=0.32, has_flowerbox=True, flower_sw=th["flower"])
            b.add_round_window((tx, 0.42 - 0.84, z0 + 1.40), radius=0.32)
        else:
            b.add_chibi_wing((tx, 0.42, z0), (1.52, 2.20, 2.45), "cream_wall", th["awning"], "hip", "wood_mid")
            b.add_tall_shop_window((tx, 0.42 - 1.10, z0 + 1.25), width=1.08, height=1.25, frame_sw="wood_mid")
        b.add_hanging_lantern((side * 1.48, -1.52, z0 + 2.15), chain_len=0.18, glow_idx=1)

    b.add_arched_door((-1.05, 0.42 - 1.52, z0), width=1.18, height=1.74)
    b.add_tall_shop_window((0.78, 0.42 - 1.52, z0 + 1.20), width=1.82, height=1.14, frame_sw="wood_mid")
    b.add_striped_canopy((0.78, 0.42 - 1.58, z0 + 2.10), width=2.14, depth=0.88, sw_a=th["awning"])
    for sx in (-0.95, 0.95):
        b.add_arched_window((sx, 0.42 - 1.25, z0 + 3.30), width=0.74, height=0.90,
                            has_shutters=True, shutter_sw=th["shutter"], has_flowerbox=True, flower_sw=th["flower"])
    add_craft_display_shelf(b, (-2.68, -1.68, z0), rot_z_deg=20)
    add_craft_display_shelf(b, ( 2.68, -1.68, z0), rot_z_deg=-20)
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 2.2: Building 16 B_CraftWorkshop Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_craft_lv1, 2: build_craft_lv2, 3: build_craft_lv3, 4: build_craft_lv4}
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

    print(f"[Audit] All 16 B_CraftWorkshop verified <= 8x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_CraftWorkshop.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_CraftWorkshop_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.28 if lv == 1 else (-2.50 if lv <= 3 else -2.65),
        dist_fn=lambda lv: 15.2 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 2.0 + (lv - 1) * 0.52,
    )
    print(f"[Done] 16 B_CraftWorkshop Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
