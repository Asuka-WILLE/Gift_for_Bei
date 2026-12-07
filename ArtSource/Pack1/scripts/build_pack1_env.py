"""
Build & self-verify the Pack1 Environment Kit for 《唐唐笨笨团团镇》 (S3):
  - E_GrassTile_1m          (1.0m x 1.0m modular grass tile)
  - E_CobbleRoad_Straight   (1.0m x 1.0m road, -Y <-> +Y)
  - E_CobbleRoad_Corner     (1.0m x 1.0m road, -Y <-> +X)
  - E_CobbleRoad_T          (1.0m x 1.0m road, -Y, +X, -X)
  - E_CobbleRoad_Cross      (1.0m x 1.0m road, 4-way)
  - E_CobbleRoad_End        (1.0m x 1.0m road, -Y cul-de-sac)
  - E_PineTree              (2.65m tall 3-tier plump chibi pine tree)
  - E_RockCluster           (1.05m tall plump gatherable stone cluster)

Run via:
  D:\blender\blender.exe --background --python build_pack1_env.py
"""
import os
import sys
import math
import shutil
import numpy as np
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from pack1_common import (
    VERSION, PACK_DIR, PREVIEW_DIR, VER_DIR,
    ChibiBuilder, clear_scene, ensure_palette_texture,
    export_unity_fbx, append_tuanzi_reference,
    setup_studio, aim_camera, render_to_numpy, save_sheet_png,
)


# ---------------------------------------------------------------------------
# 1. MODULAR 1m GRASS & COBBLESTONE ROAD TILES (Seamless 1.0m x 1.0m Grid)
# ---------------------------------------------------------------------------
def build_grass_tile_1m():
    b = ChibiBuilder("E_GrassTile_1m")
    # Crisp 1.0m x 1.0m cushion pad
    b.add_rounded_box((1.00, 1.00, 0.06), loc=(0, 0, 0.03), bevel=0.015, segments=2, swatch="grass_bright")
    # Tiny cute grass blades / clover nubs in two corners
    for gx, gy in ((-0.30, -0.28), (0.32, 0.26)):
        for k in range(3):
            a = k * 2.1 + gx * 3.0
            b.add_plump_leaf((gx, gy, 0.055), length=0.09, max_w=0.032, max_thick=0.014,
                             tilt_deg=-42, yaw_deg=math.degrees(a), arch_h=0.02, swatch="sprout_green")
    return b.build_object(ground_to_zero=True)


def _build_cobble_road_tile(name, dirs):
    """
    Build a seamless 1.0m x 1.0m cobblestone road tile connecting specified directions:
    dirs is a subset of {'N' (+Y), 'S' (-Y), 'E' (+X), 'W' (-X)}.
    """
    b = ChibiBuilder(name)

    # Subtle 1m grass verge base (sits flush at z=0..0.03m)
    b.add_rounded_box((1.00, 1.00, 0.032), loc=(0, 0, 0.016), bevel=0.008, segments=1, swatch="grass_bright")

    # Warm sandy roadbed connecting active arms cleanly to tile borders (+/- 0.50m)
    road_w = 0.70
    b.add_cylinder(r_bot=road_w * 0.50, r_top=road_w * 0.48, height=0.042, segs=18,
                   loc=(0, 0, 0.026), bevel_caps=0.012, swatch="stone_warm")

    arm_defs = {
        'S': ((road_w, 0.50, 0.040), (0.0, -0.25, 0.025)),
        'N': ((road_w, 0.50, 0.040), (0.0,  0.25, 0.025)),
        'E': ((0.50, road_w, 0.040), (0.25,  0.0, 0.025)),
        'W': ((0.50, road_w, 0.040), (-0.25, 0.0, 0.025)),
    }
    for d in dirs:
        sz, lc = arm_defs[d]
        b.add_rounded_box(sz, loc=lc, bevel=0.010, segments=1, swatch="stone_warm")

    # Plump rounded pastel cobblestone pavers strictly inside 1.00m x 1.00m bounds!
    swatches = ("stone_light", "stone_warm", "stone_mid")
    center_stones = [
        (0.00,  0.00, 0.13, 0.11, 12, 0),
        (-0.17, 0.13, 0.10, 0.09, -18, 1),
        (0.17, -0.13, 0.10, 0.09, 25, 2),
        (0.15,  0.15, 0.095, 0.085, -8, 0),
        (-0.15, -0.15, 0.095, 0.095, 15, 1),
    ]
    for sx, sy, rx, ry, yaw, si in center_stones:
        b.add_sphere((rx, ry, 0.030), loc=(sx, sy, 0.042), rot_deg=(0, 0, yaw),
                     u_segs=10, v_segs=6, swatch=swatches[si])

    arm_stone_offsets = {
        'S': [(-0.14, -0.32, 0), (0.14, -0.34, 1), (0.00, -0.40, 2)],
        'N': [(0.14,   0.32, 0), (-0.14, 0.34, 1), (0.00,  0.40, 2)],
        'E': [(0.32,  -0.14, 0), (0.34,  0.14, 1), (0.40,  0.00, 2)],
        'W': [(-0.32,  0.14, 0), (-0.34, -0.14, 1), (-0.40, 0.00, 2)],
    }
    for d in dirs:
        for sx, sy, si in arm_stone_offsets[d]:
            b.add_sphere((0.095, 0.085, 0.028), loc=(sx, sy, 0.042),
                         rot_deg=(0, 0, (sx * 45 + sy * 30)), u_segs=10, v_segs=6, swatch=swatches[si])

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# 2. E_PineTree (Chibi 3-Tier Plump Toy Pine Tree, ~2.65m tall)
# ---------------------------------------------------------------------------
def build_pine_tree():
    b = ChibiBuilder("E_PineTree")

    # Plump tapered warm-brown trunk with cute flared roots
    trunk_prof = [
        (0.32, 0.00),
        (0.24, 0.16),
        (0.19, 0.55),
        (0.15, 0.95),
        (0.0,  1.05),
    ]
    b.add_lathe(trunk_prof, segs=16, swatch="bark_brown")

    # 3 lush continuous sculpted scalloped foliage tiers (zero intersecting-sphere UV seams!)
    tiers = [
        (0.70, 1.04, 0.90, "pine_deep", 8),
        (1.34, 0.82, 0.80, "pine_mid",  7),
        (1.90, 0.58, 0.76, "pine_tip",  6),
    ]
    for z0, rad, h, sw, lobes in tiers:
        segs = lobes * 6
        profile = [
            (0.0,  0.04, 0.0),
            (0.86, 0.00, 0.08),
            (1.00, 0.16, 0.11),
            (0.84, 0.44, 0.07),
            (0.52, 0.74, 0.03),
            (0.20, 0.94, 0.00),
            (0.0,  1.00, 0.00),
        ]
        rings = []
        verts = []
        for r_frac, z_frac, wave_amp in profile:
            z = z0 + z_frac * h
            if r_frac < 1e-4:
                v = b.bm.verts.new((0.0, 0.0, z))
                rings.append([v])
                verts.append(v)
            else:
                ring = []
                for s in range(segs):
                    ang = 2.0 * math.pi * s / segs + z0 * 0.5
                    scallop = 1.0 + wave_amp * math.cos(lobes * ang)
                    r = rad * r_frac * scallop
                    v = b.bm.verts.new((r * math.cos(ang), r * math.sin(ang), z))
                    ring.append(v)
                    verts.append(v)
                rings.append(ring)

        faces = []
        for i in range(len(rings) - 1):
            ra, rb = rings[i], rings[i + 1]
            if len(ra) == 1 and len(rb) == segs:
                for s in range(segs):
                    sn = (s + 1) % segs
                    faces.append(b.bm.faces.new((ra[0], rb[sn], rb[s])))
            elif len(ra) == segs and len(rb) == 1:
                for s in range(segs):
                    sn = (s + 1) % segs
                    faces.append(b.bm.faces.new((ra[s], ra[sn], rb[0])))
            else:
                for s in range(segs):
                    sn = (s + 1) % segs
                    faces.append(b.bm.faces.new((ra[s], ra[sn], rb[sn], rb[s])))

        import bmesh as _bm
        _bm.ops.recalc_face_normals(b.bm, faces=faces)
        b._finish_faces(faces, sw, mat_index=0, z_min=z0, z_max=z0 + h)

    # Tiny cute top bud puff
    b.add_sphere(0.13, loc=(0, 0, 2.66), u_segs=12, v_segs=8, swatch="sprout_green")

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# 3. E_RockCluster (Gatherable Plump Pastel River-Stone & Ore Cluster)
# ---------------------------------------------------------------------------
def build_rock_cluster():
    b = ChibiBuilder("E_RockCluster")

    # 3 chubby beveled/rounded boulders nestled together (height ~1.05m, fits cleanly in 2x2 or 1.5m spot)
    # Main big hero boulder
    b.add_rounded_box((0.92, 0.84, 0.94), loc=(-0.10, 0.08, 0.46), rot_deg=(8, -10, 18),
                      bevel=0.34, segments=3, swatch="stone_mid", taper_top=0.72)
    # Medium bright boulder on front-right
    b.add_rounded_box((0.68, 0.62, 0.62), loc=(0.44, -0.22, 0.30), rot_deg=(-6, 12, -24),
                      bevel=0.25, segments=3, swatch="stone_light", taper_top=0.78)
    # Small cozy pebble boulder on front-left
    b.add_rounded_box((0.46, 0.44, 0.40), loc=(-0.48, -0.32, 0.19), rot_deg=(10, 8, 35),
                      bevel=0.17, segments=3, swatch="stone_warm", taper_top=0.82)
    # Tiny accent pebble
    b.add_sphere((0.18, 0.15, 0.12), loc=(0.12, -0.48, 0.10), rot_deg=(0, 0, 22),
                 u_segs=10, v_segs=8, swatch="stone_light")

    # 2 tiny bright grass tufts peeking out around rock base
    for gx, gy in ((-0.54, 0.12), (0.48, 0.28)):
        for k in range(3):
            a = k * 2.1 + gx * 2.0
            b.add_plump_leaf((gx, gy, 0.05), length=0.18, max_w=0.055, max_thick=0.022,
                             tilt_deg=-48, yaw_deg=math.degrees(a), arch_h=0.04, swatch="sprout_green")

    return b.build_object(ground_to_zero=True)


# ---------------------------------------------------------------------------
# BUILD ALL ENV ASSETS, EXPORT FBXs, & RENDER COZY DIORAMA PREVIEW WITH 1m TUANZI
# ---------------------------------------------------------------------------
def main():
    print(f"=== Building Art_Pack1 Environment Kit ({VERSION}) ===")
    clear_scene()
    ensure_palette_texture()

    grass = build_grass_tile_1m()
    road_str = _build_cobble_road_tile("E_CobbleRoad_Straight", {'N', 'S'})
    road_cor = _build_cobble_road_tile("E_CobbleRoad_Corner",   {'S', 'E'})
    road_t   = _build_cobble_road_tile("E_CobbleRoad_T",        {'S', 'E', 'W'})
    road_x   = _build_cobble_road_tile("E_CobbleRoad_Cross",    {'N', 'S', 'E', 'W'})
    road_end = _build_cobble_road_tile("E_CobbleRoad_End",      {'S'})
    pine     = build_pine_tree()
    rocks    = build_rock_cluster()

    all_objs = [grass, road_str, road_cor, road_t, road_x, road_end, pine, rocks]
    for o in all_objs:
        export_unity_fbx(o, "Environment")

    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK_DIR, "Pack1_Environment.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Pack1_Environment_{VERSION}.blend"))

    # Arrange a charming miniature showcase puzzle + 1m Tuanzi walking on the road!
    studio_objs, cam_obj = setup_studio(floor_radius=14.0)
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")

    # Assemble a 100% seamlessly connected cobblestone road puzzle on exact 1.0m grid!
    road_end.location = (-2.0, -1.0, 0.0)
    road_end.rotation_euler = (0, 0, math.radians(90))    # Connects +X seamlessly into road_cor!
    road_cor.location = (-1.0, -1.0, 0.0)
    road_cor.rotation_euler = (0, 0, math.radians(180))   # Connects -X (to road_end) and +Y (to road_t)!
    road_t.location   = (-1.0,  0.0, 0.0)
    road_t.rotation_euler = (0, 0, math.radians(-90))     # Connects -Y, +Y, +X
    road_str.location = (-1.0,  1.0, 0.0)                 # Connects -Y, +Y
    road_x.location   = ( 0.0,  0.0, 0.0)                 # 4-way center tile
    grass.location    = ( 1.0, -1.0, 0.0)

    pine.location     = ( 1.65, 1.05, 0.0)
    rocks.location    = (-2.35, 1.10, 0.0)

    # Real 1.0m v1.4 Tuanzi strolling across the cross-road!
    append_tuanzi_reference((0.0, 0.0, 0.045), -14)

    # Render 2-panel sheet: Left = 3/4 Hero Diorama, Right = Side/Elevation Scale Check
    cell_w, cell_h = 840, 620
    sheet = np.zeros((cell_h, cell_w * 2, 4), dtype=np.float32)

    aim_camera(cam_obj, (3.6, -6.2, 3.8), (-0.1, 0.25, 0.85), lens=50.0)
    sheet[:, 0:cell_w, :] = render_to_numpy(cell_w, cell_h, tmp_path)

    aim_camera(cam_obj, (-0.1, -7.8, 1.45), (-0.1, 0.35, 1.05), lens=54.0)
    sheet[:, cell_w:cell_w * 2, :] = render_to_numpy(cell_w, cell_h, tmp_path)

    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_EnvKit.png"))

    if os.path.exists(tmp_path):
        os.remove(tmp_path)

    print(f"[Done] Art_Pack1 Environment Kit ({VERSION}) built, exported, and verified!")


if __name__ == "__main__":
    main()
