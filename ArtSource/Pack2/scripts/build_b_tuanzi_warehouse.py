"""
Art_Pack2 Batch 1 Building 1 — B_TuanziWarehouse Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

REFACTORED ARCHITECTURE — Heavy Timber Freight Depot (barrel-vault cargo warehouse standing on a
raised stone loading dock).  Zero cream-white cottage boxes, zero green lawn pads, zero rooftop props.

Specs:
  - Footprint: Fixed 6.0m x 6.0m (3x3 primary 2m grid cells; geometry strictly centered <= 5.96m x 5.96m)
  - Scale: Calibrated for 1.0m Tuanzi (cargo doorway 1.78m tall and 55%+ of the facade width)
  - Signature silhouette (fully readable with every roof prop removed):
      * Hard-paved sandstone freight yard (no grass!) with flagstone joints
      * 0.48m raised stone-masonry LOADING DOCK with timber bumper beam, bollards & a sloped ramp
      * Heavy plank/timber walls with horizontal batten ribs + exposed dark X-bracing
      * Wide BARREL-VAULT (Quonset) arch roof with a timber arch molding on both gables
      * Giant twin SLIDING barn doors hung on an iron rail, half-open, exposing the warm-lit
        warehouse interior stocked with crates & grain sacks
      * Cantilever pulley hoist crane, side storage tanks, open timber cargo canopy, jib crane
  - Progression:
      Lv1: Single-span vault depot + raised dock + ramp + half-open sliding doors + crate/sack yard
      Lv2: + open timber cargo canopy wing + cantilever hoist crane + dock work lamps
      Lv3: Two-story heavy depot (dock level + arched upper loading window + hoist + side tanks)
      Lv4: Central double-height vault depot + left grain silo + right open cargo canopy +
           rotating jib crane + fully loaded dock + twin warm warehouse floodlights
  - Variants A / B / C / D:
      A: Classic oak timber + iron-gray vault
      B: Red-brick stone depot + caramel timber vault
      C: Blue-gray slate industrial depot
      D: Warm fir timber + olive-green vault & cargo canopy

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_tuanzi_warehouse.py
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
    "A": {"wall": "wood_light", "rib": "wood_mid",   "roof": "metal_soft",  "trim": "wood_dark",
          "leaf": "wood_mid",  "brace": "wood_light", "accent": "awning_red", "plinth": "stone_mid",
          "dock": "stone_mid", "dockcap": "stone_light", "pave": "sandstone", "joint": "stone_mid",
          "crate": "wood_light", "canopy": "metal_soft"},
    "B": {"wall": "brick_red",  "rib": "brick_warm",  "roof": "roof_caramel", "trim": "wood_dark",
          "leaf": "wood_dark", "brace": "wood_light", "accent": "sky_pastel",  "plinth": "stone_mid",
          "dock": "stone_mid", "dockcap": "stone_light", "pave": "sandstone", "joint": "stone_mid",
          "crate": "wood_light", "canopy": "roof_caramel"},
    "C": {"wall": "stone_mid",  "rib": "roof_slate",  "roof": "roof_slate",  "trim": "iron_dark",
          "leaf": "roof_slate", "brace": "stone_light", "accent": "hardhat_yellow", "plinth": "stone_light",
          "dock": "stone_light", "dockcap": "stone_mid", "pave": "stone_warm", "joint": "stone_mid",
          "crate": "wood_light", "canopy": "roof_slate"},
    "D": {"wall": "wood_mid",   "rib": "wood_dark",   "roof": "moss_green",  "trim": "wood_dark",
          "leaf": "wood_mid",  "brace": "straw_hat",  "accent": "wheat_gold", "plinth": "stone_warm",
          "dock": "stone_warm", "dockcap": "stone_light", "pave": "sandstone", "joint": "stone_mid",
          "crate": "straw_hat", "canopy": "moss_green"},
}

ZG = 0.22          # top of the paved freight yard
DOCK_H = 0.48      # raised loading-dock height above the yard


# ---------------------------------------------------------------------------
# LOW-LEVEL SHAPE HELPERS
# ---------------------------------------------------------------------------
def add_wedge(b, size, loc, swatch, bevel=0.03, rot_z_deg=0.0, mat_index=0):
    """Right-triangle prism: near-zero height at -Y, full height at +Y (ramps, sawtooth bays)."""
    sx, sy, sz = size
    verts = b.add_rounded_box((sx, sy, sz), loc=(0.0, 0.0, 0.0), bevel=bevel,
                              swatch=swatch, mat_index=mat_index)
    for v in verts:
        t = max(0.07, min(1.0, (v.co.y + sy * 0.5) / sy))
        v.co.z = (v.co.z + sz * 0.5) * t
    b._transform_verts(verts, loc=loc, rot_deg=(0.0, 0.0, rot_z_deg))
    return verts


def add_arch_trim(b, cx, y, z_eave, half_w, rise, r=0.085, swatch="wood_dark", steps=14, segs=8):
    """Half-ellipse timber molding hugging the barrel-vault gable edge."""
    pts = []
    for i in range(steps + 1):
        a = math.pi * i / steps
        pts.append((cx + half_w * math.cos(a), y, z_eave + rise * math.sin(a)))
    b.add_curved_tube(pts, r, segs=segs, swatch=swatch)


def add_barrel_vault(b, cx, cy, z_eave, width, depth, rise, roof_sw, gable_sw=None,
                     trim_sw="wood_dark", segs=26):
    """Quonset barrel-vault roof: flattened horizontal half-ellipse arch with gable infill panel."""
    R = width * 0.5
    prof = [(0.0, -depth * 0.5), (R * 0.95, -depth * 0.5), (R, -depth * 0.5 + 0.12),
            (R, depth * 0.5 - 0.12), (R * 0.95, depth * 0.5), (0.0, depth * 0.5)]
    b.add_lathe(prof, segs=segs, loc=(cx, cy, z_eave), rot_deg=(90, 0, 0),
                scale=(1.0, rise / R, 1.0), swatch=roof_sw)
    if gable_sw:
        R2 = R - 0.17
        rise2 = rise - 0.15
        prof2 = [(0.0, -0.05), (R2, -0.05), (R2, 0.05), (0.0, 0.05)]
        b.add_lathe(prof2, segs=segs, loc=(cx, cy - depth * 0.5, z_eave), rot_deg=(90, 0, 0),
                    scale=(1.0, rise2 / R2, 1.0), swatch=gable_sw)
        b.add_lathe(prof2, segs=segs, loc=(cx, cy + depth * 0.5, z_eave), rot_deg=(90, 0, 0),
                    scale=(1.0, rise2 / R2, 1.0), swatch=gable_sw)
    add_arch_trim(b, cx, cy - depth * 0.5 - 0.02, z_eave, R - 0.04, rise - 0.03, swatch=trim_sw)
    add_arch_trim(b, cx, cy + depth * 0.5 + 0.02, z_eave, R - 0.04, rise - 0.03, swatch=trim_sw)
    return z_eave + rise


# ---------------------------------------------------------------------------
# GROUND: HARD-PAVED FREIGHT YARD + RAISED STONE LOADING DOCK
# ---------------------------------------------------------------------------
def add_freight_yard(b, th, w=5.84, d=5.84):
    """Sandstone flagstone freight yard with a stone curb (NO grass anywhere)."""
    b.add_rounded_box((w, d, 0.14), loc=(0, 0, 0.07), bevel=0.05, swatch="stone_mid")
    b.add_rounded_box((w - 0.30, d - 0.30, 0.10), loc=(0, 0, 0.17), bevel=0.04, swatch=th["pave"])
    for x in (-1.92, -0.64, 0.64, 1.92):
        b.add_rounded_box((0.07, d - 0.50, 0.03), loc=(x, 0, 0.222), bevel=0.012, segments=1,
                          swatch=th["joint"])
    for y in (-1.92, -0.64, 0.64, 1.92):
        b.add_rounded_box((w - 0.50, 0.07, 0.03), loc=(0, y, 0.222), bevel=0.012, segments=1,
                          swatch=th["joint"])
    return ZG


def add_dock_platform(b, th, x0, x1, y0, y1, zg=ZG, h=DOCK_H):
    """Raised stone-masonry loading dock with cap slab, masonry courses & timber bumper beam."""
    w, d = x1 - x0, y1 - y0
    cx, cy = (x0 + x1) * 0.5, (y0 + y1) * 0.5
    b.add_rounded_box((w, d, h - 0.06), loc=(cx, cy, zg + (h - 0.06) * 0.5), bevel=0.06, swatch=th["dock"])
    b.add_rounded_box((w + 0.14, d + 0.14, 0.10), loc=(cx, cy, zg + h - 0.05), bevel=0.04, swatch=th["dockcap"])
    for i in (1, 2):
        b.add_rounded_box((w + 0.02, 0.06, 0.045), loc=(cx, y0 - 0.01, zg + 0.15 * i),
                          bevel=0.015, segments=1, swatch=th["dockcap"])
    for s in (-1.0, 1.0):
        b.add_rounded_box((0.06, d * 0.9, 0.045), loc=(cx + s * (w * 0.5 + 0.01), cy, zg + 0.15),
                          bevel=0.015, segments=1, swatch=th["dockcap"])
    b.add_rounded_box((w + 0.10, 0.17, 0.17), loc=(cx, y0 - 0.07, zg + h - 0.10), bevel=0.04, swatch=th["trim"])
    return zg + h


def add_dock_bollard(b, loc, h=0.72, sw="wood_dark", band_sw="iron_dark"):
    """Chunky anti-collision timber bollard with an iron band."""
    x, y, z = loc
    b.add_cylinder(0.14, 0.12, h, segs=10, loc=(x, y, z + h * 0.5), bevel_caps=0.03, swatch=sw)
    b.add_torus(0.135, 0.03, major_segs=12, minor_segs=6, loc=(x, y, z + h * 0.80), swatch=band_sw)


def add_loading_ramp(b, th, x, y_top, length, width, zg=ZG, h=DOCK_H):
    """Sloped stone freight ramp with timber curbs and traction cleats."""
    add_wedge(b, (width, length, h), (x, y_top - length * 0.5, zg), th["dockcap"], bevel=0.04)
    ang = math.degrees(math.atan2(h, length))
    for s in (-1.0, 1.0):
        px = x + s * (width * 0.5 - 0.05)
        b.add_capsule((px, y_top - 0.04, zg + h + 0.05), (px, y_top - length + 0.04, zg + 0.10),
                      0.075, 0.075, segs=8, swatch=th["trim"])
    for t in (0.22, 0.48, 0.74):
        b.add_rounded_box((width - 0.26, 0.09, 0.06),
                          loc=(x, y_top - length * t, zg + h * (1.0 - t) + 0.015),
                          rot_deg=(ang, 0, 0), bevel=0.02, segments=1, swatch="wood_mid")


# ---------------------------------------------------------------------------
# HEAVY TIMBER DEPOT BODY
# ---------------------------------------------------------------------------
def add_timber_body(b, th, cx, cy, z_floor, w, d, h, ribs=True, plinth=True):
    """Heavy plank-walled depot volume: stone plinth, horizontal batten ribs, corner posts."""
    b.add_rounded_box((w, d, h), loc=(cx, cy, z_floor + h * 0.5), bevel=0.10, swatch=th["wall"])
    if plinth:
        b.add_rounded_box((w + 0.16, d + 0.16, 0.32), loc=(cx, cy, z_floor + 0.16), bevel=0.07,
                          swatch=th["plinth"])
    if ribs:
        n = max(3, int(round(h / 0.46)))
        for i in range(1, n):
            zz = z_floor + 0.34 + (h - 0.44) * (i / n)
            b.add_rounded_box((w + 0.07, d + 0.07, 0.075), loc=(cx, cy, zz), bevel=0.025, segments=1,
                              swatch=th["rib"])
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            b.add_cylinder(0.145, 0.135, h, segs=10, loc=(cx + sx * w * 0.47, cy + sy * d * 0.47,
                                                          z_floor + h * 0.5),
                           bevel_caps=0.03, swatch=th["trim"])
    return z_floor + h


def add_x_brace(b, center, span, height, axis="y", swatch="wood_dark", r=0.055):
    """Exposed dark-timber X bracing on a wall (axis='y' -> side wall, axis='x' -> front/back wall)."""
    cx, cy, cz = center
    hs, hh = span * 0.5, height * 0.5
    if axis == "y":
        b.add_capsule((cx, cy - hs, cz - hh), (cx, cy + hs, cz + hh), r, r, segs=8, swatch=swatch)
        b.add_capsule((cx, cy - hs, cz + hh), (cx, cy + hs, cz - hh), r, r, segs=8, swatch=swatch)
    else:
        b.add_capsule((cx - hs, cy, cz - hh), (cx + hs, cy, cz + hh), r, r, segs=8, swatch=swatch)
        b.add_capsule((cx - hs, cy, cz + hh), (cx + hs, cy, cz - hh), r, r, segs=8, swatch=swatch)


def add_side_wall_bracing(b, th, cx, cy, z_floor, w, d, h, bays=2):
    """X-braced side walls (the freight-depot signature, readable from any 3/4 view)."""
    span = d / bays * 0.78
    for s in (-1.0, 1.0):
        px = cx + s * (w * 0.5 + 0.035)
        for i in range(bays):
            by = cy - d * 0.5 + d * (i + 0.5) / bays
            add_x_brace(b, (px, by, z_floor + h * 0.55), span, h * 0.62, axis="y", swatch=th["trim"])
            b.add_rounded_box((0.10, 0.12, h * 0.72), loc=(px, by + d / bays * 0.5, z_floor + h * 0.55),
                              bevel=0.03, segments=1, swatch=th["trim"])


# ---------------------------------------------------------------------------
# GIANT SLIDING CARGO DOORS (55%+ OF THE FACADE)
# ---------------------------------------------------------------------------
def add_door_leaf(b, th, loc, w, h, inner_side=1.0):
    """One heavy sliding barn-door leaf: stiles, rails, X bracing, iron rollers & pull handle."""
    x, y, z = loc
    b.add_rounded_box((w, 0.10, h), loc=(x, y, z + h * 0.5), bevel=0.03, swatch=th["leaf"])
    for s in (-1.0, 1.0):
        b.add_rounded_box((0.11, 0.14, h), loc=(x + s * (w * 0.5 - 0.055), y, z + h * 0.5),
                          bevel=0.03, segments=1, swatch=th["trim"])
    for zz in (z + 0.08, z + h - 0.08):
        b.add_rounded_box((w, 0.14, 0.13), loc=(x, y, zz), bevel=0.03, segments=1, swatch=th["trim"])
    b.add_capsule((x - w * 0.40, y - 0.065, z + 0.18), (x + w * 0.40, y - 0.065, z + h - 0.18),
                  0.045, 0.045, segs=6, swatch=th["brace"])
    b.add_capsule((x - w * 0.40, y - 0.065, z + h - 0.18), (x + w * 0.40, y - 0.065, z + 0.18),
                  0.045, 0.045, segs=6, swatch=th["brace"])
    for s in (-1.0, 1.0):
        b.add_cylinder(0.075, 0.075, 0.10, segs=10, loc=(x + s * w * 0.30, y, z + h + 0.16),
                       rot_deg=(90, 0, 0), bevel_caps=0.015, swatch="iron_dark")
    b.add_rounded_box((0.07, 0.12, 0.34), loc=(x - inner_side * (w * 0.5 - 0.20), y - 0.07, z + h * 0.46),
                      bevel=0.025, segments=1, swatch="iron_dark")


def add_sliding_cargo_doors(b, th, cx, y_wall, z_floor, width, height, open_ratio=0.5, rail_w=None):
    """Huge twin sliding barn doors on an iron rail, half-open, exposing the glowing storehouse."""
    b.add_rounded_box((width, 0.07, height), loc=(cx, y_wall - 0.13, z_floor + height * 0.5),
                      bevel=0.02, swatch="window_glow", mat_index=1)
    for s in (-1.0, 1.0):
        b.add_rounded_box((0.24, 0.22, height + 0.22), loc=(cx + s * (width * 0.5 + 0.09), y_wall - 0.12,
                                                            z_floor + height * 0.5 + 0.11),
                          bevel=0.05, swatch=th["trim"])
    b.add_rounded_box((width + 0.56, 0.26, 0.24), loc=(cx, y_wall - 0.14, z_floor + height + 0.14),
                      bevel=0.05, swatch=th["trim"])
    rw = rail_w if rail_w else width * 2.02
    b.add_rounded_box((rw, 0.13, 0.13), loc=(cx, y_wall - 0.36, z_floor + height + 0.22),
                      bevel=0.03, swatch="iron_dark")
    lw = width * 0.5
    slide = lw * open_ratio
    for s in (-1.0, 1.0):
        add_door_leaf(b, th, (cx + s * (lw * 0.5 + slide), y_wall - 0.36, z_floor), lw, height,
                      inner_side=s)
    return lw * open_ratio * 2.0


# ---------------------------------------------------------------------------
# CARGO PROPS
# ---------------------------------------------------------------------------
def add_crate(b, loc, size=0.5, sw="wood_light", strap_sw="wood_dark", rot_z=0.0):
    x, y, z = loc
    b.add_rounded_box((size, size, size), loc=(x, y, z + size * 0.5), rot_deg=(0, 0, rot_z),
                      bevel=0.04, swatch=sw)
    b.add_rounded_box((size * 1.06, size * 1.06, size * 0.17), loc=(x, y, z + size * 0.5),
                      rot_deg=(0, 0, rot_z), bevel=0.02, segments=1, swatch=strap_sw)


def add_doorway_cargo(b, th, cx, y, z_floor, gap):
    """Neatly stacked crates & sacks glimpsed inside the glowing warehouse."""
    s = min(0.46, gap * 0.40)
    add_crate(b, (cx - gap * 0.24, y, z_floor), s, th["crate"])
    add_crate(b, (cx + gap * 0.22, y + 0.02, z_floor), s * 0.88, th["crate"], rot_z=8.0)
    add_crate(b, (cx - gap * 0.22, y, z_floor + s), s * 0.76, th["crate"], rot_z=-10.0)
    add_sack(b, (cx + gap * 0.22, y - 0.03, z_floor + s * 0.88), s * 0.92, tie_sw=th["accent"])


def add_crate_stack(b, loc, count=3, scale=1.0, sw="wood_light", rot_z=0.0):
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    s = scale
    boxes = [
        (0.0, 0.0, 0.0, 0.60 * s, 4),
        (0.64 * s, 0.06 * s, 0.0, 0.52 * s, -12),
        (0.26 * s, 0.03 * s, 0.60 * s, 0.46 * s, 18),
    ]
    for idx in range(min(count, len(boxes))):
        ox, oy, oz, sz, yaw = boxes[idx]
        add_crate(b, wpos((ox, oy, oz)), sz, sw, rot_z=rot_z + yaw)


def add_sack(b, loc, s=1.0, sw="straw_hat", tie_sw="awning_red"):
    x, y, z = loc
    b.add_sphere((0.25 * s, 0.21 * s, 0.29 * s), loc=(x, y, z + 0.26 * s), u_segs=12, v_segs=8, swatch=sw)
    b.add_torus(0.105 * s, 0.026 * s, major_segs=12, minor_segs=6, loc=(x, y, z + 0.50 * s), swatch=tie_sw)
    b.add_sphere((0.10 * s, 0.10 * s, 0.075 * s), loc=(x, y, z + 0.57 * s), u_segs=8, v_segs=6, swatch=sw)


def add_sack_pile(b, loc, tie_sw="awning_red", sw="straw_hat", s=1.0):
    x, y, z = loc
    add_sack(b, (x - 0.26 * s, y, z), s, sw, tie_sw)
    add_sack(b, (x + 0.26 * s, y + 0.05 * s, z), s, sw, tie_sw)
    add_sack(b, (x, y - 0.26 * s, z), s * 0.92, sw, tie_sw)
    add_sack(b, (x, y + 0.02 * s, z + 0.44 * s), s * 0.86, sw, tie_sw)


def add_barrel(b, loc, s=1.0, sw="wood_mid", hoop_sw="iron_dark"):
    x, y, z = loc
    prof = [(0.0, 0.0), (0.25 * s, 0.0), (0.325 * s, 0.34 * s), (0.25 * s, 0.68 * s), (0.0, 0.68 * s)]
    b.add_lathe(prof, segs=14, loc=(x, y, z), swatch=sw)
    for hz in (0.17 * s, 0.51 * s):
        b.add_torus(0.305 * s, 0.027 * s, major_segs=14, minor_segs=6, loc=(x, y, z + hz), swatch=hoop_sw)


def add_pallet(b, loc, w=0.95, d=0.72, sw="wood_light", rot_z=0.0):
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for i in range(3):
        oy = -d * 0.5 + (i + 0.5) * d / 3.0
        b.add_rounded_box((w, 0.10, 0.07), loc=wpos((0, oy, 0.035)), rot_deg=(0, 0, rot_z),
                          bevel=0.02, segments=1, swatch="wood_mid")
    for i in range(4):
        ox = -w * 0.5 + (i + 0.5) * w / 4.0
        b.add_rounded_box((w / 4.0 * 0.78, d, 0.05), loc=wpos((ox, 0, 0.095)), rot_deg=(0, 0, rot_z),
                          bevel=0.018, segments=1, swatch=sw)


def add_handcart(b, loc, s=1.0, rot_z=0.0, bed_sw="wood_light"):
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


def add_log_pile(b, loc, length=1.25, r=0.15, n=3):
    x, y, z = loc
    for i in range(n):
        ox = x + (i - (n - 1) * 0.5) * r * 2.05
        b.add_cylinder(r, r, length, segs=12, loc=(ox, y, z + r), rot_deg=(90, 0, 0),
                       bevel_caps=0.03, swatch="bark_brown")
        b.add_cylinder(r * 0.82, r * 0.82, length + 0.03, segs=10, loc=(ox, y, z + r),
                       rot_deg=(90, 0, 0), bevel_caps=0.02, swatch="log_cut")
    for i in range(n - 1):
        ox = x + (i - (n - 2) * 0.5) * r * 2.05
        b.add_cylinder(r, r, length, segs=12, loc=(ox, y, z + r + r * 1.72), rot_deg=(90, 0, 0),
                       bevel_caps=0.03, swatch="bark_brown")
        b.add_cylinder(r * 0.82, r * 0.82, length + 0.03, segs=10, loc=(ox, y, z + r + r * 1.72),
                       rot_deg=(90, 0, 0), bevel_caps=0.02, swatch="log_cut")


def add_brick_pallet(b, loc, sw="brick_red", rot_z=0.0):
    """Pallet of freshly fired bricks / cut stone blocks."""
    add_pallet(b, loc, rot_z=rot_z)
    for i in range(2):
        for j in range(2):
            b.add_rounded_box((0.38, 0.28, 0.20), loc=(b._local_to_world(loc, rot_z, ((i - 0.5) * 0.42, (j - 0.5) * 0.32, 0.22))),
                              rot_deg=(0, 0, rot_z), bevel=0.03, segments=1, swatch=sw)
    b.add_rounded_box((0.36, 0.26, 0.20), loc=b._local_to_world(loc, rot_z, (0.0, 0.0, 0.42)),
                      rot_deg=(0, 0, rot_z + 12), bevel=0.03, segments=1, swatch=sw)


# ---------------------------------------------------------------------------
# HOIST CRANES, STORAGE TANKS, LAMPS, CANOPY
# ---------------------------------------------------------------------------
def add_cantilever_hoist(b, th, loc, reach=1.0, drop=0.55, has_crate=True, brace=True, rot_z_deg=0.0):
    """Heavy cantilever pulley hoist: timber jib, knee brace, iron sheave, rope, hook & crate."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((0.24, reach + 0.34, 0.24), loc=wpos((0, -(reach + 0.34) * 0.5 + 0.17, 0)),
                      rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch=th["trim"])
    if brace:
        b.add_capsule(wpos((0, -0.06, -0.58)), wpos((0, -reach * 0.74, -0.12)), 0.062, 0.062, segs=8,
                      swatch=th["rib"])
    b.add_cylinder(0.18, 0.18, 0.10, segs=14, loc=wpos((0, -reach, -0.21)),
                   rot_deg=(0, 90, rot_z_deg), bevel_caps=0.02, swatch="iron_dark")
    b.add_capsule(wpos((0, -reach, -0.21)), wpos((0, -reach, -drop)), 0.028, 0.028, segs=6,
                  swatch="straw_hat")
    b.add_torus(0.085, 0.028, major_segs=12, minor_segs=6, loc=wpos((0, -reach, -drop - 0.09)),
                rot_deg=(0, 90, rot_z_deg), swatch="iron_dark")
    if has_crate:
        b.add_capsule(wpos((0, -reach, -drop - 0.14)), wpos((0, -reach, -drop - 0.24)), 0.03, 0.03,
                      segs=6, swatch="iron_dark")
        b.add_rounded_box((0.58, 0.58, 0.52), loc=wpos((0, -reach, -drop - 0.50)),
                          rot_deg=(0, 0, rot_z_deg + 12), bevel=0.045, swatch=th["crate"])
        b.add_rounded_box((0.61, 0.61, 0.10), loc=wpos((0, -reach, -drop - 0.50)),
                          rot_deg=(0, 0, rot_z_deg + 12), bevel=0.02, segments=1, swatch=th["trim"])


def add_jib_crane(b, th, loc, height=3.4, jib=1.75, yaw_deg=-32.0, drop=1.55, counter=0.55):
    """Large rotating-arm freight crane: mast, slewing collar, jib + counter-jib, rope & crate."""
    x, y, z = loc
    b.add_cylinder(0.30, 0.26, 0.26, segs=14, loc=(x, y, z + 0.13), bevel_caps=0.05, swatch="stone_mid")
    b.add_cylinder(0.15, 0.12, height, segs=12, loc=(x, y, z + 0.20 + height * 0.5), bevel_caps=0.03,
                   swatch=th["trim"])
    for f in (0.35, 0.68):
        b.add_torus(0.155, 0.035, major_segs=12, minor_segs=6, loc=(x, y, z + 0.20 + height * f),
                    swatch="iron_dark")
    top = z + 0.20 + height
    b.add_cylinder(0.24, 0.24, 0.20, segs=14, loc=(x, y, top - 0.06), bevel_caps=0.04, swatch="iron_dark")

    ca, sa = math.cos(math.radians(yaw_deg)), math.sin(math.radians(yaw_deg))
    jx, jy = x + ca * jib, y + sa * jib
    bx, by = x - ca * counter, y - sa * counter
    b.add_capsule((bx, by, top + 0.10), (jx, jy, top + 0.10), 0.105, 0.085, segs=10, swatch=th["trim"])
    b.add_capsule((x, y, top + 0.85), (jx - ca * 0.25, jy - sa * 0.25, top + 0.16), 0.045, 0.045, segs=8,
                  swatch="iron_dark")
    b.add_capsule((x, y, top + 0.85), (bx, by, top + 0.16), 0.045, 0.045, segs=8, swatch="iron_dark")
    b.add_cylinder(0.10, 0.10, 0.34, segs=10, loc=(x, y, top + 0.72), bevel_caps=0.02, swatch="iron_dark")
    b.add_rounded_box((0.44, 0.40, 0.40), loc=(bx, by, top - 0.14), rot_deg=(0, 0, yaw_deg), bevel=0.06,
                      swatch="stone_mid")
    b.add_cylinder(0.16, 0.16, 0.09, segs=14, loc=(jx, jy, top - 0.04), rot_deg=(0, 90, yaw_deg),
                   bevel_caps=0.02, swatch="iron_dark")
    b.add_capsule((jx, jy, top - 0.04), (jx, jy, top - drop), 0.028, 0.028, segs=6, swatch="straw_hat")
    b.add_rounded_box((0.60, 0.60, 0.54), loc=(jx, jy, top - drop - 0.30), rot_deg=(0, 0, yaw_deg + 14),
                      bevel=0.045, swatch=th["crate"])
    b.add_rounded_box((0.63, 0.63, 0.10), loc=(jx, jy, top - drop - 0.30), rot_deg=(0, 0, yaw_deg + 14),
                      bevel=0.02, segments=1, swatch=th["trim"])
    return top + 0.85


def add_storage_tank(b, th, loc, r=0.60, h=2.6, wall_sw=None, roof_sw=None):
    """Round banded storage tank / grain silo with a domed cap, finial and ladder."""
    x, y, z = loc
    wall_sw = wall_sw or th["wall"]
    roof_sw = roof_sw or th["roof"]
    b.add_cylinder(r * 1.08, r * 1.05, 0.30, segs=18, loc=(x, y, z + 0.15), bevel_caps=0.05, swatch="stone_mid")
    b.add_cylinder(r, r * 0.97, h, segs=18, loc=(x, y, z + 0.28 + h * 0.5), bevel_caps=0.04, swatch=wall_sw)
    for f in (0.24, 0.54, 0.84):
        b.add_torus(r * 0.995, 0.045, major_segs=18, minor_segs=6, loc=(x, y, z + 0.28 + h * f),
                    swatch="iron_dark")
    top = z + 0.28 + h
    prof = [(r * 1.14, 0.0), (r * 1.12, 0.11), (r * 0.84, 0.46), (r * 0.40, 0.70), (0.0, 0.78)]
    b.add_lathe(prof, segs=18, loc=(x, y, top - 0.03), cap_bottom=True, swatch=roof_sw)
    b.add_sphere(0.11, loc=(x, y, top + 0.80), u_segs=10, v_segs=8, swatch="gold_bell")
    for s in (-1.0, 1.0):
        b.add_capsule((x + s * 0.14, y - r - 0.04, z + 0.34), (x + s * 0.14, y - r - 0.04, top - 0.10),
                      0.03, 0.03, segs=6, swatch="iron_dark")
    n_rungs = max(3, int(h / 0.45))
    for i in range(n_rungs):
        rz = z + 0.45 + (h - 0.50) * (i / max(1, n_rungs - 1))
        b.add_capsule((x - 0.14, y - r - 0.04, rz), (x + 0.14, y - r - 0.04, rz), 0.025, 0.025, segs=6,
                      swatch="iron_dark")
    return top + 0.80


def add_wall_lamp(b, loc, reach=0.36, glow_idx=1, metal_sw="iron_dark", scale=0.95):
    """Gooseneck warm dock work-lamp hanging from the wall."""
    x, y, z = loc
    b.add_bezier_tube((x, y, z), (x, y - reach * 0.55, z + 0.22), (x, y - reach, z + 0.03),
                      0.036, 0.03, steps=6, segs=8, swatch=metal_sw)
    b.add_hanging_lantern((x, y - reach, z + 0.03), chain_len=0.10, scale=scale, glow_idx=glow_idx,
                          metal_sw=metal_sw)


def add_open_canopy(b, th, x_in, x_out, y0, y1, z_base, h, tilt=13.0):
    """Open timber-post cargo canopy with a mono-pitch roof (no walls — fully see-through)."""
    w, d = x_out - x_in, y1 - y0
    cx, cy = (x_in + x_out) * 0.5, (y0 + y1) * 0.5
    t = math.tan(math.radians(tilt))
    roof_c = z_base + h + 0.12

    def rz(px):
        return roof_c - (px - cx) * t

    b.add_rounded_box((w + 0.42, d + 0.34, 0.17), loc=(cx, cy, roof_c), rot_deg=(0, tilt, 0),
                      bevel=0.05, swatch=th["canopy"])
    for py in (y0 + 0.10, y1 - 0.10):
        b.add_rounded_box((w + 0.10, 0.16, 0.16), loc=(cx, py, roof_c - 0.15), rot_deg=(0, tilt, 0),
                          bevel=0.04, swatch=th["trim"])
        px = x_out - 0.12
        b.add_capsule((px, py, z_base), (px, py, rz(px) - 0.18), 0.11, 0.10, segs=10, swatch=th["trim"])
        b.add_capsule((px, py, rz(px) - 0.62), (px - w * 0.42, py, rz(px - w * 0.42) - 0.22),
                      0.055, 0.055, segs=8, swatch=th["rib"])
        b.add_cylinder(0.16, 0.14, 0.14, segs=10, loc=(px, py, z_base + 0.07), bevel_caps=0.03,
                       swatch="stone_mid")
    return roof_c + 0.20


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDERS — B_TuanziWarehouse (6x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_warehouse_lv1(var):
    b = Pack2Builder(f"B_TuanziWarehouse_Lv1_{var}")
    th = THEMES[var]
    zg = add_freight_yard(b, th)
    zf = add_dock_platform(b, th, -2.30, 2.30, -1.10, 2.82, zg)

    BW, BD, BH = 4.10, 2.70, 2.35
    BCY = 1.40
    y_wall = BCY - BD * 0.5
    add_timber_body(b, th, 0.0, BCY, zf, BW, BD, BH)
    add_side_wall_bracing(b, th, 0.0, BCY, zf, BW, BD, BH, bays=2)
    eave = zf + BH
    add_barrel_vault(b, 0.0, BCY, eave, BW + 0.50, BD + 0.06, 1.05, th["roof"], th["wall"], th["trim"])
    b.add_round_window((0.0, y_wall - 0.12, eave + 0.46), radius=0.30, frame_sw=th["trim"])

    gap = add_sliding_cargo_doors(b, th, 0.0, y_wall, zf, 2.40, 1.75, open_ratio=0.5, rail_w=BW - 0.06)
    add_doorway_cargo(b, th, 0.0, y_wall - 0.34, zf, gap)

    add_loading_ramp(b, th, 1.30, -1.10, 1.32, 1.16, zg)
    for px in (-1.92, -0.95, 0.10, 2.16):
        add_dock_bollard(b, (px, -1.17, zg))

    add_crate_stack(b, (-1.62, -0.52, zf), count=3, scale=0.92, sw=th["crate"])
    add_barrel(b, (1.74, -0.46, zf), 0.95)
    add_barrel(b, (1.24, -0.28, zf), 0.86)
    add_sack_pile(b, (-1.60, -1.86, zg), tie_sw=th["accent"], s=0.94)
    add_pallet(b, (-0.35, -1.95, zg), rot_z=14.0)
    add_crate(b, (-0.35, -1.95, zg + 0.12), 0.50, th["crate"], rot_z=14.0)

    if var == "B":
        add_brick_pallet(b, (-1.35, -2.30, zg), sw="brick_warm", rot_z=-12.0)
    elif var == "C":
        add_wall_lamp(b, (-1.58, y_wall - 0.04, zf + 2.02), reach=0.32)
        add_wall_lamp(b, (1.58, y_wall - 0.04, zf + 2.02), reach=0.32)
    elif var == "D":
        add_log_pile(b, (-0.30, -2.42, zg), length=1.05, r=0.14, n=3)

    return b.build_object(ground_to_zero=True)


def build_warehouse_lv2(var):
    b = Pack2Builder(f"B_TuanziWarehouse_Lv2_{var}")
    th = THEMES[var]
    zg = add_freight_yard(b, th)
    zf = add_dock_platform(b, th, -2.62, 2.78, -1.12, 2.82, zg)

    BW, BD, BH = 3.30, 2.70, 2.55
    BCX, BCY = -0.80, 1.40
    y_wall = BCY - BD * 0.5
    add_timber_body(b, th, BCX, BCY, zf, BW, BD, BH)
    add_side_wall_bracing(b, th, BCX, BCY, zf, BW, BD, BH, bays=2)
    eave = zf + BH
    add_barrel_vault(b, BCX, BCY, eave, BW + 0.50, BD + 0.06, 1.15, th["roof"], th["wall"], th["trim"])
    b.add_round_window((BCX, y_wall - 0.12, eave + 0.50), radius=0.32, frame_sw=th["trim"])

    gap = add_sliding_cargo_doors(b, th, BCX, y_wall, zf, 2.02, 1.80, open_ratio=0.5, rail_w=BW - 0.06)
    add_doorway_cargo(b, th, BCX, y_wall - 0.34, zf, gap)

    add_cantilever_hoist(b, th, (BCX + 1.18, y_wall - 0.06, eave - 0.18), reach=0.92, drop=0.50)

    # Open timber cargo canopy wing on the right
    add_open_canopy(b, th, BCX + BW * 0.5, 2.68, 0.18, 2.66, zf, 1.92)
    add_crate_stack(b, (1.62, 1.42, zf), count=3, scale=0.94, sw=th["crate"])
    add_barrel(b, (1.50, 2.28, zf), 0.95)
    add_barrel(b, (2.14, 2.30, zf), 0.90)
    add_log_pile(b, (2.22, 0.62, zf), length=0.86, r=0.14, n=3)

    add_loading_ramp(b, th, -1.42, -1.12, 1.32, 1.16, zg)
    for px in (-2.42, 0.05, 1.05, 2.10):
        add_dock_bollard(b, (px, -1.19, zg))

    add_sack_pile(b, (0.72, -0.45, zf), tie_sw=th["accent"], s=0.92)
    add_pallet(b, (1.90, -0.50, zf), rot_z=-8.0)
    add_crate(b, (1.90, -0.50, zf + 0.12), 0.52, th["crate"], rot_z=-8.0)
    add_handcart(b, (1.05, -1.98, zg), s=0.95, rot_z=22.0, bed_sw=th["crate"])
    add_sack_pile(b, (-2.42, -1.98, zg), tie_sw=th["accent"], s=0.88)

    add_wall_lamp(b, (BCX - 1.18, y_wall - 0.04, zf + 2.08), reach=0.34)
    add_wall_lamp(b, (BCX + 1.22, y_wall - 0.04, zf + 2.08), reach=0.34)
    if var in ("B", "D"):
        add_wall_lamp(b, (2.55, 0.20, zf + 1.78), reach=0.30, glow_idx=2)
        add_wall_lamp(b, (2.55, 2.64, zf + 1.78), reach=0.30, glow_idx=2)
    elif var == "C":
        add_brick_pallet(b, (0.20, -2.25, zg), sw="stone_light", rot_z=10.0)

    return b.build_object(ground_to_zero=True)


def build_warehouse_lv3(var):
    b = Pack2Builder(f"B_TuanziWarehouse_Lv3_{var}")
    th = THEMES[var]
    zg = add_freight_yard(b, th)
    zf = add_dock_platform(b, th, -2.66, 2.66, -1.14, 2.82, zg)

    BW, BD, BH = 4.00, 2.76, 2.22
    BCY = 1.42
    y_wall = BCY - BD * 0.5
    add_timber_body(b, th, 0.0, BCY, zf, BW, BD, BH)
    add_side_wall_bracing(b, th, 0.0, BCY, zf, BW, BD, BH, bays=2)
    mid = zf + BH
    b.add_rounded_box((BW + 0.30, BD + 0.30, 0.20), loc=(0.0, BCY, mid + 0.02), bevel=0.06, swatch=th["trim"])

    UW, UD, UH = 3.36, 2.24, 1.52
    UCY = BCY + 0.10
    uy_wall = UCY - UD * 0.5
    add_timber_body(b, th, 0.0, UCY, mid + 0.08, UW, UD, UH, ribs=True, plinth=False)
    eave = mid + 0.08 + UH
    add_barrel_vault(b, 0.0, UCY, eave, UW + 0.52, UD + 0.06, 1.08, th["roof"], th["wall"], th["trim"])
    b.add_round_window((0.0, uy_wall - 0.12, eave + 0.46), radius=0.26, frame_sw=th["trim"])

    gap = add_sliding_cargo_doors(b, th, 0.0, y_wall, zf, 2.42, 1.78, open_ratio=0.5, rail_w=BW - 0.06)
    add_doorway_cargo(b, th, 0.0, y_wall - 0.34, zf, gap)

    b.add_tall_shop_window((0.0, uy_wall - 0.04, mid + 0.86), width=1.52, height=1.02, frame_sw=th["trim"])
    add_cantilever_hoist(b, th, (0.0, uy_wall - 0.06, eave - 0.16), reach=1.26, drop=0.92)

    for s in (-1.0, 1.0):
        add_storage_tank(b, th, (s * 2.34, 1.55, zf), r=0.30, h=1.90, wall_sw="wood_light", roof_sw=th["roof"])

    add_loading_ramp(b, th, 1.36, -1.14, 1.32, 1.16, zg)
    for px in (-2.28, -1.30, -0.32, 0.42, 2.26):
        add_dock_bollard(b, (px, -1.21, zg))

    add_crate_stack(b, (-1.62, -0.52, zf), count=3, scale=0.98, sw=th["crate"])
    add_barrel(b, (-2.24, -0.34, zf), 0.92)
    add_sack_pile(b, (-1.85, -1.90, zg), tie_sw=th["accent"], s=0.95)
    add_pallet(b, (-0.40, -1.92, zg), rot_z=-10.0)
    add_crate(b, (-0.42, -1.92, zg + 0.12), 0.54, th["crate"], rot_z=-10.0)
    add_crate(b, (-0.40, -1.90, zg + 0.66), 0.40, th["crate"], rot_z=16.0)
    add_handcart(b, (2.25, -1.82, zg), s=0.92, rot_z=160.0, bed_sw=th["crate"])

    add_wall_lamp(b, (-1.62, y_wall - 0.04, zf + 1.98), reach=0.34)
    add_wall_lamp(b, (1.62, y_wall - 0.04, zf + 1.98), reach=0.34)
    if var in ("A", "C"):
        add_wall_lamp(b, (-2.30, 1.15, zf + 1.95), reach=0.26, glow_idx=2)
        add_wall_lamp(b, (2.30, 1.15, zf + 1.95), reach=0.26, glow_idx=2)
    elif var == "B":
        add_brick_pallet(b, (-0.90, -2.35, zg), sw="brick_warm", rot_z=-8.0)
    else:
        add_log_pile(b, (-1.00, -2.42, zg), length=1.05, r=0.14, n=3)

    return b.build_object(ground_to_zero=True)


def build_warehouse_lv4(var):
    b = Pack2Builder(f"B_TuanziWarehouse_Lv4_{var}")
    th = THEMES[var]
    zg = add_freight_yard(b, th)
    zf = add_dock_platform(b, th, -2.70, 2.76, -1.16, 2.82, zg)

    BW, BD, BH = 2.94, 2.78, 3.55
    BCX, BCY = 0.0, 1.42
    y_wall = BCY - BD * 0.5
    add_timber_body(b, th, BCX, BCY, zf, BW, BD, BH)
    add_side_wall_bracing(b, th, BCX, BCY, zf, BW, BD, BH, bays=2)
    b.add_rounded_box((BW + 0.24, BD + 0.24, 0.18), loc=(BCX, BCY, zf + 2.36), bevel=0.05, swatch=th["trim"])
    eave = zf + BH
    add_barrel_vault(b, BCX, BCY, eave, BW + 0.52, BD + 0.06, 1.30, th["roof"], th["wall"], th["trim"])
    b.add_round_window((BCX, y_wall - 0.12, eave + 0.56), radius=0.36, frame_sw=th["trim"])

    gap = add_sliding_cargo_doors(b, th, BCX, y_wall, zf, 1.82, 1.80, open_ratio=0.5, rail_w=BW - 0.06)
    add_doorway_cargo(b, th, BCX, y_wall - 0.34, zf, gap)
    b.add_tall_shop_window((BCX, y_wall - 0.04, zf + 2.94), width=1.42, height=0.92, frame_sw=th["trim"])
    add_cantilever_hoist(b, th, (BCX, y_wall - 0.06, eave - 0.22), reach=1.20, drop=0.66)

    # Left grain silo tower
    add_storage_tank(b, th, (-2.12, 1.62, zf), r=0.60, h=3.50, wall_sw="wood_light", roof_sw=th["roof"])
    # Right open cargo canopy
    add_open_canopy(b, th, BCX + BW * 0.5, 2.66, 0.16, 2.68, zf, 2.22)
    add_crate_stack(b, (1.72, 1.30, zf), count=3, scale=0.96, sw=th["crate"])
    add_barrel(b, (1.66, 2.28, zf), 1.0)
    add_barrel(b, (2.28, 2.32, zf), 0.92)
    add_log_pile(b, (2.20, 0.50, zf), length=0.82, r=0.14, n=3)

    # Rotating jib crane on the dock corner
    add_jib_crane(b, th, (1.92, -0.62, zf), height=3.05, jib=1.42, yaw_deg=-152.0, drop=1.22, counter=0.50)

    add_loading_ramp(b, th, -1.46, -1.16, 1.32, 1.16, zg)
    for px in (-2.46, -0.20, 0.82, 1.86, 2.50):
        add_dock_bollard(b, (px, -1.23, zg))

    add_crate_stack(b, (-1.72, -0.55, zf), count=3, scale=0.94, sw=th["crate"])
    add_sack_pile(b, (1.05, -0.52, zf), tie_sw=th["accent"], s=0.90)
    add_pallet(b, (-2.30, -0.48, zf), rot_z=6.0)
    add_crate(b, (-2.30, -0.48, zf + 0.12), 0.54, th["crate"], rot_z=6.0)
    add_sack_pile(b, (0.55, -1.95, zg), tie_sw=th["accent"], s=0.96)
    add_handcart(b, (1.92, -1.98, zg), s=0.96, rot_z=200.0, bed_sw=th["crate"])
    add_pallet(b, (-2.32, -1.98, zg), rot_z=-14.0)
    add_crate(b, (-2.32, -1.98, zg + 0.12), 0.50, th["crate"], rot_z=-14.0)

    add_wall_lamp(b, (BCX - 1.10, y_wall - 0.04, zf + 2.14), reach=0.36, scale=1.05)
    add_wall_lamp(b, (BCX + 1.10, y_wall - 0.04, zf + 2.14), reach=0.36, scale=1.05)
    add_wall_lamp(b, (-2.62, 1.00, zf + 2.30), reach=0.28, glow_idx=2)
    add_wall_lamp(b, (2.52, 0.20, zf + 2.05), reach=0.28, glow_idx=2)
    if var == "B":
        add_brick_pallet(b, (-0.45, -2.40, zg), sw="brick_warm", rot_z=8.0)
    elif var == "D":
        add_log_pile(b, (-0.45, -2.45, zg), length=1.05, r=0.14, n=3)

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 1.1: Building 16 B_TuanziWarehouse Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    builders = {1: build_warehouse_lv1, 2: build_warehouse_lv2, 3: build_warehouse_lv3, 4: build_warehouse_lv4}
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

    print(f"[Audit] All 16 B_TuanziWarehouse verified <= 6x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_TuanziWarehouse.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_TuanziWarehouse_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.28 if lv == 1 else (-2.50 if lv <= 3 else -2.62),
        dist_fn=lambda lv: 12.8 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 1.95 + (lv - 1) * 0.48,
    )
    print(f"[Done] 16 B_TuanziWarehouse Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
