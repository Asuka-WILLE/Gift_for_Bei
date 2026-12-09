"""
Art_Pack2 Batch 1 Building 2 — B_StoneQuarry Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

REBUILD (Open-Pit Terraced Quarry & Mine Adit):
  - ZERO enclosed cream cabins, ZERO rooftop props, ZERO grass pads.
  - 75% of the volume is an OPEN-PIT TERRACED QUARRY ROCK WALL (3 stepped benches) studded with
    glowing crystal veins; a timber-shored MINE ADIT is carved into the lowest face, with a double
    iron rail + ore cart running out of the dark tunnel; open timber scaffolding, ladders, an
    inclined ORE CHUTE and a post-and-tin OPEN WORK SHED (no walls at all) complete the worksite.
  - Footprint: Fixed 6.0m x 6.0m (3x3 grid; geometry strictly centered <= 5.96m x 5.96m)
  - Scale: Calibrated for 1.0m Tuanzi Miners (adit portal ~1.5 - 1.8m)
  - Progression:
      Lv1: Low 2-bench quarry wall + timber adit + short rail & cart + rubble + workbench
      Lv2: Taller benches + crystal veins + open post shed + inclined ore chute + lantern pole
      Lv3: High 3-bench open pit + 2-story timber scaffold with winch basket + branch rails
      Lv4: Giant crystal open-pit: embracing 3-bench wall + twin adits + tall ore-sorting tower
           with sorting chute + rail line + crystal veins everywhere + floodlights
  - Variants A / B / C / D:
      A: Classic gray granite + aqua crystal (crystal_cyan)
      B: Warm sandstone + rose quartz (crystal_pink)
      C: Deep slate iron ore + golden pyrite (gold_bell)
      D: Mossy mountain rock + emerald crystals (sprout_green / fairy_glow)

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_stone_quarry.py
"""
import os
import sys
import math
import bpy
from mathutils import Vector, Euler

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
    "A": {"rock": "stone_mid",  "rock2": "stone_light", "rock3": "stone_warm", "pad": "stone_mid",
          "floor": "sandstone",  "dark": "roof_slate",  "crystal": "crystal_cyan", "ore": "stone_light", "tin": "metal_soft"},
    "B": {"rock": "sandstone",  "rock2": "stone_warm",  "rock3": "brick_warm", "pad": "stone_warm",
          "floor": "stone_mid",  "dark": "soil_warm",   "crystal": "crystal_pink", "ore": "stone_warm",  "tin": "wood_light"},
    "C": {"rock": "roof_slate", "rock2": "stone_mid",   "rock3": "iron_dark",  "pad": "stone_mid",
          "floor": "sandstone",  "dark": "iron_dark",   "crystal": "gold_bell",    "ore": "iron_dark",   "tin": "metal_soft"},
    "D": {"rock": "stone_mid",  "rock2": "moss_green",  "rock3": "stone_light", "pad": "stone_mid",
          "floor": "soil_warm",  "dark": "pine_deep",   "crystal": "sprout_green", "ore": "stone_light", "tin": "wood_light"},
}

LV = {
    1: {"face_h": 1.95, "t2_h": 2.72, "t3_h": 0.0,  "adit_w": 1.46, "adit_h": 1.50,
        "scaf": [], "shed": False, "branch": False, "winch": False, "tower": False, "adit2": False},
    2: {"face_h": 2.10, "t2_h": 3.02, "t3_h": 0.0,  "adit_w": 1.52, "adit_h": 1.58,
        "scaf": [1.22], "shed": True, "branch": False, "winch": False, "tower": False, "adit2": False},
    3: {"face_h": 2.20, "t2_h": 3.16, "t3_h": 4.06, "adit_w": 1.60, "adit_h": 1.66,
        "scaf": [1.22, 2.28], "shed": True, "branch": True, "winch": True, "tower": False, "adit2": False},
    4: {"face_h": 2.35, "t2_h": 3.42, "t3_h": 4.58, "adit_w": 1.78, "adit_h": 1.78,
        "scaf": [], "shed": False, "branch": False, "winch": False, "tower": True, "adit2": True},
}


def _rng(seed):
    state = [(seed * 7919 + 13) & 0x7FFFFFFF]

    def r():
        state[0] = (state[0] * 1103515245 + 12345) & 0x7FFFFFFF
        return state[0] / 0x7FFFFFFF
    return r


def _beam_rot(p0, p1):
    """Euler XYZ (pitch, 0, yaw) that maps the local +Y axis onto p0->p1, plus the length."""
    d = Vector(p1) - Vector(p0)
    length = d.length
    pitch = math.degrees(math.asin(max(-1.0, min(1.0, d.z / length))))
    yaw = math.degrees(math.atan2(-d.x, d.y))
    return length, pitch, yaw


def add_beam(b, p0, p1, w=0.14, h=0.14, swatch="wood_mid", bevel=0.03, segments=1, mat_index=0):
    """Chunky rounded timber/iron beam whose long axis runs exactly from p0 to p1."""
    length, pitch, yaw = _beam_rot(p0, p1)
    mid = (Vector(p0) + Vector(p1)) * 0.5
    b.add_rounded_box((w, length, h), loc=tuple(mid), rot_deg=(pitch, 0, yaw),
                      bevel=bevel, segments=segments, swatch=swatch, mat_index=mat_index)


def add_pole(b, p0, p1, r0=0.07, r1=0.06, swatch="wood_mid", segs=8):
    b.add_capsule(tuple(p0), tuple(p1), r0, r1, segs=segs, hemi=2, swatch=swatch)


# ---------------------------------------------------------------------------
# ROCK, RUBBLE & CRYSTAL HELPERS
# ---------------------------------------------------------------------------
def add_rock_block(b, cx, cy, z0, sx, sy, sz, sw, taper=0.92, bevel=0.20, rot_z=0.0):
    b.add_rounded_box((sx, sy, sz), loc=(cx, cy, z0 + sz * 0.5), rot_deg=(0, 0, rot_z),
                      bevel=bevel, segments=2, swatch=sw, taper_top=taper)


def add_rock_column(b, loc, size, sw, tilt=(0.0, 0.0, 0.0), taper=0.78):
    b.add_rounded_box(size, loc=loc, rot_deg=tilt, bevel=min(size) * 0.30, segments=2,
                      swatch=sw, taper_top=taper)


def scatter_boulders(b, sws, x0, x1, y, z, n, rmin, rmax, rnd, avoid=(), yjit=0.08, squash=0.80):
    for i in range(n):
        t = (i + 0.5) / n
        x = x0 + (x1 - x0) * t + (rnd() - 0.5) * 0.24
        if any(abs(x - cx) < hw for cx, hw in avoid):
            continue
        r = rmin + (rmax - rmin) * rnd()
        b.add_sphere((r, r * 0.86, r * squash), loc=(x, y + (rnd() - 0.5) * yjit * 2.0, z),
                     rot_deg=(rnd() * 30.0, rnd() * 30.0, rnd() * 90.0),
                     u_segs=10, v_segs=8, swatch=sws[i % len(sws)])


def add_rubble_heap(b, loc, r, sws, rnd, n=5):
    x, y, z = loc
    b.add_cylinder(r, r * 0.30, r * 0.90, segs=8, loc=(x, y, z + r * 0.45),
                   bevel_caps=0.05, swatch=sws[0])
    for i in range(n):
        ang = 2.0 * math.pi * (i / n) + rnd()
        rr = r * (0.24 + 0.16 * rnd())
        b.add_sphere((rr, rr * 0.9, rr * 0.75),
                     loc=(x + math.cos(ang) * r * 0.92, y + math.sin(ang) * r * 0.92, z + rr * 0.55),
                     rot_deg=(rnd() * 40.0, rnd() * 40.0, rnd() * 90.0),
                     u_segs=8, v_segs=6, swatch=sws[(i + 1) % len(sws)])


def add_cut_block_row(b, x0, x1, y, z, n, sws, rnd, bw=0.46, bh=0.26):
    """Row of freshly cut squared quarry blocks sitting on a bench edge."""
    step = (x1 - x0) / n
    for i in range(n):
        cx = x0 + (i + 0.5) * step
        if rnd() < 0.16:
            continue
        h = bh * (0.85 + 0.35 * rnd())
        b.add_rounded_box((bw, 0.36, h), loc=(cx, y + (rnd() - 0.5) * 0.06, z + h * 0.5),
                          rot_deg=(0, 0, (rnd() - 0.5) * 14.0), bevel=0.04, segments=1,
                          swatch=sws[i % len(sws)])


def add_log_pile(b, loc, rot_z=0.0, n=3):
    """Stack of raw mine timber logs (bark + fresh cut ends)."""
    x, y, z = loc
    for i, (ox, oz) in enumerate(((-0.26, 0.13), (0.0, 0.13), (0.26, 0.13), (-0.13, 0.36), (0.13, 0.36))[:n]):
        ca, sa = math.cos(math.radians(rot_z)), math.sin(math.radians(rot_z))
        px, py = x + ox * ca, y + ox * sa
        b.add_cylinder(0.13, 0.13, 1.05, segs=10, loc=(px, py, z + oz), rot_deg=(90, 0, rot_z),
                       bevel_caps=0.03, swatch="bark_brown")
        for sgn in (-1.0, 1.0):
            b.add_cylinder(0.10, 0.10, 0.03, segs=10,
                           loc=(px - sa * sgn * 0.53, py + ca * sgn * 0.53, z + oz),
                           rot_deg=(90, 0, rot_z), bevel_caps=0.0, swatch="log_cut")


def add_shard(b, base, tilt, length, r, sw, mat_index=0):
    """Faceted crystal shard growing out of `base` along the tilted local +Z axis."""
    m = Euler((math.radians(tilt[0]), math.radians(tilt[1]), 0.0), 'XYZ').to_matrix()
    axis = m @ Vector((0.0, 0.0, 1.0))
    c = Vector(base) + axis * (length * 0.5)
    b.add_cylinder(r, r * 0.16, length, segs=6, loc=tuple(c), rot_deg=(tilt[0], tilt[1], 0.0),
                   bevel_caps=0.0, swatch=sw, mat_index=mat_index)


def add_crystal_cluster(b, loc, s=1.0, sw="crystal_cyan", tilt=(52.0, 18.0), n=3, core=True):
    """Multi-shard crystal outcrop with a softly glowing fairy-glow core (mat_index=2)."""
    x, y, z = loc
    add_shard(b, (x, y, z), tilt, 0.74 * s, 0.17 * s, sw)
    if n >= 2:
        add_shard(b, (x + 0.15 * s, y - 0.04 * s, z - 0.05 * s), (tilt[0] - 18.0, tilt[1] + 28.0),
                  0.54 * s, 0.12 * s, sw)
    if n >= 3:
        add_shard(b, (x - 0.14 * s, y - 0.03 * s, z - 0.07 * s), (tilt[0] + 14.0, tilt[1] - 30.0),
                  0.44 * s, 0.10 * s, sw)
    if core:
        add_shard(b, (x + 0.02 * s, y - 0.10 * s, z - 0.02 * s), (tilt[0] - 10.0, tilt[1] - 12.0),
                  0.34 * s, 0.09 * s, "fairy_glow", 2)


def add_crystal_vein(b, p0, p1, sw="crystal_cyan", s=1.0):
    """Thin glowing mineral seam running along a rock crack (fairy_glow, mat_index=2)."""
    add_beam(b, p0, p1, w=0.11, h=0.08, swatch="fairy_glow", bevel=0.03, mat_index=2)
    mid = (Vector(p0) + Vector(p1)) * 0.5
    add_shard(b, (mid.x, mid.y, mid.z), (48.0, 12.0), 0.36 * s, 0.09 * s, sw)
    add_shard(b, (mid.x + 0.16, mid.y, mid.z - 0.10), (40.0, -24.0), 0.28 * s, 0.08 * s, sw)


# ---------------------------------------------------------------------------
# TIMBER WORKSITE STRUCTURES
# ---------------------------------------------------------------------------
def add_face_with_adit(b, th, x0, x1, y0, y1, z0, h, adits):
    """Quarry face wall with real carved adit gaps (left / right / lintel rock blocks)."""
    segs = []
    cur = x0
    for ax, w, ah in sorted(adits):
        left = ax - w * 0.5
        if left - cur > 0.16:
            segs.append((cur, left))
        cur = ax + w * 0.5
        top_h = h - ah
        if top_h > 0.14:
            add_rock_block(b, ax, (y0 + y1) * 0.5 + 0.03, z0 + ah, w + 0.34, y1 - y0 - 0.06, top_h,
                           th["rock2"], taper=0.96, bevel=0.16)
    if x1 - cur > 0.16:
        segs.append((cur, x1))
    for sa, sb in segs:
        wseg = sb - sa
        cx = (sa + sb) * 0.5
        add_rock_block(b, cx, (y0 + y1) * 0.5, z0, wseg, y1 - y0, h, th["rock"])
        # Layered strata ridges + dark vertical cracks (reads as a cut rock face)
        for i, fz in enumerate((0.40, 0.72)):
            b.add_rounded_box((wseg * 0.90, 0.16, 0.14), loc=(cx + (0.05 if i else -0.05), y0 - 0.02, z0 + h * fz),
                              bevel=0.04, segments=1, swatch=th["dark"] if i == 0 else th["rock3"])
        if wseg > 0.9:
            for k, fx in enumerate((-0.24, 0.20)):
                kx = cx + wseg * fx
                add_beam(b, (kx, y0 - 0.04, z0 + 0.22 + 0.25 * k), (kx + 0.14, y0 - 0.04, z0 + h * (0.56 + 0.14 * k)),
                         w=0.08, h=0.06, swatch=th["dark"], bevel=0.02)


def add_adit(b, ax, y_face, z0, w, ah, frames=3, timber="wood_dark", lamp=True):
    """Deep dark mine adit with 3 heavy timber door-frame sets and a warm hanging miner lamp."""
    b.add_rounded_box((w + 0.34, 1.30, ah + 0.22), loc=(ax, y_face + 0.86, z0 + ah * 0.5 + 0.06),
                      bevel=0.05, segments=1, swatch="iron_dark")
    b.add_rounded_box((w + 0.10, 1.10, 0.10), loc=(ax, y_face + 0.56, z0 + ah - 0.03),
                      bevel=0.02, segments=1, swatch="iron_dark")
    for sgn in (-1.0, 1.0):
        b.add_rounded_box((0.09, 1.10, ah), loc=(ax + sgn * (w * 0.5 + 0.02), y_face + 0.56, z0 + ah * 0.5),
                          bevel=0.02, segments=1, swatch="iron_dark")
    for i in range(frames):
        fy = y_face - 0.06 + i * 0.27
        for sgn in (-1.0, 1.0):
            b.add_rounded_box((0.21, 0.23, ah + 0.08), loc=(ax + sgn * (w * 0.5 - 0.07), fy, z0 + (ah + 0.08) * 0.5),
                              bevel=0.04, segments=1, swatch=timber)
        b.add_rounded_box((w + 0.36, 0.27, 0.25), loc=(ax, fy, z0 + ah + 0.05), bevel=0.05, segments=1, swatch=timber)
        for sgn in (-1.0, 1.0):
            add_beam(b, (ax + sgn * (w * 0.5 - 0.15), fy, z0 + ah * 0.66),
                     (ax + sgn * (w * 0.5 - 0.48), fy, z0 + ah - 0.02), w=0.09, h=0.09, swatch="wood_mid")
    if lamp:
        b.add_hanging_lantern((ax, y_face - 0.17, z0 + ah - 0.02), chain_len=0.14, scale=0.98, glow_idx=1)


def add_rail(b, p0, p1, gauge=0.60, sleeper_sw="wood_dark", rail_sw="iron_dark", tie_step=0.38):
    """Double iron rail on chunky timber sleepers running from p0 to p1."""
    p0, p1 = Vector(p0), Vector(p1)
    length, _, yaw = _beam_rot(p0, p1)
    if length < 0.25:
        return
    d = (p1 - p0) / length
    side = Vector((math.cos(math.radians(yaw)), math.sin(math.radians(yaw)), 0.0))
    n = max(3, int(length / tie_step) + 1)
    for i in range(n):
        c = p0 + d * (length * (i + 0.5) / n)
        b.add_rounded_box((gauge + 0.30, 0.13, 0.07), loc=(c.x, c.y, c.z + 0.035),
                          rot_deg=(0, 0, yaw), bevel=0.02, segments=1, swatch=sleeper_sw)
    for sgn in (-1.0, 1.0):
        off = side * (sgn * gauge * 0.5) + Vector((0.0, 0.0, 0.10))
        add_beam(b, tuple(p0 + off), tuple(p1 + off), w=0.07, h=0.08, swatch=rail_sw, bevel=0.02)


def add_mine_cart(b, loc, rot_z=0.0, ore_sw="stone_light", crystal_sw="crystal_cyan", glow_ore=False):
    """Plump riveted iron ore cart heaped with rock & sparkling crystal ore."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for sx in (-0.30, 0.30):
        for wy in (-0.26, 0.26):
            b.add_cylinder(0.13, 0.13, 0.07, segs=12, loc=wpos((sx, wy, 0.20)),
                           rot_deg=(0, 90, rot_z), bevel_caps=0.015, swatch="iron_dark")
    b.add_rounded_box((0.74, 0.98, 0.52), loc=wpos((0, 0, 0.54)), rot_deg=(0, 0, rot_z),
                      bevel=0.06, segments=1, swatch="iron_dark", taper_top=1.16)
    b.add_rounded_box((0.86, 1.10, 0.09), loc=wpos((0, 0, 0.80)), rot_deg=(0, 0, rot_z),
                      bevel=0.03, segments=1, swatch="copper_warm")
    b.add_sphere((0.30, 0.38, 0.20), loc=wpos((0, 0, 0.86)), u_segs=10, v_segs=8, swatch=ore_sw)
    for ox, oy, r, sw, mi in ((-0.16, -0.18, 0.13, crystal_sw, 0), (0.17, 0.16, 0.14, crystal_sw, 0),
                              (0.02, 0.02, 0.11, "fairy_glow" if glow_ore else ore_sw, 2 if glow_ore else 0)):
        b.add_sphere(r, loc=wpos((ox, oy, 0.96)), u_segs=8, v_segs=6, swatch=sw, mat_index=mi)


def add_scaffold(b, cx, cy, z0, w, d, levels, post_sw="wood_mid", plank_sw="wood_light", rail_top=True):
    """Open timber mining scaffold: posts, beams, plank decks, X-braces (no walls!)."""
    top = z0 + levels[-1] + 0.62
    for sx in (-w * 0.5, w * 0.5):
        for sy in (-d * 0.5, d * 0.5):
            add_pole(b, (cx + sx, cy + sy, z0), (cx + sx, cy + sy, top), 0.078, 0.066, post_sw)
    prev = z0
    for lv_z in levels:
        z = z0 + lv_z
        for sy in (-d * 0.5, d * 0.5):
            add_beam(b, (cx - w * 0.5 - 0.09, cy + sy, z - 0.07), (cx + w * 0.5 + 0.09, cy + sy, z - 0.07),
                     w=0.10, h=0.12, swatch=post_sw)
        for sx in (-w * 0.5, w * 0.5):
            add_beam(b, (cx + sx, cy - d * 0.5 - 0.09, z - 0.07), (cx + sx, cy + d * 0.5 + 0.09, z - 0.07),
                     w=0.10, h=0.12, swatch=post_sw)
        b.add_rounded_box((w + 0.18, d + 0.18, 0.09), loc=(cx, cy, z + 0.03), bevel=0.03, segments=1, swatch=plank_sw)
        add_beam(b, (cx - w * 0.5, cy - d * 0.5, prev + 0.06), (cx + w * 0.5, cy - d * 0.5, z - 0.14),
                 w=0.07, h=0.07, swatch="wood_dark")
        add_beam(b, (cx + w * 0.5, cy + d * 0.5, prev + 0.06), (cx - w * 0.5, cy + d * 0.5, z - 0.14),
                 w=0.07, h=0.07, swatch="wood_dark")
        prev = z
    if rail_top:
        add_beam(b, (cx - w * 0.5, cy - d * 0.5, top - 0.06), (cx + w * 0.5, cy - d * 0.5, top - 0.06),
                 w=0.08, h=0.08, swatch=post_sw)
    return top


def add_ladder(b, p0, p1, width=0.44, sw="wood_light", rungs=6):
    p0, p1 = Vector(p0), Vector(p1)
    _, _, yaw = _beam_rot(p0, p1)
    side = Vector((math.cos(math.radians(yaw)), math.sin(math.radians(yaw)), 0.0))
    for sgn in (-1.0, 1.0):
        add_beam(b, tuple(p0 + side * sgn * width * 0.5), tuple(p1 + side * sgn * width * 0.5),
                 w=0.07, h=0.07, swatch=sw)
    for i in range(1, rungs):
        c = p0.lerp(p1, i / rungs)
        add_beam(b, tuple(c - side * width * 0.5), tuple(c + side * width * 0.5), w=0.05, h=0.05, swatch=sw)


def add_chute(b, p_hi, p_lo, w=0.54, sw="wood_mid", lip_sw="wood_dark"):
    """Inclined wooden ore chute (open trough with raised side lips)."""
    p_hi, p_lo = Vector(p_hi), Vector(p_lo)
    _, _, yaw = _beam_rot(p_hi, p_lo)
    side = Vector((math.cos(math.radians(yaw)), math.sin(math.radians(yaw)), 0.0))
    add_beam(b, tuple(p_hi), tuple(p_lo), w=w, h=0.10, swatch=sw)
    for sgn in (-1.0, 1.0):
        off = side * (sgn * w * 0.5) + Vector((0.0, 0.0, 0.10))
        add_beam(b, tuple(p_hi + off), tuple(p_lo + off), w=0.08, h=0.20, swatch=lip_sw)
    # Ore chunks tumbling down the trough
    for t in (0.30, 0.58, 0.84):
        c = p_hi.lerp(p_lo, t) + Vector((0.0, 0.0, 0.12))
        b.add_sphere((0.13, 0.13, 0.10), loc=tuple(c), u_segs=8, v_segs=6, swatch="stone_light")


def add_winch_basket(b, base, tip, drop=1.10, ore_sw="stone_light"):
    """Timber hoist boom with rope drum, rope and a hanging ore basket."""
    base, tip = Vector(base), Vector(tip)
    add_beam(b, tuple(base), tuple(tip), w=0.15, h=0.15, swatch="wood_dark")
    b.add_cylinder(0.17, 0.17, 0.34, segs=10, loc=tuple(base), rot_deg=(0, 90, 0),
                   bevel_caps=0.03, swatch="wood_mid")
    b.add_capsule(tuple(tip), (tip.x, tip.y, tip.z - drop), 0.026, 0.026, segs=6, hemi=2, swatch="straw_hat")
    b.add_rounded_box((0.60, 0.60, 0.42), loc=(tip.x, tip.y, tip.z - drop - 0.20),
                      bevel=0.05, segments=1, swatch="wood_light", taper_top=1.18)
    b.add_sphere((0.24, 0.24, 0.15), loc=(tip.x, tip.y, tip.z - drop + 0.02), u_segs=10, v_segs=8, swatch=ore_sw)


def add_ore_tower(b, cx, cy, z0, w=1.16, h=3.30, ore_sw="stone_light"):
    """Tall open timber ore-sorting tower: braced frame, hopper deck, hoist wheel."""
    levels = [h * 0.44, h * 0.84]
    top = add_scaffold(b, cx, cy, z0, w, w, levels)
    b.add_rounded_box((0.82, 0.82, 0.60), loc=(cx, cy, z0 + levels[-1] + 0.38),
                      bevel=0.06, segments=1, swatch="wood_dark", taper_top=1.34)
    b.add_sphere((0.30, 0.30, 0.20), loc=(cx, cy, z0 + levels[-1] + 0.70), u_segs=10, v_segs=8, swatch=ore_sw)
    b.add_torus(0.24, 0.05, major_segs=14, minor_segs=6, loc=(cx, cy, top + 0.16),
                rot_deg=(90, 0, 0), swatch="iron_dark")
    b.add_capsule((cx, cy, top + 0.16), (cx, cy, z0 + levels[-1] + 0.70), 0.024, 0.024,
                  segs=6, hemi=2, swatch="straw_hat")
    return z0 + levels[-1] + 0.12


def add_open_shed(b, cx, cy, z0, w, d, h, tin_sw="metal_soft", post_sw="wood_dark", slope=13.0):
    """Post-and-tin OPEN quarry work shed (4 posts + beams + slanted plank roof, zero walls)."""
    for sx in (-w * 0.5 + 0.10, w * 0.5 - 0.10):
        for sy, hh in ((-d * 0.5 + 0.10, h - 0.30), (d * 0.5 - 0.10, h + 0.05)):
            b.add_rounded_box((0.17, 0.17, hh), loc=(cx + sx, cy + sy, z0 + hh * 0.5),
                              bevel=0.035, segments=1, swatch=post_sw)
    add_beam(b, (cx - w * 0.5 - 0.06, cy - d * 0.5 + 0.10, z0 + h - 0.32), (cx + w * 0.5 + 0.06, cy - d * 0.5 + 0.10, z0 + h - 0.32),
             w=0.15, h=0.15, swatch=post_sw)
    add_beam(b, (cx - w * 0.5 - 0.06, cy + d * 0.5 - 0.10, z0 + h + 0.02), (cx + w * 0.5 + 0.06, cy + d * 0.5 - 0.10, z0 + h + 0.02),
             w=0.15, h=0.15, swatch=post_sw)
    n = 4
    pw = (w + 0.24) / n
    for i in range(n):
        px = cx - (w + 0.24) * 0.5 + (i + 0.5) * pw
        b.add_rounded_box((pw * 1.03, d + 0.30, 0.09), loc=(px, cy - 0.02, z0 + h - 0.08),
                          rot_deg=(slope, 0, 0), bevel=0.03, segments=1,
                          swatch=tin_sw if i % 2 == 0 else "wood_light")
    b.add_hanging_lantern((cx, cy - d * 0.5 + 0.06, z0 + h - 0.36), chain_len=0.16, scale=0.92, glow_idx=1)


def add_crate(b, loc, s=0.50, rot_z=0.0, sw="wood_light", band_sw="wood_dark"):
    x, y, z = loc
    b.add_rounded_box((s, s, s), loc=(x, y, z + s * 0.5), rot_deg=(0, 0, rot_z),
                      bevel=0.04, segments=1, swatch=sw)
    b.add_rounded_box((s * 1.05, s * 1.05, s * 0.18), loc=(x, y, z + s * 0.5), rot_deg=(0, 0, rot_z),
                      bevel=0.02, segments=1, swatch=band_sw)


def add_pickaxe(b, base, tilt=(0.0, 0.0, 0.0), s=1.0):
    m = Euler([math.radians(a) for a in tilt], 'XYZ').to_matrix()
    axis = m @ Vector((0.0, 0.0, 1.0))
    head = m @ Vector((1.0, 0.0, 0.0))
    base = Vector(base)
    top = base + axis * (0.94 * s)
    b.add_capsule(tuple(base), tuple(top), 0.048 * s, 0.042 * s, segs=8, hemi=2, swatch="wood_light")
    for sgn in (-1.0, 1.0):
        tip = top + head * (sgn * 0.34 * s) - axis * (0.11 * s)
        b.add_capsule(tuple(top), tuple(tip), 0.066 * s, 0.030 * s, segs=8, hemi=2, swatch="metal_soft")


def add_workbench(b, loc, rot_z=0.0):
    """Simple quarry workbench with planks, pickaxe and a warm lantern."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for sx in (-0.46, 0.46):
        for sy in (-0.22, 0.22):
            b.add_rounded_box((0.11, 0.11, 0.62), loc=wpos((sx, sy, 0.31)), rot_deg=(0, 0, rot_z),
                              bevel=0.02, segments=1, swatch="wood_mid")
    b.add_rounded_box((1.14, 0.64, 0.10), loc=wpos((0, 0, 0.66)), rot_deg=(0, 0, rot_z),
                      bevel=0.03, segments=1, swatch="wood_light")
    b.add_rounded_box((0.40, 0.32, 0.24), loc=wpos((-0.26, 0.02, 0.83)), rot_deg=(0, 0, rot_z + 12),
                      bevel=0.04, segments=1, swatch="stone_light")
    b.add_cylinder(0.10, 0.08, 0.22, segs=10, loc=wpos((0.32, -0.06, 0.82)),
                   bevel_caps=0.02, swatch="window_glow", mat_index=1)
    b.add_cylinder(0.12, 0.06, 0.08, segs=10, loc=wpos((0.32, -0.06, 0.96)),
                   bevel_caps=0.02, swatch="iron_dark")
    add_pickaxe(b, wpos((0.60, -0.20, 0.0)), tilt=(8.0, 0.0, rot_z), s=0.92)


def add_lamp_post(b, x, y, z0, h=2.05, glow_idx=1):
    add_pole(b, (x, y, z0), (x, y, z0 + h), 0.075, 0.062, "wood_dark")
    add_beam(b, (x, y, z0 + h - 0.08), (x, y - 0.36, z0 + h - 0.08), w=0.09, h=0.09, swatch="wood_dark")
    b.add_hanging_lantern((x, y - 0.32, z0 + h - 0.12), chain_len=0.14, scale=0.94, glow_idx=glow_idx)


def add_floodlight(b, x, y, z0, h=2.55, yaw=0.0):
    add_pole(b, (x, y, z0), (x, y, z0 + h), 0.08, 0.065, "wood_dark")
    b.add_rounded_box((0.36, 0.18, 0.28), loc=(x, y - 0.06, z0 + h + 0.06), rot_deg=(-18, 0, yaw),
                      bevel=0.04, segments=1, swatch="iron_dark")
    b.add_rounded_box((0.28, 0.07, 0.20), loc=(x, y - 0.15, z0 + h + 0.04), rot_deg=(-18, 0, yaw),
                      bevel=0.02, segments=1, swatch="window_glow", mat_index=1)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDER FOR STONE QUARRY (6x6m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_quarry(lv, var):
    b = Pack2Builder(f"B_StoneQuarry_Lv{lv}_{var}")
    th = THEMES[var]
    c = LV[lv]
    side = -1.0 if var in ("A", "C") else 1.0
    ax = side * (0.62 if var in ("A", "B") else 0.34)
    rnd = _rng(lv * 31 + ord(var))
    z0 = 0.14
    glow_ore = var in ("B", "D")

    # 1) Raw crushed-stone quarry pad (no grass, no white tiles) -----------------
    b.add_rounded_box((5.90, 5.90, 0.14), loc=(0, 0, 0.07), bevel=0.05, segments=1, swatch=th["pad"])
    b.add_rounded_box((5.24, 3.06, 0.05), loc=(0, -1.28, z0 + 0.015), bevel=0.03, segments=1, swatch=th["floor"])
    for i, (rx, ry, rr) in enumerate(((-2.55, -2.62, 0.20), (2.50, -2.70, 0.17), (-2.66, -0.42, 0.16),
                                      (2.68, -0.10, 0.18), (side * 1.30, -2.78, 0.15), (-side * 0.60, -2.82, 0.14))):
        b.add_sphere((rr, rr * 0.9, rr * 0.72), loc=(rx, ry, z0 + rr * 0.55),
                     rot_deg=(rnd() * 40.0, rnd() * 40.0, rnd() * 90.0), u_segs=8, v_segs=6,
                     swatch=(th["rock2"], th["rock3"], th["rock"])[i % 3])
    add_rubble_heap(b, (-side * 2.45, -0.20, z0), 0.36, (th["rock3"], th["rock2"], th["rock"]), rnd)

    # 2) Terraced open-pit quarry rock wall (75% of the volume) -----------------
    adits = [(ax, c["adit_w"], c["adit_h"])]
    if c["adit2"]:
        adits.append((-side * 1.52, 1.14, 1.34))
    add_face_with_adit(b, th, -2.78, 2.78, 0.35, 2.85, z0, c["face_h"], adits)
    add_rock_block(b, 0.0, 2.08, z0 + c["face_h"] - 0.02, 4.92, 1.56, c["t2_h"] - c["face_h"] + 0.02,
                   th["rock2"], taper=0.92)
    add_cut_block_row(b, -2.20, 2.20, 0.72, z0 + c["face_h"], 8, (th["rock3"], th["rock2"], th["rock"]), rnd)
    if c["t3_h"] > 0.0:
        add_rock_block(b, -side * 0.22, 2.48, z0 + c["t2_h"] - 0.02, 3.72, 0.78, c["t3_h"] - c["t2_h"] + 0.02,
                       th["rock"], taper=0.88)
        add_cut_block_row(b, -1.60, 1.60, 1.60, z0 + c["t2_h"], 6, (th["rock3"], th["rock"], th["rock2"]), rnd, bw=0.44)
    if lv == 4:
        for sgn in (-1.0, 1.0):
            add_rock_block(b, sgn * 2.30, -0.24, z0, 0.94, 1.16, 1.72, th["rock2"], taper=0.86, rot_z=sgn * 4.0)
            b.add_rounded_box((0.86, 0.16, 0.14), loc=(sgn * 2.30, -0.80, z0 + 0.78),
                              bevel=0.04, segments=1, swatch=th["dark"])

    avoid = [(a[0], a[1] * 0.5 + 0.30) for a in adits]
    scatter_boulders(b, (th["rock"], th["rock2"], th["rock3"]), -2.62, 2.62, 0.33, z0 + 0.26, 8, 0.20, 0.34, rnd, avoid)
    scatter_boulders(b, (th["rock2"], th["rock3"], th["rock"]), -2.30, 2.30, 1.28, z0 + c["face_h"] + 0.10,
                     6, 0.18, 0.28, rnd)
    if c["t3_h"] > 0.0:
        scatter_boulders(b, (th["rock"], th["rock3"], th["rock2"]), -1.70, 1.70, 2.08, z0 + c["t2_h"] + 0.08,
                         5, 0.16, 0.26, rnd)
        for (bx, by, br) in ((-side * 1.35, 2.45, 0.40), (side * 1.20, 2.48, 0.34), (-side * 0.55, 2.50, 0.28)):
            b.add_sphere((br, br * 0.85, br * 0.72), loc=(bx, by, z0 + c["t3_h"] + br * 0.42),
                         rot_deg=(rnd() * 30.0, rnd() * 30.0, rnd() * 90.0), u_segs=10, v_segs=8, swatch=th["rock3"])
    for i, (cx, cz, sw) in enumerate(((-side * 2.25, 0.95, th["rock3"]), (-side * 1.30, 1.35, th["rock2"]),
                                      (side * 2.20, 1.05, th["rock2"]), (side * 1.35, 1.42, th["rock3"]))):
        if any(abs(cx - a[0]) < a[1] * 0.5 + 0.32 for a in adits):
            continue
        add_rock_column(b, (cx, 0.36, z0 + cz), (0.52, 0.34, 1.10), sw, tilt=(0.0, 0.0, (i - 1.5) * 6.0))

    # 3) Timber-shored mine adit with warm miner lamp ---------------------------
    for a in adits:
        add_adit(b, a[0], 0.35, z0, a[1], a[2], frames=3 if a is adits[0] else 2)

    # 4) Double iron rail + ore cart --------------------------------------------
    rail_y0 = 0.98
    rail_y1 = -2.74
    add_rail(b, (ax, rail_y0, z0), (ax, rail_y1, z0))
    add_mine_cart(b, (ax, -1.42, z0 + 0.06), rot_z=0.0, ore_sw=th["ore"], crystal_sw=th["crystal"], glow_ore=glow_ore)
    if c["branch"]:
        add_rail(b, (ax, -0.55, z0), (side * 1.62, -2.70, z0))
        add_mine_cart(b, (side * 1.16, -1.95, z0 + 0.06), rot_z=-side * 30.0, ore_sw=th["ore"],
                      crystal_sw=th["crystal"], glow_ore=glow_ore)

    # 5) Open timber worksite structures -----------------------------------------
    if c["scaf"]:
        scx, scy = side * 2.18, -0.36
        top = add_scaffold(b, scx, scy, z0, 1.18, 1.08, c["scaf"])
        add_ladder(b, (scx - side * 0.30, scy - 0.66, z0), (scx - side * 0.30, scy - 0.56, z0 + c["scaf"][0] + 0.05))
        add_chute(b, (scx - side * 0.42, scy - 0.62, z0 + c["scaf"][0] + 0.10),
                  (ax + side * 0.36, -1.30, z0 + 1.02))
        if c["winch"]:
            add_winch_basket(b, (scx - side * 0.30, scy, top + 0.16), (scx - side * 1.48, scy - 0.10, top + 0.34),
                             drop=0.92, ore_sw=th["ore"])
    if c["tower"]:
        tcx, tcy = side * 2.16, -1.82
        deck = add_ore_tower(b, tcx, tcy, z0, w=1.16, h=3.34, ore_sw=th["ore"])
        add_chute(b, (tcx - side * 0.52, tcy + 0.12, deck + 0.06), (ax + side * 0.38, -1.46, z0 + 1.04), w=0.58)
        add_ladder(b, (tcx, tcy - 0.68, z0), (tcx, tcy - 0.58, deck + 0.02))
        add_mine_cart(b, (ax, -2.30, z0 + 0.06), rot_z=0.0, ore_sw=th["ore"], crystal_sw=th["crystal"], glow_ore=glow_ore)
    if c["shed"]:
        shx, shy = -side * 2.10, -2.16
        add_open_shed(b, shx, shy, z0, 1.34, 1.18, 1.62, tin_sw=th["tin"])
        add_crate(b, (shx - 0.28, shy + 0.20, z0), s=0.48, rot_z=8.0)
        add_crate(b, (shx + 0.32, shy + 0.24, z0), s=0.40, rot_z=-14.0)
        add_crate(b, (shx - 0.26, shy + 0.20, z0 + 0.48), s=0.34, rot_z=-20.0)
        add_pickaxe(b, (shx + 0.42, shy - 0.28, z0), tilt=(10.0, 0.0, -side * 24.0), s=0.95)
        b.add_rounded_box((0.60, 0.42, 0.30), loc=(shx - 0.16, shy - 0.28, z0 + 0.15), rot_deg=(0, 0, 12),
                          bevel=0.04, segments=1, swatch=th["rock2"])
        add_log_pile(b, (-side * 2.30, -0.92, z0), rot_z=90.0, n=5 if lv >= 3 else 3)
    elif lv == 1:
        add_workbench(b, (-side * 2.02, -1.86, z0), rot_z=-side * 8.0)
        add_log_pile(b, (-side * 2.34, -0.70, z0), rot_z=90.0, n=3)
    else:
        add_log_pile(b, (-side * 2.34, -1.05, z0), rot_z=90.0, n=5)
        add_crate(b, (-side * 2.30, -2.24, z0), s=0.52, rot_z=10.0)
        add_crate(b, (-side * 1.72, -2.44, z0), s=0.42, rot_z=-16.0)
        add_pickaxe(b, (-side * 2.32, -1.64, z0), tilt=(10.0, 0.0, -side * 24.0), s=0.98)

    if lv >= 2:
        add_lamp_post(b, -side * 0.72, -0.38, z0, h=2.05 if lv < 4 else 2.25)
    if lv == 4:
        add_floodlight(b, -side * 2.48, -0.90, z0, h=2.60, yaw=-side * 14.0)
        add_floodlight(b, side * 0.92, -2.62, z0, h=2.20, yaw=side * 10.0)

    # 6) Glowing crystal veins & clusters (fairy_glow cores, mat_index=2) -------
    cz = z0
    face_crystals = [(-side * 2.30, 0.36, 0.62, 1.00), (side * 2.28, 0.34, 0.80, 0.92),
                     (-side * 0.98, 0.36, 1.46, 0.86), (side * 1.42, 0.36, 1.52, 0.80)]
    for (cx, cy, cz_, s) in face_crystals:
        if any(abs(cx - a[0]) < a[1] * 0.5 + 0.34 for a in adits):
            continue
        add_crystal_cluster(b, (cx, cy, z0 + cz_), s=s, sw=th["crystal"], tilt=(54.0, 16.0 * (1 if cx > 0 else -1)))
    add_crystal_cluster(b, (-side * 1.85, 1.28, z0 + c["face_h"] + 0.16), s=1.05, sw=th["crystal"], tilt=(20.0, -22.0))
    add_crystal_cluster(b, (side * 1.60, 1.30, z0 + c["face_h"] + 0.14), s=0.90, sw=th["crystal"], tilt=(24.0, 26.0))
    if c["t3_h"] > 0.0:
        add_crystal_cluster(b, (-side * 0.90, 2.10, z0 + c["t2_h"] + 0.14), s=1.10, sw=th["crystal"], tilt=(18.0, -18.0))
        add_crystal_cluster(b, (side * 0.75, 2.12, z0 + c["t2_h"] + 0.12), s=0.95, sw=th["crystal"], tilt=(22.0, 24.0))
        add_crystal_cluster(b, (-side * 0.20, 2.62, z0 + c["t3_h"] + 0.10), s=1.25, sw=th["crystal"], tilt=(8.0, 10.0), n=3)
    else:
        add_crystal_cluster(b, (-side * 0.35, 2.30, z0 + c["t2_h"] + 0.10), s=1.10, sw=th["crystal"], tilt=(10.0, -14.0))
    add_crystal_vein(b, (-side * 2.05, 0.30, z0 + 0.55), (-side * 1.55, 0.30, z0 + 1.28), sw=th["crystal"])
    add_crystal_vein(b, (side * 2.10, 0.30, z0 + 0.62), (side * 1.62, 0.30, z0 + 1.32), sw=th["crystal"])
    if lv >= 3:
        add_crystal_vein(b, (-side * 0.60, 1.26, z0 + c["face_h"] + 0.30), (side * 0.20, 1.26, z0 + c["face_h"] + 0.62), sw=th["crystal"])
        add_crystal_cluster(b, (side * 2.48, -0.72, z0), s=0.78, sw=th["crystal"], tilt=(14.0, -24.0))
    if lv == 4:
        add_crystal_vein(b, (side * 1.95, 2.06, z0 + c["t2_h"] + 0.30), (side * 1.10, 2.06, z0 + c["t2_h"] + 0.66), sw=th["crystal"])
        add_crystal_cluster(b, (-side * 2.30, -0.42, z0 + 1.74), s=1.05, sw=th["crystal"], tilt=(14.0, 22.0))
        add_crystal_cluster(b, (side * 2.30, -0.40, z0 + 1.74), s=1.00, sw=th["crystal"], tilt=(14.0, -22.0))
        add_crystal_cluster(b, (side * 1.10, 2.62, z0 + c["t3_h"] + 0.10), s=1.05, sw=th["crystal"], tilt=(8.0, -16.0))
        # Giant crown crystal spires atop the highest bench
        for (cx, cy, ln, r, tilt) in ((-side * 0.95, 2.55, 1.45, 0.26, (10.0, -14.0)),
                                      (side * 0.30, 2.60, 1.10, 0.22, (14.0, 12.0)),
                                      (-side * 0.30, 2.66, 0.80, 0.17, (20.0, 22.0))):
            add_shard(b, (cx, cy, z0 + c["t3_h"] + 0.02), tilt, ln, r, th["crystal"])
            add_shard(b, (cx + 0.22, cy - 0.06, z0 + c["t3_h"]), (tilt[0] + 16.0, tilt[1] - 28.0), ln * 0.62, r * 0.68,
                      "fairy_glow", 2)

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 1.2: Building 16 B_StoneQuarry Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    grid_objs = {}
    all_objs = []
    max_dx, max_dy = 0.0, 0.0

    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = build_quarry(lv, var)
            info = audit_mesh_object(obj, max_width=5.96, max_depth=5.96)
            max_dx = max(max_dx, info["dx"])
            max_dy = max(max_dy, info["dy"])
            export_pack2_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    print(f"[Audit] All 16 B_StoneQuarry verified <= 6x6m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_StoneQuarry.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_StoneQuarry_16Matrix.png",
        tuanzi_y_fn=lambda lv: -2.55,
        dist_fn=lambda lv: 12.8 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 1.95 + (lv - 1) * 0.48,
    )
    print(f"[Done] 16 B_StoneQuarry Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
