"""
Art_Pack2 Batch 1 Building 4 — B_DairyRanch Complete 16-Variant Pack (Lv1-Lv4 x A-D)
for 《唐唐笨笨团团镇》.

REBUILD (Classic Gambrel Barn, Tall Silo & Paddock):
  - No more house + giant rooftop milk bottle. The silhouette is now the globally readable
    "GAMBREL RED BARN + TALL CYLINDRICAL SILO + OPEN PADDOCK" trio.
  - Signature volumes:
      * Classic American GAMBREL (four-slope) barn: steep lower + shallow upper roof slabs,
        vertical board-and-batten red walls with white corner/batten trim, big white X double
        doors and a half-open hayloft door spilling golden hay.
      * TALL GRAIN SILO hugging the barn: metal hoops, round dome, wall ladder, unload pipe.
      * OPEN MILKING LEAN-TO on the other side: sloped roof on posts, feed trough, gleaming
        milk cans and chibi black-and-white cows.
      * Wide fenced pasture: white 3-rail ranch fence, dirt cow path, hay rolls, water trough,
        windmill pump tower and grazing cows.
  - Footprint: Fixed 8.0m x 8.0m (4x4 grid; geometry strictly centered <= 7.96m x 7.96m)
  - Progression:
      Lv1: Small gambrel barn + white paddock fence + hay rolls + milk cans + 1 cow
      Lv2: + tall silo + open milking lean-to + 2 cows
      Lv3: Wide tall gambrel barn with hay hoist & glowing parlour windows + taller silo
           + elevated windmill water tower + trough
      Lv4: Model ranch estate: grand gambrel barn with ridge cupola + tallest double-hoop silo
           + wide dairy lean-to + windmill + 3 cows + warm pasture lamp posts
  - Variants A / B / C / D:
      A: Classic American red & white barn
      B: Warm caramel honey-timber barn
      C: Swiss mint-green & white alpine ranch
      D: Creamy blue-grey Nordic barn

Run via:
  D:/Blender/blender.exe --background --python-exit-code 1 --python build_b_dairy_ranch.py
"""
import os
import sys
import math
import bpy
import bmesh
from mathutils import Vector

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
    "A": {"wall": "awning_red",  "roof": "roof_slate",   "trim": "white_clean", "door": "wood_dark",
          "silo": "plaza_cream", "dome": "awning_red",   "accent": "sky_pastel", "soil": "soil_warm"},
    "B": {"wall": "wood_light",  "roof": "roof_caramel", "trim": "butter_wall", "door": "wood_mid",
          "silo": "butter_wall", "dome": "roof_caramel", "accent": "wheat_gold", "soil": "soil_warm"},
    "C": {"wall": "wall_mint",   "roof": "roof_sage",    "trim": "white_clean", "door": "wood_dark",
          "silo": "white_clean", "dome": "roof_sage",    "accent": "candy_mint", "soil": "sandstone"},
    "D": {"wall": "cream_wall",  "roof": "roof_slate",   "trim": "sky_pastel",  "door": "postman_blue",
          "silo": "plaza_cream", "dome": "roof_slate",   "accent": "sky_pastel", "soil": "sandstone"},
}

LV = {
    1: {"bw": 3.30, "bd": 2.90, "wall": 1.85, "h1": 0.84, "h2": 0.54, "silo": None, "lean": None,
        "cows": 1, "wind": 0.0, "cupola": False, "hoist": False, "windows": False, "lamp": False},
    2: {"bw": 3.50, "bd": 3.00, "wall": 1.95, "h1": 0.88, "h2": 0.56, "silo": (0.80, 3.50), "lean": (1.40, 2.30),
        "cows": 2, "wind": 0.0, "cupola": False, "hoist": False, "windows": False, "lamp": False},
    3: {"bw": 3.80, "bd": 3.10, "wall": 2.25, "h1": 0.95, "h2": 0.60, "silo": (0.88, 4.40), "lean": (1.55, 2.55),
        "cows": 2, "wind": 3.55, "cupola": False, "hoist": True, "windows": True, "lamp": False},
    4: {"bw": 4.00, "bd": 3.20, "wall": 2.50, "h1": 1.05, "h2": 0.66, "silo": (0.95, 5.20), "lean": (1.70, 2.80),
        "cows": 3, "wind": 4.35, "cupola": True, "hoist": True, "windows": True, "lamp": True},
}


# ---------------------------------------------------------------------------
# GENERIC GEOMETRY HELPERS
# ---------------------------------------------------------------------------
def _beam_rot(p0, p1):
    d = Vector(p1) - Vector(p0)
    length = d.length
    pitch = math.degrees(math.asin(max(-1.0, min(1.0, d.z / length))))
    yaw = math.degrees(math.atan2(-d.x, d.y))
    return length, pitch, yaw


def add_beam(b, p0, p1, w=0.14, h=0.14, swatch="wood_mid", bevel=0.03, segments=1, mat_index=0):
    """Rounded beam / plank / roof slab whose long axis runs exactly from p0 to p1."""
    length, pitch, yaw = _beam_rot(p0, p1)
    mid = (Vector(p0) + Vector(p1)) * 0.5
    b.add_rounded_box((w, length, h), loc=tuple(mid), rot_deg=(pitch, 0, yaw),
                      bevel=bevel, segments=segments, swatch=swatch, mat_index=mat_index)


def add_profile_prism(b, profile_xz, y0, y1, bevel=0.10, segments=2, swatch="cream_wall", mat_index=0):
    """Extrude a convex (x, z) profile along Y into a softly beveled solid (gambrel barn body!)."""
    bm = b.bm
    front = [bm.verts.new((x, y0, z)) for x, z in profile_xz]
    back = [bm.verts.new((x, y1, z)) for x, z in profile_xz]
    n = len(profile_xz)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((front[i], front[j], back[j], back[i]))
    bm.faces.new(list(reversed(front)))
    bm.faces.new(back)
    verts = front + back
    if bevel > 1e-4:
        edges = list({e for v in verts for e in v.link_edges})
        res = bmesh.ops.bevel(bm, geom=edges, offset=bevel, offset_type='OFFSET', segments=segments,
                              profile=0.55, affect='EDGES', clamp_overlap=True)
        verts = [v for v in (set(verts) | set(res['verts'])) if v.is_valid]
    faces = list({f for v in verts for f in v.link_faces})
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    b._finish_faces(faces, swatch, mat_index=mat_index)
    return verts


# ---------------------------------------------------------------------------
# RANCH COMPONENTS
# ---------------------------------------------------------------------------
def add_ranch_fence(b, p0, p1, height=0.78, post_step=1.15, swatch="white_clean"):
    """White three-rail ranch paddock fence between p0 and p1."""
    p0, p1 = Vector(p0), Vector(p1)
    dist = (p1 - p0).length
    if dist < 0.4:
        return
    n = max(1, int(round(dist / post_step)))
    for i in range(n + 1):
        c = p0.lerp(p1, i / n)
        b.add_capsule((c.x, c.y, c.z), (c.x, c.y, c.z + height), 0.062, 0.055, segs=8, hemi=2, swatch=swatch)
    for rz in (0.22, 0.45, 0.68):
        b.add_capsule((p0.x, p0.y, p0.z + rz), (p1.x, p1.y, p1.z + rz), 0.034, 0.034, segs=6, hemi=2, swatch=swatch)


def add_barn_double_door(b, loc, width=1.60, height=1.62, door_sw="wood_dark", trim_sw="white_clean"):
    """Iconic white X-cross double barn doors."""
    x, y, z = loc
    b.add_rounded_box((width + 0.20, 0.20, height + 0.12), loc=(x, y - 0.02, z + height * 0.5 + 0.03),
                      bevel=0.04, segments=1, swatch=trim_sw)
    lw = width * 0.5 - 0.03
    for sgn in (-1.0, 1.0):
        lx = x + sgn * (lw * 0.5 + 0.015)
        b.add_rounded_box((lw, 0.12, height), loc=(lx, y - 0.09, z + height * 0.5),
                          bevel=0.03, segments=1, swatch=door_sw)
        for (ax, az, bx, bz) in ((-0.40, 0.10, 0.40, 0.90), (0.40, 0.10, -0.40, 0.90)):
            b.add_capsule((lx + ax * lw, y - 0.15, z + az * height), (lx + bx * lw, y - 0.15, z + bz * height),
                          0.042, 0.042, segs=6, hemi=2, swatch=trim_sw)
        b.add_rounded_box((lw * 0.94, 0.06, 0.07), loc=(lx, y - 0.15, z + height * 0.5),
                          bevel=0.02, segments=1, swatch=trim_sw)
    b.add_rounded_box((0.06, 0.07, height), loc=(x, y - 0.15, z + height * 0.5), bevel=0.02, segments=1, swatch=trim_sw)


def add_hayloft_door(b, loc, w=0.76, h=0.68, trim_sw="white_clean"):
    """Half-open hayloft door with golden hay spilling out."""
    x, y, z = loc
    b.add_rounded_box((w, 0.16, h), loc=(x, y - 0.02, z + h * 0.5), bevel=0.03, segments=1, swatch="wood_dark")
    for sgn in (-1.0, 1.0):
        b.add_rounded_box((0.09, 0.18, h + 0.16), loc=(x + sgn * (w * 0.5 + 0.04), y - 0.04, z + h * 0.5),
                          bevel=0.03, segments=1, swatch=trim_sw)
    b.add_rounded_box((w + 0.26, 0.18, 0.10), loc=(x, y - 0.04, z + h + 0.06), bevel=0.03, segments=1, swatch=trim_sw)
    b.add_rounded_box((w + 0.26, 0.22, 0.10), loc=(x, y - 0.06, z - 0.02), bevel=0.03, segments=1, swatch=trim_sw)
    b.add_sphere((0.30, 0.18, 0.22), loc=(x + 0.04, y - 0.10, z + 0.20), u_segs=10, v_segs=8, swatch="wheat_gold")
    b.add_sphere((0.20, 0.14, 0.16), loc=(x - 0.16, y - 0.12, z + 0.16), u_segs=8, v_segs=6, swatch="straw_hat")
    # Half-open leaf swung outward
    b.add_rounded_box((w * 0.50, 0.06, h * 0.96), loc=(x - w * 0.5 - 0.16, y - 0.20, z + h * 0.5),
                      rot_deg=(0, 0, 52), bevel=0.02, segments=1, swatch=trim_sw)


def add_hay_bale_stack(b, loc, rot_z=0.0):
    """Stack of rectangular golden hay bales."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for (ox, oy, oz, rz) in ((0.0, 0.0, 0.19, 0.0), (0.86, 0.04, 0.19, 6.0), (0.42, 0.02, 0.57, -8.0)):
        b.add_rounded_box((0.80, 0.52, 0.38), loc=wpos((ox, oy, oz)), rot_deg=(0, 0, rot_z + rz),
                          bevel=0.06, segments=1, swatch="wheat_gold")
        b.add_rounded_box((0.10, 0.54, 0.40), loc=wpos((ox - 0.20, oy, oz)), rot_deg=(0, 0, rot_z + rz),
                          bevel=0.02, segments=1, swatch="straw_hat")
        b.add_rounded_box((0.10, 0.54, 0.40), loc=wpos((ox + 0.20, oy, oz)), rot_deg=(0, 0, rot_z + rz),
                          bevel=0.02, segments=1, swatch="straw_hat")


def add_gate_arch(b, cx, y, z0, half_w=0.90, swatch="white_clean", sign_sw="wood_light"):
    """Ranch entrance gate arch with a hanging wooden name board."""
    for sgn in (-1.0, 1.0):
        b.add_capsule((cx + sgn * half_w, y, z0), (cx + sgn * half_w, y, z0 + 1.72), 0.085, 0.072,
                      segs=8, hemi=2, swatch=swatch)
    add_beam(b, (cx - half_w - 0.16, y, z0 + 1.60), (cx + half_w + 0.16, y, z0 + 1.60), w=0.13, h=0.15, swatch=swatch)
    b.add_rounded_box((1.10, 0.08, 0.34), loc=(cx, y, z0 + 1.30), bevel=0.03, segments=1, swatch=sign_sw)
    for sgn in (-1.0, 1.0):
        b.add_capsule((cx + sgn * 0.42, y, z0 + 1.47), (cx + sgn * 0.42, y, z0 + 1.54), 0.02, 0.02,
                      segs=6, hemi=2, swatch="iron_dark")


def add_barn_window(b, loc, w=0.62, h=0.62, rot_z_deg=0.0, trim_sw="white_clean"):
    """Square glowing barn window with white cross mullions."""
    def wpos(off):
        return b._local_to_world(loc, rot_z_deg, off)

    b.add_rounded_box((w + 0.16, 0.14, h + 0.16), loc=wpos((0, 0, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.035, segments=1, swatch=trim_sw)
    b.add_rounded_box((w, 0.09, h), loc=wpos((0, -0.04, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.02, segments=1, swatch="window_glow", mat_index=1)
    b.add_rounded_box((0.05, 0.05, h), loc=wpos((0, -0.09, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.012, segments=1, swatch=trim_sw)
    b.add_rounded_box((w, 0.05, 0.05), loc=wpos((0, -0.09, 0)), rot_deg=(0, 0, rot_z_deg),
                      bevel=0.012, segments=1, swatch=trim_sw)


def add_gambrel_barn(b, cx, cy, z0, w, d, wall_h, h1, h2, th, cupola=False, hoist=False, windows=False):
    """Classic American gambrel (four-slope) barn with batten siding, X doors and hayloft door."""
    hw = w * 0.5
    bx = hw * 0.62
    ridge_z = z0 + wall_h + h1 + h2
    prof = [(-hw, 0.0), (hw, 0.0), (hw, wall_h), (bx, wall_h + h1), (0.0, wall_h + h1 + h2),
            (-bx, wall_h + h1), (-hw, wall_h)]
    add_profile_prism(b, [(cx + x, z0 + z) for x, z in prof], cy - d * 0.5, cy + d * 0.5,
                      bevel=0.10, swatch=th["wall"])
    b.add_rounded_box((w + 0.18, d + 0.18, 0.24), loc=(cx, cy, z0 + 0.12), bevel=0.06, segments=1, swatch="stone_light")

    # Four-slope gambrel roof slabs + white barge boards on both gable ends
    ov = 0.20
    for sgn in (-1.0, 1.0):
        eave = (cx + sgn * (hw + ov), cy, z0 + wall_h - ov * 0.40)
        brk = (cx + sgn * bx, cy, z0 + wall_h + h1)
        add_beam(b, eave, brk, w=d + 0.40, h=0.22, swatch=th["roof"], bevel=0.07, segments=2)
        add_beam(b, brk, (cx, cy, ridge_z + 0.05), w=d + 0.40, h=0.22, swatch=th["roof"], bevel=0.07, segments=2)
        for yy in (cy - d * 0.5 - 0.20, cy + d * 0.5 + 0.20):
            add_beam(b, (eave[0], yy, eave[2] - 0.04), (brk[0], yy, brk[2] - 0.04), w=0.10, h=0.14, swatch=th["trim"])
            add_beam(b, (brk[0], yy, brk[2] - 0.04), (cx, yy, ridge_z - 0.02), w=0.10, h=0.14, swatch=th["trim"])
    b.add_capsule((cx, cy - d * 0.5 - 0.22, ridge_z + 0.14), (cx, cy + d * 0.5 + 0.22, ridge_z + 0.14),
                  0.11, 0.11, segs=10, hemi=2, swatch=th["trim"])

    # White corner trim posts + sparse vertical battens
    for sx in (-hw, hw):
        for sy in (-d * 0.5, d * 0.5):
            b.add_rounded_box((0.17, 0.17, wall_h), loc=(cx + sx, cy + sy, z0 + wall_h * 0.5),
                              bevel=0.035, segments=1, swatch=th["trim"])
    yf = cy - d * 0.5
    for fx in (-0.44, -0.34, 0.34, 0.44):
        b.add_rounded_box((0.08, 0.08, wall_h * 0.96), loc=(cx + fx * w, yf - 0.02, z0 + wall_h * 0.5),
                          bevel=0.02, segments=1, swatch=th["trim"])
    for sgn in (-1.0, 1.0):
        for fy in (-0.30, 0.0, 0.30):
            b.add_rounded_box((0.08, 0.08, wall_h * 0.96), loc=(cx + sgn * (hw + 0.02), cy + fy * d, z0 + wall_h * 0.5),
                              bevel=0.02, segments=1, swatch=th["trim"])

    # Front: giant white X double doors + hayloft door
    door_w = min(w * 0.48, 1.86)
    door_h = min(wall_h - 0.22, 1.72)
    add_barn_double_door(b, (cx, yf, z0), width=door_w, height=door_h, door_sw=th["door"], trim_sw=th["trim"])
    add_hayloft_door(b, (cx, yf, z0 + wall_h + 0.06), w=0.76, h=0.68, trim_sw=th["trim"])
    # Warm porch lantern over the big doors (night glow)
    add_beam(b, (cx + door_w * 0.5 + 0.22, yf, z0 + door_h + 0.22), (cx + door_w * 0.5 + 0.22, yf - 0.30, z0 + door_h + 0.22),
             w=0.08, h=0.08, swatch="iron_dark")
    b.add_hanging_lantern((cx + door_w * 0.5 + 0.22, yf - 0.26, z0 + door_h + 0.18), chain_len=0.12, scale=0.90, glow_idx=1)
    # Back gable window so the rear elevation is not blank
    add_barn_window(b, (cx, cy + d * 0.5 + 0.01, z0 + wall_h * 0.62), 0.62, 0.62, rot_z_deg=180.0, trim_sw=th["trim"])

    if windows:
        for sgn in (-1.0, 1.0):
            add_barn_window(b, (cx + sgn * (hw + 0.01), cy - d * 0.16, z0 + wall_h * 0.58), 0.58, 0.62,
                            rot_z_deg=sgn * 90.0, trim_sw=th["trim"])
            add_barn_window(b, (cx + sgn * (hw + 0.01), cy + d * 0.16, z0 + wall_h * 0.58), 0.58, 0.62,
                            rot_z_deg=sgn * 90.0, trim_sw=th["trim"])
        for fx in (-0.36, 0.36):
            if abs(fx * w) > door_w * 0.5 + 0.42:
                add_barn_window(b, (cx + fx * w, yf - 0.01, z0 + wall_h * 0.62), 0.46, 0.56, trim_sw=th["trim"])

    if hoist:
        add_beam(b, (cx, yf + 0.10, ridge_z - 0.30), (cx, yf - 0.82, ridge_z - 0.30), w=0.13, h=0.13, swatch="wood_dark")
        b.add_torus(0.13, 0.035, major_segs=12, minor_segs=6, loc=(cx, yf - 0.70, ridge_z - 0.44),
                    rot_deg=(0, 90, 0), swatch="iron_dark")
        b.add_capsule((cx, yf - 0.70, ridge_z - 0.50), (cx, yf - 0.70, ridge_z - 1.05), 0.022, 0.022,
                      segs=6, hemi=2, swatch="straw_hat")
        b.add_sphere((0.26, 0.20, 0.18), loc=(cx, yf - 0.70, ridge_z - 1.16), u_segs=10, v_segs=8, swatch="wheat_gold")

    if cupola:
        b.add_rounded_box((0.70, 0.70, 0.48), loc=(cx, cy, ridge_z + 0.26), bevel=0.06, segments=1, swatch=th["wall"])
        for sgn in (-1.0, 1.0):
            b.add_rounded_box((0.44, 0.08, 0.26), loc=(cx, cy + sgn * 0.34, ridge_z + 0.30),
                              bevel=0.02, segments=1, swatch="window_glow", mat_index=1)
        b.add_rounded_box((0.98, 0.98, 0.36), loc=(cx, cy, ridge_z + 0.64), bevel=0.08, segments=1,
                          swatch=th["roof"], taper_top=0.20)
        b.add_capsule((cx, cy, ridge_z + 0.80), (cx, cy, ridge_z + 1.22), 0.03, 0.025, segs=6, hemi=2, swatch="iron_dark")
        b.add_sphere((0.09, 0.09, 0.09), loc=(cx, cy, ridge_z + 1.26), u_segs=8, v_segs=6, swatch="gold_bell")
        b.add_rounded_box((0.46, 0.05, 0.07), loc=(cx, cy, ridge_z + 1.10), bevel=0.02, segments=1, swatch="gold_bell")
    return ridge_z


def add_grain_silo(b, cx, cy, z0, r, h, body_sw, dome_sw, hoop_sw="metal_soft", double_hoops=False):
    """Tall cylindrical grain silo: metal hoops, round dome cap, wall ladder, unload pipe."""
    b.add_cylinder(r * 1.06, r * 1.03, 0.30, segs=20, loc=(cx, cy, z0 + 0.15), bevel_caps=0.05, swatch="stone_light")
    b.add_cylinder(r, r * 0.97, h, segs=20, loc=(cx, cy, z0 + 0.26 + h * 0.5), bevel_caps=0.04, swatch=body_sw)
    n_hoops = 5 if double_hoops else 3
    for i in range(n_hoops):
        fz = 0.16 + 0.68 * (i / (n_hoops - 1))
        b.add_torus(r * 0.995, 0.046, major_segs=20, minor_segs=6, loc=(cx, cy, z0 + 0.26 + h * fz), swatch=hoop_sw)
    top = z0 + 0.26 + h
    prof = [(0.0, top), (r * 1.08, top), (r * 1.06, top + 0.26), (r * 0.74, top + 0.72),
            (r * 0.34, top + 0.96), (0.0, top + 1.03)]
    b.add_lathe(prof, segs=20, loc=(cx, cy, 0), swatch=dome_sw)
    b.add_sphere(0.13, loc=(cx, cy, top + 1.09), u_segs=10, v_segs=8, swatch="gold_bell")
    # Wall ladder
    lx, ly = cx + r * 0.30, cy - r * 1.02
    for sgn in (-1.0, 1.0):
        b.add_capsule((lx + sgn * 0.17, ly, z0 + 0.34), (lx + sgn * 0.17, ly, top + 0.10), 0.028, 0.028,
                      segs=6, hemi=2, swatch="iron_dark")
    n_rungs = int(h / 0.46)
    for i in range(n_rungs):
        rz = z0 + 0.50 + i * 0.46
        b.add_capsule((lx - 0.17, ly, rz), (lx + 0.17, ly, rz), 0.022, 0.022, segs=6, hemi=2, swatch="iron_dark")
    # Unload pipe arcing over to the barn roof
    b.add_curved_tube([(cx - r * 0.86, cy, z0 + h * 0.62), (cx - r * 1.05, cy, z0 + h * 0.86),
                       (cx - r * 1.30, cy, z0 + h * 0.90), (cx - r * 1.62, cy, z0 + h * 0.72)],
                      [0.085, 0.085, 0.085, 0.085], segs=8, swatch=hoop_sw)
    return top + 1.03


def add_milking_leanto(b, x_wall, cy, z0, depth_x, d_y, h_hi, h_lo, roof_sw, post_sw="wood_dark", trim_sw="white_clean"):
    """Open sloped-roof milking lean-to attached to the barn side (posts only, no walls)."""
    xo = x_wall - depth_x
    add_beam(b, (x_wall + 0.06, cy, z0 + h_hi), (xo, cy, z0 + h_lo), w=d_y + 0.24, h=0.16,
             swatch=roof_sw, bevel=0.05, segments=2)
    add_beam(b, (xo + 0.14, cy - d_y * 0.5, z0 + h_lo - 0.09), (xo + 0.14, cy + d_y * 0.5, z0 + h_lo - 0.09),
             w=0.15, h=0.15, swatch=post_sw)
    for sy in (-d_y * 0.5 + 0.12, 0.0, d_y * 0.5 - 0.12):
        b.add_rounded_box((0.16, 0.16, h_lo - 0.06), loc=(xo + 0.14, cy + sy, z0 + (h_lo - 0.06) * 0.5),
                          bevel=0.035, segments=1, swatch=post_sw)
        b.add_rounded_box((0.20, 0.20, 0.10), loc=(xo + 0.14, cy + sy, z0 + 0.05), bevel=0.03, segments=1, swatch="stone_light")
    for sy in (-d_y * 0.5 - 0.12, d_y * 0.5 + 0.12):
        add_beam(b, (x_wall + 0.04, cy + sy, z0 + h_hi - 0.05), (xo, cy + sy, z0 + h_lo - 0.05),
                 w=0.09, h=0.12, swatch=trim_sw)
    return xo


def add_feed_trough(b, loc, length=1.30, rot_z=0.0):
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    b.add_rounded_box((0.46, length, 0.30), loc=wpos((0, 0, 0.22)), rot_deg=(0, 0, rot_z),
                      bevel=0.04, segments=1, swatch="wood_mid")
    b.add_rounded_box((0.34, length - 0.12, 0.10), loc=wpos((0, 0, 0.36)), rot_deg=(0, 0, rot_z),
                      bevel=0.03, segments=1, swatch="wheat_gold")
    for sy in (-length * 0.40, length * 0.40):
        b.add_rounded_box((0.52, 0.10, 0.34), loc=wpos((0, sy, 0.17)), rot_deg=(0, 0, rot_z),
                          bevel=0.03, segments=1, swatch="wood_dark")


def add_milk_cans(b, loc, n=3, accent_sw="sky_pastel"):
    x, y, z = loc
    spots = ((0.0, 0.0, 1.0), (0.42, -0.12, 0.88), (-0.40, -0.14, 0.84), (0.20, 0.40, 0.80), (-0.22, 0.38, 0.78))
    for ox, oy, s in spots[:n]:
        b.add_cylinder(0.17 * s, 0.16 * s, 0.46 * s, segs=14, loc=(x + ox, y + oy, z + 0.23 * s),
                       bevel_caps=0.025, swatch="metal_soft")
        b.add_cylinder(0.115 * s, 0.135 * s, 0.17 * s, segs=12, loc=(x + ox, y + oy, z + 0.50 * s),
                       bevel_caps=0.02, swatch=accent_sw)
        b.add_torus(0.17 * s, 0.022 * s, major_segs=12, minor_segs=6, loc=(x + ox, y + oy, z + 0.32 * s), swatch="white_clean")


def add_hay_roll(b, loc, r=0.42, w=0.86, rot_z=0.0, sw="wheat_gold"):
    x, y, z = loc
    b.add_cylinder(r, r, w, segs=14, loc=(x, y, z + r), rot_deg=(0, 90, rot_z), bevel_caps=0.07, swatch=sw)
    ca, sa = math.cos(math.radians(rot_z)), math.sin(math.radians(rot_z))
    for sgn in (-1.0, 1.0):
        b.add_cylinder(r * 0.55, r * 0.55, 0.03, segs=12, loc=(x + ca * sgn * (w * 0.5 + 0.005), y + sa * sgn * (w * 0.5 + 0.005), z + r),
                       rot_deg=(0, 90, rot_z), bevel_caps=0.0, swatch="straw_hat")


def add_water_trough(b, loc, rot_z=0.0, length=1.28):
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    b.add_rounded_box((0.62, length, 0.44), loc=wpos((0, 0, 0.22)), rot_deg=(0, 0, rot_z),
                      bevel=0.05, segments=1, swatch="wood_mid")
    b.add_rounded_box((0.46, length - 0.16, 0.10), loc=wpos((0, 0, 0.42)), rot_deg=(0, 0, rot_z),
                      bevel=0.03, segments=1, swatch="water_clear")
    for sy in (-length * 0.42, length * 0.42):
        b.add_rounded_box((0.68, 0.10, 0.48), loc=wpos((0, sy, 0.24)), rot_deg=(0, 0, rot_z),
                          bevel=0.03, segments=1, swatch="wood_dark")


def add_chibi_cow(b, loc, rot_z=0.0, s=1.0):
    """Round chubby black-and-white dairy cow (faces -Y before rot_z)."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, (off[0] * s, off[1] * s, off[2] * s))

    b.add_sphere((0.34 * s, 0.50 * s, 0.30 * s), loc=wpos((0, 0, 0.44)), u_segs=12, v_segs=10, swatch="white_clean")
    for sx in (-0.17, 0.17):
        for sy in (-0.28, 0.26):
            b.add_capsule(wpos((sx, sy, 0.03)), wpos((sx, sy, 0.30)), 0.072 * s, 0.078 * s, segs=8, hemi=2, swatch="white_clean")
    b.add_sphere((0.25 * s, 0.23 * s, 0.23 * s), loc=wpos((0, -0.48, 0.62)), u_segs=12, v_segs=10, swatch="white_clean")
    b.add_sphere((0.17 * s, 0.11 * s, 0.12 * s), loc=wpos((0, -0.66, 0.55)), u_segs=10, v_segs=8, swatch="sakura_pink")
    for sgn in (-1.0, 1.0):
        b.add_sphere(0.042 * s, loc=wpos((sgn * 0.11, -0.70, 0.70)), u_segs=8, v_segs=6, swatch="iron_dark")
        b.add_sphere((0.11 * s, 0.04 * s, 0.07 * s), loc=wpos((sgn * 0.27, -0.44, 0.70)), u_segs=8, v_segs=6, swatch="white_clean")
        b.add_cylinder(0.036 * s, 0.018 * s, 0.13 * s, segs=6, loc=wpos((sgn * 0.11, -0.44, 0.88)),
                       bevel_caps=0.0, swatch="straw_hat")
    for (ox, oy, oz, r) in ((0.19, -0.08, 0.60, 0.15), (-0.22, 0.14, 0.54, 0.16), (0.04, 0.28, 0.66, 0.12), (-0.10, -0.30, 0.66, 0.10)):
        b.add_sphere((r * s, r * s, r * 0.48 * s), loc=wpos((ox, oy, oz)), u_segs=8, v_segs=6, swatch="iron_dark")
    b.add_capsule(wpos((0, 0.50, 0.54)), wpos((0, 0.64, 0.30)), 0.032 * s, 0.026 * s, segs=6, hemi=2, swatch="white_clean")


def add_windmill(b, loc, height=3.6, rot_z=0.0, accent_sw="awning_red", tank=True):
    """Farm windmill pump tower with multi-blade wheel and an elevated wooden water tank."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for sx in (-0.46, 0.46):
        for sy in (-0.46, 0.46):
            b.add_capsule(wpos((sx, sy, 0.0)), wpos((sx * 0.30, sy * 0.30, height)), 0.072, 0.055,
                          segs=8, hemi=2, swatch="wood_mid")
    for hz in (height * 0.28, height * 0.64):
        s = 1.0 - (hz / height) * 0.66
        b.add_rounded_box((0.98 * s, 0.98 * s, 0.09), loc=wpos((0, 0, hz)), rot_deg=(0, 0, rot_z),
                          bevel=0.02, segments=1, swatch="wood_dark")
    if tank:
        tz = height * 0.40
        b.add_rounded_box((0.86, 0.86, 0.10), loc=wpos((0, 0, tz)), rot_deg=(0, 0, rot_z),
                          bevel=0.03, segments=1, swatch="wood_light")
        b.add_cylinder(0.35, 0.35, 0.54, segs=14, loc=wpos((0, 0, tz + 0.32)), bevel_caps=0.04, swatch="wood_mid")
        for dz in (0.18, 0.44):
            b.add_torus(0.355, 0.03, major_segs=14, minor_segs=6, loc=wpos((0, 0, tz + dz)), swatch="metal_soft")
    b.add_cylinder(0.18, 0.18, 0.44, segs=12, loc=wpos((0, -0.06, height)), rot_deg=(90, 0, rot_z),
                   bevel_caps=0.03, swatch="iron_dark")
    for i in range(8):
        a = i * 45.0
        rad = math.radians(a)
        b.add_rounded_box((0.23, 0.06, 0.80), loc=wpos((math.cos(rad) * 0.62, -0.30, height + math.sin(rad) * 0.62)),
                          rot_deg=(0, 90.0 - a, rot_z), bevel=0.02, segments=1,
                          swatch="white_clean" if i % 2 == 0 else accent_sw)


def add_beehive(b, loc):
    """Straw skep beehive (Var B honey ranch)."""
    x, y, z = loc
    b.add_cylinder(0.20, 0.22, 0.10, segs=12, loc=(x, y, z + 0.05), bevel_caps=0.02, swatch="wood_mid")
    b.add_lathe([(0.0, z + 0.10), (0.25, z + 0.10), (0.25, z + 0.22), (0.18, z + 0.38), (0.0, z + 0.47)],
                segs=12, loc=(x, y, 0), swatch="straw_hat")
    b.add_cylinder(0.05, 0.05, 0.03, segs=8, loc=(x, y - 0.23, z + 0.18), rot_deg=(90, 0, 0),
                   bevel_caps=0.0, swatch="iron_dark")


def add_woodpile(b, loc, rot_z=0.0):
    """Stacked firewood pile (Var D Nordic ranch)."""
    def wpos(off):
        return b._local_to_world(loc, rot_z, off)

    for (ox, oz) in ((-0.24, 0.13), (0.0, 0.13), (0.24, 0.13), (-0.12, 0.35), (0.12, 0.35)):
        b.add_cylinder(0.13, 0.13, 0.72, segs=10, loc=wpos((ox, 0, oz)), rot_deg=(90, 0, rot_z),
                       bevel_caps=0.03, swatch="bark_brown")
        for sgn in (-1.0, 1.0):
            b.add_cylinder(0.10, 0.10, 0.03, segs=10, loc=wpos((ox, sgn * 0.37, oz)),
                           rot_deg=(90, 0, rot_z), bevel_caps=0.0, swatch="log_cut")


def add_pasture_lamp(b, x, y, z0, h=2.15):
    b.add_capsule((x, y, z0), (x, y, z0 + h), 0.075, 0.062, segs=8, hemi=2, swatch="wood_dark")
    add_beam(b, (x, y, z0 + h - 0.08), (x, y - 0.34, z0 + h - 0.08), w=0.09, h=0.09, swatch="wood_dark")
    b.add_hanging_lantern((x, y - 0.30, z0 + h - 0.12), chain_len=0.14, scale=0.95, glow_idx=1)


# ---------------------------------------------------------------------------
# LEVEL 1..4 BUILDER FOR DAIRY RANCH (8x8m, 16 Distinct Models)
# ---------------------------------------------------------------------------
def build_ranch(lv, var):
    b = Pack2Builder(f"B_DairyRanch_Lv{lv}_{var}")
    th = THEMES[var]
    c = LV[lv]
    z0 = 0.12
    bw, bd, wall_h = c["bw"], c["bd"], c["wall"]
    lx = c["lean"][0] if c["lean"] else 0.0
    sr = c["silo"][0] if c["silo"] else 0.0
    total = lx + bw + (0.20 + 2.0 * sr if sr else 0.0)
    x_left = -total * 0.5 + (-0.35 if lv == 1 else 0.0)
    barn_x0 = x_left + lx
    cx = barn_x0 + bw * 0.5
    silo_x = barn_x0 + bw + 0.20 + sr
    cy = 3.62 - bd * 0.5
    yf = cy - bd * 0.5

    # 1) Lush pasture pad + trampled dirt cow path (custom, no add_plot_base) ----
    b.add_rounded_box((7.90, 7.90, 0.12), loc=(0, 0, 0.06), bevel=0.05, segments=1, swatch="grass_bright")
    b.add_rounded_box((bw * 0.86, 1.10, 0.05), loc=(cx, yf - 0.50, z0 + 0.015), bevel=0.03, segments=1, swatch=th["soil"])
    b.add_rounded_box((1.20, abs(yf - 0.35 + 3.70), 0.05), loc=(cx, (yf - 0.35 - 3.70) * 0.5, z0 + 0.02),
                      bevel=0.03, segments=1, swatch=th["soil"])
    for (gx, gy, gr) in ((-3.30, -3.35, 0.42), (3.35, -3.30, 0.46), (-3.25, -0.60, 0.36), (3.30, -1.00, 0.40),
                         (1.20, -3.40, 0.34), (-1.60, -3.42, 0.32)):
        b.add_sphere((gr, gr * 0.8, 0.06), loc=(gx, gy, z0 + 0.02), u_segs=10, v_segs=6, swatch="clover_green")

    # 2) Gambrel barn + silo + lean-to -------------------------------------------
    ridge_z = add_gambrel_barn(b, cx, cy, z0, bw, bd, wall_h, c["h1"], c["h2"], th,
                               cupola=c["cupola"], hoist=c["hoist"], windows=c["windows"])
    if c["silo"]:
        silo_h = c["silo"][1]
        add_grain_silo(b, silo_x, 3.62 - sr - 0.12, z0, sr, silo_h, th["silo"], th["dome"], double_hoops=(lv == 4))
    if c["lean"]:
        lean_d, lean_w = c["lean"]
        xo = add_milking_leanto(b, barn_x0, cy - 0.05, z0, lean_d, lean_w, min(wall_h - 0.12, 2.05), 1.32,
                                th["roof"], trim_sw=th["trim"])
        add_feed_trough(b, (barn_x0 - 0.34, cy + 0.25, z0), length=lean_w * 0.62)
        add_milk_cans(b, (xo + 0.50, cy - lean_w * 0.30, z0), n=3 if lv < 4 else 5, accent_sw=th["accent"])
        add_chibi_cow(b, (xo + 0.72, cy + lean_w * 0.10, z0), rot_z=70.0 if var in ("A", "C") else -70.0, s=0.86)

    # 3) White three-rail paddock fence with a gate gap on the cow path ----------
    fx, fy0, fy1 = 3.74, -3.74, yf - 0.18
    add_ranch_fence(b, (-fx, fy0, z0), (cx - 0.90, fy0, z0))
    add_ranch_fence(b, (cx + 0.90, fy0, z0), (fx, fy0, z0))
    add_ranch_fence(b, (-fx, fy0, z0), (-fx, fy1, z0))
    add_ranch_fence(b, (fx, fy0, z0), (fx, fy1, z0))
    add_gate_arch(b, cx, fy0, z0, half_w=0.90, swatch=th["trim"])

    # 4) Pasture life: hay rolls, trough, cows, windmill, lamps -----------------
    add_hay_roll(b, (2.55, -1.05, z0), r=0.44, w=0.92, rot_z=22.0)
    add_hay_roll(b, (2.10, -2.20, z0), r=0.38, w=0.80, rot_z=-28.0, sw="straw_hat")
    add_hay_bale_stack(b, (-2.90, -2.95, z0), rot_z=6.0)
    for (tx, ty, fsw) in ((-3.20, -0.25, "tulip_yellow"), (3.25, -2.85, "white_clean"), (3.30, -0.35, "sakura_pink"),
                          (-3.30, -2.05, "white_clean")):
        b.add_flower_tuft((tx, ty, z0), scale=1.10, flower_sw=fsw, leaf_sw="sprout_green", num_blooms=4)
    if lv >= 2:
        add_water_trough(b, (-2.55, -1.10, z0), rot_z=8.0)
        add_milk_cans(b, (cx + bw * 0.5 + 0.50, yf - 0.36, z0), n=2, accent_sw=th["accent"])
    else:
        add_milk_cans(b, (cx + bw * 0.5 + 0.48, yf - 0.36, z0), n=3, accent_sw=th["accent"])
    if c["wind"] > 0.0:
        add_windmill(b, (2.82, 0.42, z0), height=c["wind"], rot_z=-12.0, accent_sw=th["accent"])
    if c["lamp"]:
        add_pasture_lamp(b, cx - 1.15, fy0 + 0.22, z0, h=2.20)
        add_pasture_lamp(b, cx + 1.15, fy0 + 0.22, z0, h=2.20)

    cow_spots = [(1.05, -2.15, 24.0), (-1.75, -2.55, -32.0), (0.15, -1.30, 150.0)]
    for i in range(c["cows"]):
        px, py, pr = cow_spots[i]
        if c["lean"] and i == 0:
            px, py = (1.35, -1.95)
        add_chibi_cow(b, (px, py, z0), rot_z=pr, s=0.92 if i == 0 else 0.84)

    # 5) Variant-specific pasture details ------------------------------------------
    if var == "A":
        add_hay_bale_stack(b, (2.05, -3.08, z0), rot_z=-8.0)
    elif var == "B":
        add_beehive(b, (-3.32, -1.72, z0))
        add_beehive(b, (-3.32, -2.28, z0))
    elif var == "C":
        for tx in (-3.00, -2.00, 1.60, 2.60):
            b.add_flower_tuft((tx, -3.40, z0), scale=1.15, flower_sw="tulip_yellow", leaf_sw="sprout_green", num_blooms=5)
    else:
        add_woodpile(b, (3.15, -2.92, z0), rot_z=0.0)

    return b.build_object(ground_to_zero=True)


def main():
    print(f"=== Pack2 Batch 1.4: Building 16 B_DairyRanch Variants ({VERSION}) ===")
    clear_scene()
    sync_pack2_palette_texture()

    grid_objs = {}
    all_objs = []
    max_dx, max_dy = 0.0, 0.0

    for lv in (1, 2, 3, 4):
        for var in ("A", "B", "C", "D"):
            obj = build_ranch(lv, var)
            info = audit_mesh_object(obj, max_width=7.96, max_depth=7.96)
            max_dx = max(max_dx, info["dx"])
            max_dy = max(max_dy, info["dy"])
            export_pack2_fbx(obj, "Buildings")
            grid_objs[(lv, var)] = obj
            all_objs.append(obj)

    print(f"[Audit] All 16 B_DairyRanch verified <= 8x8m! Max footprint: {max_dx:.2f}m x {max_dy:.2f}m")
    save_pack2_blend("Pack2_B_DairyRanch.blend")

    render_16matrix_sheet(
        grid_objs,
        all_objs,
        "Preview_B_DairyRanch_16Matrix.png",
        tuanzi_y_fn=lambda lv: -3.10,
        dist_fn=lambda lv: 16.5 + (lv - 1) * 1.15,
        tz_fn=lambda lv: 2.0 + (lv - 1) * 0.52,
    )
    print(f"[Done] 16 B_DairyRanch Variants ({VERSION}) complete!")


if __name__ == "__main__":
    main()
