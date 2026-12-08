"""
Art_Pack2 Batch 2 Building 2 — B_CraftWorkshop Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

REFACTORED ARCHITECTURE — Artisan Atelier & Craft Studio (north-light art atelier).
Zero regular cream-white boxes, zero rooftop giant props.

Specs:
  - Footprint: Fixed 8.0m x 6.0m (4x3 primary 2m grid cells; geometry strictly centered <= 7.96m x 5.96m)
  - Scale: Calibrated for 1.0m Tuanzi Artisans (doorway ~1.66m)
  - Signature silhouette (fully readable with every roof prop removed):
      * Patchwork fairytale cobblestone courtyard + wooden artisan display deck
      * ASYMMETRIC 45-DEGREE GLASS SKYLIGHT ATELIER ROOF: one entire roof slope is a huge
        wood-gridded glowing glass studio skylight (the unmistakable art-studio language)
      * Rounded pottery / weaving bay wing with a curved multi-facet glowing glass showcase
      * Outdoor craft yard: dye-cloth drying rack with 4 wavy colored cloth banners, easel with a
        colorful canvas, stepped pottery / yarn / carving display stand, paint buckets, fairy lights
  - Progression:
      Lv1: Single-story asymmetric skylight atelier + dye-cloth rack + easel + pottery display
      Lv2: + round pottery/weaving glass bay wing + open display shed + hanging craft light strings
      Lv3: Split-level two-story studio (open ground-floor display gallery + upper 45-deg skylight
           studio + outdoor art terrace)
      Lv4: Twin-slope glazed master studio + two-story round glass showroom tower + large dye-cloth
           canopy + full courtyard of pots / paint buckets / easels / warm lanterns
  - Variants A / B / C / D:
      A: Lavender gallery + warm wood
      B: Sakura-pink pottery & textile studio
      C: Mint woodcarving & dyeing workshop
      D: Sky-blue glass craft workshop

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
    "A": {"wall": "wood_light",  "roof": "lavender_purple", "trim": "wood_dark", "base": "stone_warm",
          "frame": "wood_mid",   "deck": "wood_light",      "accent": "lavender_purple",
          "cloths": ("lavender_purple", "sakura_pink", "sky_pastel", "tulip_yellow")},
    "B": {"wall": "wall_peach",  "roof": "sakura_deep",     "trim": "wood_mid",  "base": "stone_warm",
          "frame": "wood_dark",  "deck": "wood_light",      "accent": "sakura_deep",
          "cloths": ("sakura_pink", "rose_red", "tulip_coral", "white_clean")},
    "C": {"wall": "wall_mint",   "roof": "mushroom_teal",   "trim": "wood_mid",  "base": "stone_light",
          "frame": "wood_dark",  "deck": "wood_light",      "accent": "mushroom_teal",
          "cloths": ("candy_mint", "sprout_green", "tulip_yellow", "sky_pastel")},
    "D": {"wall": "sandstone",   "roof": "postman_blue",    "trim": "wood_dark", "base": "stone_warm",
          "frame": "wood_mid",   "deck": "wood_light",      "accent": "postman_blue",
          "cloths": ("sky_pastel", "tulip_yellow", "sakura_pink", "lavender_purple")},
}

ZG = 0.25
COBBLE_SW = ("plaza_cream", "sandstone", "stone_light", "stone_warm")


# ---------------------------------------------------------------------------
# LOW-LEVEL SHAPE HELPERS
# ---------------------------------------------------------------------------
def add_wedge(b, size, loc, swatch, bevel=0.03, rot_z_deg=0.0, mat_index=0):
    """Right-triangle prism: near-zero height at local -Y, full height at local +Y."""
    sx, sy, sz = size
    verts = b.add_rounded_box((sx, sy, sz), loc=(0.0, 0.0, 0.0), bevel=bevel,
                              swatch=swatch, mat_index=mat_index)
    for v in verts:
        t = max(0.07, min(1.0, (v.co.y + sy * 0.5) / sy))
        v.co.z = (v.co.z + sz * 0.5) * t
    b._transform_verts(verts, loc=loc, rot_deg=(0.0, 0.0, rot_z_deg))
    return verts


def add_sloped_slab(b, x0, x1, ya, za, yb, zb, thick, swatch, bevel=0.05, extend=0.0):
    """Roof slab spanning a slope in the YZ plane (used for the studio skylight slopes)."""
    w = x1 - x0
    cx = (x0 + x1) * 0.5
    dy, dz = yb - ya, zb - za
    L = math.hypot(dy, dz)
    ang = math.degrees(math.atan2(dz, dy))
    if extend:
        ux, uz = dy / L, dz / L
        ya -= ux * extend
        za -= uz * extend
        yb += ux * extend
        zb += uz * extend
        L += 2.0 * extend
    cy, cz = (ya + yb) * 0.5, (za + zb) * 0.5
    b.add_rounded_box((w, L, thick), loc=(cx, cy, cz), rot_deg=(ang, 0, 0), bevel=bevel, swatch=swatch)
    return cx, cy, cz, L, ang


def add_glass_skylight(b, x0, x1, ya, za, yb, zb, roof_sw, frame_sw, grid=(4, 3),
                       thick=0.16, extend=0.0, inset=0.17):
    """A roof slope that is almost entirely a wood-gridded glowing studio skylight."""
    cx, cy, cz, L, ang = add_sloped_slab(b, x0, x1, ya, za, yb, zb, thick, roof_sw, extend=extend)
    w = x1 - x0
    ca, sa = math.cos(math.radians(ang)), math.sin(math.radians(ang))
    ny, nz = -sa, ca
    gw, gl = w - 2.0 * inset, L - 2.0 * inset
    off = thick * 0.5 + 0.035
    b.add_rounded_box((gw, gl, 0.10), loc=(cx, cy + ny * off, cz + nz * off), rot_deg=(ang, 0, 0),
                      bevel=0.03, swatch="window_glow", mat_index=1)
    off2 = thick * 0.5 + 0.07
    nx, nyc = grid
    for i in range(nx + 1):
        ox = -gw * 0.5 + gw * i / nx
        b.add_rounded_box((0.09, gl + 0.08, 0.15), loc=(cx + ox, cy + ny * off2, cz + nz * off2),
                          rot_deg=(ang, 0, 0), bevel=0.03, segments=1, swatch=frame_sw)
    for j in range(nyc + 1):
        t = -0.5 + j / nyc
        oy, oz = t * gl * ca, t * gl * sa
        b.add_rounded_box((gw + 0.08, 0.09, 0.15), loc=(cx, cy + ny * off2 + oy, cz + nz * off2 + oz),
                          rot_deg=(ang, 0, 0), bevel=0.03, segments=1, swatch=frame_sw)


# ---------------------------------------------------------------------------
# GROUND: PATCHWORK COBBLE COURTYARD + WOODEN DISPLAY DECK
# ---------------------------------------------------------------------------
def add_craft_courtyard(b, th, w=7.84, d=5.84):
    b.add_rounded_box((w, d, 0.14), loc=(0, 0, 0.07), bevel=0.05, swatch="stone_mid")
    b.add_rounded_box((w - 0.26, d - 0.26, 0.08), loc=(0, 0, 0.16), bevel=0.04, swatch="stone_warm")
    nx, ny = 7, 5
    tw, td = (w - 0.40) / nx, (d - 0.40) / ny
    for i in range(nx):
        for j in range(ny):
            sw = COBBLE_SW[(i * 2 + j * 3) % 4]
            b.add_rounded_box((tw * 0.93, td * 0.93, 0.06),
                              loc=(-(w - 0.40) * 0.5 + (i + 0.5) * tw, -(d - 0.40) * 0.5 + (j + 0.5) * td, 0.215),
                              bevel=0.03, segments=1, swatch=sw)
    return ZG


def add_wood_deck(b, x0, x1, y0, y1, z, sw="wood_light", plank_sw="wood_mid"):
    w, d = x1 - x0, y1 - y0
    cx, cy = (x0 + x1) * 0.5, (y0 + y1) * 0.5
    b.add_rounded_box((w, d, 0.10), loc=(cx, cy, z + 0.05), bevel=0.03, swatch=sw)
    n = max(2, int(round(d / 0.30)))
    for i in range(1, n):
        yy = y0 + d * i / n
        b.add_rounded_box((w - 0.04, 0.05, 0.03), loc=(cx, yy, z + 0.105), bevel=0.012, segments=1,
                          swatch=plank_sw)
    return z + 0.10


# ---------------------------------------------------------------------------
# ATELIER WING (ASYMMETRIC 45-DEGREE GLASS SKYLIGHT ROOF)
# ---------------------------------------------------------------------------
def add_atelier_wing(b, th, x0, x1, y0, y1, z_base, h, ridge_frac=0.62, grid=(4, 3),
                     both_glass=False, plinth=True):
    """Asymmetric gable: front slope is a full 45-degree glowing glass studio skylight."""
    w, d = x1 - x0, y1 - y0
    cx, cy = (x0 + x1) * 0.5, (y0 + y1) * 0.5
    b.add_rounded_box((w, d, h), loc=(cx, cy, z_base + h * 0.5), bevel=0.12, swatch=th["wall"])
    if plinth:
        b.add_rounded_box((w + 0.16, d + 0.16, 0.30), loc=(cx, cy, z_base + 0.15), bevel=0.07, swatch=th["base"])
    for px in (x0 + 0.11, x1 - 0.11):
        for py in (y0 + 0.11, y1 - 0.11):
            b.add_cylinder(0.12, 0.11, h, segs=10, loc=(px, py, z_base + h * 0.5), bevel_caps=0.03,
                           swatch=th["trim"])
    eave = z_base + h
    if both_glass:
        yr = cy
        rise = d * 0.5
    else:
        yr = y0 + d * ridge_frac
        rise = yr - y0
    # Gable end walls built from two back-to-back wedges
    for gx in (x0 + 0.14, x1 - 0.14):
        add_wedge(b, (0.28, yr - y0, rise), (gx, (y0 + yr) * 0.5, eave), th["wall"], bevel=0.03)
        add_wedge(b, (0.28, y1 - yr, rise), (gx, (yr + y1) * 0.5, eave), th["wall"], bevel=0.03,
                  rot_z_deg=180.0)
    add_glass_skylight(b, x0 - 0.20, x1 + 0.20, y0, eave, yr, eave + rise, th["roof"], th["frame"],
                       grid=grid, extend=0.16)
    if both_glass:
        add_glass_skylight(b, x0 - 0.20, x1 + 0.20, yr, eave + rise, y1, eave, th["roof"], th["frame"],
                           grid=grid, extend=0.16)
    else:
        add_sloped_slab(b, x0 - 0.20, x1 + 0.20, yr, eave + rise, y1, eave, 0.16, th["roof"], extend=0.16)
    # Ridge beam
    b.add_capsule((x0 - 0.24, yr, eave + rise + 0.06), (x1 + 0.24, yr, eave + rise + 0.06),
                  0.09, 0.09, segs=8, swatch=th["trim"])
    return eave + rise


def add_round_bay(b, th, loc, r=0.98, h=1.80, bands=1, roof_h=1.05, mullions=7, pots=True):
    """Rounded pottery / weaving bay wing with curved multi-facet glowing showcase glass."""
    x, y, z = loc
    b.add_cylinder(r * 1.07, r * 1.04, 0.30, segs=20, loc=(x, y, z + 0.15), bevel_caps=0.05, swatch=th["base"])
    b.add_cylinder(r, r, h, segs=20, loc=(x, y, z + 0.28 + h * 0.5), bevel_caps=0.04, swatch=th["wall"])
    band_h = h * 0.42
    for bi in range(bands):
        g0 = z + 0.28 + h * (0.24 + 0.42 * bi)
        g1 = g0 + band_h
        b.add_cylinder(r * 1.025, r * 1.025, band_h, segs=20, loc=(x, y, (g0 + g1) * 0.5),
                       bevel_caps=0.02, swatch="window_glow", mat_index=1)
        b.add_torus(r * 1.05, 0.065, major_segs=20, minor_segs=6, loc=(x, y, g0 - 0.04), swatch=th["trim"])
        b.add_torus(r * 1.05, 0.065, major_segs=20, minor_segs=6, loc=(x, y, g1 + 0.04), swatch=th["trim"])
        for i in range(mullions):
            a = math.radians(-90.0 - 118.0 + 236.0 * i / (mullions - 1))
            px, py = x + math.cos(a) * r * 1.045, y + math.sin(a) * r * 1.045
            b.add_capsule((px, py, g0 - 0.04), (px, py, g1 + 0.04), 0.05, 0.05, segs=6, swatch=th["trim"])
    if pots:
        ledge_z = z + 0.28 + h * 0.24 - 0.12
        b.add_cylinder(r * 1.24, r * 1.24, 0.10, segs=20, loc=(x, y, ledge_z), bevel_caps=0.03, swatch=th["trim"])
        for i, sw in enumerate(("tulip_coral", "sky_pastel", "tulip_yellow", "lavender_purple", "sprout_green")):
            a = math.radians(-90.0 - 72.0 + 144.0 * i / 4.0)
            px, py = x + math.cos(a) * r * 1.12, y + math.sin(a) * r * 1.12
            add_pot(b, (px, py, ledge_z + 0.05), s=0.78, sw=sw)
    prof = [(r * 1.20, 0.0), (r * 1.16, 0.11), (r * 0.72, roof_h * 0.60), (r * 0.30, roof_h * 0.92),
            (0.0, roof_h)]
    b.add_lathe(prof, segs=20, loc=(x, y, z + 0.28 + h - 0.02), cap_bottom=True, swatch=th["roof"])
    b.add_sphere(0.11, loc=(x, y, z + 0.28 + h + roof_h + 0.04), u_segs=10, v_segs=8, swatch="gold_bell")
    return z + 0.28 + h + roof_h


# ---------------------------------------------------------------------------
# CRAFT PROPS
# ---------------------------------------------------------------------------
def add_pot(b, loc, s=1.0, sw="tulip_coral"):
    x, y, z = loc
    prof = [(0.0, 0.0), (0.09 * s, 0.0), (0.17 * s, 0.11 * s), (0.15 * s, 0.24 * s), (0.08 * s, 0.31 * s),
            (0.11 * s, 0.36 * s), (0.0, 0.36 * s)]
    b.add_lathe(prof, segs=12, loc=(x, y, z), swatch=sw)


def add_yarn_ball(b, loc, s=1.0, sw="lavender_purple"):
    x, y, z = loc
    b.add_sphere(0.16 * s, loc=(x, y, z + 0.15 * s), u_segs=12, v_segs=8, swatch=sw)
    b.add_torus(0.155 * s, 0.03 * s, major_segs=14, minor_segs=6, loc=(x, y, z + 0.15 * s),
                rot_deg=(25, 0, 0), swatch=sw)
    b.add_torus(0.155 * s, 0.03 * s, major_segs=14, minor_segs=6, loc=(x, y, z + 0.15 * s),
                rot_deg=(-60, 40, 0), swatch=sw)


def add_paint_bucket(b, loc, s=1.0, sw="sky_pastel"):
    x, y, z = loc
    b.add_cylinder(0.17 * s, 0.20 * s, 0.30 * s, segs=12, loc=(x, y, z + 0.15 * s), bevel_caps=0.03,
                   swatch="metal_soft")
    b.add_cylinder(0.18 * s, 0.18 * s, 0.06 * s, segs=12, loc=(x, y, z + 0.30 * s), bevel_caps=0.02, swatch=sw)
    b.add_torus(0.20 * s, 0.022 * s, major_segs=12, minor_segs=6, loc=(x, y, z + 0.25 * s), swatch="iron_dark")


def add_dye_rack(b, loc, width=2.30, h=1.95, cloths=("lavender_purple", "sakura_pink", "sky_pastel", "tulip_yellow"),
                 rot_z=0.0):
    """Timber dye-cloth drying rack hung with wavy colored cloth banners."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for s in (-1.0, 1.0):
        b.add_capsule(wpos((s * width * 0.5, 0, 0)), wpos((s * width * 0.5, 0, h)), 0.085, 0.075, segs=8,
                      swatch="wood_dark")
        b.add_capsule(wpos((s * width * 0.5, -0.34, 0)), wpos((s * width * 0.5, 0, h * 0.55)), 0.055, 0.055,
                      segs=6, swatch="wood_mid")
        b.add_capsule(wpos((s * width * 0.5, 0.34, 0)), wpos((s * width * 0.5, 0, h * 0.55)), 0.055, 0.055,
                      segs=6, swatch="wood_mid")
    b.add_capsule(wpos((-width * 0.5 - 0.14, 0, h)), wpos((width * 0.5 + 0.14, 0, h)), 0.06, 0.06, segs=8,
                  swatch="wood_mid")
    n = len(cloths)
    cw = (width - 0.24) / n
    for i, sw in enumerate(cloths):
        cx = -width * 0.5 + 0.12 + (i + 0.5) * cw
        b.add_capsule(wpos((cx - cw * 0.44, 0, h - 0.03)), wpos((cx + cw * 0.44, 0, h - 0.03)), 0.035, 0.035,
                      segs=6, swatch="wood_light")
        segs = 6
        for k in range(segs):
            t = k / (segs - 1)
            zz = h - 0.16 - t * 1.20
            yy = 0.075 * math.sin(k * 1.7 + i * 1.3)
            b.add_rounded_box((cw * 0.86, 0.07, 0.30), loc=wpos((cx, yy, zz)),
                              rot_deg=(0, 0, rot_z + 9.0 * math.sin(k * 1.4 + i)), bevel=0.03, segments=1,
                              swatch=sw)


def add_easel(b, loc, s=1.0, rot_z=0.0):
    """Painter's easel with a colorful canvas."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for sx in (-0.32, 0.32):
        b.add_capsule(wpos((sx * s, 0.10 * s, 0)), wpos((sx * 0.25 * s, -0.05 * s, 1.55 * s)), 0.04 * s,
                      0.035 * s, segs=6, swatch="wood_mid")
    b.add_capsule(wpos((0, 0.44 * s, 0)), wpos((0, 0.02 * s, 1.50 * s)), 0.04 * s, 0.035 * s, segs=6,
                  swatch="wood_mid")
    b.add_rounded_box((0.92 * s, 0.10 * s, 0.08 * s), loc=wpos((0, -0.10 * s, 0.55 * s)), rot_deg=(0, 0, rot_z),
                      bevel=0.025, segments=1, swatch="wood_dark")
    b.add_rounded_box((0.82 * s, 0.07 * s, 0.96 * s), loc=wpos((0, -0.12 * s, 1.06 * s)), rot_deg=(-8, 0, rot_z),
                      bevel=0.03, swatch="white_clean")
    for ox, oz, sw in ((-0.22, 1.26, "rose_red"), (0.05, 1.33, "tulip_yellow"), (0.25, 1.12, "sky_pastel"),
                       (-0.10, 0.94, "sprout_green"), (0.19, 0.86, "lavender_purple")):
        b.add_sphere((0.13 * s, 0.05 * s, 0.11 * s), loc=wpos((ox * s, -0.18 * s, oz * s)),
                     rot_deg=(0, 0, rot_z), u_segs=8, v_segs=6, swatch=sw)


def add_display_steps(b, loc, s=1.0, rot_z=0.0, items=("tulip_coral", "sky_pastel", "tulip_yellow", "lavender_purple")):
    """Stepped outdoor craft display stand loaded with pots, yarn balls and carvings."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for i in range(3):
        hh = 0.24 * s * (i + 1)
        b.add_rounded_box((1.55 * s, 0.38 * s, hh), loc=wpos((0, (i - 1) * 0.38 * s, hh * 0.5)),
                          rot_deg=(0, 0, rot_z), bevel=0.04, swatch="wood_light" if i % 2 == 0 else "wood_mid")
    for i in range(3):
        hh = 0.24 * s * (i + 1)
        for k, ox in enumerate((-0.52, -0.17, 0.18, 0.53)):
            sw = items[(i * 2 + k) % len(items)]
            if (i + k) % 3 == 2:
                add_yarn_ball(b, wpos((ox * s, (i - 1) * 0.38 * s, hh)), s=0.85 * s, sw=sw)
            else:
                add_pot(b, wpos((ox * s, (i - 1) * 0.38 * s, hh)), s=0.80 * s, sw=sw)


def add_light_string(b, p0, p1, sag=0.34, n=7, glow_idx=2):
    """Sagging string of fairy lights between two anchor points."""
    pts = []
    for i in range(n + 1):
        t = i / n
        pts.append((p0[0] + (p1[0] - p0[0]) * t, p0[1] + (p1[1] - p0[1]) * t,
                    p0[2] + (p1[2] - p0[2]) * t - sag * 4.0 * t * (1.0 - t)))
    b.add_curved_tube(pts, 0.022, segs=6, swatch="iron_dark")
    for i in range(1, n):
        px, py, pz = pts[i]
        b.add_sphere(0.075, loc=(px, py, pz - 0.08), u_segs=8, v_segs=6, swatch="fairy_glow", mat_index=glow_idx)


def add_open_shed(b, th, x0, x1, y0, y1, z_base, h, tilt=11.0):
    """Open artisan display shed: posts + rafters + a mono-pitch roof, fully see-through."""
    w, d = x1 - x0, y1 - y0
    cx, cy = (x0 + x1) * 0.5, (y0 + y1) * 0.5
    t = math.tan(math.radians(tilt))
    roof_c = z_base + h + 0.12

    def rz(py):
        return roof_c + (py - cy) * t

    b.add_rounded_box((w + 0.40, d + 0.40, 0.17), loc=(cx, cy, roof_c), rot_deg=(tilt, 0, 0), bevel=0.05,
                      swatch=th["roof"])
    for px in (x0 + 0.12, x1 - 0.12):
        b.add_rounded_box((0.16, d + 0.10, 0.16), loc=(px, cy, roof_c - 0.15), rot_deg=(tilt, 0, 0), bevel=0.04,
                          swatch=th["trim"])
        for py in (y0 + 0.12, y1 - 0.12):
            b.add_capsule((px, py, z_base), (px, py, rz(py) - 0.18), 0.10, 0.09, segs=10, swatch=th["trim"])
            b.add_cylinder(0.15, 0.13, 0.14, segs=10, loc=(px, py, z_base + 0.07), bevel_caps=0.03,
                           swatch=th["base"])
    return roof_c + 0.20


def add_pennant(b, loc, h=0.70, sw="tulip_coral"):
    """Tiny weathervane pennant flag on the studio ridge."""
    x, y, z = loc
    b.add_capsule((x, y, z), (x, y, z + h), 0.03, 0.025, segs=6, swatch="iron_dark")
    b.add_sphere(0.055, loc=(x, y, z + h + 0.03), u_segs=8, v_segs=6, swatch="gold_bell")
    add_wedge(b, (0.05, 0.44, 0.26), (x + 0.22, y, z + h - 0.30), sw, bevel=0.02, rot_z_deg=90.0)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS — B_CraftWorkshop (8x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_craft_lv1(var):
    b = Pack2Builder(f"B_CraftWorkshop_Lv1_{var}")
    th = THEMES[var]
    zg = add_craft_courtyard(b, th)

    X0, X1 = -3.55, 1.60
    Y0, Y1 = 0.50, 2.75
    HB = 1.95
    ridge = add_atelier_wing(b, th, X0, X1, Y0, Y1, zg, HB, ridge_frac=0.62, grid=(5, 3))
    b.add_arched_door((-1.55, Y0 - 0.02, zg), width=1.10, height=1.64, frame_sw=th["trim"], panel_sw=th["accent"])
    b.add_tall_shop_window((0.15, Y0 - 0.02, zg + 1.10), width=1.55, height=1.10, frame_sw=th["trim"])
    add_wood_deck(b, -2.35, 1.10, -0.35, Y0 - 0.05, zg, sw=th["deck"])
    b.add_chimney((1.05, 2.35, ridge - 0.55), width=0.44, height=0.95, brick_sw="brick_warm", cap_sw="stone_warm")
    add_pennant(b, (-2.95, 1.90, ridge + 0.05), h=0.62, sw=th["accent"])

    add_dye_rack(b, (-2.15, -1.50, zg), width=2.30, h=1.95, cloths=th["cloths"])
    add_easel(b, (1.35, -1.30, zg), s=0.98, rot_z=-16.0)
    add_display_steps(b, (2.72, -1.75, zg), s=0.92, rot_z=-6.0, items=th["cloths"])
    add_paint_bucket(b, (0.35, -2.35, zg), 1.0, "sky_pastel")
    add_paint_bucket(b, (0.78, -2.48, zg), 0.92, "tulip_yellow")
    add_paint_bucket(b, (-0.10, -2.45, zg), 0.90, "rose_red")
    add_pot(b, (-0.35, -0.12, zg + 0.10), s=1.0, sw="tulip_coral")
    add_pot(b, (0.20, -0.10, zg + 0.10), s=0.85, sw="sky_pastel")
    add_yarn_ball(b, (-2.95, -0.30, zg + 0.10), s=1.0, sw=th["cloths"][0])
    add_yarn_ball(b, (-2.60, -0.42, zg + 0.10), s=0.85, sw=th["cloths"][2])

    return b.build_object(ground_to_zero=True)


def build_craft_lv2(var):
    b = Pack2Builder(f"B_CraftWorkshop_Lv2_{var}")
    th = THEMES[var]
    zg = add_craft_courtyard(b, th)

    X0, X1 = -3.55, 1.35
    Y0, Y1 = 0.40, 2.75
    HB = 2.05
    ridge = add_atelier_wing(b, th, X0, X1, Y0, Y1, zg, HB, ridge_frac=0.62, grid=(5, 3))
    b.add_arched_door((-1.75, Y0 - 0.02, zg), width=1.12, height=1.66, frame_sw=th["trim"], panel_sw=th["accent"])
    b.add_tall_shop_window((-0.15, Y0 - 0.02, zg + 1.14), width=1.55, height=1.14, frame_sw=th["trim"])
    add_wood_deck(b, -2.55, 0.95, -0.45, Y0 - 0.05, zg, sw=th["deck"])
    b.add_chimney((0.85, 2.35, ridge - 0.55), width=0.46, height=1.00, brick_sw="brick_warm", cap_sw="stone_warm")
    add_pennant(b, (-3.05, 1.90, ridge + 0.05), h=0.64, sw=th["accent"])

    # Rounded pottery / weaving glass bay wing
    add_round_bay(b, th, (2.55, 1.42, zg), r=0.98, h=1.80, bands=1, roof_h=1.05)

    # Open artisan display shed in the front-right yard
    add_open_shed(b, th, 1.15, 3.65, -2.62, -0.72, zg, 1.80)
    add_display_steps(b, (2.40, -1.72, zg), s=1.0, rot_z=0.0, items=th["cloths"])
    add_easel(b, (1.55, -1.05, zg), s=0.92, rot_z=14.0)

    add_dye_rack(b, (-2.10, -1.50, zg), width=2.40, h=2.00, cloths=th["cloths"])
    add_paint_bucket(b, (0.20, -2.40, zg), 1.0, "sky_pastel")
    add_paint_bucket(b, (0.62, -2.52, zg), 0.92, "tulip_yellow")
    add_paint_bucket(b, (-0.28, -2.48, zg), 0.90, "rose_red")
    add_pot(b, (-0.55, -0.20, zg + 0.10), s=1.0, sw="tulip_coral")
    add_yarn_ball(b, (-3.05, -0.35, zg + 0.10), s=1.0, sw=th["cloths"][0])
    add_yarn_ball(b, (-2.70, -0.48, zg + 0.10), s=0.85, sw=th["cloths"][2])

    add_light_string(b, (X1 + 0.05, Y0 - 0.10, zg + HB - 0.05), (1.15, -0.72, zg + 1.85), sag=0.30, n=6)
    add_light_string(b, (X0 + 0.20, Y0 - 0.10, zg + HB - 0.05), (-3.25, -1.50, zg + 2.00), sag=0.26, n=5)

    return b.build_object(ground_to_zero=True)


def build_craft_lv3(var):
    b = Pack2Builder(f"B_CraftWorkshop_Lv3_{var}")
    th = THEMES[var]
    zg = add_craft_courtyard(b, th)

    X0, X1 = -3.55, 1.30
    Y0, Y1 = 0.20, 2.75
    HB = 1.90
    # Ground floor: enclosed back volume + open display gallery in front
    b.add_rounded_box((X1 - X0, Y1 - 1.25, HB), loc=((X0 + X1) * 0.5, (1.25 + Y1) * 0.5, zg + HB * 0.5),
                      bevel=0.12, swatch=th["wall"])
    b.add_rounded_box((X1 - X0 + 0.16, Y1 - 1.25 + 0.16, 0.30), loc=((X0 + X1) * 0.5, (1.25 + Y1) * 0.5, zg + 0.15),
                      bevel=0.07, swatch=th["base"])
    b.add_rounded_box((X1 - X0 + 0.10, 1.15, 0.14), loc=((X0 + X1) * 0.5, 0.72, zg + 0.07), bevel=0.04,
                      swatch=th["deck"])
    for px in (-3.40, -2.05, -0.70, 0.65, 1.15):
        b.add_capsule((px, Y0 + 0.12, zg + 0.10), (px, Y0 + 0.12, zg + HB - 0.02), 0.11, 0.10, segs=10,
                      swatch=th["trim"])
        b.add_cylinder(0.16, 0.14, 0.16, segs=10, loc=(px, Y0 + 0.12, zg + 0.18), bevel_caps=0.03,
                       swatch=th["base"])
    b.add_rounded_box((X1 - X0 + 0.14, 0.20, 0.20), loc=((X0 + X1) * 0.5, Y0 + 0.12, zg + HB - 0.06),
                      bevel=0.05, swatch=th["trim"])
    b.add_arched_door((-1.35, 1.23, zg + 0.12), width=1.10, height=1.60, frame_sw=th["trim"], panel_sw=th["accent"])
    b.add_tall_shop_window((0.20, 1.23, zg + 1.18), width=1.35, height=1.05, frame_sw=th["trim"])
    add_display_steps(b, (-2.55, 0.78, zg + 0.12), s=0.82, rot_z=0.0, items=th["cloths"])
    add_easel(b, (0.45, 0.70, zg + 0.12), s=0.82, rot_z=8.0)
    b.add_hanging_lantern((-1.35, 0.55, zg + HB - 0.12), chain_len=0.18, scale=0.9, glow_idx=1)
    b.add_hanging_lantern((-2.75, 0.55, zg + HB - 0.12), chain_len=0.18, scale=0.9, glow_idx=1)

    # Upper 45-degree skylight studio
    HU = 1.25
    ridge = add_atelier_wing(b, th, X0, X1, Y0, Y1, zg + HB + 0.10, HU, ridge_frac=0.62, grid=(5, 3),
                             plinth=False)
    for uwx in (-2.55, -1.15, 0.25):
        b.add_tall_shop_window((uwx, Y0 - 0.02, zg + HB + 0.10 + 0.66), width=1.02, height=0.78, frame_sw=th["trim"])
    b.add_rounded_box((X1 - X0 + 0.24, Y1 - Y0 + 0.24, 0.18), loc=((X0 + X1) * 0.5, (Y0 + Y1) * 0.5, zg + HB + 0.05),
                      bevel=0.05, swatch=th["trim"])
    b.add_chimney((0.80, 2.35, ridge - 0.55), width=0.48, height=1.05, brick_sw="brick_warm", cap_sw="stone_warm")
    add_pennant(b, (-3.05, 1.90, ridge + 0.05), h=0.66, sw=th["accent"])

    # Outdoor art terrace + round bay wing
    add_round_bay(b, th, (2.55, 1.42, zg), r=0.98, h=1.95, bands=1, roof_h=1.05)
    add_wood_deck(b, 1.45, 3.70, -1.15, 0.30, zg, sw=th["deck"])
    add_easel(b, (2.55, -0.45, zg + 0.10), s=0.95, rot_z=-12.0)
    add_pot(b, (1.80, -0.85, zg + 0.10), s=0.95, sw="tulip_coral")
    add_pot(b, (3.35, -0.80, zg + 0.10), s=0.90, sw="sky_pastel")

    add_dye_rack(b, (-2.15, -1.62, zg), width=2.45, h=2.05, cloths=th["cloths"])
    add_display_steps(b, (0.25, -2.20, zg), s=0.88, rot_z=4.0, items=th["cloths"])
    add_paint_bucket(b, (1.70, -2.35, zg), 1.0, "sky_pastel")
    add_paint_bucket(b, (2.15, -2.48, zg), 0.92, "tulip_yellow")
    add_paint_bucket(b, (2.60, -2.38, zg), 0.90, "rose_red")

    add_light_string(b, (X1 + 0.05, Y0 - 0.10, zg + HB + HU - 0.10), (1.45, -1.15, zg + 1.95), sag=0.32, n=6)
    add_light_string(b, (X0 + 0.20, Y0 - 0.10, zg + HB + HU - 0.10), (-3.35, -1.62, zg + 2.05), sag=0.28, n=5)

    return b.build_object(ground_to_zero=True)


def build_craft_lv4(var):
    b = Pack2Builder(f"B_CraftWorkshop_Lv4_{var}")
    th = THEMES[var]
    zg = add_craft_courtyard(b, th)

    X0, X1 = -3.55, 1.20
    Y0, Y1 = 0.25, 2.75
    HB = 2.25
    b.add_rounded_box((X1 - X0, Y1 - Y0, HB), loc=((X0 + X1) * 0.5, (Y0 + Y1) * 0.5, zg + HB * 0.5),
                      bevel=0.12, swatch=th["wall"])
    b.add_rounded_box((X1 - X0 + 0.16, Y1 - Y0 + 0.16, 0.32), loc=((X0 + X1) * 0.5, (Y0 + Y1) * 0.5, zg + 0.16),
                      bevel=0.07, swatch=th["base"])
    for px in (X0 + 0.11, X1 - 0.11):
        for py in (Y0 + 0.11, Y1 - 0.11):
            b.add_cylinder(0.13, 0.12, HB, segs=10, loc=(px, py, zg + HB * 0.5), bevel_caps=0.03, swatch=th["trim"])
    b.add_arched_door((-1.55, Y0 - 0.02, zg), width=1.14, height=1.68, frame_sw=th["trim"], panel_sw=th["accent"])
    b.add_tall_shop_window((0.05, Y0 - 0.02, zg + 1.16), width=1.60, height=1.16, frame_sw=th["trim"])
    add_wood_deck(b, -2.45, 1.05, -0.50, Y0 - 0.05, zg, sw=th["deck"])
    b.add_rounded_box((X1 - X0 + 0.26, Y1 - Y0 + 0.26, 0.20), loc=((X0 + X1) * 0.5, (Y0 + Y1) * 0.5, zg + HB + 0.04),
                      bevel=0.06, swatch=th["trim"])

    # Upper master studio with TWIN glazed slopes
    HU = 1.85
    ridge = add_atelier_wing(b, th, X0, X1, Y0, Y1, zg + HB + 0.10, HU, both_glass=True, grid=(5, 3),
                             plinth=False)
    for uwx in (-2.60, -1.20, 0.20):
        b.add_tall_shop_window((uwx, Y0 - 0.02, zg + HB + 0.10 + 0.98), width=1.08, height=1.02, frame_sw=th["trim"])
    b.add_chimney((0.70, 1.50, ridge - 0.30), width=0.48, height=0.95, brick_sw="brick_warm", cap_sw="stone_warm")
    add_pennant(b, (-3.05, 1.50, ridge + 0.05), h=0.70, sw=th["accent"])

    # Two-story round glass showroom tower
    add_round_bay(b, th, (2.55, 1.45, zg), r=1.00, h=3.55, bands=2, roof_h=1.10)

    # Large dye-cloth canopy rack across the front-left yard
    add_dye_rack(b, (-2.10, -1.65, zg), width=2.60, h=2.25,
                 cloths=(th["cloths"][0], th["cloths"][1], th["cloths"][2], th["cloths"][3], th["cloths"][0]))
    add_display_steps(b, (0.45, -2.25, zg), s=0.95, rot_z=4.0, items=th["cloths"])
    add_easel(b, (2.30, -1.55, zg), s=1.0, rot_z=-14.0)
    add_easel(b, (3.25, -1.25, zg), s=0.88, rot_z=18.0)
    add_paint_bucket(b, (1.45, -2.42, zg), 1.0, "sky_pastel")
    add_paint_bucket(b, (1.90, -2.52, zg), 0.92, "tulip_yellow")
    add_paint_bucket(b, (-0.85, -2.48, zg), 0.92, "rose_red")
    add_paint_bucket(b, (-1.30, -2.55, zg), 0.86, "sprout_green")
    add_pot(b, (-0.50, -0.20, zg + 0.10), s=1.05, sw="tulip_coral")
    add_pot(b, (0.05, -0.14, zg + 0.10), s=0.90, sw="sky_pastel")
    add_yarn_ball(b, (-3.15, -0.42, zg + 0.10), s=1.05, sw=th["cloths"][0])
    add_yarn_ball(b, (-2.78, -0.55, zg + 0.10), s=0.90, sw=th["cloths"][2])

    add_light_string(b, (X1 + 0.05, Y0 - 0.10, zg + HB + 0.10), (1.55, -1.00, zg + 2.10), sag=0.34, n=6)
    add_light_string(b, (X0 + 0.20, Y0 - 0.10, zg + HB + 0.10), (-3.40, -1.65, zg + 2.25), sag=0.30, n=6)
    add_light_string(b, (2.55, 0.45, zg + 3.30), (2.30, -1.55, zg + 1.90), sag=0.30, n=5)
    b.add_hanging_lantern((-1.55, Y0 - 0.36, zg + 1.98), chain_len=0.16, scale=0.95, glow_idx=1)
    b.add_hanging_lantern((0.05, Y0 - 0.36, zg + 2.02), chain_len=0.16, scale=0.95, glow_idx=1)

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
