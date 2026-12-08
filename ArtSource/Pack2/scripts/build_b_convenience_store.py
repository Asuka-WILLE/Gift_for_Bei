"""
Art_Pack2 Batch 2 Building 4 — B_ConvenienceStore Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 6.0m x 6.0m (3x3 primary 2m grid cells; geometry strictly centered <= 5.96m x 5.96m)
  - Scale: Calibrated for 1.0m Tuanzi Shop Clerks (doorway ~1.62 - 1.74m)
  - Signature silhouette: Vibrant candy-striped market awning & fascia, GIANT GOLDEN COIN & SHOPPING
    BAG rooftop emblem, overflowing outdoor fruit/goods display crates & racks, bright glowing retail
    showcase windows & festive market pennants!
  - Progression:
      Lv1: Lively open-front corner market stall / mini convenience kiosk + fruit/goods crates (~3.7 - 4.3m)
      Lv2: Enclosed neighborhood convenience store + wide striped awning + coin sign + goods bins (~4.5 - 5.1m)
      Lv3: Two-story bustling Town Emporium + rooftop golden coin/bag crest + glowing display bays (~5.4 - 6.1m)
      Lv4: Grand Fairytale Grand Bazaar & Mart + 2-story corner gallery + glowing fascia + lanterns (~6.3 - 7.1m)
  - Variants A / B / C / D:
      A: Classic Red-White Corner Mart (cream wall + awning_red roof/stripes + giant golden coin crest!)
      B: Mint Candy Market Pavilion (mint wall + candy_mint & sky_pastel awning + giant shopping bag crest!)
      C: Sunny Orange Caravan Bazaar (butter wall + maple_orange striped tent roof + gift crates!)
      D: Sky-Sakura Boutique Emporium (peach wall + postman_blue roof + pink awning + flower & snack racks!)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_convenience_store.py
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
    "A": {"wall": "cream_wall",  "roof": "awning_red",    "awning": "awning_red",   "accent": "gold_bell",    "flower": "tulip_yellow"},
    "B": {"wall": "wall_mint",   "roof": "candy_mint",    "awning": "sky_pastel",   "accent": "candy_mint",   "flower": "sakura_pink"},
    "C": {"wall": "butter_wall", "roof": "maple_orange",  "awning": "maple_orange", "accent": "wheat_gold",   "flower": "tulip_coral"},
    "D": {"wall": "wall_peach",  "roof": "postman_blue",  "awning": "sakura_deep",  "accent": "sakura_pink",  "flower": "tulip_yellow"},
}


def add_gold_coin_crest(b, loc, scale=1.0, frame_sw="awning_red"):
    """Giant shiny golden coin + star emblem crowning the Convenience Store!"""
    x, y, z = loc
    s = scale
    b.add_rounded_box((1.48 * s, 0.22 * s, 0.72 * s), loc=(x, y, z + 0.36 * s), bevel=0.06 * s, swatch=frame_sw)
    b.add_cylinder(0.46 * s, 0.46 * s, 0.18 * s, segs=20, loc=(x, y - 0.08 * s, z + 0.56 * s),
                   rot_deg=(90, 0, 0), bevel_caps=0.04, swatch="gold_bell")
    b.add_torus(0.42 * s, 0.045 * s, major_segs=20, minor_segs=6, loc=(x, y - 0.14 * s, z + 0.56 * s),
                rot_deg=(90, 0, 0), swatch="wheat_gold")
    b.add_rounded_box((0.18 * s, 0.08 * s, 0.22 * s), loc=(x, y - 0.18 * s, z + 0.56 * s), bevel=0.02 * s, swatch="window_glow", mat_index=1)


def add_shopping_bag_crest(b, loc, scale=1.0, bag_sw="candy_mint"):
    """Giant adorable pastel shopping tote bag sculpture crowning Var B/D!"""
    x, y, z = loc
    s = scale
    b.add_rounded_box((0.96 * s, 0.54 * s, 0.88 * s), loc=(x, y, z + 0.44 * s), bevel=0.08 * s, swatch=bag_sw, taper_top=0.90)
    b.add_torus(0.24 * s, 0.055 * s, major_segs=16, minor_segs=6, loc=(x, y, z + 0.90 * s), rot_deg=(90, 0, 0), swatch="white_clean")
    b.add_sphere(0.16 * s, loc=(x, y - 0.28 * s, z + 0.48 * s), u_segs=10, v_segs=8, swatch="gold_bell")


def add_market_goods_rack(b, loc, rot_z_deg=0.0):
    """Colorful outdoor produce & snack display stand overflowing with goods!"""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((1.22, 0.58, 0.56), loc=wpos((0, 0, 0.28)), rot_deg=(0, 0, rot_z_deg), bevel=0.04, swatch="wood_light")
    for ox, sw in ((-0.38, "rose_red"), (0.0, "tulip_yellow"), (0.38, "sprout_green")):
        b.add_rounded_box((0.34, 0.44, 0.18), loc=wpos((ox, -0.02, 0.62)), rot_deg=(12, 0, rot_z_deg), bevel=0.03, swatch="wood_mid")
        for gx in (-0.08, 0.08):
            b.add_sphere(0.088, loc=wpos((ox + gx, -0.04, 0.75)), u_segs=8, v_segs=6, swatch=sw)


def add_store_crest(b, var, loc, scale=1.0, roof_sw="awning_red"):
    if var in ("A", "C"):
        add_gold_coin_crest(b, loc, scale, frame_sw=roof_sw)
    else:
        add_shopping_bag_crest(b, loc, scale, bag_sw=roof_sw)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR CONVENIENCE STORE (6x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_store_lv1(var):
    b = Pack2Builder(f"B_ConvenienceStore_Lv1_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 1, terrace_sw="stone_warm", has_steps=False)
    rstyle = {"A": "flat_parapet", "B": "hip", "C": "gable", "D": "mansard"}[var]

    top = b.add_chibi_wing((0.0, 0.45, z0), (3.55, 2.55, 2.20), th["wall"], th["roof"], rstyle, "wood_mid")
    add_store_crest(b, var, (0.0, 0.45, top - 0.04), scale=0.88, roof_sw=th["roof"])
    b.add_arched_door((-0.92, 0.45 - 1.28, z0), width=1.10, height=1.62)
    b.add_tall_shop_window((0.68, 0.45 - 1.28, z0 + 1.15), width=1.52, height=1.06, frame_sw="wood_mid")
    b.add_striped_canopy((0.0, 0.45 - 1.34, z0 + 1.98), width=3.35, depth=0.86, stripes=9, sw_a=th["awning"])
    add_market_goods_rack(b, (1.42, -1.58, z0), rot_z_deg=-14)
    b.add_flower_tuft((-1.85, -1.58, z0), scale=1.20, flower_sw=th["flower"])
    return b.build_object(ground_to_zero=True)


def build_store_lv2(var):
    b = Pack2Builder(f"B_ConvenienceStore_Lv2_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 2, terrace_sw="stone_warm")
    rstyle = {"A": "flat_parapet", "B": "hip", "C": "gable", "D": "mansard"}[var]

    top = b.add_chibi_wing((0.0, 0.52, z0), (4.05, 2.68, 2.40), th["wall"], th["roof"], rstyle, "wood_mid")
    add_store_crest(b, var, (0.0, 0.52, top - 0.04), scale=1.00, roof_sw=th["roof"])
    b.add_arched_door((-1.12, 0.52 - 1.34, z0), width=1.14, height=1.66)
    b.add_tall_shop_window((0.68, 0.52 - 1.34, z0 + 1.18), width=1.78, height=1.10, frame_sw="wood_mid")
    b.add_striped_canopy((0.0, 0.52 - 1.40, z0 + 2.06), width=3.85, depth=0.90, stripes=9, sw_a=th["awning"])
    add_market_goods_rack(b, (-1.52, -1.65, z0), rot_z_deg=14)
    add_market_goods_rack(b, ( 1.52, -1.65, z0), rot_z_deg=-14)
    b.add_hanging_lantern((-1.78, -1.45, z0 + 2.02), chain_len=0.16, glow_idx=1)
    b.add_hanging_lantern(( 1.78, -1.45, z0 + 2.02), chain_len=0.16, glow_idx=1)
    return b.build_object(ground_to_zero=True)


def build_store_lv3(var):
    b = Pack2Builder(f"B_ConvenienceStore_Lv3_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 3, terrace_sw="stone_warm")
    rstyle = {"A": "flat_parapet", "B": "hip", "C": "gable", "D": "mansard"}[var]

    b.add_chibi_wing((0.0, 0.55, z0), (4.40, 2.78, 2.28), th["wall"], th["roof"], "mansard", "wood_mid")
    top = b.add_chibi_wing((0.0, 0.55, z0 + 2.24), (3.55, 2.38, 1.72), "cream_wall", th["roof"], rstyle, "wood_mid")
    add_store_crest(b, var, (0.0, 0.55, top - 0.04), scale=1.16, roof_sw=th["roof"])
    b.add_arched_door((0.0, 0.55 - 1.38, z0), width=1.16, height=1.70)
    for sx in (-1.38, 1.38):
        b.add_tall_shop_window((sx, 0.55 - 1.38, z0 + 1.18), width=1.18, height=1.06, frame_sw="wood_mid")
    b.add_striped_canopy((0.0, 0.55 - 1.44, z0 + 2.08), width=4.22, depth=0.92, stripes=11, sw_a=th["awning"])
    for sx in (-0.95, 0.95):
        b.add_arched_window((sx, 0.55 - 1.18, z0 + 3.10), width=0.72, height=0.88, has_flowerbox=True, flower_sw=th["flower"])
    add_market_goods_rack(b, (-1.58, -1.72, z0), rot_z_deg=14)
    add_market_goods_rack(b, ( 1.58, -1.72, z0), rot_z_deg=-14)
    return b.build_object(ground_to_zero=True)


def build_store_lv4(var):
    b = Pack2Builder(f"B_ConvenienceStore_Lv4_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(3, 3, 4, terrace_sw="stone_warm")
    rstyle = {"A": "flat_parapet", "B": "hip", "C": "gable", "D": "mansard"}[var]

    # GRAND TOWN EMPORIUM & BAZAAR — 2-Story Storefront + Illuminated Fascia + Upper Gallery + Giant Crest!
    b.add_chibi_wing((0.0, 0.52, z0), (4.65, 2.86, 2.38), th["wall"], th["roof"], "mansard", "wood_mid")
    top = b.add_chibi_wing((0.0, 0.52, z0 + 2.34), (3.85, 2.42, 1.88), "cream_wall", th["roof"], rstyle, "wood_mid")
    add_store_crest(b, var, (0.0, 0.52, top - 0.04), scale=1.32, roof_sw=th["roof"])
    b.add_arched_door((0.0, 0.52 - 1.42, z0), width=1.20, height=1.74)
    for sx in (-1.48, 1.48):
        b.add_tall_shop_window((sx, 0.52 - 1.42, z0 + 1.20), width=1.26, height=1.10, frame_sw="wood_mid")
        b.add_hanging_lantern((sx * 1.18, -1.55, z0 + 2.12), chain_len=0.18, glow_idx=1)
    b.add_striped_canopy((0.0, 0.52 - 1.48, z0 + 2.14), width=4.48, depth=0.94, stripes=11, sw_a=th["awning"])
    # Upper gallery glowing windows & railing
    b.add_rounded_box((3.25, 0.62, 0.16), loc=(0.0, -0.92, z0 + 2.45), bevel=0.04, swatch="wood_mid")
    b.add_picket_fence((-1.52, -1.18, z0 + 2.52), (1.52, -1.18, z0 + 2.52), height=0.44, spacing=0.28, swatch="white_clean")
    for sx in (-1.05, 0.0, 1.05):
        b.add_arched_window((sx, 0.52 - 1.20, z0 + 3.32), width=0.68, height=0.88, has_flowerbox=True, flower_sw=th["flower"])
    add_market_goods_rack(b, (-1.62, -1.78, z0), rot_z_deg=12)
    add_market_goods_rack(b, ( 1.62, -1.78, z0), rot_z_deg=-12)
    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 2.4: Building 16 B_ConvenienceStore Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_store_lv1, 2: build_store_lv2, 3: build_store_lv3, 4: build_store_lv4}
    grid_objs = {}
    all_objs = []
    max_dx, max_dy = 0.0, 0.0

    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = builders[lv](var)
            info = audit_mesh_object(obj, max_width=5.96, max_depth=5.96)
            max_dx = max(max_dx, info["dx"])
            max_dy = max(max_dy, info["dy"])
            export_pack2_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    print(f"[Audit] All 16 B_ConvenienceStore verified <= 6x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_ConvenienceStore.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_ConvenienceStore_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.28 if lv == 1 else (-2.50 if lv <= 3 else -2.62),
        dist_fn=lambda lv: 12.8 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 1.95 + (lv - 1) * 0.48,
    )
    print(f"[Done] 16 B_ConvenienceStore Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
