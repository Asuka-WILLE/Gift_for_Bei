"""
Art_Pack2 Batch 1 Building 3 — B_StrawberryOrchard Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

Specs:
  - Footprint: Fixed 8.0m x 8.0m (4x4 primary 2m grid cells; geometry strictly centered <= 7.96m x 7.96m)
  - Scale: Calibrated for 1.0m Tuanzi Farmers/Gardeners (doorway ~1.64 - 1.74m)
  - Signature silhouette: Lush raised strawberry garden rows bursting with plump red/pink berries
    & white blossoms, wicker harvest baskets, wooden trellis arches, cozy fruit stand/cottage crowned
    with a GIANT plush strawberry sculpture, and warm glowing glass nursery greenhouse!
  - Progression:
      Lv1: Raised strawberry beds + rustic wooden harvest stand + wicker berry baskets + fence (~3.4 - 4.1m)
      Lv2: Expanded orchard plot + cozy sorting shed crowned by giant strawberry + trellis arch (~4.4 - 5.1m)
      Lv3: Rich berry estate + glowing glasshouse nursery wing + berry cottage + striped fruit stall (~5.4 - 6.2m)
      Lv4: Grand Fairytale Strawberry Estate + 2-story giant-strawberry cottage + glass conservatory + lanterns (~6.5 - 7.4m)
  - Variants A / B / C / D:
      A: Classic Crimson Berry Barn & Trellis (cream wall + rose_red giant strawberry + red/white awning)
      B: Sakura Pink Glasshouse Nursery (blush wall + sakura_deep berry crown + glowing glasshouse tunnel)
      C: Mint Pergola Garden Orchard (mint wall + sage roof + mint awning + wooden floral pergola)
      D: Honey Jam & Basket Cottage (butter wall + caramel roof + brick chimney + stacked berry crates)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_strawberry_orchard.py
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
    "A": {"wall": "cream_wall",  "roof": "mushroom_red",  "awning": "awning_red",   "berry": "rose_red",     "flower": "white_clean"},
    "B": {"wall": "wall_peach",  "roof": "sakura_deep",   "awning": "sakura_pink",  "berry": "sakura_deep",  "flower": "white_clean"},
    "C": {"wall": "wall_mint",   "roof": "roof_sage",     "awning": "candy_mint",   "berry": "tulip_coral",  "flower": "tulip_yellow"},
    "D": {"wall": "butter_wall", "roof": "roof_caramel",  "awning": "roof_peach",   "berry": "rose_red",     "flower": "tulip_yellow"},
}


def add_giant_strawberry_crown(b, loc, scale=1.0, berry_sw="rose_red"):
    """Iconic giant plump plush strawberry sculpture with golden seed dots & leafy green calyx!"""
    x, y, z = loc
    s = scale
    prof = [
        (0.0,       0.0),
        (0.28 * s,  0.04 * s),
        (0.56 * s,  0.26 * s),
        (0.68 * s,  0.60 * s),
        (0.60 * s,  0.96 * s),
        (0.38 * s,  1.22 * s),
        (0.0,       1.32 * s),
    ]
    b.add_lathe(prof, segs=22, loc=(x, y, z), swatch=berry_sw)
    # Tiny golden strawberry seed pips around belly
    for ring_z, ring_r, cnt in ((0.42 * s, 0.62 * s, 8), (0.82 * s, 0.62 * s, 7)):
        for i in range(cnt):
            a = 2.0 * math.pi * i / cnt + ring_z * 2.0
            b.add_sphere(0.042 * s, loc=(x + math.cos(a) * ring_r, y + math.sin(a) * ring_r, z + ring_z),
                         u_segs=6, v_segs=4, swatch="wheat_gold")
    # Lush 5-leaf star calyx crown & stem on top!
    b.add_capsule((x, y, z + 1.24 * s), (x, y, z + 1.56 * s), 0.065 * s, 0.05 * s, segs=8, swatch="sprout_green")
    for i in range(5):
        a = i * 72.0 + 18.0
        b.add_plump_leaf((x, y, z + 1.28 * s), length=0.58 * s, max_w=0.18 * s, max_thick=0.06 * s,
                         tilt_deg=18, yaw_deg=a, arch_h=0.08 * s, swatch="clover_green")


def add_strawberry_rows(b, x0, y0, width, depth, rows=3, cols=5, z0=0.12, berry_sw="rose_red"):
    """Plump raised soil beds overflowing with leafy green bushes, bright strawberries & white blooms!"""
    row_step = depth / max(1, rows)
    for r in range(rows):
        ry = y0 - depth * 0.5 + (r + 0.5) * row_step
        b.add_rounded_box((width, row_step * 0.68, 0.24), loc=(x0, ry, z0 + 0.12), bevel=0.07, swatch="soil_warm")
        # Wooden plank bed edging
        b.add_rounded_box((width + 0.08, row_step * 0.74, 0.16), loc=(x0, ry, z0 + 0.08), bevel=0.03, swatch="wood_light")
        for c in range(cols):
            bx = x0 - width * 0.42 + (c / max(1, cols - 1)) * (width * 0.84)
            b.add_sphere((0.30, 0.28, 0.22), loc=(bx, ry, z0 + 0.34), u_segs=10, v_segs=8, swatch="clover_green")
            for k in range(3):
                a = k * 2.1 + c * 0.9 + r
                px, py = bx + math.cos(a) * 0.19, ry + math.sin(a) * 0.17
                b.add_sphere((0.085, 0.085, 0.105), loc=(px, py, z0 + 0.44), u_segs=8, v_segs=6, swatch=berry_sw)
            b.add_sphere(0.055, loc=(bx, ry - 0.10, z0 + 0.56), u_segs=6, v_segs=4, swatch="white_clean")


def add_berry_baskets(b, loc, count=2, berry_sw="rose_red"):
    """Cute round wicker baskets heaped with freshly picked strawberries!"""
    x, y, z = loc
    offs = [(0.0, 0.0, 1.0), (0.68, -0.18, 0.86), (-0.58, -0.22, 0.82)]
    for i in range(min(count, len(offs))):
        ox, oy, s = offs[i]
        b.add_cylinder(0.24 * s, 0.30 * s, 0.34 * s, segs=14, loc=(x + ox, y + oy, z + 0.17 * s),
                       bevel_caps=0.03, swatch="straw_hat")
        b.add_torus(0.28 * s, 0.03 * s, major_segs=14, minor_segs=6, loc=(x + ox, y + oy, z + 0.34 * s), swatch="wood_light")
        for k in range(5):
            a = k * 2.0 * math.pi / 5.0
            b.add_sphere(0.09 * s, loc=(x + ox + math.cos(a) * 0.12 * s, y + oy + math.sin(a) * 0.12 * s, z + 0.38 * s),
                         u_segs=8, v_segs=6, swatch=berry_sw)
        b.add_sphere(0.095 * s, loc=(x + ox, y + oy, z + 0.45 * s), u_segs=8, v_segs=6, swatch=berry_sw)


def add_berry_greenhouse(b, loc, size_xyz, frame_sw="white_clean", berry_sw="rose_red"):
    """Glowing arched fairy glasshouse tunnel filled with berry planters."""
    sx, sy, sz = size_xyz
    x, y, z = loc
    b.add_rounded_box((sx, sy, 0.46), loc=(x, y, z + 0.23), bevel=0.06, swatch="stone_warm")
    # Glowing vaulted glass dome/tunnel core
    b.add_rounded_box((sx * 0.88, sy * 0.88, sz * 0.62), loc=(x, y, z + 0.46 + sz * 0.31),
                      bevel=0.14, swatch="window_glow", mat_index=1)
    b.add_cylinder(sx * 0.45, sx * 0.45, sy * 0.88, segs=18, loc=(x, y, z + 0.46 + sz * 0.60),
                   rot_deg=(90, 0, 0), bevel_caps=0.06, swatch="window_glow", mat_index=1)
    # Crisp structural white greenhouse ribs
    for ry in (-sy * 0.42, 0.0, sy * 0.42):
        b.add_torus(sx * 0.47, 0.055, major_segs=18, minor_segs=6, loc=(x, y + ry, z + 0.46 + sz * 0.58),
                    rot_deg=(90, 0, 0), swatch=frame_sw)
        for side in (-1.0, 1.0):
            b.add_capsule((x + side * sx * 0.46, y + ry, z + 0.42),
                          (x + side * sx * 0.46, y + ry, z + 0.46 + sz * 0.60), 0.055, 0.055, segs=8, swatch=frame_sw)
    b.add_arched_door((x, y - sy * 0.46, z + 0.12), width=1.02, height=1.52, frame_sw=frame_sw, panel_sw="wood_light", has_window=True)


def add_berry_trellis_arch(b, loc, width=1.95, height=2.25, rot_z_deg=0.0, berry_sw="rose_red"):
    """Welcoming wooden orchard trellis arch draped in leafy berry vines."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    for sx in (-width * 0.5, width * 0.5):
        b.add_capsule(wpos((sx, 0, 0)), wpos((sx, 0, height * 0.72)), 0.08, 0.075, segs=8, swatch="white_clean")
    b.add_bezier_tube(wpos((-width * 0.5, 0, height * 0.70)),
                      wpos((0, 0, height * 1.18)),
                      wpos((width * 0.5, 0, height * 0.70)), 0.075, 0.075, steps=12, segs=8, swatch="white_clean")
    for t in (0.18, 0.38, 0.62, 0.82):
        mt = 1.0 - t
        ax = (-width * 0.5) * mt * mt + (width * 0.5) * t * t
        az = (height * 0.70) * mt * mt + (height * 1.18) * 2 * mt * t + (height * 0.70) * t * t
        b.add_sphere(0.18, loc=wpos((ax, 0, az + 0.05)), u_segs=8, v_segs=6, swatch="clover_green")
        b.add_sphere(0.095, loc=wpos((ax, -0.12, az - 0.02)), u_segs=8, v_segs=6, swatch=berry_sw)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR STRAWBERRY ORCHARD (8x8m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_orchard_lv1(var):
    b = Pack2Builder(f"B_StrawberryOrchard_Lv1_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 4, 1, terrace_sw="stone_warm", has_steps=False)

    if var == "A":
        add_strawberry_rows(b, -1.45, 0.15, 3.65, 4.85, rows=3, cols=4, z0=z0, berry_sw=th["berry"])
        top = b.add_chibi_wing((1.88, 1.35, z0), (2.45, 2.25, 2.05), th["wall"], th["roof"], "gable", "wood_mid")
        add_giant_strawberry_crown(b, (1.88, 1.35, top - 0.10), scale=0.88, berry_sw=th["berry"])
        b.add_striped_canopy((1.88, 1.35 - 1.18, z0 + 1.85), width=2.20, depth=0.78, sw_a=th["awning"])
        b.add_tall_shop_window((1.88, 1.35 - 1.12, z0 + 1.08), width=1.45, height=0.96, frame_sw="wood_mid")
        add_berry_baskets(b, (1.75, -1.65, z0), count=3, berry_sw=th["berry"])
        b.add_picket_fence((-3.35, -3.10, z0 - 0.08), (-0.85, -3.10, z0 - 0.08), height=0.60, swatch="white_clean")

    elif var == "B":
        add_strawberry_rows(b, 1.45, 0.15, 3.65, 4.85, rows=3, cols=4, z0=z0, berry_sw=th["berry"])
        add_berry_greenhouse(b, (-1.75, 1.15, z0), (2.65, 3.05, 2.25), frame_sw="white_clean", berry_sw=th["berry"])
        add_giant_strawberry_crown(b, (-1.75, 1.15, z0 + 2.48), scale=0.82, berry_sw=th["berry"])
        add_berry_baskets(b, (-1.85, -1.75, z0), count=3, berry_sw=th["berry"])
        b.add_picket_fence((0.85, -3.10, z0 - 0.08), (3.35, -3.10, z0 - 0.08), height=0.60, swatch="white_clean")

    elif var == "C":
        add_strawberry_rows(b, 0.0, -1.15, 6.25, 2.85, rows=2, cols=6, z0=z0, berry_sw=th["berry"])
        top = b.add_chibi_wing((0.0, 1.78, z0), (3.45, 2.35, 2.10), th["wall"], th["roof"], "hip", "wood_mid")
        add_giant_strawberry_crown(b, (0.0, 1.78, top - 0.12), scale=0.92, berry_sw=th["berry"])
        b.add_arched_door((-0.82, 1.78 - 1.18, z0), width=1.10, height=1.62)
        b.add_tall_shop_window((0.72, 1.78 - 1.18, z0 + 1.12), width=1.35, height=0.96, frame_sw="wood_mid")
        b.add_striped_canopy((0.72, 1.78 - 1.24, z0 + 1.92), width=1.65, depth=0.76, sw_a=th["awning"])
        add_berry_trellis_arch(b, (0.0, -3.10, z0), width=2.05, height=2.25, berry_sw=th["berry"])

    else:  # var == "D"
        add_strawberry_rows(b, -1.45, -0.35, 3.65, 4.45, rows=3, cols=4, z0=z0, berry_sw=th["berry"])
        top = b.add_chibi_wing((1.88, 1.15, z0), (2.65, 2.45, 2.15), th["wall"], th["roof"], "gable", "wood_dark")
        b.add_arched_door((1.88, 1.15 - 1.22, z0), width=1.10, height=1.62, has_awning=True, awning_sw=th["awning"])
        b.add_chimney((2.75, 1.85, top - 0.18), width=0.46, height=1.10, has_smoke_puff=True)
        add_berry_baskets(b, (1.65, -1.85, z0), count=3, berry_sw=th["berry"])
        b.add_flower_tuft((-2.95, 2.55, z0), scale=1.45, flower_sw=th["flower"], num_blooms=5)

    return b.build_object(ground_to_zero=True)


def build_orchard_lv2(var):
    b = Pack2Builder(f"B_StrawberryOrchard_Lv2_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 4, 2, terrace_sw="stone_warm")

    if var == "A":
        add_strawberry_rows(b, -1.55, -0.15, 3.75, 5.15, rows=3, cols=4, z0=z0, berry_sw=th["berry"])
        top = b.add_chibi_wing((1.85, 1.38, z0), (2.85, 2.55, 2.30), th["wall"], th["roof"], "gable", "wood_mid")
        add_giant_strawberry_crown(b, (1.85, 1.38, top - 0.10), scale=1.05, berry_sw=th["berry"])
        b.add_arched_door((1.05, 1.38 - 1.26, z0), width=1.12, height=1.64)
        b.add_tall_shop_window((2.38, 1.38 - 1.26, z0 + 1.15), width=1.12, height=0.98, frame_sw="wood_mid")
        b.add_striped_canopy((2.38, 1.38 - 1.32, z0 + 1.98), width=1.40, depth=0.78, sw_a=th["awning"])
        add_berry_trellis_arch(b, (-1.55, -3.05, z0), width=2.05, height=2.30, berry_sw=th["berry"])
        add_berry_baskets(b, (1.85, -1.85, z0), count=3, berry_sw=th["berry"])

    elif var == "B":
        add_strawberry_rows(b, 1.55, -0.15, 3.75, 5.15, rows=3, cols=4, z0=z0, berry_sw=th["berry"])
        add_berry_greenhouse(b, (-1.85, 1.15, z0), (2.95, 3.35, 2.48), frame_sw="white_clean", berry_sw=th["berry"])
        add_giant_strawberry_crown(b, (-1.85, 1.15, z0 + 2.75), scale=1.0, berry_sw=th["berry"])
        add_berry_baskets(b, (-1.85, -1.95, z0), count=3, berry_sw=th["berry"])
        add_berry_trellis_arch(b, (1.55, -3.05, z0), width=2.05, height=2.30, berry_sw=th["berry"])

    elif var == "C":
        add_strawberry_rows(b, 0.0, -1.25, 6.45, 2.95, rows=2, cols=6, z0=z0, berry_sw=th["berry"])
        top = b.add_chibi_wing((0.0, 1.75, z0), (4.15, 2.55, 2.35), th["wall"], th["roof"], "mansard", "wood_mid")
        add_giant_strawberry_crown(b, (0.0, 1.75, top - 0.08), scale=1.08, berry_sw=th["berry"])
        b.add_arched_door((-1.05, 1.75 - 1.26, z0), width=1.14, height=1.66)
        b.add_tall_shop_window((0.78, 1.75 - 1.26, z0 + 1.16), width=1.72, height=1.04, frame_sw="wood_mid")
        b.add_striped_canopy((0.78, 1.75 - 1.32, z0 + 2.02), width=2.05, depth=0.84, sw_a=th["awning"])
        add_berry_trellis_arch(b, (0.0, -3.12, z0), width=2.15, height=2.35, berry_sw=th["berry"])
        add_berry_baskets(b, (-2.65, -2.55, z0), count=2, berry_sw=th["berry"])

    else:  # var == "D"
        add_strawberry_rows(b, -1.55, -0.25, 3.75, 4.95, rows=3, cols=4, z0=z0, berry_sw=th["berry"])
        top = b.add_chibi_wing((1.85, 1.25, z0), (2.95, 2.65, 2.35), th["wall"], th["roof"], "gable", "wood_dark")
        add_giant_strawberry_crown(b, (1.85, 1.25, top - 0.10), scale=1.0, berry_sw=th["berry"])
        b.add_arched_door((1.05, 1.25 - 1.32, z0), width=1.14, height=1.66)
        b.add_tall_shop_window((2.38, 1.25 - 1.32, z0 + 1.15), width=1.12, height=0.98, frame_sw="wood_dark")
        b.add_striped_canopy((2.38, 1.25 - 1.38, z0 + 1.98), width=1.42, depth=0.78, sw_a=th["awning"])
        b.add_chimney((2.85, 1.98, top - 0.15), width=0.50, height=1.22, has_smoke_puff=True)
        add_berry_baskets(b, (1.85, -1.95, z0), count=3, berry_sw=th["berry"])

    return b.build_object(ground_to_zero=True)


def build_orchard_lv3(var):
    b = Pack2Builder(f"B_StrawberryOrchard_Lv3_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 4, 3, terrace_sw="stone_warm")

    if var == "A":
        # Two-story Red Strawberry Cottage + Side Glasshouse Nursery + Front Berry Beds!
        add_strawberry_rows(b, 0.0, -1.55, 6.45, 2.75, rows=2, cols=6, z0=z0, berry_sw=th["berry"])
        b.add_chibi_wing((-1.25, 1.75, z0), (3.85, 2.68, 2.25), th["wall"], th["roof"], "mansard", "wood_mid")
        top = b.add_chibi_wing((-1.25, 1.75, z0 + 2.20), (3.05, 2.25, 1.65), "cream_wall", th["roof"], "dome", "wood_mid")
        add_giant_strawberry_crown(b, (-1.25, 1.75, top - 0.14), scale=1.22, berry_sw=th["berry"])
        add_berry_greenhouse(b, (2.15, 1.68, z0), (2.45, 2.85, 2.35), frame_sw="white_clean", berry_sw=th["berry"])
        b.add_arched_door((-2.15, 1.75 - 1.34, z0), width=1.14, height=1.68)
        b.add_tall_shop_window((-0.55, 1.75 - 1.34, z0 + 1.18), width=1.62, height=1.04, frame_sw="wood_mid")
        b.add_striped_canopy((-0.55, 1.75 - 1.40, z0 + 2.04), width=1.94, depth=0.84, sw_a=th["awning"])
        for sx in (-2.05, -0.45):
            b.add_arched_window((sx, 1.75 - 1.12, z0 + 3.06), width=0.68, height=0.84, has_flowerbox=True, flower_sw=th["flower"])
        add_berry_trellis_arch(b, (0.0, -3.22, z0), width=2.20, height=2.40, berry_sw=th["berry"])

    elif var == "B":
        # Sakura Berry Glass Conservatory Palace + Berry Kiosk!
        add_strawberry_rows(b, 0.0, -1.55, 6.45, 2.75, rows=2, cols=6, z0=z0, berry_sw=th["berry"])
        b.add_chibi_wing((1.35, 1.75, z0), (3.55, 2.65, 2.25), th["wall"], th["roof"], "mansard", "wood_mid")
        top = b.add_chibi_wing((1.35, 1.75, z0 + 2.20), (2.85, 2.20, 1.65), "cream_wall", th["roof"], "dome", "wood_mid")
        add_giant_strawberry_crown(b, (1.35, 1.75, top - 0.14), scale=1.22, berry_sw=th["berry"])
        add_berry_greenhouse(b, (-1.95, 1.68, z0), (2.75, 2.95, 2.55), frame_sw="white_clean", berry_sw=th["berry"])
        b.add_arched_door((0.45, 1.75 - 1.32, z0), width=1.14, height=1.68)
        b.add_tall_shop_window((2.05, 1.75 - 1.32, z0 + 1.18), width=1.45, height=1.02, frame_sw="wood_mid")
        b.add_striped_canopy((2.05, 1.75 - 1.38, z0 + 2.02), width=1.75, depth=0.82, sw_a=th["awning"])
        b.add_round_window((1.35, 1.75 - 1.10, z0 + 3.08), radius=0.36, has_flowerbox=True, flower_sw=th["flower"])
        add_berry_baskets(b, (-2.65, -2.85, z0), count=3, berry_sw=th["berry"])

    elif var == "C":
        # Two-story Mint Orchard Pavilion + Twin Berry Beds + Pergola Arch!
        add_strawberry_rows(b, 0.0, -1.45, 6.55, 2.85, rows=2, cols=6, z0=z0, berry_sw=th["berry"])
        b.add_chibi_wing((0.0, 1.75, z0), (4.65, 2.68, 2.28), th["wall"], th["roof"], "mansard", "wood_mid")
        top = b.add_chibi_wing((0.0, 1.75, z0 + 2.24), (3.55, 2.25, 1.68), "cream_wall", th["roof"], "hip", "wood_mid")
        add_giant_strawberry_crown(b, (0.0, 1.75, top - 0.12), scale=1.26, berry_sw=th["berry"])
        b.add_arched_door((-1.15, 1.75 - 1.34, z0), width=1.14, height=1.68)
        b.add_tall_shop_window((0.85, 1.75 - 1.34, z0 + 1.18), width=1.88, height=1.06, frame_sw="wood_mid")
        b.add_striped_canopy((0.85, 1.75 - 1.40, z0 + 2.05), width=2.22, depth=0.86, sw_a=th["awning"])
        for sx in (-0.95, 0.95):
            b.add_arched_window((sx, 1.75 - 1.12, z0 + 3.10), width=0.72, height=0.88, has_flowerbox=True, flower_sw=th["flower"])
        add_berry_trellis_arch(b, (0.0, -3.22, z0), width=2.25, height=2.45, berry_sw=th["berry"])

    else:  # var == "D"
        # Two-story Honey Jam & Harvest Manor + Berry Beds + Chimney!
        add_strawberry_rows(b, 0.0, -1.50, 6.45, 2.75, rows=2, cols=6, z0=z0, berry_sw=th["berry"])
        b.add_chibi_wing((0.0, 1.75, z0), (4.55, 2.68, 2.28), th["wall"], th["roof"], "mansard", "wood_dark")
        top = b.add_chibi_wing((0.0, 1.75, z0 + 2.24), (3.55, 2.25, 1.70), "butter_wall", th["roof"], "gable", "wood_dark")
        add_giant_strawberry_crown(b, (0.0, 1.75, top - 0.10), scale=1.18, berry_sw=th["berry"])
        b.add_arched_door((-1.12, 1.75 - 1.34, z0), width=1.14, height=1.68)
        b.add_tall_shop_window((0.82, 1.75 - 1.34, z0 + 1.18), width=1.82, height=1.04, frame_sw="wood_dark")
        b.add_striped_canopy((0.82, 1.75 - 1.40, z0 + 2.04), width=2.14, depth=0.84, sw_a=th["awning"])
        b.add_chimney((-1.62, 2.40, top - 0.15), width=0.54, height=1.35, has_smoke_puff=True)
        for sx in (-0.92, 0.92):
            b.add_arched_window((sx, 1.75 - 1.12, z0 + 3.10), width=0.72, height=0.88, has_shutters=True, shutter_sw="roof_sage")
        add_berry_baskets(b, (2.65, -2.85, z0), count=3, berry_sw=th["berry"])

    return b.build_object(ground_to_zero=True)


def build_orchard_lv4(var):
    b = Pack2Builder(f"B_StrawberryOrchard_Lv4_{var}")
    th = THEMES[var]
    z0 = b.add_plot_base(4, 4, 4, terrace_sw="stone_warm")

    if var == "A":
        # GRAND STRAWBERRY ESTATE — 2-Story Giant-Berry Chateau + Glasshouse + Lush Orchard & Arch!
        add_strawberry_rows(b, 0.0, -1.52, 6.55, 2.72, rows=2, cols=6, z0=z0, berry_sw=th["berry"])
        b.add_chibi_wing((-1.15, 1.75, z0), (4.15, 2.78, 2.38), th["wall"], th["roof"], "mansard", "wood_mid")
        top = b.add_chibi_wing((-1.15, 1.75, z0 + 2.34), (3.25, 2.30, 1.85), "cream_wall", th["roof"], "dome", "wood_mid")
        add_giant_strawberry_crown(b, (-1.15, 1.75, top - 0.14), scale=1.42, berry_sw=th["berry"])
        add_berry_greenhouse(b, (2.25, 1.65, z0), (2.45, 2.95, 2.55), frame_sw="white_clean", berry_sw=th["berry"])
        b.add_arched_door((-2.15, 1.75 - 1.38, z0), width=1.18, height=1.74)
        b.add_tall_shop_window((-0.42, 1.75 - 1.38, z0 + 1.20), width=1.76, height=1.08, frame_sw="wood_mid")
        b.add_striped_canopy((-0.42, 1.75 - 1.44, z0 + 2.10), width=2.08, depth=0.88, sw_a=th["awning"])
        for sx in (-1.95, -0.35):
            b.add_arched_window((sx, 1.75 - 1.14, z0 + 3.28), width=0.72, height=0.90, has_flowerbox=True, flower_sw=th["flower"])
        add_berry_trellis_arch(b, (0.0, -3.28, z0), width=2.35, height=2.55, berry_sw=th["berry"])
        add_berry_baskets(b, (-2.85, -3.00, z0), count=3, berry_sw=th["berry"])
        b.add_hanging_lantern((0.0, -3.28, z0 + 2.32), chain_len=0.14, glow_idx=1)

    elif var == "B":
        # GRAND SAKURA GLASSHOUSE CONSERVATORY — Symmetrical Twin Glass Wings + Giant Pink Berry Dome!
        add_strawberry_rows(b, 0.0, -1.55, 6.55, 2.68, rows=2, cols=6, z0=z0, berry_sw=th["berry"])
        b.add_chibi_wing((0.0, 1.75, z0), (3.45, 2.75, 2.38), th["wall"], th["roof"], "mansard", "wood_mid")
        top = b.add_chibi_wing((0.0, 1.75, z0 + 2.34), (2.85, 2.28, 1.82), "cream_wall", th["roof"], "dome", "wood_mid")
        add_giant_strawberry_crown(b, (0.0, 1.75, top - 0.14), scale=1.42, berry_sw=th["berry"])
        for side in (-1.0, 1.0):
            add_berry_greenhouse(b, (side * 2.55, 1.68, z0), (1.88, 2.65, 2.35), frame_sw="white_clean", berry_sw=th["berry"])
        b.add_arched_door((0.0, 1.75 - 1.38, z0), width=1.18, height=1.74, has_awning=True, awning_sw=th["awning"])
        b.add_round_window((0.0, 1.75 - 1.14, z0 + 3.28), radius=0.40, has_flowerbox=True, flower_sw=th["flower"])
        add_berry_trellis_arch(b, (0.0, -3.28, z0), width=2.30, height=2.50, berry_sw=th["berry"])
        b.add_hanging_lantern((0.0, -3.28, z0 + 2.28), chain_len=0.14, glow_idx=2)

    elif var == "C":
        # GRAND MINT BOTANICAL BERRY MANOR — 2-Story Pavilion + Twin Corner Berry Turrets + Arch!
        add_strawberry_rows(b, 0.0, -1.52, 6.55, 2.72, rows=2, cols=6, z0=z0, berry_sw=th["berry"])
        b.add_chibi_wing((0.0, 1.75, z0), (4.35, 2.78, 2.38), th["wall"], th["roof"], "mansard", "wood_mid")
        top = b.add_chibi_wing((0.0, 1.75, z0 + 2.34), (3.45, 2.30, 1.85), "cream_wall", th["roof"], "hip", "wood_mid")
        add_giant_strawberry_crown(b, (0.0, 1.75, top - 0.12), scale=1.40, berry_sw=th["berry"])
        for side in (-1.0, 1.0):
            tx = side * 2.65
            b.add_cylinder(0.84, 0.80, 4.15, segs=18, loc=(tx, 1.68, z0 + 2.08), swatch="cream_wall")
            b.add_cylinder(1.04, 0.08, 1.28, segs=18, loc=(tx, 1.68, z0 + 4.75), swatch=th["roof"])
            b.add_round_window((tx, 1.68 - 0.82, z0 + 3.18), radius=0.30, has_flowerbox=True, flower_sw=th["flower"])
        b.add_arched_door((-0.95, 1.75 - 1.38, z0), width=1.18, height=1.74)
        b.add_tall_shop_window((0.82, 1.75 - 1.38, z0 + 1.20), width=1.72, height=1.08, frame_sw="wood_mid")
        b.add_striped_canopy((0.82, 1.75 - 1.44, z0 + 2.10), width=2.04, depth=0.86, sw_a=th["awning"])
        add_berry_trellis_arch(b, (0.0, -3.28, z0), width=2.35, height=2.55, berry_sw=th["berry"])

    else:  # var == "D"
        # GRAND HONEY JAM HOUSE & ORCHARD — 2.5-Story Jam Cottage + Twin Chimneys + Berry Terrace!
        add_strawberry_rows(b, 0.0, -1.52, 6.55, 2.72, rows=2, cols=6, z0=z0, berry_sw=th["berry"])
        b.add_chibi_wing((0.0, 1.75, z0), (4.85, 2.78, 2.38), th["wall"], th["roof"], "mansard", "wood_dark")
        top = b.add_chibi_wing((0.0, 1.75, z0 + 2.34), (3.85, 2.32, 1.88), "butter_wall", th["roof"], "gable", "wood_dark")
        add_giant_strawberry_crown(b, (0.0, 1.75, top - 0.10), scale=1.36, berry_sw=th["berry"])
        b.add_arched_door((-1.18, 1.75 - 1.38, z0), width=1.18, height=1.74)
        b.add_tall_shop_window((0.88, 1.75 - 1.38, z0 + 1.20), width=1.96, height=1.08, frame_sw="wood_dark")
        b.add_striped_canopy((0.88, 1.75 - 1.44, z0 + 2.10), width=2.30, depth=0.88, sw_a=th["awning"])
        for sx in (-1.05, 1.05):
            b.add_arched_window((sx, 1.75 - 1.16, z0 + 3.30), width=0.74, height=0.90, has_shutters=True, shutter_sw="roof_sage", has_flowerbox=True, flower_sw=th["flower"])
        b.add_chimney((-1.85, 2.40, top - 0.15), width=0.56, height=1.50, has_smoke_puff=True)
        b.add_chimney(( 1.85, 2.40, top - 0.15), width=0.56, height=1.30)
        add_berry_baskets(b, (-2.85, -3.02, z0), count=3, berry_sw=th["berry"])
        add_berry_baskets(b, ( 2.85, -3.02, z0), count=2, berry_sw=th["berry"])

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 1.3: Building 16 B_StrawberryOrchard Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_orchard_lv1, 2: build_orchard_lv2, 3: build_orchard_lv3, 4: build_orchard_lv4}
    grid_objs = {}
    all_objs = []
    max_dx, max_dy = 0.0, 0.0

    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = builders[lv](var)
            info = audit_mesh_object(obj, max_width=7.96, max_depth=7.96)
            max_dx = max(max_dx, info["dx"])
            max_dy = max(max_dy, info["dy"])
            export_pack2_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    print(f"[Audit] All 16 B_StrawberryOrchard verified <= 8x8m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_StrawberryOrchard.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_StrawberryOrchard_16Matrix.png",
        tuanzi_y_fn=lambda lv: -3.28 if lv <= 2 else -3.55,
        dist_fn=lambda lv: 16.5 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 2.0 + (lv - 1) * 0.52,
    )
    print(f"[Done] 16 B_StrawberryOrchard Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
