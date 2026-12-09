"""
Art_Pack2 Batch 2 Building 3 — B_MilkTeaShop Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

REBUILD (v2.0): "Circular Rotunda Boba & Dessert Bar" — the square cream box + giant rooftop
boba cup is GONE. The building itself is now a round all-curved-glass dessert rotunda:
  - Rounded cream-frosting CHECKERBOARD STONE PLAZA (plaza_cream / stone_warm) with curved
    low lawn + pink flower troughs at the corners (no green lawn box!).
  - Big cylindrical rotunda (r ~1.8m) with a 180-degree wrap-around glowing floor-to-ceiling
    glass storefront (mat_index=1) + slim white mullion posts.
  - Curved wrap-around ORDER BAR (counter top at z0 + 0.85m) with boba cups, glass dessert
    cloches & macarons, and 3 colorful bar stools.
  - Signature double-layer scalloped "drip icing" skirt canopy (add_scalloped_lathe) wrapping
    the mid/upper body + puffy macaron dome roof (tiny straw/cherry garnish only).
  - Progression:
      Lv1: Single open-front boba rotunda + curved bar & 3 stools + drip-icing canopy + dome
           + side dessert cold-case display window (~4.1m)
      Lv2: Main rotunda + linked small round macaron takeout kiosk (right for A/C, left for B/D)
           + outdoor candy umbrella table + glowing menu board (~4.4m)
      Lv3: Two-tier "wedding cake" stacked rotunda + upper glass dessert lounge + cake-dollop
           ring terrace + outdoor curved staircase + string lights (~5.1m)
      Lv4: Three-rotunda fairytale dessert castle + twin sweet towers + curved glass galleries
           + twin candy umbrella tables + string lights (~5.8m)
  - Variants A / B / C / D:
      A: Caramel Pudding Cream   B: Strawberry Sakura Macaron
      C: Matcha Mint Cream       D: Taro Lavender Cream
  - Footprint: Fixed 8.0m x 6.0m (4x3 grid); geometry strictly centered <= 7.96m x 5.96m
  - Scale: Calibrated for 1.0m Tuanzi Patissiers (door ~1.60m)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_milk_tea_shop.py
"""
import os
import sys
import math
import bmesh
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
    "A": {"wall": "butter_wall", "wall2": "cream_wall", "roof": "roof_caramel",    "trim": "white_clean",
          "bar": "roof_caramel", "bar_top": "plaza_cream", "door": "wood_dark",    "cake": "butter_wall",
          "tea": "butter_wall",  "straw": "awning_red",   "umbrella": "roof_peach",
          "stools": ("awning_red", "tulip_yellow", "candy_mint"), "flower": "tulip_yellow", "cherry": "rose_red"},
    "B": {"wall": "wall_peach",  "wall2": "cream_wall", "roof": "sakura_deep",     "trim": "white_clean",
          "bar": "sakura_deep",  "bar_top": "plaza_cream", "door": "sakura_deep",  "cake": "sakura_pink",
          "tea": "sakura_pink",  "straw": "rose_red",     "umbrella": "sakura_pink",
          "stools": ("sakura_deep", "sky_pastel", "tulip_coral"), "flower": "sakura_deep", "cherry": "rose_red"},
    "C": {"wall": "wall_mint",   "wall2": "cream_wall", "roof": "candy_mint",      "trim": "white_clean",
          "bar": "roof_sage",    "bar_top": "plaza_cream", "door": "roof_sage",    "cake": "sprout_green",
          "tea": "sprout_green", "straw": "roof_sage",    "umbrella": "candy_mint",
          "stools": ("sprout_green", "tulip_yellow", "sakura_pink"), "flower": "tulip_yellow", "cherry": "maple_red"},
    "D": {"wall": "cream_wall",  "wall2": "wall_peach", "roof": "lavender_purple", "trim": "white_clean",
          "bar": "mushroom_berry", "bar_top": "plaza_cream", "door": "mushroom_berry", "cake": "lavender_purple",
          "tea": "lavender_purple", "straw": "sakura_deep", "umbrella": "sky_pastel",
          "stools": ("lavender_purple", "sakura_pink", "tulip_yellow"), "flower": "sakura_pink", "cherry": "sakura_deep"},
}


# ---------------------------------------------------------------------------
# SHARED ROTUNDA / CANDY-PLAZA HELPERS
# ---------------------------------------------------------------------------
def _polar(cx, cy, r, a_deg):
    a = math.radians(a_deg)
    return cx + r * math.cos(a), cy + r * math.sin(a)


def add_arc_boxes(b, cx, cy, r, zc, h, thick, a0, a1, n, swatch, mat_index=0, bevel=0.03, segments=1, gap=1.04):
    """n rounded boxes laid along an arc (degrees a0 -> a1) around (cx, cy) at radius r."""
    da = (a1 - a0) / n
    chord = 2.0 * r * math.sin(math.radians(abs(da)) * 0.5) * gap
    for i in range(n):
        am = a0 + (i + 0.5) * da
        x, y = _polar(cx, cy, r, am)
        b.add_rounded_box((chord, thick, h), loc=(x, y, zc), rot_deg=(0, 0, am + 90.0),
                          bevel=bevel, segments=segments, swatch=swatch, mat_index=mat_index)


def add_arc_posts(b, cx, cy, r, zc, h, rad, a0, a1, n, swatch, mat_index=0, closed=False):
    """n slim vertical posts along an arc (closed=True => full circle without duplicate)."""
    for i in range(n):
        am = a0 + (a1 - a0) * (i / n if closed else i / max(1, n - 1))
        x, y = _polar(cx, cy, r, am)
        b.add_cylinder(rad, rad, h, segs=6, loc=(x, y, zc), bevel_caps=min(0.02, rad * 0.4),
                       swatch=swatch, mat_index=mat_index)


def add_light_string(b, p0, p1, count, sag=0.22, glow_idx=1, wire_sw="iron_dark"):
    """Sagging wire with glowing fairy/warm bulbs (night-time charm)."""
    steps = max(6, count * 2)
    pts, rads = [], []
    for i in range(steps + 1):
        t = i / steps
        pts.append((p0[0] + (p1[0] - p0[0]) * t,
                    p0[1] + (p1[1] - p0[1]) * t,
                    p0[2] + (p1[2] - p0[2]) * t - sag * 4.0 * t * (1.0 - t)))
        rads.append(0.020)
    b.add_curved_tube(pts, rads, segs=6, swatch=wire_sw)
    glow_sw = "window_glow" if glow_idx == 1 else "fairy_glow"
    for i in range(count):
        t = (i + 0.5) / count
        b.add_sphere(0.075, loc=(p0[0] + (p1[0] - p0[0]) * t,
                                 p0[1] + (p1[1] - p0[1]) * t,
                                 p0[2] + (p1[2] - p0[2]) * t - sag * 4.0 * t * (1.0 - t) - 0.07),
                     u_segs=8, v_segs=6, swatch=glow_sw, mat_index=glow_idx)


def add_candy_plaza(b, flower_sw):
    """Rounded cream-frosting checkerboard stone plaza with curved lawn/flower troughs."""
    b.add_rounded_box((7.86, 5.86, 0.10), loc=(0, 0, 0.05), bevel=0.05, segments=1, swatch="stone_warm")
    for ix in range(-3, 4):
        for iy in range(-2, 3):
            sw = "plaza_cream" if (ix + iy) % 2 == 0 else "stone_warm"
            b.add_rounded_box((0.95, 0.95, 0.05), loc=(ix, iy, 0.125), bevel=0.02, segments=1, swatch=sw)
    z0 = 0.15
    for sx, sy, a0 in ((1.0, 1.0, 0.0), (-1.0, 1.0, 90.0), (-1.0, -1.0, 180.0), (1.0, -1.0, 270.0)):
        px, py = sx * 3.32, sy * 2.32
        add_arc_boxes(b, px, py, 0.40, z0 + 0.03, 0.14, 0.42, a0, a0 + 90.0, 3, "white_clean", bevel=0.04)
        add_arc_boxes(b, px, py, 0.40, z0 + 0.10, 0.10, 0.30, a0 + 4.0, a0 + 86.0, 3, "grass_bright", bevel=0.04)
        for k in range(3):
            x, y = _polar(px, py, 0.40, a0 + 18.0 + k * 27.0)
            b.add_sphere(0.085, loc=(x, y, z0 + 0.19), u_segs=8, v_segs=6, swatch=flower_sw)
    return z0


def add_rotunda(b, cx, cy, z0, r, h, wall_sw, trim_sw="white_clean", base_sw="stone_warm",
                glass_a0=-180.0, glass_a1=0.0, glass_n=10, gl0=0.90, gl1=None):
    """Round all-curved body with stone plinth, cream cornice & glowing curved glass band."""
    gl1 = h - 0.42 if gl1 is None else gl1
    b.add_cylinder(r + 0.10, r + 0.10, 0.26, segs=24, loc=(cx, cy, z0 + 0.13), bevel_caps=0.05, swatch=base_sw)
    b.add_cylinder(r, r, h, segs=24, loc=(cx, cy, z0 + h * 0.5), bevel_caps=0.04, swatch=wall_sw)
    b.add_cylinder(r + 0.07, r + 0.07, 0.14, segs=24, loc=(cx, cy, z0 + h - 0.10), bevel_caps=0.04, swatch=trim_sw)
    zc = z0 + (gl0 + gl1) * 0.5
    gh = gl1 - gl0
    add_arc_boxes(b, cx, cy, r + 0.03, zc, gh, 0.10, glass_a0, glass_a1, glass_n,
                  "window_glow", mat_index=1, bevel=0.02)
    add_arc_boxes(b, cx, cy, r + 0.06, z0 + gl0 - 0.06, 0.12, 0.16, glass_a0 - 2.0, glass_a1 + 2.0,
                  glass_n, trim_sw, bevel=0.03)
    add_arc_boxes(b, cx, cy, r + 0.06, z0 + gl1 + 0.06, 0.12, 0.16, glass_a0 - 2.0, glass_a1 + 2.0,
                  glass_n, trim_sw, bevel=0.03)
    closed = abs((glass_a1 - glass_a0) - 360.0) < 1e-3
    add_arc_posts(b, cx, cy, r + 0.08, zc, gh + 0.10, 0.048, glass_a0, glass_a1,
                  glass_n if closed else glass_n + 1, trim_sw, closed=closed)


def add_icing_skirt(b, cx, cy, z, r_wall, reach, drop, lobes, swatch, amp=0.09):
    """Scalloped 'drip icing' skirt canopy wrapping a round body (macaron / frosting look)."""
    prof = [
        (r_wall * 0.94,            z + 0.30,          0.0),
        (r_wall + reach * 0.40,    z + 0.28,          0.02),
        (r_wall + reach * 0.80,    z + 0.14,          0.05),
        (r_wall + reach,           z - 0.04,          amp),
        (r_wall + reach * 0.92,    z - drop * 0.55,   amp * 1.15),
        (r_wall + reach * 0.55,    z - drop * 0.50,   0.04),
        (r_wall * 0.94,            z - drop * 0.30,   0.0),
    ]
    b.add_scalloped_lathe(prof, lobes=lobes, segs_per_lobe=4, loc=(cx, cy, 0), swatch=swatch)
    for k in range(lobes):
        x, y = _polar(cx, cy, (r_wall + reach) * (1.0 + amp) * 0.96, 360.0 * k / lobes)
        b.add_sphere((0.15, 0.15, 0.24), loc=(x, y, z - 0.04 - drop * 0.55 - 0.05), u_segs=6, v_segs=4, swatch=swatch)


def add_macaron_roof(b, cx, cy, z, r, h, dome_sw, cream_sw="white_clean"):
    """Puffy macaron dome with a ruffled cream 'feet' ring."""
    b.add_torus(r * 0.99, 0.075, major_segs=20, minor_segs=6, loc=(cx, cy, z + 0.02), swatch=cream_sw)
    prof = [(0.0, h), (r * 0.36, h * 0.93), (r * 0.68, h * 0.72), (r * 0.92, h * 0.36), (r, 0.0), (r * 0.95, -0.14)]
    b.add_lathe(prof, segs=20, loc=(cx, cy, z), swatch=dome_sw)
    return z + h


def add_rotunda_roof(b, cx, cy, zr, r, th, lobes=12, dome_h=0.95, reach=0.55):
    """Double-layer drip-icing skirt + macaron dome (signature milk-tea silhouette)."""
    add_icing_skirt(b, cx, cy, zr - 0.18, r, reach, 0.50, lobes, "white_clean", amp=0.09)
    add_icing_skirt(b, cx, cy, zr + 0.14, r - 0.28, reach * 0.62, 0.34, lobes, th["roof"], amp=0.08)
    return add_macaron_roof(b, cx, cy, zr + 0.30, (r - 0.28) * 0.98, dome_h, th["roof"])


def add_cream_topper(b, cx, cy, z, th, s=1.0, with_straw=True):
    """Tiny whipped-cream dollop + cherry (+ optional mini straw) — light garnish only."""
    b.add_sphere((0.30 * s, 0.30 * s, 0.20 * s), loc=(cx, cy, z + 0.08 * s), u_segs=12, v_segs=8, swatch="white_clean")
    b.add_sphere(0.15 * s, loc=(cx, cy, z + 0.28 * s), u_segs=10, v_segs=8, swatch=th["cherry"])
    if with_straw:
        b.add_capsule((cx + 0.10 * s, cy, z + 0.10 * s), (cx + 0.34 * s, cy - 0.06 * s, z + 0.62 * s),
                      0.055 * s, 0.055 * s, segs=8, swatch=th["straw"])


def add_radial_door(b, cx, cy, r, z0, ang, th):
    """Arched staff door set into the curved wall at polar angle `ang`."""
    x, y = _polar(cx, cy, r + 0.06, ang)
    b.add_arched_door((x, y, z0), width=1.00, height=1.60, rot_z_deg=ang + 90.0,
                      frame_sw=th["trim"], panel_sw=th["door"], step_sw="plaza_cream")


def add_dessert_case(b, cx, cy, r, z0, ang, th):
    """Side dessert cold-case display window with glowing back panel & cakes on shelves."""
    rot = ang + 90.0
    x, y = _polar(cx, cy, r + 0.20, ang)
    loc = (x, y, z0)

    def wpos(off):
        return b._local_to_world(loc, rot, off)

    b.add_rounded_box((1.16, 0.52, 0.60), loc=wpos((0, 0, 0.30)), rot_deg=(0, 0, rot), bevel=0.05, swatch=th["bar"])
    b.add_rounded_box((1.26, 0.62, 0.10), loc=wpos((0, 0, 0.64)), rot_deg=(0, 0, rot), bevel=0.04, swatch=th["bar_top"])
    b.add_rounded_box((1.02, 0.10, 0.80), loc=wpos((0, 0.12, 1.09)), rot_deg=(0, 0, rot), bevel=0.03,
                      swatch="window_glow", mat_index=1)
    for ox in (-0.50, 0.50):
        b.add_rounded_box((0.09, 0.30, 0.80), loc=wpos((ox, 0.06, 1.09)), rot_deg=(0, 0, rot), bevel=0.03, swatch=th["trim"])
    for sz in (0.74, 1.12):
        b.add_rounded_box((1.02, 0.36, 0.06), loc=wpos((0, 0.02, sz)), rot_deg=(0, 0, rot), bevel=0.02, swatch="white_clean")
        for ox, sw in ((-0.30, th["cake"]), (0.0, "sakura_pink"), (0.30, "candy_mint")):
            b.add_cylinder(0.095, 0.085, 0.13, segs=10, loc=wpos((ox, -0.02, sz + 0.095)), bevel_caps=0.02, swatch=sw)
            b.add_sphere(0.035, loc=wpos((ox, -0.02, sz + 0.185)), u_segs=6, v_segs=4, swatch="white_clean")
    b.add_rounded_box((1.22, 0.56, 0.12), loc=wpos((0, 0.02, 1.55)), rot_deg=(0, 0, rot), bevel=0.04, swatch=th["roof"])


def add_bar_counter(b, cx, cy, r_bar, z0, a0, a1, n, body_sw, top_sw):
    """Curved wrap-around order bar; counter top surface sits at z0 + 0.85m."""
    add_arc_boxes(b, cx, cy, r_bar, z0 + 0.37, 0.74, 0.40, a0, a1, n, body_sw, bevel=0.05, segments=2)
    add_arc_boxes(b, cx, cy, r_bar, z0 + 0.80, 0.10, 0.58, a0 - 1.5, a1 + 1.5, n, top_sw, bevel=0.04, segments=2)
    add_arc_boxes(b, cx, cy, r_bar + 0.02, z0 + 0.46, 0.07, 0.46, a0, a1, n, "white_clean", bevel=0.02)


def add_boba_cup(b, x, y, z, tea_sw, straw_sw, s=1.0):
    """Mini boba milk-tea cup with cream dome lid, straw & cocoa pearls."""
    b.add_cylinder(0.065 * s, 0.085 * s, 0.17 * s, segs=10, loc=(x, y, z + 0.085 * s), bevel_caps=0.015 * s, swatch=tea_sw)
    b.add_sphere((0.082 * s, 0.082 * s, 0.06 * s), loc=(x, y, z + 0.18 * s), u_segs=8, v_segs=6, swatch="white_clean")
    b.add_capsule((x, y, z + 0.18 * s), (x + 0.03 * s, y, z + 0.34 * s), 0.017 * s, 0.017 * s, segs=6, swatch=straw_sw)
    for k in range(3):
        b.add_sphere(0.030 * s, loc=(x + 0.05 * s * math.cos(k * 2.1), y + 0.05 * s * math.sin(k * 2.1), z + 0.045 * s),
                     u_segs=6, v_segs=4, swatch="sunflower_brown")


def add_dessert_cloche(b, x, y, z, cake_sw, s=1.0):
    """Glass dessert cloche (pale aqua dome) over a mini cake on a plate."""
    b.add_cylinder(0.16 * s, 0.17 * s, 0.04 * s, segs=12, loc=(x, y, z + 0.02 * s), swatch="white_clean")
    b.add_cylinder(0.11 * s, 0.10 * s, 0.11 * s, segs=12, loc=(x, y, z + 0.095 * s), bevel_caps=0.02 * s, swatch=cake_sw)
    b.add_sphere(0.032 * s, loc=(x, y, z + 0.17 * s), u_segs=8, v_segs=6, swatch="rose_red")
    b.add_sphere((0.16 * s, 0.16 * s, 0.16 * s), loc=(x, y, z + 0.07 * s), u_segs=12, v_segs=8, swatch="water_clear")
    b.add_sphere(0.032 * s, loc=(x, y, z + 0.24 * s), u_segs=8, v_segs=6, swatch="water_clear")


def add_macaron_stack(b, x, y, z, swatches, s=1.0):
    for i, sw in enumerate(swatches):
        zz = z + 0.025 * s + i * 0.062 * s
        b.add_cylinder(0.078 * s, 0.078 * s, 0.045 * s, segs=10, loc=(x, y, zz), bevel_caps=0.018 * s, swatch=sw)
        b.add_cylinder(0.068 * s, 0.068 * s, 0.018 * s, segs=10, loc=(x, y, zz + 0.031 * s), swatch="white_clean")


def add_bar_goods(b, cx, cy, r_bar, z, a0, a1, th):
    """Boba cups, dessert cloches & macaron stacks lined along the curved bar top."""
    span = a1 - a0
    for i in range(7):
        am = a0 + span * (i + 0.5) / 7.0
        x, y = _polar(cx, cy, r_bar, am)
        if i % 3 == 0:
            add_boba_cup(b, x, y, z, th["tea"], th["straw"])
        elif i % 3 == 1:
            add_dessert_cloche(b, x, y, z, th["cake"] if i % 2 == 1 else "sakura_pink")
        else:
            add_macaron_stack(b, x, y, z, ("sakura_pink", "candy_mint", "tulip_yellow"))


def add_stool(b, x, y, z0, seat_sw, post_sw="white_clean"):
    """Colorful high bar stool (seat ~0.66m)."""
    b.add_cylinder(0.17, 0.13, 0.06, segs=12, loc=(x, y, z0 + 0.03), swatch="iron_dark")
    b.add_cylinder(0.045, 0.045, 0.54, segs=8, loc=(x, y, z0 + 0.31), swatch=post_sw)
    b.add_torus(0.14, 0.026, major_segs=12, minor_segs=6, loc=(x, y, z0 + 0.27), swatch=post_sw)
    b.add_cylinder(0.21, 0.21, 0.13, segs=14, loc=(x, y, z0 + 0.62), bevel_caps=0.045, swatch=seat_sw)


def add_back_windows(b, cx, cy, r, z0, angles, th, zc=1.25, radius=0.28):
    """Glowing round windows (with flowerboxes) on the rear half of a rotunda."""
    for ang in angles:
        x, y = _polar(cx, cy, r + 0.02, ang)
        b.add_round_window((x, y, z0 + zc), radius=radius, rot_z_deg=ang + 90.0,
                           frame_sw=th["trim"], has_flowerbox=True, flower_sw=th["flower"])


def add_glow_menu_board(b, loc, rot_z_deg, frame_sw):
    """Glowing pastel dessert & boba menu stand."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_cylinder(0.24, 0.20, 0.14, segs=10, loc=wpos((0, 0, 0.07)), swatch="stone_warm")
    b.add_capsule(wpos((0, 0, 0.10)), wpos((0, 0, 1.36)), 0.055, 0.048, segs=8, swatch="white_clean")
    b.add_rounded_box((0.68, 0.12, 0.62), loc=wpos((0, 0, 1.06)), rot_deg=(0, 0, rot_z_deg), bevel=0.04, swatch=frame_sw)
    b.add_rounded_box((0.52, 0.08, 0.46), loc=wpos((0, -0.05, 1.06)), rot_deg=(0, 0, rot_z_deg), bevel=0.02,
                      swatch="window_glow", mat_index=1)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS FOR MILK TEA SHOP (8x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_milktea_lv1(var):
    b = Pack2Builder(f"B_MilkTeaShop_Lv1_{var}")
    th = THEMES[var]
    z0 = add_candy_plaza(b, th["flower"])
    cx, cy, r, h = 0.0, 0.30, 1.95, 2.25

    add_rotunda(b, cx, cy, z0, r, h, th["wall"], trim_sw=th["trim"])
    add_radial_door(b, cx, cy, r, z0, 40.0, th)
    add_dessert_case(b, cx, cy, r, z0, -15.0, th)
    add_back_windows(b, cx, cy, r, z0, (100.0, 142.0), th)

    add_bar_counter(b, cx, cy, r + 0.35, z0, -152.0, -40.0, 8, th["bar"], th["bar_top"])
    add_bar_goods(b, cx, cy, r + 0.35, z0 + 0.85, -148.0, -44.0, th)
    for ang, sw in zip((-146.0, -124.0, -102.0), th["stools"]):
        x, y = _polar(cx, cy, r + 0.92, ang)
        add_stool(b, x, y, z0, sw)

    top = add_rotunda_roof(b, cx, cy, z0 + h, r, th, lobes=12, dome_h=1.00, reach=0.45)
    add_cream_topper(b, cx, cy, top - 0.04, th, s=1.0, with_straw=(var in ("A", "C")))
    return b.build_object(ground_to_zero=True)


def build_milktea_lv2(var):
    b = Pack2Builder(f"B_MilkTeaShop_Lv2_{var}")
    th = THEMES[var]
    z0 = add_candy_plaza(b, th["flower"])
    side = 1.0 if var in ("A", "C") else -1.0  # takeout kiosk on the right for A/C, left for B/D
    cx, cy, r, h = -side * 0.60, 0.30, 1.95, 2.35

    add_rotunda(b, cx, cy, z0, r, h, th["wall"], trim_sw=th["trim"])
    add_radial_door(b, cx, cy, r, z0, 40.0, th)
    add_back_windows(b, cx, cy, r, z0, (100.0, 142.0), th)
    add_bar_counter(b, cx, cy, r + 0.35, z0, -152.0, -40.0, 8, th["bar"], th["bar_top"])
    add_bar_goods(b, cx, cy, r + 0.35, z0 + 0.85, -148.0, -44.0, th)
    for ang, sw in zip((-146.0, -124.0, -102.0), th["stools"]):
        x, y = _polar(cx, cy, r + 0.92, ang)
        add_stool(b, x, y, z0, sw)

    top = add_rotunda_roof(b, cx, cy, z0 + h, r, th, lobes=12, dome_h=1.05, reach=0.45)
    add_cream_topper(b, cx, cy, top - 0.04, th, s=1.05, with_straw=(var in ("A", "C")))

    # Linked small round macaron takeout kiosk
    kx, ky, kr, kh = side * 2.60, 0.40, 0.85, 1.95
    add_rotunda(b, kx, ky, z0, kr, kh, th["wall2"], trim_sw=th["trim"],
                glass_a0=-150.0, glass_a1=-30.0, glass_n=5, gl0=0.88, gl1=1.52)
    add_arc_boxes(b, kx, ky, kr + 0.17, z0 + 0.84, 0.10, 0.36, -140.0, -40.0, 5, th["bar_top"], bevel=0.03)
    for am, sw in ((-112.0, th["tea"]), (-90.0, "sakura_pink"), (-68.0, "candy_mint")):
        x, y = _polar(kx, ky, kr + 0.20, am)
        add_boba_cup(b, x, y, z0 + 0.89, sw, th["straw"])
    add_icing_skirt(b, kx, ky, z0 + kh - 0.18, kr, 0.30, 0.40, 8, "white_clean", amp=0.08)
    add_macaron_roof(b, kx, ky, z0 + kh + 0.06, kr * 0.92, 0.66, th["roof"])
    b.add_sphere(0.14, loc=(kx, ky, z0 + kh + 0.76), u_segs=10, v_segs=8, swatch=th["cherry"])

    # Link corridor between rotunda and kiosk
    lx = (cx + side * r + kx - side * kr) * 0.5
    b.add_rounded_box((0.95, 1.05, 1.50), loc=(lx, 0.40, z0 + 0.75), bevel=0.07, swatch=th["wall2"])
    b.add_rounded_box((1.05, 1.15, 0.14), loc=(lx, 0.40, z0 + 1.55), bevel=0.05, swatch=th["roof"])
    b.add_round_window((lx, 0.40 - 0.54, z0 + 0.95), radius=0.26, frame_sw=th["trim"], has_flowerbox=True,
                       flower_sw=th["flower"])

    b.add_cafe_umbrella_set((side * 2.35, -2.05, z0), umbrella_sw=th["umbrella"], scale=0.70)
    add_glow_menu_board(b, (-side * 2.55, -2.15, z0), rot_z_deg=-side * 22.0, frame_sw=th["bar"])
    return b.build_object(ground_to_zero=True)


def build_milktea_lv3(var):
    b = Pack2Builder(f"B_MilkTeaShop_Lv3_{var}")
    th = THEMES[var]
    z0 = add_candy_plaza(b, th["flower"])
    cx, cy, r1, h1 = 0.0, 0.25, 2.05, 2.20

    add_rotunda(b, cx, cy, z0, r1, h1, th["wall"], trim_sw=th["trim"], glass_n=11)
    add_radial_door(b, cx, cy, r1, z0, 55.0, th)
    add_dessert_case(b, cx, cy, r1, z0, -15.0, th)
    add_back_windows(b, cx, cy, r1, z0, (20.0, 100.0), th)
    add_bar_counter(b, cx, cy, r1 + 0.35, z0, -140.0, -40.0, 8, th["bar"], th["bar_top"])
    add_bar_goods(b, cx, cy, r1 + 0.35, z0 + 0.85, -136.0, -44.0, th)
    for ang, sw in zip((-134.0, -112.0, -90.0), th["stools"]):
        x, y = _polar(cx, cy, r1 + 0.85, ang)
        add_stool(b, x, y, z0, sw)

    # Cake-plate terrace + scalloped drip rim around the lower rotunda top
    zt = z0 + h1
    b.add_cylinder(r1 + 0.14, r1 + 0.14, 0.16, segs=28, loc=(cx, cy, zt + 0.05), bevel_caps=0.05, swatch="plaza_cream")
    add_icing_skirt(b, cx, cy, zt - 0.20, r1, 0.30, 0.42, 14, th["roof"], amp=0.07)
    zf = zt + 0.13

    # Upper glass dessert lounge (full-circle glowing glass band)
    r2, h2 = 1.28, 1.50
    add_rotunda(b, cx, cy, zf, r2, h2, th["wall2"], trim_sw=th["trim"],
                glass_a0=-180.0, glass_a1=180.0, glass_n=14, gl0=0.42, gl1=1.12)

    # Cake-dollop ring terrace railing
    rr = r1 + 0.02
    add_arc_posts(b, cx, cy, rr, zf + 0.22, 0.44, 0.055, -176.0, -4.0, 13, th["trim"])
    add_arc_boxes(b, cx, cy, rr, zf + 0.42, 0.07, 0.10, -178.0, -2.0, 13, th["trim"], bevel=0.02)
    for i in range(13):
        x, y = _polar(cx, cy, rr, -176.0 + 172.0 * i / 12.0)
        b.add_sphere(0.10, loc=(x, y, zf + 0.52), u_segs=8, v_segs=6, swatch="white_clean")

    # Outdoor curved staircase hugging the left flank up to the terrace
    n_steps = 8
    a_start, a_end = 195.0, 122.0
    rise = (zf - z0) / n_steps
    prev_top = None
    for i in range(n_steps):
        am = a_start + (a_end - a_start) * (i + 0.5) / n_steps
        x, y = _polar(cx, cy, r1 + 0.30, am)
        b.add_rounded_box((0.48, 0.62, 0.16), loc=(x, y, z0 + rise * (i + 1) - 0.08),
                          rot_deg=(0, 0, am + 90.0), bevel=0.04, swatch="plaza_cream")
        px, py = _polar(cx, cy, r1 + 0.58, am)
        b.add_cylinder(0.04, 0.04, 0.52, segs=8, loc=(px, py, z0 + rise * (i + 1) + 0.26), swatch=th["trim"])
        cur_top = (px, py, z0 + rise * (i + 1) + 0.52)
        if prev_top is not None:
            b.add_capsule(prev_top, cur_top, 0.032, 0.032, segs=8, swatch=th["trim"])
        prev_top = cur_top
    lx, ly = _polar(cx, cy, r1 + 0.30, a_end - 5.0)
    b.add_rounded_box((0.62, 0.70, 0.16), loc=(lx, ly, zf - 0.08), rot_deg=(0, 0, a_end - 5.0 + 90.0),
                      bevel=0.04, swatch="plaza_cream")

    top = add_rotunda_roof(b, cx, cy, zf + h2, r2, th, lobes=10, dome_h=0.85, reach=0.45)
    add_cream_topper(b, cx, cy, top - 0.04, th, s=1.05, with_straw=(var in ("A", "C")))

    add_light_string(b, (cx - r2 - 0.05, cy - 0.2, zf + h2 - 0.25), (-rr, cy - 0.3, zf + 0.60), 5, sag=0.18, glow_idx=2)
    add_light_string(b, (cx + r2 + 0.05, cy - 0.2, zf + h2 - 0.25), (rr, cy - 0.3, zf + 0.60), 5, sag=0.18, glow_idx=2)
    add_light_string(b, (-rr * 0.72, cy - rr * 0.70, zf + 0.58), (rr * 0.72, cy - rr * 0.70, zf + 0.58), 7, sag=0.26, glow_idx=1)
    return b.build_object(ground_to_zero=True)


def build_milktea_lv4(var):
    b = Pack2Builder(f"B_MilkTeaShop_Lv4_{var}")
    th = THEMES[var]
    z0 = add_candy_plaza(b, th["flower"])
    cx, cy, r1, h1 = 0.0, 0.40, 1.90, 2.35

    add_rotunda(b, cx, cy, z0, r1, h1, th["wall"], trim_sw=th["trim"])
    add_radial_door(b, cx, cy, r1, z0, 40.0, th)
    add_back_windows(b, cx, cy, r1, z0, (100.0, 140.0), th)
    add_bar_counter(b, cx, cy, r1 + 0.35, z0, -150.0, -40.0, 8, th["bar"], th["bar_top"])
    add_bar_goods(b, cx, cy, r1 + 0.35, z0 + 0.85, -146.0, -44.0, th)
    for ang, sw in zip((-146.0, -124.0, -102.0), th["stools"]):
        x, y = _polar(cx, cy, r1 + 0.92, ang)
        add_stool(b, x, y, z0, sw)

    zt = z0 + h1
    b.add_cylinder(r1 + 0.14, r1 + 0.14, 0.16, segs=28, loc=(cx, cy, zt + 0.05), bevel_caps=0.05, swatch="plaza_cream")
    add_icing_skirt(b, cx, cy, zt - 0.20, r1, 0.30, 0.42, 14, th["roof"], amp=0.07)
    zf = zt + 0.13
    r2, h2 = 1.25, 1.60
    add_rotunda(b, cx, cy, zf, r2, h2, th["wall2"], trim_sw=th["trim"],
                glass_a0=-180.0, glass_a1=180.0, glass_n=14, gl0=0.42, gl1=1.20)
    rr = r1 + 0.02
    add_arc_posts(b, cx, cy, rr, zf + 0.22, 0.44, 0.055, -176.0, -4.0, 13, th["trim"])
    add_arc_boxes(b, cx, cy, rr, zf + 0.42, 0.07, 0.10, -178.0, -2.0, 13, th["trim"], bevel=0.02)
    for i in range(13):
        x, y = _polar(cx, cy, rr, -176.0 + 172.0 * i / 12.0)
        b.add_sphere(0.10, loc=(x, y, zf + 0.52), u_segs=8, v_segs=6, swatch="white_clean")

    top = add_rotunda_roof(b, cx, cy, zf + h2, r2, th, lobes=10, dome_h=0.92, reach=0.45)
    add_cream_topper(b, cx, cy, top - 0.04, th, s=1.15, with_straw=(var in ("A", "C")))

    # Twin sweet towers + curved glass galleries
    for side in (-1.0, 1.0):
        tx, ty, tr, tht = side * 2.60, 0.75, 0.78, 3.05
        add_rotunda(b, tx, ty, z0, tr, tht, th["wall2"], trim_sw=th["trim"],
                    glass_a0=-160.0, glass_a1=-20.0, glass_n=5, gl0=0.95, gl1=1.80)
        wx, wy = _polar(tx, ty, tr + 0.02, -90.0)
        b.add_round_window((wx, wy, z0 + 2.45), radius=0.26, frame_sw=th["trim"], has_flowerbox=True,
                           flower_sw=th["flower"])
        add_icing_skirt(b, tx, ty, z0 + tht - 0.18, tr, 0.34, 0.40, 8, "white_clean", amp=0.08)
        b.add_cylinder(tr * 1.05, 0.12, 1.05, segs=16, loc=(tx, ty, z0 + tht + 0.46), bevel_caps=0.03, swatch=th["roof"])
        b.add_sphere(0.15, loc=(tx, ty, z0 + tht + 1.06), u_segs=10, v_segs=8, swatch=th["cherry"])
        # curved glass gallery linking tower and central rotunda
        g0, g1 = (180.0, 270.0) if side > 0 else (270.0, 360.0)
        add_arc_boxes(b, tx, ty, 0.95, z0 + 0.74, 1.48, 0.26, g0, g1, 5, th["wall2"], bevel=0.05, segments=2)
        add_arc_boxes(b, tx, ty, 1.06, z0 + 0.92, 0.72, 0.08, g0 + 8.0, g1 - 8.0, 5, "window_glow",
                      mat_index=1, bevel=0.02)
        add_arc_posts(b, tx, ty, 1.10, z0 + 0.92, 0.78, 0.04, g0 + 8.0, g1 - 8.0, 6, th["trim"])
        add_arc_boxes(b, tx, ty, 0.98, z0 + 1.52, 0.12, 0.44, g0 - 4.0, g1 + 4.0, 5, th["roof"], bevel=0.04)

    b.add_cafe_umbrella_set((-2.55, -2.05, z0), umbrella_sw=th["umbrella"], scale=0.70)
    b.add_cafe_umbrella_set((2.55, -2.05, z0), umbrella_sw="sakura_pink" if var != "B" else "sky_pastel", scale=0.70)

    add_light_string(b, (-1.80, 0.60, z0 + 2.88), (-1.36, cy, zf + h2 - 0.12), 5, sag=0.20, glow_idx=1)
    add_light_string(b, (1.80, 0.60, z0 + 2.88), (1.36, cy, zf + h2 - 0.12), 5, sag=0.20, glow_idx=1)
    add_light_string(b, (-2.55, -2.05, z0 + 1.66), (2.55, -2.05, z0 + 1.66), 9, sag=0.32, glow_idx=2)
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
        tuanzi_y_fn=lambda lv: -2.62 if lv <= 2 else -2.72,
        dist_fn=lambda lv: 13.6 + (lv - 1) * 0.95,
        tz_fn=lambda lv: 1.75 + (lv - 1) * 0.42,
    )
    print(f"[Done] 16 B_MilkTeaShop Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
