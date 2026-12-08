"""
Art_Pack2 Batch 2 Building 1 — B_MaterialWorkshop Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

REFACTORED ARCHITECTURE — Sawtooth Mill & Brick Kiln Yard.
Zero cream-white cottage boxes, zero green lawn pads, zero rooftop props.

Specs:
  - Footprint: Fixed 8.0m x 6.0m (4x3 primary 2m grid cells; geometry strictly centered <= 7.96m x 5.96m)
  - Scale: Calibrated for 1.0m Tuanzi Craft/Lumber Workers (doorway ~1.70m)
  - Signature silhouette (fully readable with every roof prop removed):
      * Heavy industrial stone/brick paved yard (no grass!) with a timber stacking edge
      * MODULE 1 — SAWTOOTH FACTORY: 1~3 sloped sawtooth bays whose vertical faces are continuous
        warm-glowing industrial glass skylights with iron mullions
      * MODULE 2 — OPEN SAWMILL / STONECUTTING SHED: un-walled timber-post lean-to with a big
        saw bench, circular sawblade, half logs, stacked plank piles and cut stone blocks
      * MODULE 3 — BRICK KILN + SMOKESTACK: plump round brick kiln with iron hoops, an open
        arched mouth blazing with fire glow, and a tall tapered brick chimney puffing white smoke
  - Progression:
      Lv1: Single sawtooth bay + open sawmill shed + small round kiln & chimney
      Lv2: Twin sawtooth bays + enlarged kiln with hooped tall chimney + brick/plank yard + cart
      Lv3: Triple sawtooth bays + wall-mounted gear drive shaft + big arched kiln + stonecutting area
      Lv4: Double-height triple-sawtooth mill + giant hooped kiln tower + large open shed with
           gantry crane + full timber/stone yard + warm industrial floodlights
  - Variants A / B / C / D:
      A: Classic red-brick kiln + dark iron sawtooth roof
      B: Warm sandstone works + caramel copper roof
      C: Industrial blue steel roof + stone-brick walls
      D: Forest timber mill + moss-green roof

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_material_workshop.py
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
    "A": {"wall": "brick_warm",  "course": "brick_red",  "roof": "iron_dark",   "kiln": "brick_red",
          "trim": "wood_dark",   "accent": "hardhat_yellow", "plinth": "stone_mid",
          "yard": "stone_mid",   "yard_edge": "stone_light", "joint": "stone_light",
          "shed": "iron_dark",   "plank": "wood_light"},
    "B": {"wall": "sandstone",   "course": "stone_warm", "roof": "copper_warm", "kiln": "brick_warm",
          "trim": "wood_dark",   "accent": "sky_pastel",     "plinth": "stone_mid",
          "yard": "sandstone",   "yard_edge": "stone_warm",  "joint": "stone_mid",
          "shed": "copper_warm", "plank": "wood_light"},
    "C": {"wall": "stone_light", "course": "stone_mid",  "roof": "postman_blue", "kiln": "brick_red",
          "trim": "iron_dark",   "accent": "hardhat_yellow", "plinth": "stone_mid",
          "yard": "stone_light", "yard_edge": "stone_mid",   "joint": "stone_mid",
          "shed": "postman_blue", "plank": "wood_light"},
    "D": {"wall": "wood_light",  "course": "wood_mid",   "roof": "moss_green",  "kiln": "brick_warm",
          "trim": "wood_dark",   "accent": "wheat_gold",    "plinth": "stone_warm",
          "yard": "sandstone",   "yard_edge": "stone_warm",  "joint": "stone_mid",
          "shed": "moss_green",  "plank": "log_cut"},
}

ZG = 0.22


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


# ---------------------------------------------------------------------------
# GROUND: HEAVY INDUSTRIAL PAVED YARD
# ---------------------------------------------------------------------------
def add_industrial_yard(b, th, w=7.84, d=5.84):
    b.add_rounded_box((w, d, 0.14), loc=(0, 0, 0.07), bevel=0.05, swatch=th["yard_edge"])
    b.add_rounded_box((w - 0.30, d - 0.30, 0.10), loc=(0, 0, 0.17), bevel=0.04, swatch=th["yard"])
    for x in (-2.72, -1.36, 0.0, 1.36, 2.72):
        b.add_rounded_box((0.07, d - 0.50, 0.03), loc=(x, 0, 0.222), bevel=0.012, segments=1,
                          swatch=th["joint"])
    for y in (-1.92, -0.64, 0.64, 1.92):
        b.add_rounded_box((w - 0.50, 0.07, 0.03), loc=(0, y, 0.222), bevel=0.012, segments=1,
                          swatch=th["joint"])
    return ZG


# ---------------------------------------------------------------------------
# MODULE 1 — SAWTOOTH FACTORY
# ---------------------------------------------------------------------------
def add_factory_body(b, th, x0, x1, y0, y1, z_base, h):
    w, d = x1 - x0, y1 - y0
    cx, cy = (x0 + x1) * 0.5, (y0 + y1) * 0.5
    b.add_rounded_box((w, d, h), loc=(cx, cy, z_base + h * 0.5), bevel=0.10, swatch=th["wall"])
    b.add_rounded_box((w + 0.16, d + 0.16, 0.34), loc=(cx, cy, z_base + 0.17), bevel=0.07, swatch=th["plinth"])
    n = max(3, int(round(h / 0.52)))
    for i in range(1, n):
        zz = z_base + 0.36 + (h - 0.46) * (i / n)
        b.add_rounded_box((w + 0.06, d + 0.06, 0.07), loc=(cx, cy, zz), bevel=0.025, segments=1,
                          swatch=th["course"])
    for px in (x0 + 0.10, x1 - 0.10):
        for py in (y0 + 0.10, y1 - 0.10):
            b.add_rounded_box((0.30, 0.30, h), loc=(px, py, z_base + h * 0.5), bevel=0.06, swatch=th["plinth"])
    return z_base + h


def add_sawtooth_roof(b, th, x0, x1, y_front, y_back, z_base, n, rise, frame_sw="iron_dark"):
    """N sloped sawtooth bays; every vertical front face is a glowing industrial glass skylight."""
    w = x1 - x0
    cx = (x0 + x1) * 0.5
    bay = (y_back - y_front) / n
    for i in range(n):
        yb = y_front + i * bay
        ya = yb + bay
        add_wedge(b, (w + 0.30, bay, rise), (cx, (yb + ya) * 0.5, z_base), th["roof"],
                  bevel=0.04, rot_z_deg=180.0)
        b.add_rounded_box((w - 0.10, 0.08, rise - 0.26), loc=(cx, yb - 0.015, z_base + rise * 0.5 + 0.02),
                          bevel=0.02, swatch="window_glow", mat_index=1)
        nm = max(3, int(round(w / 0.62)))
        for k in range(nm + 1):
            xx = x0 + 0.10 + (w - 0.20) * k / nm
            b.add_rounded_box((0.07, 0.12, rise - 0.18), loc=(xx, yb - 0.035, z_base + rise * 0.5 + 0.02),
                              bevel=0.02, segments=1, swatch=frame_sw)
        b.add_rounded_box((w + 0.34, 0.14, 0.14), loc=(cx, yb - 0.035, z_base + rise - 0.05),
                          bevel=0.03, segments=1, swatch=frame_sw)
        b.add_rounded_box((w + 0.34, 0.14, 0.14), loc=(cx, yb - 0.035, z_base + 0.07),
                          bevel=0.03, segments=1, swatch=frame_sw)
    return z_base + rise


def add_industrial_window(b, loc, width=0.9, height=1.0, rot_z_deg=0.0, frame_sw="iron_dark"):
    """Multi-pane iron-framed factory window (warm glow)."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((width, 0.16, height), loc=wpos((0, 0, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.04, swatch=frame_sw)
    b.add_rounded_box((width - 0.16, 0.10, height - 0.16), loc=wpos((0, -0.05, 0)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch="window_glow", mat_index=1)
    nx = max(2, int(round(width / 0.34)))
    for i in range(1, nx):
        ox = -width * 0.5 + 0.08 + (width - 0.16) * i / nx
        b.add_rounded_box((0.05, 0.06, height - 0.14), loc=wpos((ox, -0.10, 0)),
                          rot_deg=(0, 0, rot_z_deg), bevel=0.012, segments=1, swatch=frame_sw)
    for oz in (-height * 0.17, height * 0.17):
        b.add_rounded_box((width - 0.14, 0.06, 0.05), loc=wpos((0, -0.10, oz)),
                          rot_deg=(0, 0, rot_z_deg), bevel=0.012, segments=1, swatch=frame_sw)


def add_factory_door(b, th, loc, width=1.18, height=1.70, rot_z_deg=0.0):
    """Heavy iron-bound sliding workshop door with a glowing transom light."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((width + 0.24, 0.24, height + 0.14), loc=wpos((0, 0, height * 0.5 + 0.04)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch=th["trim"])
    b.add_rounded_box((width, 0.16, height), loc=wpos((0, -0.08, height * 0.5)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.03, swatch=th["accent"])
    b.add_rounded_box((width - 0.12, 0.10, 0.34), loc=wpos((0, -0.14, height - 0.28)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch="window_glow", mat_index=1)
    for s in (-1.0, 1.0):
        b.add_rounded_box((0.10, 0.20, height), loc=wpos((s * (width * 0.5 - 0.05), -0.10, height * 0.5)),
                          rot_deg=(0, 0, rot_z_deg), bevel=0.025, segments=1, swatch="iron_dark")
    b.add_rounded_box((width, 0.20, 0.10), loc=wpos((0, -0.10, height * 0.36)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.025, segments=1, swatch="iron_dark")
    b.add_rounded_box((0.08, 0.16, 0.36), loc=wpos((width * 0.28, -0.18, height * 0.52)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.025, segments=1, swatch="iron_dark")


# ---------------------------------------------------------------------------
# MODULE 2 — OPEN SAWMILL / STONECUTTING SHED
# ---------------------------------------------------------------------------
def add_open_shed(b, th, x_in, x_out, y0, y1, z_base, h, tilt=12.0):
    """Un-walled timber-post lean-to: fully see-through, posts + rafters + mono-pitch roof."""
    w, d = x_out - x_in, y1 - y0
    cx, cy = (x_in + x_out) * 0.5, (y0 + y1) * 0.5
    t = math.tan(math.radians(tilt))
    roof_c = z_base + h + 0.12

    def rz(px):
        return roof_c - (px - cx) * t

    b.add_rounded_box((w + 0.40, d + 0.40, 0.17), loc=(cx, cy, roof_c), rot_deg=(0, tilt, 0),
                      bevel=0.05, swatch=th["shed"])
    for py in (y0 + 0.12, y1 - 0.12):
        b.add_rounded_box((w + 0.10, 0.16, 0.16), loc=(cx, py, roof_c - 0.15), rot_deg=(0, tilt, 0),
                          bevel=0.04, swatch=th["trim"])
        px = x_out - 0.14
        b.add_capsule((px, py, z_base), (px, py, rz(px) - 0.18), 0.115, 0.10, segs=10, swatch=th["trim"])
        b.add_cylinder(0.17, 0.15, 0.14, segs=10, loc=(px, py, z_base + 0.07), bevel_caps=0.03,
                       swatch=th["plinth"])
        b.add_capsule((px, py, rz(px) - 0.62), (px - w * 0.44, py, rz(px - w * 0.44) - 0.22),
                      0.055, 0.055, segs=8, swatch=th["trim"])
    return roof_c + 0.20


def add_saw_bench(b, loc, s=1.0, rot_z=0.0):
    """Big joinery saw bench with a circular sawblade and a half log on the table."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    b.add_rounded_box((1.55 * s, 0.62 * s, 0.12 * s), loc=wpos((0, 0, 0.62 * s)), rot_deg=(0, 0, rot_z),
                      bevel=0.04, swatch="wood_mid")
    for sx in (-0.66, 0.66):
        for sy in (-0.24, 0.24):
            b.add_capsule(wpos((sx * s, sy * s, 0.0)), wpos((sx * s, sy * s, 0.58 * s)), 0.055 * s, 0.05 * s,
                          segs=8, swatch="wood_dark")
    b.add_rounded_box((1.40 * s, 0.08 * s, 0.08 * s), loc=wpos((0, 0, 0.20 * s)), rot_deg=(0, 0, rot_z),
                      bevel=0.02, segments=1, swatch="wood_dark")
    # Circular sawblade (metal_soft) + copper hub
    b.add_cylinder(0.42 * s, 0.42 * s, 0.05 * s, segs=22, loc=wpos((0.14 * s, 0, 0.74 * s)),
                   rot_deg=(90, 0, rot_z), bevel_caps=0.015, swatch="metal_soft")
    b.add_cylinder(0.11 * s, 0.11 * s, 0.10 * s, segs=12, loc=wpos((0.14 * s, 0, 0.74 * s)),
                   rot_deg=(90, 0, rot_z), bevel_caps=0.02, swatch="copper_warm")
    # Half log being cut
    b.add_cylinder(0.17 * s, 0.17 * s, 0.95 * s, segs=12, loc=wpos((-0.38 * s, 0, 0.82 * s)),
                   rot_deg=(0, 90, rot_z), bevel_caps=0.03, swatch="bark_brown")
    b.add_cylinder(0.14 * s, 0.14 * s, 0.97 * s, segs=10, loc=wpos((-0.38 * s, 0, 0.82 * s)),
                   rot_deg=(0, 90, rot_z), bevel_caps=0.02, swatch="log_cut")


def add_plank_stack(b, loc, n=4, length=1.55, w=0.56, rot_z=0.0, sw="wood_light"):
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for i in range(n):
        b.add_rounded_box((length, w, 0.10), loc=wpos((0.03 * (i % 2), 0, 0.09 + i * 0.105)),
                          rot_deg=(0, 0, rot_z + (i % 2) * 3.0), bevel=0.03, segments=1,
                          swatch=sw if i % 2 == 0 else "wood_mid")
    for s in (-0.36, 0.36):
        b.add_rounded_box((0.12, w + 0.06, 0.07), loc=wpos((s * length, 0, 0.03)),
                          rot_deg=(0, 0, rot_z), bevel=0.02, segments=1, swatch="wood_dark")


def add_stone_blocks(b, loc, sw="stone_light", rot_z=0.0, s=1.0):
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for i in range(2):
        for j in range(2):
            b.add_rounded_box((0.44 * s, 0.34 * s, 0.26 * s),
                              loc=wpos(((i - 0.5) * 0.48 * s, (j - 0.5) * 0.38 * s, 0.13 * s)),
                              rot_deg=(0, 0, rot_z), bevel=0.04, segments=1, swatch=sw)
    b.add_rounded_box((0.42 * s, 0.32 * s, 0.24 * s), loc=wpos((0.0, 0.0, 0.38 * s)),
                      rot_deg=(0, 0, rot_z + 14), bevel=0.04, segments=1, swatch=sw)


def add_log_pile(b, loc, length=1.30, r=0.16, n=3, rot_z=0.0):
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for i in range(n):
        ox = (i - (n - 1) * 0.5) * r * 2.05
        b.add_cylinder(r, r, length, segs=12, loc=wpos((ox, 0, r)), rot_deg=(90, 0, rot_z),
                       bevel_caps=0.03, swatch="bark_brown")
        b.add_cylinder(r * 0.82, r * 0.82, length + 0.03, segs=10, loc=wpos((ox, 0, r)),
                       rot_deg=(90, 0, rot_z), bevel_caps=0.02, swatch="log_cut")
    for i in range(n - 1):
        ox = (i - (n - 2) * 0.5) * r * 2.05
        b.add_cylinder(r, r, length, segs=12, loc=wpos((ox, 0, r + r * 1.72)), rot_deg=(90, 0, rot_z),
                       bevel_caps=0.03, swatch="bark_brown")
        b.add_cylinder(r * 0.82, r * 0.82, length + 0.03, segs=10, loc=wpos((ox, 0, r + r * 1.72)),
                       rot_deg=(90, 0, rot_z), bevel_caps=0.02, swatch="log_cut")


def add_handcart(b, loc, s=1.0, rot_z=0.0, bed_sw="wood_light", load_sw="stone_light"):
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    b.add_rounded_box((0.92 * s, 0.56 * s, 0.12 * s), loc=wpos((0, 0, 0.36 * s)), rot_deg=(0, 0, rot_z),
                      bevel=0.035, swatch=bed_sw)
    for sy in (-1.0, 1.0):
        b.add_rounded_box((0.92 * s, 0.06 * s, 0.20 * s), loc=wpos((0, sy * 0.26 * s, 0.48 * s)),
                          rot_deg=(0, 0, rot_z), bevel=0.02, segments=1, swatch="wood_mid")
        b.add_cylinder(0.20 * s, 0.20 * s, 0.08 * s, segs=14, loc=wpos((-0.18 * s, sy * 0.33 * s, 0.20 * s)),
                       rot_deg=(90, 0, rot_z), bevel_caps=0.02, swatch="iron_dark")
        b.add_capsule(wpos((0.42 * s, sy * 0.22 * s, 0.40 * s)), wpos((0.98 * s, sy * 0.22 * s, 0.62 * s)),
                      0.036 * s, 0.036 * s, segs=6, swatch="wood_dark")
    b.add_capsule(wpos((-0.42 * s, 0.0, 0.30 * s)), wpos((-0.42 * s, 0.0, 0.04 * s)),
                  0.035 * s, 0.035 * s, segs=6, swatch="wood_dark")
    for i in range(2):
        b.add_rounded_box((0.36 * s, 0.40 * s, 0.22 * s), loc=wpos(((i - 0.5) * 0.40 * s, 0, 0.52 * s)),
                          rot_deg=(0, 0, rot_z), bevel=0.04, segments=1, swatch=load_sw)


# ---------------------------------------------------------------------------
# MODULE 3 — BRICK KILN + SMOKESTACK
# ---------------------------------------------------------------------------
def add_kiln(b, th, loc, r=0.95, h=2.2, door_w=0.86, door_h=0.92, chimney_h=2.0, bands=2):
    """Plump round brick kiln with iron hoops, blazing arched mouth and a tapered smokestack."""
    x, y, z = loc
    b.add_cylinder(r * 1.10, r * 1.06, 0.26, segs=20, loc=(x, y, z + 0.13), bevel_caps=0.05, swatch="stone_mid")
    prof = [(0.0, 0.0), (r * 0.94, 0.0), (r, 0.16), (r, h * 0.56), (r * 0.93, h * 0.80),
            (r * 0.64, h * 0.97), (0.0, h * 1.04)]
    b.add_lathe(prof, segs=22, loc=(x, y, z + 0.20), swatch=th["kiln"])
    for i in range(bands):
        f = 0.24 + 0.34 * i
        b.add_torus(r * 1.005, 0.052, major_segs=22, minor_segs=6, loc=(x, y, z + 0.20 + h * f),
                    swatch="iron_dark")

    # Open arched kiln mouth blazing with fire glow
    my = y - r * 0.92
    zb = z + 0.20
    arch_r = door_w * 0.5
    rect_h = max(0.30, door_h - arch_r)
    b.add_rounded_box((door_w + 0.34, 0.36, rect_h + 0.12), loc=(x, my, zb + rect_h * 0.5 + 0.05),
                      bevel=0.06, swatch=th["kiln"])
    b.add_cylinder(arch_r + 0.17, arch_r + 0.17, 0.36, segs=18, loc=(x, my, zb + rect_h),
                   rot_deg=(90, 0, 0), bevel_caps=0.05, swatch=th["kiln"])
    b.add_rounded_box((door_w, 0.22, rect_h), loc=(x, my - 0.13, zb + rect_h * 0.5),
                      bevel=0.04, swatch="window_glow", mat_index=1)
    b.add_cylinder(arch_r, arch_r, 0.22, segs=16, loc=(x, my - 0.13, zb + rect_h),
                   rot_deg=(90, 0, 0), bevel_caps=0.02, swatch="window_glow", mat_index=1)
    for i in (-1, 0, 1):
        b.add_rounded_box((0.06, 0.08, door_h * 0.92), loc=(x + i * door_w * 0.27, my - 0.26, zb + door_h * 0.46),
                          bevel=0.02, segments=1, swatch="iron_dark")
    b.add_rounded_box((door_w + 0.42, 0.20, 0.12), loc=(x, my - 0.18, zb - 0.02), bevel=0.04,
                      swatch="stone_mid")
    # Blazing fire tongues licking out through the grate
    for fx, fh, fsw in ((-0.26, 0.30, "maple_orange"), (0.0, 0.44, "tulip_yellow"),
                        (0.26, 0.30, "maple_orange"), (-0.12, 0.24, "maple_red"),
                        (0.13, 0.24, "maple_red")):
        b.add_sphere((door_w * 0.15, 0.11, fh), loc=(x + fx * door_w, my - 0.28, zb + fh * 0.78),
                     u_segs=8, v_segs=6, swatch=fsw)

    # Tapered brick smokestack with iron collar + white smoke puffs
    top = z + 0.20 + h * 1.04
    b.add_cylinder(r * 0.40, r * 0.26, chimney_h, segs=14, loc=(x, y, top + chimney_h * 0.5 - 0.14),
                   bevel_caps=0.03, swatch=th["kiln"])
    b.add_torus(r * 0.33, 0.05, major_segs=14, minor_segs=6, loc=(x, y, top + chimney_h * 0.35),
                swatch="iron_dark")
    b.add_torus(r * 0.28, 0.05, major_segs=14, minor_segs=6, loc=(x, y, top + chimney_h - 0.30),
                swatch="iron_dark")
    b.add_cylinder(r * 0.36, r * 0.32, 0.18, segs=14, loc=(x, y, top + chimney_h - 0.10), bevel_caps=0.04,
                   swatch="stone_mid")
    b.add_sphere(0.22, loc=(x + 0.05, y, top + chimney_h + 0.24), u_segs=12, v_segs=8, swatch="white_clean")
    b.add_sphere(0.30, loc=(x + 0.22, y + 0.06, top + chimney_h + 0.62), u_segs=12, v_segs=8, swatch="white_clean")
    b.add_sphere(0.24, loc=(x + 0.46, y + 0.12, top + chimney_h + 0.98), u_segs=12, v_segs=8, swatch="white_clean")
    return top + chimney_h


# ---------------------------------------------------------------------------
# WALL-MOUNTED GEAR DRIVE, GANTRY, FLOODLIGHTS
# ---------------------------------------------------------------------------
def add_gear(b, loc, r=0.36, thick=0.12, lobes=10, sw="metal_soft", hub_sw="copper_warm", rot_deg=(90, 0, 0)):
    b.add_scalloped_lathe([(0.0, -thick * 0.5, 0.0), (r, -thick * 0.5, 0.11), (r, thick * 0.5, 0.11),
                           (0.0, thick * 0.5, 0.0)],
                          lobes=lobes, segs_per_lobe=4, loc=loc, rot_deg=rot_deg, swatch=sw)
    b.add_cylinder(r * 0.34, r * 0.34, thick * 1.5, segs=12, loc=loc, rot_deg=rot_deg, bevel_caps=0.02,
                   swatch=hub_sw)


def add_gear_drive(b, th, x0, x1, y_wall, z, rot_z_deg=0.0):
    """Wall-mounted line shaft with meshed gears, flywheel and belt (works on the wall, not the roof)."""
    def wpos(off):
        return b._local_to_world((0.0, y_wall, z), rot_z_deg, off)

    span = x1 - x0
    b.add_capsule(wpos((x0, -0.18, 0)), wpos((x1, -0.18, 0)), 0.05, 0.05, segs=8, swatch="iron_dark")
    for bx in (x0 + 0.05, (x0 + x1) * 0.5, x1 - 0.05):
        b.add_rounded_box((0.12, 0.22, 0.16), loc=wpos((bx, -0.09, 0)), bevel=0.03, segments=1,
                          swatch="iron_dark")
    add_gear(b, wpos((x0 + span * 0.20, -0.20, 0.0)), r=0.34, thick=0.11, lobes=10)
    add_gear(b, wpos((x0 + span * 0.52, -0.20, 0.05)), r=0.24, thick=0.11, lobes=8, sw="copper_warm")
    add_gear(b, wpos((x0 + span * 0.82, -0.20, -0.02)), r=0.40, thick=0.11, lobes=12)
    b.add_cylinder(0.20, 0.20, 0.10, segs=16, loc=wpos((x0 + span * 0.82, -0.16, -0.58)),
                   rot_deg=(90, 0, rot_z_deg), bevel_caps=0.02, swatch="iron_dark")
    b.add_capsule(wpos((x0 + span * 0.82 - 0.16, -0.18, -0.02)), wpos((x0 + span * 0.82 - 0.14, -0.18, -0.58)),
                  0.028, 0.028, segs=6, swatch="leather_tan")
    b.add_capsule(wpos((x0 + span * 0.82 + 0.16, -0.18, -0.02)), wpos((x0 + span * 0.82 + 0.14, -0.18, -0.58)),
                  0.028, 0.028, segs=6, swatch="leather_tan")


def add_gantry(b, loc, span=2.2, h=2.35, beam_sw="wood_dark"):
    """Open timber gantry crane with a travelling hoist lifting a cut stone block."""
    x, y, z = loc
    for s in (-1.0, 1.0):
        px = x + s * span * 0.5
        b.add_capsule((px, y - 0.38, z), (px, y, z + h), 0.095, 0.085, segs=8, swatch=beam_sw)
        b.add_capsule((px, y + 0.38, z), (px, y, z + h), 0.095, 0.085, segs=8, swatch=beam_sw)
        b.add_capsule((px, y - 0.20, z + h * 0.45), (px, y + 0.20, z + h * 0.45), 0.05, 0.05, segs=6,
                      swatch=beam_sw)
    b.add_rounded_box((span + 0.55, 0.22, 0.24), loc=(x, y, z + h + 0.06), bevel=0.05, swatch=beam_sw)
    b.add_rounded_box((0.38, 0.32, 0.26), loc=(x + 0.30, y, z + h - 0.16), bevel=0.05, swatch="iron_dark")
    b.add_capsule((x + 0.30, y, z + h - 0.28), (x + 0.30, y, z + h - 0.95), 0.028, 0.028, segs=6,
                  swatch="straw_hat")
    b.add_rounded_box((0.62, 0.50, 0.44), loc=(x + 0.30, y, z + h - 1.18), rot_deg=(0, 0, 12), bevel=0.05,
                      swatch="stone_light")
    return z + h + 0.20


def add_floodlight(b, loc, h=2.35, glow_idx=1):
    x, y, z = loc
    b.add_cylinder(0.20, 0.17, 0.16, segs=12, loc=(x, y, z + 0.08), bevel_caps=0.03, swatch="stone_mid")
    b.add_capsule((x, y, z + 0.14), (x, y, z + h), 0.07, 0.06, segs=8, swatch="iron_dark")
    b.add_rounded_box((0.50, 0.28, 0.36), loc=(x, y - 0.10, z + h + 0.06), rot_deg=(-18, 0, 0), bevel=0.06,
                      swatch="iron_dark")
    b.add_rounded_box((0.40, 0.10, 0.26), loc=(x, y - 0.23, z + h + 0.03), rot_deg=(-18, 0, 0), bevel=0.03,
                      swatch="window_glow", mat_index=glow_idx)


def add_wall_lamp(b, loc, reach=0.34, glow_idx=1, scale=0.95):
    x, y, z = loc
    b.add_bezier_tube((x, y, z), (x, y - reach * 0.55, z + 0.22), (x, y - reach, z + 0.03),
                      0.036, 0.03, steps=6, segs=8, swatch="iron_dark")
    b.add_hanging_lantern((x, y - reach, z + 0.03), chain_len=0.10, scale=scale, glow_idx=glow_idx)


def add_light_string(b, p0, p1, sag=0.32, n=7, glow_idx=2):
    """Sagging string of fairy-glow work lights strung across the yard."""
    pts = []
    for i in range(n + 1):
        t = i / n
        pts.append((p0[0] + (p1[0] - p0[0]) * t, p0[1] + (p1[1] - p0[1]) * t,
                    p0[2] + (p1[2] - p0[2]) * t - sag * 4.0 * t * (1.0 - t)))
    b.add_curved_tube(pts, 0.022, segs=6, swatch="iron_dark")
    for i in range(1, n):
        px, py, pz = pts[i]
        b.add_sphere(0.08, loc=(px, py, pz - 0.08), u_segs=8, v_segs=6, swatch="fairy_glow", mat_index=glow_idx)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS — B_MaterialWorkshop (8x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_material_lv1(var):
    b = Pack2Builder(f"B_MaterialWorkshop_Lv1_{var}")
    th = THEMES[var]
    zg = add_industrial_yard(b, th)

    FX0, FX1 = -3.62, 0.20
    FY0, FY1 = 0.65, 2.74
    HB = 2.05
    top = add_factory_body(b, th, FX0, FX1, FY0, FY1, zg, HB)
    add_sawtooth_roof(b, th, FX0, FX1, FY0, FY1, top, 1, 0.95)
    add_factory_door(b, th, (-0.72, FY0 - 0.02, zg))
    add_industrial_window(b, (-2.55, FY0 - 0.02, zg + 1.28), width=1.05, height=0.96)
    add_industrial_window(b, (-1.45, FY0 - 0.02, zg + 1.28), width=0.62, height=0.96)
    for bwx in (-2.60, -1.10):
        add_industrial_window(b, (bwx, FY1 + 0.02, zg + 1.28), width=0.95, height=0.96, rot_z_deg=180.0)

    add_open_shed(b, th, FX1, 3.62, 0.72, 2.70, zg, 1.78)
    add_saw_bench(b, (1.95, 1.85, zg), s=0.92)
    add_plank_stack(b, (2.62, 0.98, zg), n=4, length=1.30, rot_z=8.0, sw=th["plank"])
    add_stone_blocks(b, (1.10, 2.25, zg), sw="stone_light", rot_z=-10.0, s=0.90)

    add_kiln(b, th, (-2.42, -1.58, zg), r=0.82, h=1.85, door_w=0.78, door_h=0.84, chimney_h=1.55, bands=2)

    add_plank_stack(b, (1.30, -1.95, zg), n=3, length=1.35, rot_z=-12.0, sw=th["plank"])
    add_stone_blocks(b, (2.72, -1.75, zg), sw="stone_light", rot_z=12.0, s=0.95)
    add_log_pile(b, (2.30, -0.75, zg), length=1.20, r=0.15, n=3, rot_z=90.0)

    if var == "C":
        add_wall_lamp(b, (-0.72, FY0 - 0.04, zg + 1.98), reach=0.30)
    elif var == "D":
        add_log_pile(b, (0.35, -1.60, zg), length=1.10, r=0.14, n=3, rot_z=0.0)
    elif var == "B":
        add_stone_blocks(b, (0.20, -2.35, zg), sw="sandstone", rot_z=-6.0, s=0.85)
    add_light_string(b, (FX1, 0.84, zg + 1.70), (3.48, 0.84, zg + 1.55), sag=0.22, n=6)

    return b.build_object(ground_to_zero=True)


def build_material_lv2(var):
    b = Pack2Builder(f"B_MaterialWorkshop_Lv2_{var}")
    th = THEMES[var]
    zg = add_industrial_yard(b, th)

    FX0, FX1 = -3.62, 0.55
    FY0, FY1 = 0.30, 2.74
    HB = 2.20
    top = add_factory_body(b, th, FX0, FX1, FY0, FY1, zg, HB)
    add_sawtooth_roof(b, th, FX0, FX1, FY0, FY1, top, 2, 0.86)
    add_factory_door(b, th, (-0.45, FY0 - 0.02, zg))
    add_industrial_window(b, (-2.60, FY0 - 0.02, zg + 1.36), width=1.10, height=1.00)
    add_industrial_window(b, (-1.55, FY0 - 0.02, zg + 1.36), width=0.66, height=1.00)
    for bwx in (-2.60, -1.00):
        add_industrial_window(b, (bwx, FY1 + 0.02, zg + 1.36), width=1.00, height=1.00, rot_z_deg=180.0)

    add_open_shed(b, th, FX1, 3.62, 0.40, 2.70, zg, 1.95)
    add_saw_bench(b, (2.10, 1.90, zg), s=0.96)
    add_plank_stack(b, (2.68, 0.90, zg), n=5, length=1.35, rot_z=6.0, sw=th["plank"])
    add_stone_blocks(b, (1.25, 2.28, zg), sw="stone_light", rot_z=-8.0, s=0.95)

    add_kiln(b, th, (-2.40, -1.55, zg), r=0.92, h=2.10, door_w=0.86, door_h=0.92, chimney_h=1.90, bands=2)

    add_plank_stack(b, (0.95, -2.00, zg), n=4, length=1.45, rot_z=-10.0, sw=th["plank"])
    add_stone_blocks(b, (2.55, -2.05, zg), sw="stone_light", rot_z=10.0, s=1.0)
    add_handcart(b, (1.85, -1.05, zg), s=0.92, rot_z=18.0, load_sw="stone_light")
    add_log_pile(b, (2.95, -0.60, zg), length=1.25, r=0.15, n=3, rot_z=90.0)
    add_stone_blocks(b, (0.05, -2.35, zg), sw=th["kiln"], rot_z=-8.0, s=0.88)

    add_wall_lamp(b, (-0.45, FY0 - 0.04, zg + 2.06), reach=0.32)
    if var in ("A", "C"):
        add_floodlight(b, (3.20, -2.40, zg), h=2.05)
    elif var == "D":
        add_log_pile(b, (0.20, -1.10, zg), length=1.10, r=0.14, n=3)
    add_light_string(b, (FX1, 0.52, zg + 1.88), (3.48, 0.52, zg + 1.72), sag=0.24, n=6)
    add_light_string(b, (-3.45, FY0 - 0.06, zg + 1.95), (-1.55, FY0 - 0.06, zg + 1.95), sag=0.22, n=5)

    return b.build_object(ground_to_zero=True)


def build_material_lv3(var):
    b = Pack2Builder(f"B_MaterialWorkshop_Lv3_{var}")
    th = THEMES[var]
    zg = add_industrial_yard(b, th)

    FX0, FX1 = -3.62, 1.30
    FY0, FY1 = -0.05, 2.74
    HB = 2.40
    top = add_factory_body(b, th, FX0, FX1, FY0, FY1, zg, HB)
    add_sawtooth_roof(b, th, FX0, FX1, FY0, FY1, top, 3, 0.80)
    add_factory_door(b, th, (-0.90, FY0 - 0.02, zg))
    add_industrial_window(b, (-2.70, FY0 - 0.02, zg + 1.42), width=1.10, height=1.02)
    add_gear_drive(b, th, -0.15, 1.10, FY0 - 0.02, zg + 1.72)
    for bwx in (-2.70, -0.80):
        add_industrial_window(b, (bwx, FY1 + 0.02, zg + 1.42), width=1.05, height=1.02, rot_z_deg=180.0)

    add_open_shed(b, th, FX1, 3.62, 0.10, 2.70, zg, 2.10)
    add_saw_bench(b, (2.42, 1.95, zg), s=0.98)
    add_plank_stack(b, (2.90, 0.75, zg), n=5, length=1.30, rot_z=6.0, sw=th["plank"])
    add_stone_blocks(b, (1.85, 2.30, zg), sw="stone_light", rot_z=-8.0, s=0.98)
    add_log_pile(b, (1.85, 0.62, zg), length=1.05, r=0.14, n=3, rot_z=0.0)

    add_kiln(b, th, (-2.38, -1.58, zg), r=1.00, h=2.35, door_w=0.96, door_h=1.00, chimney_h=2.15, bands=3)

    add_plank_stack(b, (0.55, -2.05, zg), n=5, length=1.50, rot_z=-8.0, sw=th["plank"])
    add_stone_blocks(b, (2.35, -2.20, zg), sw="stone_light", rot_z=12.0, s=1.05)
    add_stone_blocks(b, (3.20, -1.35, zg), sw="stone_light", rot_z=-14.0, s=0.95)
    add_handcart(b, (1.45, -1.15, zg), s=0.95, rot_z=20.0, load_sw="stone_light")
    add_stone_blocks(b, (-0.75, -2.30, zg), sw=th["kiln"], rot_z=-6.0, s=0.90)

    add_wall_lamp(b, (-0.90, FY0 - 0.04, zg + 2.22), reach=0.32)
    add_floodlight(b, (3.25, -2.45, zg), h=2.20)
    if var == "B":
        add_stone_blocks(b, (-0.20, -1.20, zg), sw="sandstone", rot_z=10.0, s=0.85)
    elif var == "D":
        add_log_pile(b, (-0.25, -1.05, zg), length=1.10, r=0.14, n=3)
    add_light_string(b, (FX1, 0.22, zg + 2.02), (3.48, 0.22, zg + 1.86), sag=0.26, n=6)
    add_light_string(b, (-3.45, FY0 - 0.06, zg + 2.10), (-1.45, FY0 - 0.06, zg + 2.10), sag=0.24, n=5)

    return b.build_object(ground_to_zero=True)


def build_material_lv4(var):
    b = Pack2Builder(f"B_MaterialWorkshop_Lv4_{var}")
    th = THEMES[var]
    zg = add_industrial_yard(b, th)

    FX0, FX1 = -3.62, 1.15
    FY0, FY1 = -0.20, 2.74
    HB = 3.05
    top = add_factory_body(b, th, FX0, FX1, FY0, FY1, zg, HB)
    add_sawtooth_roof(b, th, FX0, FX1, FY0, FY1, top, 3, 0.92)
    add_factory_door(b, th, (-0.85, FY0 - 0.02, zg))
    add_industrial_window(b, (-2.65, FY0 - 0.02, zg + 1.55), width=1.25, height=1.30)
    add_industrial_window(b, (-0.85, FY0 - 0.02, zg + 2.52), width=1.10, height=0.62)
    add_industrial_window(b, (-2.65, FY0 - 0.02, zg + 2.52), width=1.25, height=0.62)
    add_gear_drive(b, th, -0.15, 0.95, FY0 - 0.02, zg + 1.85)
    for bwx in (-2.70, -0.80):
        add_industrial_window(b, (bwx, FY1 + 0.02, zg + 1.70), width=1.10, height=1.20, rot_z_deg=180.0)

    add_open_shed(b, th, FX1, 3.62, -0.05, 2.70, zg, 2.35)
    add_saw_bench(b, (2.38, 2.00, zg), s=1.0)
    add_plank_stack(b, (2.90, 0.80, zg), n=6, length=1.30, rot_z=6.0, sw=th["plank"])
    add_stone_blocks(b, (1.80, 2.32, zg), sw="stone_light", rot_z=-8.0, s=1.0)
    add_log_pile(b, (1.80, 0.55, zg), length=1.05, r=0.14, n=3)
    add_gantry(b, (2.30, -1.35, zg), span=2.05, h=2.25, beam_sw=th["trim"])

    # Giant hooped kiln tower
    add_kiln(b, th, (-2.35, -1.55, zg), r=1.06, h=2.85, door_w=1.02, door_h=1.08, chimney_h=2.35, bands=3)

    add_plank_stack(b, (0.35, -2.10, zg), n=6, length=1.50, rot_z=-6.0, sw=th["plank"])
    add_stone_blocks(b, (0.35, -1.00, zg), sw="stone_light", rot_z=10.0, s=0.95)
    add_stone_blocks(b, (-0.85, -2.35, zg), sw=th["kiln"], rot_z=-8.0, s=0.92)
    add_handcart(b, (1.30, -2.45, zg), s=0.95, rot_z=196.0, load_sw="stone_light")

    add_wall_lamp(b, (-0.85, FY0 - 0.04, zg + 2.32), reach=0.34, scale=1.05)
    add_floodlight(b, (3.30, -2.50, zg), h=2.45)
    add_floodlight(b, (-0.15, -2.55, zg), h=2.20)
    if var == "D":
        add_log_pile(b, (-0.85, -1.10, zg), length=1.10, r=0.14, n=3)
    elif var == "B":
        add_stone_blocks(b, (-0.90, -1.20, zg), sw="sandstone", rot_z=12.0, s=0.88)
    add_light_string(b, (FX1, 0.08, zg + 2.26), (3.48, 0.08, zg + 2.08), sag=0.26, n=6)
    add_light_string(b, (-3.45, FY0 - 0.06, zg + 2.40), (-1.45, FY0 - 0.06, zg + 2.40), sag=0.24, n=5)
    add_light_string(b, (-3.45, FY0 - 0.06, zg + 2.40), (1.00, FY0 - 0.06, zg + 2.40), sag=0.30, n=8)

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 2.1: Building 16 B_MaterialWorkshop Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_material_lv1, 2: build_material_lv2, 3: build_material_lv3, 4: build_material_lv4}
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

    print(f"[Audit] All 16 B_MaterialWorkshop verified <= 8x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_MaterialWorkshop.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_MaterialWorkshop_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.28 if lv == 1 else (-2.50 if lv <= 3 else -2.65),
        dist_fn=lambda lv: 15.2 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 2.0 + (lv - 1) * 0.52,
    )
    print(f"[Done] 16 B_MaterialWorkshop Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
