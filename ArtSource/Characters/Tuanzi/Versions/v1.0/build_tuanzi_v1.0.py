"""
Build the complete 3D character asset for 长草颜团子 (Tuanzi) — Base Protagonist
for 《唐唐笨笨团团镇》 (Blender 5.3.0 -> Unity/Tuanjie URP pipeline).

Generates:
  - ArtSource/Characters/Tuanzi/Tuanzi_Base.blend
  - ArtSource/Characters/Tuanzi/Previews/Preview_Turnaround.png
  - ArtSource/Characters/Tuanzi/Previews/Preview_Expressions.png
  - ArtSource/Characters/Tuanzi/Previews/Preview_Animations.png
  - UnityExport/Characters/Tuanzi/Tuanzi_Base.fbx
  - UnityExport/Characters/Tuanzi/Textures/*.png

Run via:
  D:\blender\blender.exe --background --python build_tuanzi.py
"""
import os
import math
import shutil
import numpy as np
import bpy
import bmesh
from mathutils import Vector, Euler, Matrix

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "..", "..", ".."))
ART_DIR = os.path.join(PROJECT_ROOT, "ArtSource", "Characters", "Tuanzi")
TEX_DIR = os.path.join(ART_DIR, "Textures")
PREVIEW_DIR = os.path.join(ART_DIR, "Previews")
UNITY_DIR = os.path.join(PROJECT_ROOT, "UnityExport", "Characters", "Tuanzi")
UNITY_TEX_DIR = os.path.join(UNITY_DIR, "Textures")

for d in (ART_DIR, PREVIEW_DIR, UNITY_DIR, UNITY_TEX_DIR):
    os.makedirs(d, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def get_node_by_type(nt, node_type):
    for n in nt.nodes:
        if n.type == node_type:
            return n
    return None


def set_smooth_shading(obj):
    mesh = obj.data
    n = len(mesh.polygons)
    if n > 0:
        mesh.polygons.foreach_set("use_smooth", [True] * n)
    mesh.update()


# ---------------------------------------------------------------------------
# 1. BUILD BODY MESH (Authentic Pop-Mart / Blind-Box 2-Head Mochi Chibi)
# ---------------------------------------------------------------------------
def make_smooth_capsule_mesh(name, p0, p1, r0, r1, rings=10, segs=24):
    """Build a silky-smooth tapered rounded capsule between p0 (radius r0) and p1 (radius r1)."""
    p0 = Vector(p0)
    p1 = Vector(p1)
    axis = p1 - p0
    length = axis.length
    z_dir = axis.normalized()
    ref = Vector((0, 1, 0)) if abs(z_dir.y) < 0.9 else Vector((1, 0, 0))
    x_dir = ref.cross(z_dir).normalized()
    y_dir = z_dir.cross(x_dir).normalized()

    bm = bmesh.new()
    hemi_steps = 6
    all_rings = []

    # Bottom hemisphere around p0
    v_bot = bm.verts.new(p0 - z_dir * r0)
    for i in range(1, hemi_steps):
        ang = -math.pi * 0.5 + (math.pi * 0.5) * (i / hemi_steps)
        r = r0 * math.cos(ang)
        z = r0 * math.sin(ang)
        ring = []
        for s in range(segs):
            a = 2.0 * math.pi * s / segs
            pt = p0 + z_dir * z + (x_dir * math.cos(a) + y_dir * math.sin(a)) * r
            ring.append(bm.verts.new(pt))
        all_rings.append(ring)

    # Middle tapered shaft
    for i in range(rings + 1):
        t = i / rings
        c = p0.lerp(p1, t)
        r = r0 * (1.0 - t) + r1 * t
        # Tiny soft plush plumpness in middle
        r += 0.004 * math.sin(t * math.pi)
        ring = []
        for s in range(segs):
            a = 2.0 * math.pi * s / segs
            pt = c + (x_dir * math.cos(a) + y_dir * math.sin(a)) * r
            ring.append(bm.verts.new(pt))
        all_rings.append(ring)

    # Top hemisphere around p1
    for i in range(1, hemi_steps):
        ang = (math.pi * 0.5) * (i / hemi_steps)
        r = r1 * math.cos(ang)
        z = r1 * math.sin(ang)
        ring = []
        for s in range(segs):
            a = 2.0 * math.pi * s / segs
            pt = p1 + z_dir * z + (x_dir * math.cos(a) + y_dir * math.sin(a)) * r
            ring.append(bm.verts.new(pt))
        all_rings.append(ring)
    v_top = bm.verts.new(p1 + z_dir * r1)

    # Stitch bottom cap, rings, top cap
    r_first = all_rings[0]
    for s in range(segs):
        sn = (s + 1) % segs
        bm.faces.new((v_bot, r_first[sn], r_first[s]))
    for i in range(len(all_rings) - 1):
        ra, rb = all_rings[i], all_rings[i + 1]
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((ra[s], ra[sn], rb[sn], rb[s]))
    r_last = all_rings[-1]
    for s in range(segs):
        sn = (s + 1) % segs
        bm.faces.new((r_last[s], r_last[sn], v_top))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def build_tuanzi_body():
    """
    Build a silky-smooth, authentic blind-box 长草颜团子 2-head chibi body:
    - Plump rounded mochi/steamed-bun head (round dome, soft chubby cheeks, NOT pointy!)
    - Snug chubby pear-shaped torso (plump belly, full depth front-to-back, minimal neck!)
    - Smooth rounded stubby plush arms (tapered capsules in relaxed A-pose, zero lumps!)
    - Smooth stubby chubby legs & cute rounded paws resting cleanly on Z=0.0
    Voxel remesh + organic vinyl-clay smooth -> symmetrical QuadriFlow (~2,000 tris).
    """
    parts = []

    # 1. HEAD: Authentic plump rounded mochi / steamed-bun head (Z in [0.40, 0.96], center Z=0.68)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=32, radius=1.0, location=(0, 0, 0))
    head = bpy.context.active_object
    head.name = "_Part_Head"
    for v in head.data.vertices:
        x, y, z = v.co.x, v.co.y, v.co.z
        # Slightly wider across lower cheeks (soft mochi squash), round gentle dome on top!
        cheek_bulge = 1.0 + 0.085 * math.exp(-((z + 0.22) / 0.45) ** 2)
        # Gently flatten bottom chin slightly so head sits warmly on shoulders
        z_shaped = z * (0.94 if z < 0 else 1.02)
        # Soft round steamed-bun proportions: wider X, full round Y, plush Z
        vx = x * 0.335 * cheek_bulge
        vy = y * 0.295 * (1.0 + 0.04 * math.exp(-((z + 0.20) / 0.50) ** 2))
        vz = 0.680 + z_shaped * 0.280
        v.co = Vector((vx, vy, vz))
    head.data.update()
    parts.append(head)

    # 2. TORSO: Plump chubby pear-shaped bean torso overlapping snugly into chin (Z in [0.11, 0.45])
    bpy.ops.mesh.primitive_uv_sphere_add(segments=40, ring_count=28, radius=1.0, location=(0, 0, 0))
    torso = bpy.context.active_object
    torso.name = "_Part_Torso"
    for v in torso.data.vertices:
        x, y, z = v.co.x, v.co.y, v.co.z
        # Pear taper: plumper soft tummy below (z < 0), gently narrower shoulders above (z > 0)
        pear = 1.0 - 0.19 * z + 0.06 * math.exp(-((z + 0.35) / 0.45) ** 2)
        vx = x * 0.202 * pear
        vy = y * 0.186 * pear
        # Tiny cute soft tummy curve forward (-Y) at lower belly
        vy -= 0.015 * math.exp(-((z + 0.25) / 0.55) ** 2)
        vz = 0.285 + z * 0.185
        v.co = Vector((vx, vy, vz))
    torso.data.update()
    parts.append(torso)

    # 3. ARMS: Silky-smooth plump chibi stub arms (relaxed A-pose, short & adorable!)
    for sx, tag in ((+1.0, "L"), (-1.0, "R")):
        arm = make_smooth_capsule_mesh(
            f"_Part_Arm_{tag}",
            p0=(sx * 0.140, -0.005, 0.345),
            p1=(sx * 0.282, -0.022, 0.242),
            r0=0.066,
            r1=0.056,
            rings=10,
            segs=24,
        )
        parts.append(arm)

    # 4. LEGS & FEET: Plump stubby legs + cute slightly forward rounded paws
    for sx, tag in ((+1.0, "L"), (-1.0, "R")):
        leg = make_smooth_capsule_mesh(
            f"_Part_Leg_{tag}",
            p0=(sx * 0.095, 0.002, 0.175),
            p1=(sx * 0.100, -0.014, 0.058),
            r0=0.075,
            r1=0.064,
            rings=8,
            segs=24,
        )
        parts.append(leg)
        # Cute rounded paw tip slightly forward
        foot = make_smooth_capsule_mesh(
            f"_Part_Foot_{tag}",
            p0=(sx * 0.100, -0.005, 0.048),
            p1=(sx * 0.102, -0.045, 0.044),
            r0=0.056,
            r1=0.048,
            rings=6,
            segs=20,
        )
        parts.append(foot)

    # Join all smooth primitives into one unified object
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = head
    bpy.ops.object.join()
    body = bpy.context.active_object
    body.name = "Tuanzi_Body"
    body.data.name = "Tuanzi_Body_Mesh"

    # High-resolution voxel remesh to fuse all pieces cleanly -> smooth organic blends -> QuadriFlow!
    body.data.remesh_voxel_size = 0.0085
    bpy.ops.object.voxel_remesh()

    # Soft blind-box vinyl smoothing melts neck, shoulder & hip junctions organically!
    mod_sm = body.modifiers.new("Smooth", 'SMOOTH')
    mod_sm.factor = 0.50
    mod_sm.iterations = 10
    bpy.ops.object.modifier_apply(modifier=mod_sm.name)

    # Flatten sole slightly & normalize height so feet rest cleanly on Z=0.000 and crown = 0.960m
    min_z = min(v.co.z for v in body.data.vertices)
    for v in body.data.vertices:
        v.co.z -= min_z
        if v.co.z < 0.016:
            t = v.co.z / 0.016
            v.co.z = 0.016 * (t ** 1.55) * 0.55
    cur_h = max(v.co.z for v in body.data.vertices)
    sf = 0.96 / cur_h
    for v in body.data.vertices:
        v.co *= sf
    body.data.update()

    # Symmetrical all-quad game topology (~1,000 quads = ~2,000 tris)
    bpy.ops.object.quadriflow_remesh(use_mesh_symmetry=True, target_faces=1000)

    # Re-snap lowest sole vertex to Z=0.000
    min_z2 = min(v.co.z for v in body.data.vertices)
    for v in body.data.vertices:
        v.co.z -= min_z2
    body.data.update()

    create_body_uvs(body)
    set_smooth_shading(body)

    tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
    print(f"[Body] Built {body.name}: {len(body.data.polygons)} polys, {tris} tris, "
          f"height={max(v.co.z for v in body.data.vertices):.3f}m")
    return body


def create_body_uvs(body):
    """
    Assign clean non-overlapping Front/Back UVs where V strictly tracks height Z.
    Left UV half [0.02..0.48] = Front (y <= 0), Right UV half [0.52..0.98] = Back (y > 0).
    """
    mesh = body.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    uv_layer = mesh.uv_layers.active.data

    max_z = max(v.co.z for v in mesh.vertices)
    max_x = max(abs(v.co.x) for v in mesh.vertices) + 1e-5

    for poly in mesh.polygons:
        is_front = poly.center.y <= 0.0
        for loop_idx in poly.loop_indices:
            co = mesh.vertices[mesh.loops[loop_idx].vertex_index].co
            v_coord = np.clip(co.z / max_z, 0.02, 0.98)
            nx = np.clip(co.x / max_x, -1.0, 1.0)
            if is_front:
                u_coord = 0.25 + nx * 0.22
            else:
                u_coord = 0.75 - nx * 0.22
            uv_layer[loop_idx].uv = (float(u_coord), float(v_coord))


# ---------------------------------------------------------------------------
# 2. BUILD FACE DECAL PATCH (Large, Bold, Ultra-Readable Kaomoji Patch)
# ---------------------------------------------------------------------------
def build_face_decal(body):
    """
    Create a smooth curved quad grid tightly conforming to the front of Tuanzi's face,
    sized generously so kaomoji expressions read clearly even from zoomed-out game camera!
    """
    bm = bmesh.new()
    nx, nz = 12, 10
    # Generous cute face coverage across the plump round cheeks!
    half_ang_x = 0.78   # ~45 deg left/right wrap
    half_h = 0.230
    center_z = 0.652
    head_center = Vector((0.0, 0.0, center_z))

    verts_grid = []
    for iz in range(nz + 1):
        row = []
        tz = iz / nz  # 0 bottom -> 1 top
        z = center_z + (tz - 0.5) * 2.0 * half_h
        for ix in range(nx + 1):
            tx = ix / nx  # 0 viewer-left (-X) -> 1 viewer-right (+X)
            ang = (tx - 0.5) * 2.0 * half_ang_x
            x = math.sin(ang) * 0.45
            y = -math.cos(ang) * 0.45
            v = bm.verts.new((x, y, z))
            row.append(v)
        verts_grid.append(row)

    bm.verts.ensure_lookup_table()
    uv_lay = bm.loops.layers.uv.new("UVMap")

    # Map cleanly to tile (col=0, row=0) -> U in [0.0, 0.25], V in [0.5, 1.0]
    for iz in range(nz):
        for ix in range(nx):
            v00 = verts_grid[iz][ix]
            v10 = verts_grid[iz][ix + 1]
            v11 = verts_grid[iz + 1][ix + 1]
            v01 = verts_grid[iz + 1][ix]
            f = bm.faces.new((v00, v10, v11, v01))
            u0, u1 = (ix / nx) * 0.25, ((ix + 1) / nx) * 0.25
            v0, v1 = 0.5 + (iz / nz) * 0.5, 0.5 + ((iz + 1) / nz) * 0.5
            for loop, uv in zip(f.loops, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]):
                loop[uv_lay].uv = uv

    mesh = bpy.data.meshes.new("Tuanzi_FaceDecal_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    decal = bpy.data.objects.new("Tuanzi_FaceDecal", mesh)
    bpy.context.scene.collection.objects.link(decal)

    depsgraph = bpy.context.evaluated_depsgraph_get()
    body_eval = body.evaluated_get(depsgraph)

    for v in decal.data.vertices:
        # Project radially inward toward the vertical head axis at each vertex's Z
        axis_pt = Vector((0.0, 0.02, v.co.z * 0.55 + center_z * 0.45))
        dir_in = (axis_pt - v.co).normalized()
        origin = axis_pt - dir_in * 0.85
        hit, loc, norm, _ = body_eval.ray_cast(origin, dir_in)
        if hit:
            v.co = loc + norm.normalized() * 0.0040
        else:
            ok, loc2, norm2, _ = body_eval.closest_point_on_mesh(v.co)
            if ok:
                v.co = loc2 + norm2.normalized() * 0.0040

    decal.data.update()
    bpy.ops.object.select_all(action='DESELECT')
    decal.select_set(True)
    bpy.context.view_layer.objects.active = decal
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode='OBJECT')

    avg_ny = sum(p.normal.y for p in decal.data.polygons) / len(decal.data.polygons)
    if avg_ny > 0:
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.mesh.flip_normals()
        bpy.ops.object.mode_set(mode='OBJECT')

    set_smooth_shading(decal)
    tris = sum(len(p.vertices) - 2 for p in decal.data.polygons)
    print(f"[FaceDecal] Built {decal.name}: {len(decal.data.polygons)} polys, {tris} tris")
    return decal


# ---------------------------------------------------------------------------
# 3. BUILD MODULAR HEAD SPROUT (Perky Tender Stem + 2 Juicy Plump Leaves)
# ---------------------------------------------------------------------------
def build_sprout():
    bm = bmesh.new()
    uv_lay = bm.loops.layers.uv.new("UVMap")

    # Perky curved tender stem tucked into crown Z=0.942..1.072
    stem_steps = 8
    stem_sides = 10
    stem_rings = []
    for i in range(stem_steps + 1):
        t = i / stem_steps
        z = 0.942 + t * 0.130
        x = 0.010 * math.sin(t * math.pi * 0.85)
        y = -0.006 * math.sin(t * math.pi)
        r = 0.021 * (1.0 - 0.24 * t) + 0.004 * (t ** 3)
        ring = []
        for s in range(stem_sides):
            ang = 2.0 * math.pi * s / stem_sides
            ring.append(bm.verts.new((x + r * math.cos(ang), y + r * math.sin(ang), z)))
        stem_rings.append((t, ring))

    for i in range(stem_steps):
        t0, r0 = stem_rings[i]
        t1, r1 = stem_rings[i + 1]
        for s in range(stem_sides):
            sn = (s + 1) % stem_sides
            f = bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
            u0, u1 = s / stem_sides, (s + 1) / stem_sides
            v0, v1 = t0 * 0.35, t1 * 0.35
            for loop, uv in zip(f.loops, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]):
                loop[uv_lay].uv = uv

    bm.faces.new(list(reversed(stem_rings[0][1])))
    bm.faces.new(stem_rings[-1][1])

    def add_leaf(side_sign, length, max_w, max_thick, tilt_deg, yaw_deg, arch_h):
        origin = Vector((0.006, -0.002, 1.068))
        rot = Euler((math.radians(yaw_deg), math.radians(side_sign * tilt_deg), math.radians(side_sign * -10.0)), 'XYZ').to_matrix()

        u_steps = 9
        c_sides = 8
        rings = []
        v_base = bm.verts.new(origin)
        for i in range(1, u_steps):
            t = i / u_steps
            w = max_w * (math.sin(t * math.pi) ** 0.68) * (1.0 - 0.16 * (1.0 - t))
            th = max_thick * (math.sin(t * math.pi) ** 0.82)
            lx = side_sign * t * length
            lz = arch_h * math.sin(t * math.pi * 0.88) - 0.020 * (t ** 2.3)
            ring = []
            for s in range(c_sides):
                ang = 2.0 * math.pi * s / c_sides
                py = w * math.cos(ang)
                pz = th * math.sin(ang) + 0.009 * (w * math.cos(ang) / (max_w + 1e-5)) ** 2 * math.sin(t * math.pi)
                world_p = origin + (rot @ Vector((lx, py, lz + pz)))
                ring.append(bm.verts.new(world_p))
            rings.append((t, ring))

        tip_local = Vector((side_sign * length, 0.0, arch_h * math.sin(math.pi * 0.88) - 0.020))
        v_tip = bm.verts.new(origin + (rot @ tip_local))

        t_first, r_first = rings[0]
        for s in range(c_sides):
            sn = (s + 1) % c_sides
            verts_tri = (v_base, r_first[s], r_first[sn]) if side_sign > 0 else (v_base, r_first[sn], r_first[s])
            f = bm.faces.new(verts_tri)
            for loop in f.loops:
                loop[uv_lay].uv = (0.5, 0.35)

        for i in range(len(rings) - 1):
            t0, r0 = rings[i]
            t1, r1 = rings[i + 1]
            v0_uv, v1_uv = 0.35 + t0 * 0.63, 0.35 + t1 * 0.63
            for s in range(c_sides):
                sn = (s + 1) % c_sides
                u0 = 0.5 + 0.45 * math.cos(2.0 * math.pi * s / c_sides)
                u1 = 0.5 + 0.45 * math.cos(2.0 * math.pi * sn / c_sides)
                if side_sign > 0:
                    f = bm.faces.new((r0[s], r1[s], r1[sn], r0[sn]))
                    uvs = [(u0, v0_uv), (u0, v1_uv), (u1, v1_uv), (u1, v0_uv)]
                else:
                    f = bm.faces.new((r0[sn], r1[sn], r1[s], r0[s]))
                    uvs = [(u1, v0_uv), (u1, v1_uv), (u0, v1_uv), (u0, v0_uv)]
                for loop, uv in zip(f.loops, uvs):
                    loop[uv_lay].uv = uv

        t_last, r_last = rings[-1]
        for s in range(c_sides):
            sn = (s + 1) % c_sides
            verts_tri = (r_last[s], v_tip, r_last[sn]) if side_sign > 0 else (r_last[sn], v_tip, r_last[s])
            f = bm.faces.new(verts_tri)
            for loop in f.loops:
                loop[uv_lay].uv = (0.5, 0.98)

    # Full, juicy iconic 2-leaf的长草颜团子 sprout!
    add_leaf(side_sign=+1.0, length=0.185, max_w=0.064, max_thick=0.019, tilt_deg=-22.0, yaw_deg=6.0, arch_h=0.052)
    add_leaf(side_sign=-1.0, length=0.155, max_w=0.056, max_thick=0.017, tilt_deg=-34.0, yaw_deg=-5.0, arch_h=0.048)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("Tuanzi_Sprout_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    sprout = bpy.data.objects.new("Tuanzi_Sprout", mesh)
    bpy.context.scene.collection.objects.link(sprout)
    set_smooth_shading(sprout)

    tris = sum(len(p.vertices) - 2 for p in sprout.data.polygons)
    print(f"[Sprout] Built {sprout.name}: {len(sprout.data.polygons)} polys, {tris} tris")
    return sprout


# ---------------------------------------------------------------------------
# 4. BLENDSHAPES (Squash, Stretch, CheekPuff synchronized on Body & FaceDecal)
# ---------------------------------------------------------------------------
def add_blendshapes(body, decal):
    def deform_squash(co):
        z_new = co.z * 0.78
        bulge = 1.15 + 0.06 * math.sin(min(co.z / 0.96, 1.0) * math.pi)
        return Vector((co.x * bulge, co.y * bulge, z_new))

    def deform_stretch(co):
        z_new = co.z * 1.18
        narrow = 0.89
        return Vector((co.x * narrow, co.y * narrow, z_new))

    def deform_cheek_puff(co):
        out = co.copy()
        for sx in (-1.0, 1.0):
            center = Vector((sx * 0.22, -0.19, 0.610))
            d = (co - center).length
            w = math.exp(-(d / 0.155) ** 2)
            push_dir = Vector((sx * 0.85, -0.50, -0.06)).normalized()
            out += push_dir * (0.045 * w)
        return out

    keys = [("Squash", deform_squash), ("Stretch", deform_stretch), ("CheekPuff", deform_cheek_puff)]
    for obj in (body, decal):
        obj.shape_key_add(name="Basis", from_mix=False)
        basis = obj.data.shape_keys.key_blocks["Basis"]
        for kname, fn in keys:
            sk = obj.shape_key_add(name=kname, from_mix=False)
            sk.value = 0.0
            for i, v in enumerate(basis.data):
                sk.data[i].co = fn(v.co)
    print("[BlendShapes] Added Squash, Stretch, CheekPuff to Body and FaceDecal")


# ---------------------------------------------------------------------------
# 5. ARMATURE (Generic Q-Chibi Rig + Sprout Physics Chain + 6 Attachment Sockets)
# ---------------------------------------------------------------------------
def build_armature():
    arm_data = bpy.data.armatures.new("Tuanzi_Armature")
    arm_obj = bpy.data.objects.new("Tuanzi_Rig", arm_data)
    bpy.context.scene.collection.objects.link(arm_obj)
    arm_obj.show_in_front = True

    bpy.ops.object.select_all(action='DESELECT')
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode='EDIT')

    eb = arm_data.edit_bones

    def make_bone(name, head, tail, parent=None, connected=False, deform=True):
        b = eb.new(name)
        b.head = Vector(head)
        b.tail = Vector(tail)
        b.roll = 0.0
        b.use_deform = deform
        if parent is not None:
            b.parent = eb[parent]
            b.use_connect = connected
        return b

    make_bone("Root", (0, 0, 0.0), (0, 0, 0.12), None, False, deform=False)
    make_bone("Pelvis", (0, 0, 0.19), (0, 0, 0.29), "Root", False)
    make_bone("Spine", (0, 0, 0.29), (0, 0, 0.42), "Pelvis", True)
    make_bone("Head", (0, 0, 0.42), (0, 0, 0.945), "Spine", True)

    make_bone("Sprout_Base", (0.0, 0.0, 0.945), (0.008, -0.004, 1.008), "Head", False)
    make_bone("Sprout_Tip", (0.008, -0.004, 1.008), (0.006, -0.002, 1.070), "Sprout_Base", True)
    make_bone("Leaf_R", (0.006, -0.002, 1.070), (0.165, -0.018, 1.155), "Sprout_Tip", False)
    make_bone("Leaf_L", (0.006, -0.002, 1.070), (-0.130, -0.012, 1.168), "Sprout_Tip", False)

    # Character Left = +X (viewer's right), Character Right = -X (viewer's left)
    make_bone("Arm_Upper.L", (0.145, -0.005, 0.345), (0.220, -0.014, 0.290), "Spine", False)
    make_bone("Arm_Lower.L", (0.220, -0.014, 0.290), (0.300, -0.024, 0.232), "Arm_Upper.L", True)

    make_bone("Arm_Upper.R", (-0.145, -0.005, 0.345), (-0.220, -0.014, 0.290), "Spine", False)
    make_bone("Arm_Lower.R", (-0.220, -0.014, 0.290), (-0.300, -0.024, 0.232), "Arm_Upper.R", True)

    make_bone("Leg_Upper.L", (0.095, 0.002, 0.175), (0.100, -0.008, 0.092), "Pelvis", False)
    make_bone("Leg_Lower.L", (0.100, -0.008, 0.092), (0.102, -0.038, 0.020), "Leg_Upper.L", True)

    make_bone("Leg_Upper.R", (-0.095, 0.002, 0.175), (-0.100, -0.008, 0.092), "Pelvis", False)
    make_bone("Leg_Lower.R", (-0.100, -0.008, 0.092), (-0.102, -0.038, 0.020), "Leg_Upper.R", True)

    # 6 Modular Attachment Socket bones (ready for hats, tools, backpacks, player grab hand!)
    make_bone("Socket_Head", (0.0, 0.0, 0.960), (0.0, 0.0, 1.030), "Head", False, deform=False)
    make_bone("Socket_Sprout", (0.0, 0.0, 0.945), (0.0, 0.0, 1.005), "Head", False, deform=False)
    make_bone("Socket_Grab", (0.0, 0.04, 0.930), (0.0, 0.04, 1.000), "Head", False, deform=False)
    make_bone("Socket_Back", (0.0, 0.185, 0.285), (0.0, 0.265, 0.285), "Spine", False, deform=False)
    make_bone("Socket_Hand_L", (0.295, -0.024, 0.238), (0.355, -0.024, 0.238), "Arm_Lower.L", False, deform=False)
    make_bone("Socket_Hand_R", (-0.295, -0.024, 0.238), (-0.355, -0.024, 0.238), "Arm_Lower.R", False, deform=False)

    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in arm_obj.pose.bones:
        pb.rotation_mode = 'XYZ'

    print(f"[Rig] Built {arm_obj.name} with {len(arm_data.bones)} bones (incl. 6 attachment sockets)")
    return arm_obj


# ---------------------------------------------------------------------------
# 6. CLEAN ANALYTIC SKIN WEIGHTING
# ---------------------------------------------------------------------------
def dist_point_to_segment(p: Vector, a: Vector, b: Vector) -> float:
    ab = b - a
    denom = ab.dot(ab)
    if denom < 1e-10:
        return (p - a).length
    t = max(0.0, min(1.0, (p - a).dot(ab) / denom))
    return (p - (a + ab * t)).length


def bind_and_weight_meshes(arm_obj, body, decal, sprout):
    bone_segs = {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in arm_obj.data.bones}

    def attach(obj):
        obj.parent = arm_obj
        mod = obj.modifiers.new("Armature", 'ARMATURE')
        mod.object = arm_obj
        for b in arm_obj.data.bones:
            if b.use_deform:
                obj.vertex_groups.new(name=b.name)

    for obj in (body, decal, sprout):
        attach(obj)

    decal.vertex_groups["Head"].add([v.index for v in decal.data.vertices], 1.0, 'REPLACE')

    def add_w(obj, v_idx, weights_dict):
        total = sum(weights_dict.values())
        if total < 1e-8:
            obj.vertex_groups["Spine"].add([v_idx], 1.0, 'REPLACE')
            return
        top4 = sorted(weights_dict.items(), key=lambda kv: kv[1], reverse=True)[:4]
        s = sum(w for _, w in top4)
        for bname, w in top4:
            if w / s > 0.005:
                obj.vertex_groups[bname].add([v_idx], w / s, 'REPLACE')

    for v in body.data.vertices:
        p = v.co
        w = {}
        head_t = np.clip((p.z - 0.39) / 0.065, 0.0, 1.0)
        head_m = head_t * head_t * (3.0 - 2.0 * head_t)

        arm_z_m = np.clip((p.z - 0.17) / 0.055, 0.0, 1.0) * np.clip((0.425 - p.z) / 0.045, 0.0, 1.0)
        arm_x_t = np.clip((abs(p.x) - 0.155) / 0.060, 0.0, 1.0)
        arm_m = arm_z_m * (arm_x_t * arm_x_t * (3.0 - 2.0 * arm_x_t))

        leg_t = np.clip((0.195 - p.z) / 0.060, 0.0, 1.0)
        leg_m = leg_t * leg_t * (3.0 - 2.0 * leg_t)

        if head_m > 0.001:
            w["Head"] = head_m * 4.5

        if arm_m > 0.001:
            side = "L" if p.x >= 0.0 else "R"
            d_up = dist_point_to_segment(p, *bone_segs[f"Arm_Upper.{side}"])
            d_lo = dist_point_to_segment(p, *bone_segs[f"Arm_Lower.{side}"])
            wu = math.exp(-(d_up / 0.065) ** 2)
            wl = math.exp(-(d_lo / 0.065) ** 2)
            s_arm = wu + wl + 1e-8
            w[f"Arm_Upper.{side}"] = arm_m * 3.8 * (wu / s_arm)
            w[f"Arm_Lower.{side}"] = arm_m * 3.8 * (wl / s_arm)

        if leg_m > 0.001:
            side = "L" if p.x >= 0.0 else "R"
            x_iso = np.clip(abs(p.x) / 0.042, 0.0, 1.0)
            d_up = dist_point_to_segment(p, *bone_segs[f"Leg_Upper.{side}"])
            d_lo = dist_point_to_segment(p, *bone_segs[f"Leg_Lower.{side}"])
            wu = math.exp(-(d_up / 0.068) ** 2)
            wl = math.exp(-(d_lo / 0.065) ** 2)
            s_leg = wu + wl + 1e-8
            w[f"Leg_Upper.{side}"] = leg_m * x_iso * 3.8 * (wu / s_leg)
            w[f"Leg_Lower.{side}"] = leg_m * x_iso * 3.8 * (wl / s_leg)

        torso_m = max(0.0, 1.0 - max(head_m, arm_m, leg_m * 0.85))
        if torso_m > 0.001 or not w:
            sp_t = np.clip((p.z - 0.21) / 0.14, 0.0, 1.0)
            w["Spine"] = w.get("Spine", 0.0) + torso_m * (0.25 + 0.75 * sp_t) * 2.5
            w["Pelvis"] = w.get("Pelvis", 0.0) + torso_m * (1.0 - 0.75 * sp_t) * 2.5

        add_w(body, v.index, w)

    for v in sprout.data.vertices:
        p = v.co
        w = {}
        if p.z < 1.062:
            t = np.clip((p.z - 0.945) / 0.117, 0.0, 1.0)
            w["Head"] = max(0.0, 1.0 - t * 3.5)
            w["Sprout_Base"] = math.exp(-((t - 0.38) / 0.34) ** 2)
            w["Sprout_Tip"] = math.exp(-((t - 0.95) / 0.35) ** 2)
        else:
            dx = p.x - 0.006
            dist_from_fork = (p - Vector((0.006, -0.002, 1.068))).length
            leaf_t = np.clip(dist_from_fork / 0.055, 0.0, 1.0)
            leaf_bone = "Leaf_R" if dx >= 0.0 else "Leaf_L"
            w["Sprout_Tip"] = (1.0 - leaf_t) * 0.85 + 0.08
            w[leaf_bone] = leaf_t * 1.4
        add_w(sprout, v.index, w)

    print("[Skinning] Assigned clean normalized weights to Body, FaceDecal, and Sprout")


# ---------------------------------------------------------------------------
# 7. MATERIALS
# ---------------------------------------------------------------------------
def setup_materials(body, decal, sprout):
    def load_tex(filename, colorspace='sRGB'):
        path = os.path.join(TEX_DIR, filename)
        img = bpy.data.images.load(path, check_existing=True)
        img.colorspace_settings.name = colorspace
        return img

    mat_body = bpy.data.materials.new("M_Tuanzi_Body")
    nt = mat_body.node_tree
    bsdf = get_node_by_type(nt, 'BSDF_PRINCIPLED')
    tex_node = nt.nodes.new('ShaderNodeTexImage')
    tex_node.image = load_tex("T_Tuanzi_Body_Albedo.png")
    nt.links.new(tex_node.outputs['Color'], bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = 0.65
    if 'Specular IOR Level' in bsdf.inputs:
        bsdf.inputs['Specular IOR Level'].default_value = 0.22
    if 'Subsurface Weight' in bsdf.inputs:
        bsdf.inputs['Subsurface Weight'].default_value = 0.08
    if 'Subsurface Scale' in bsdf.inputs:
        bsdf.inputs['Subsurface Scale'].default_value = 0.015
    body.data.materials.append(mat_body)

    mat_face = bpy.data.materials.new("M_Tuanzi_Face")
    nt = mat_face.node_tree
    bsdf = get_node_by_type(nt, 'BSDF_PRINCIPLED')
    tex_coord = nt.nodes.new('ShaderNodeTexCoord')
    mapping = nt.nodes.new('ShaderNodeMapping')
    mapping.name = "Expression_UV_Offset"
    tex_face = nt.nodes.new('ShaderNodeTexImage')
    tex_face.image = load_tex("T_Tuanzi_FaceAtlas.png")
    tex_face.extension = 'CLIP'
    nt.links.new(tex_coord.outputs['UV'], mapping.inputs['Vector'])
    nt.links.new(mapping.outputs['Vector'], tex_face.inputs['Vector'])
    nt.links.new(tex_face.outputs['Color'], bsdf.inputs['Base Color'])
    nt.links.new(tex_face.outputs['Alpha'], bsdf.inputs['Alpha'])
    bsdf.inputs['Roughness'].default_value = 0.60
    if 'Specular IOR Level' in bsdf.inputs:
        bsdf.inputs['Specular IOR Level'].default_value = 0.05
    if hasattr(mat_face, 'surface_render_method'):
        mat_face.surface_render_method = 'BLENDED'
    decal.data.materials.append(mat_face)

    mat_sprout = bpy.data.materials.new("M_Tuanzi_Sprout")
    nt = mat_sprout.node_tree
    bsdf = get_node_by_type(nt, 'BSDF_PRINCIPLED')
    tex_sp = nt.nodes.new('ShaderNodeTexImage')
    tex_sp.image = load_tex("T_Tuanzi_Sprout_Albedo.png")
    nt.links.new(tex_sp.outputs['Color'], bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = 0.48
    if 'Specular IOR Level' in bsdf.inputs:
        bsdf.inputs['Specular IOR Level'].default_value = 0.28
    if 'Subsurface Weight' in bsdf.inputs:
        bsdf.inputs['Subsurface Weight'].default_value = 0.14
    if 'Subsurface Scale' in bsdf.inputs:
        bsdf.inputs['Subsurface Scale'].default_value = 0.012
    sprout.data.materials.append(mat_sprout)

    return mat_body, mat_face, mat_sprout


# ---------------------------------------------------------------------------
# 8. 6 CORE GAMEPLAY ANIMATIONS (Character-Space Rotation Helper = 100% Exact!)
# ---------------------------------------------------------------------------
def build_animations(arm_obj):
    """
    Uses character-world-space rotation helper:
      rx > 0 = pitch forward/nod down toward -Y (front)
      ry > 0 = tilt to character's left (+X) / viewer's right
      rz > 0 = yaw turn counter-clockwise around +Z (up)
    Converted accurately into each bone's local basis so every pose is 100% predictable!
    """
    bpy.context.scene.render.fps = 30
    arm_obj.animation_data_create()
    pbs = arm_obj.pose.bones

    # Precompute each bone's rest 3x3 rotation matrix in armature space
    rest_rot = {b.name: b.matrix_local.to_3x3() for b in arm_obj.data.bones}

    def world_to_bone_euler(bname, rx_deg, ry_deg, rz_deg):
        """Convert intuitive character-space Euler (pitch_fwd, roll_side, yaw_up) to bone-local Euler."""
        # Note: in Blender, facing -Y with +Z up and +X left:
        # Right-hand rule around +X: +rx tips +Z toward -Y (FORWARD pitch!).
        # Right-hand rule around +Y: +ry tips +Z toward +X (TILT to +X / character left!).
        # Right-hand rule around +Z: +rz turns -Y toward +X (YAW!).
        R_world = Euler((math.radians(rx_deg), math.radians(ry_deg), math.radians(rz_deg)), 'XYZ').to_matrix()
        B = rest_rot[bname]
        R_local = B.transposed() @ R_world @ B
        return R_local.to_euler('XYZ')

    def world_to_bone_loc(bname, dx, dy, dz):
        B = rest_rot[bname]
        return B.transposed() @ Vector((dx, dy, dz))

    def reset_pose():
        for pb in pbs:
            pb.location = (0.0, 0.0, 0.0)
            pb.rotation_euler = (0.0, 0.0, 0.0)
            pb.scale = (1.0, 1.0, 1.0)

    def key_bone(bname, frame, wloc=None, wrot_deg=None, scale=None):
        pb = pbs[bname]
        if wloc is not None:
            pb.location = world_to_bone_loc(bname, *wloc)
            pb.keyframe_insert(data_path="location", frame=frame)
        if wrot_deg is not None:
            pb.rotation_euler = world_to_bone_euler(bname, *wrot_deg)
            pb.keyframe_insert(data_path="rotation_euler", frame=frame)
        if scale is not None:
            pb.scale = scale
            pb.keyframe_insert(data_path="scale", frame=frame)

    def create_clip(name, frame_end, key_fn):
        act = bpy.data.actions.new(name=name)
        act.use_fake_user = True
        arm_obj.animation_data.action = act
        reset_pose()
        key_fn()
        track = arm_obj.animation_data.nla_tracks.new()
        track.name = name
        strip = track.strips.new(name, 1, act)
        strip.action_frame_start = 1
        strip.action_frame_end = frame_end
        track.mute = True
        print(f"[Anim] Created clip '{name}' (1..{frame_end} @ 30fps)")
        return act

    # 1. Idle (1..40, seamless loop): soft breathing bob, gentle head tilt & sprout sway
    def anim_idle():
        for f in (1, 11, 21, 31, 40):
            phase = (f - 1) / 39.0 * 2.0 * math.pi
            s = math.sin(phase)
            c = math.cos(phase)
            dip = (1.0 - c) * 0.5
            key_bone("Pelvis", f, wloc=(0, 0, -0.012 * dip), wrot_deg=(2.0 * s, 2.0 * s, 0),
                     scale=(1.0 + 0.025 * dip, 1.0 + 0.025 * dip, 1.0 - 0.03 * dip))
            key_bone("Spine", f, wrot_deg=(1.5 * s, 0, 0))
            key_bone("Head", f, wrot_deg=(-1.5 * s, 4.5 * s, 3.0 * c))
            # Gentle arm rest sway (for Left +X arm, -ry raises arm up, +ry drops arm down!)
            key_bone("Arm_Upper.L", f, wrot_deg=(4.0 * s, 10.0 - 5.0 * dip, 0))
            key_bone("Arm_Upper.R", f, wrot_deg=(-4.0 * s, -10.0 + 5.0 * dip, 0))
            key_bone("Sprout_Base", f, wrot_deg=(5.0 * math.sin(phase - 0.5), 6.0 * math.cos(phase - 0.4), 0))
            key_bone("Leaf_L", f, wrot_deg=(0, 6.0 * math.sin(phase - 0.8), 0))
            key_bone("Leaf_R", f, wrot_deg=(0, -6.0 * math.sin(phase - 0.8), 0))

    # 2. Run (1..24, seamless loop): adorable energetic chibi waddle-run!
    def anim_run():
        for f in (1, 4, 7, 10, 13, 16, 19, 22, 24):
            t = (f - 1) / 23.0 * 2.0 * math.pi
            s = math.sin(t)
            c = math.cos(t)
            hop = abs(s) * 0.045
            key_bone("Pelvis", f, wloc=(0.014 * s, 0, hop - 0.010), wrot_deg=(10.0, 6.0 * s, -7.0 * s))
            key_bone("Spine", f, wrot_deg=(6.0, 0, 5.0 * s))
            key_bone("Head", f, wrot_deg=(-8.0, -5.0 * s, 3.0 * s))
            # Legs swing cleanly forward (-rx) and backward (+rx)!
            key_bone("Leg_Upper.L", f, wrot_deg=(-44.0 * s, 0, 0))
            key_bone("Leg_Lower.L", f, wrot_deg=(max(0.0, 32.0 * c), 0, 0))
            key_bone("Leg_Upper.R", f, wrot_deg=(44.0 * s, 0, 0))
            key_bone("Leg_Lower.R", f, wrot_deg=(max(0.0, -32.0 * c), 0, 0))
            # Opposite arms pump cheerfully forward/back (around Z = yaw!)
            key_bone("Arm_Upper.L", f, wrot_deg=(-8.0, -12.0, -38.0 * s))
            key_bone("Arm_Upper.R", f, wrot_deg=(-8.0, 12.0, -38.0 * s))
            key_bone("Sprout_Base", f, wrot_deg=(-14.0 + 10.0 * math.cos(2 * t - 0.5), 10.0 * s, 0))
            key_bone("Leaf_L", f, wrot_deg=(-8.0, 14.0 * math.sin(2 * t - 0.8), 0))
            key_bone("Leaf_R", f, wrot_deg=(-8.0, -14.0 * math.sin(2 * t - 0.8), 0))

    # 3. Grabbed_Struggle (1..24, seamless loop): arms thrown UP in panic, legs kicking in midair!
    def anim_grabbed():
        for f in (1, 4, 7, 10, 13, 16, 19, 22, 24):
            t = (f - 1) / 23.0 * 2.0 * math.pi
            s = math.sin(t)
            s2 = math.sin(2.0 * t)
            c2 = math.cos(2.0 * t)
            key_bone("Pelvis", f, wloc=(0.016 * s, 0, 0.03 + 0.01 * c2), wrot_deg=(-5.0, 11.0 * s, 8.0 * s))
            key_bone("Spine", f, wrot_deg=(4.0 * s2, -6.0 * s, -6.0 * s))
            key_bone("Head", f, wrot_deg=(-6.0 + 4.0 * s2, 5.0 * s, 0))
            # Throw arms UP above head/shoulders (-ry raises +X Left arm, +ry raises -X Right arm!)
            key_bone("Arm_Upper.L", f, wrot_deg=(-12.0 * s2, -68.0 - 18.0 * c2, 18.0 * s2))
            key_bone("Arm_Lower.L", f, wrot_deg=(0, -15.0 * c2, 12.0))
            key_bone("Arm_Upper.R", f, wrot_deg=(12.0 * s2, 68.0 + 18.0 * c2, 18.0 * s2))
            key_bone("Arm_Lower.R", f, wrot_deg=(0, 15.0 * c2, -12.0))
            # Little legs kicking rapidly forward/backward & splayed!
            key_bone("Leg_Upper.L", f, wrot_deg=(-22.0 + 42.0 * s2, -14.0, 0))
            key_bone("Leg_Lower.L", f, wrot_deg=(24.0 + 20.0 * c2, 0, 0))
            key_bone("Leg_Upper.R", f, wrot_deg=(-22.0 - 42.0 * s2, 14.0, 0))
            key_bone("Leg_Lower.R", f, wrot_deg=(24.0 - 20.0 * c2, 0, 0))
            key_bone("Sprout_Base", f, wrot_deg=(10.0 * c2, 16.0 * s2, 0))
            key_bone("Leaf_L", f, wrot_deg=(0, 20.0 * s2, 0))
            key_bone("Leaf_R", f, wrot_deg=(0, -20.0 * s2, 0))

    # 4. Work (1..30, seamless loop): cute enthusiastic hammering / crafting in front!
    def anim_work():
        # (frame, dz, pelv_rx, spine_rx, head_rx, arm_raise_deg, arm_fwd_yaw, sprout_rx)
        poses = [
            (1,   0.000,   2,   3,  -2,  -15,  32,   4),
            (10,  0.020,  -8, -10,  -6,  -72,  42, -22),  # Raise both arms high to wind up!
            (16, -0.028,  14,  14,  -6,   10,  58,  28),  # Cute energetic smash downward in front!
            (21, -0.008,   6,   6,  -2,   -4,  45,  12),
            (30,  0.000,   2,   3,  -2,  -15,  32,   4),
        ]
        for f, dz, prx, srx, hrx, arm_raise, arm_fwd, sprx in poses:
            sq = 1.0 - 0.08 * max(0.0, -dz / 0.028)
            st = 1.0 / math.sqrt(sq)
            key_bone("Pelvis", f, wloc=(0, 0, dz), wrot_deg=(prx, 0, 0), scale=(st, st, sq))
            key_bone("Spine", f, wrot_deg=(srx, 0, 0))
            key_bone("Head", f, wrot_deg=(hrx, 0, 0))
            # Both arms swing forward (+arm_fwd for L? Wait: +Z yaw moves +X toward +Y(back), -Z yaw moves +X toward -Y(front)!)
            # So for Left (+X) arm to reach forward (-Y): rz = -arm_fwd; for Right (-X) arm to reach forward (-Y): rz = +arm_fwd!
            key_bone("Arm_Upper.L", f, wrot_deg=(0, arm_raise, -arm_fwd))
            key_bone("Arm_Lower.L", f, wrot_deg=(0, -8, -16))
            key_bone("Arm_Upper.R", f, wrot_deg=(0, -arm_raise, arm_fwd))
            key_bone("Arm_Lower.R", f, wrot_deg=(0, 8, 16))
            key_bone("Leg_Upper.L", f, wrot_deg=(-prx * 0.6, -6, 0))
            key_bone("Leg_Upper.R", f, wrot_deg=(-prx * 0.6, 6, 0))
            key_bone("Sprout_Base", f, wrot_deg=(sprx, 0, 0))
            key_bone("Leaf_L", f, wrot_deg=(sprx * 0.4, 8, 0))
            key_bone("Leaf_R", f, wrot_deg=(sprx * 0.4, -8, 0))

    # 5. Slack_Sleep (1..60, seamless loop): adorable sitting nap on the ground, face clearly visible!
    def anim_sleep():
        for f in (1, 16, 31, 46, 60):
            phase = (f - 1) / 59.0 * 2.0 * math.pi
            br = math.sin(phase)
            # Sitting comfortably on ground, slight gentle sleepy lean back so face reads super clearly!
            key_bone("Pelvis", f, wloc=(0, 0, -0.068 - 0.006 * br), wrot_deg=(-8.0, 0, 0),
                     scale=(1.05 + 0.03 * br, 1.05 + 0.03 * br, 0.94 - 0.03 * br))
            key_bone("Spine", f, wrot_deg=(6.0 + 3.0 * br, 0, 0))
            key_bone("Head", f, wrot_deg=(8.0 + 5.0 * br, 12.0, 4.0 * math.cos(phase)))
            # Cute stubby legs kicked forward in sitting pose (-rx raises legs forward toward -Y!)
            key_bone("Leg_Upper.L", f, wrot_deg=(-74.0, -14.0, 0))
            key_bone("Leg_Upper.R", f, wrot_deg=(-74.0, 14.0, 0))
            # Relaxed little arms resting gently forward on lap
            key_bone("Arm_Upper.L", f, wrot_deg=(0, 22.0 + 4.0 * br, -26.0))
            key_bone("Arm_Upper.R", f, wrot_deg=(0, -22.0 - 4.0 * br, 26.0))
            key_bone("Sprout_Base", f, wrot_deg=(16.0 + 5.0 * br, 10.0, 0))
            key_bone("Leaf_L", f, wrot_deg=(10.0, -10.0 - 4.0 * br, 0))
            key_bone("Leaf_R", f, wrot_deg=(10.0, 10.0 + 4.0 * br, 0))

    # 6. GetUp (1..30, one-shot): cheerful bouncy spring-up after tumble!
    def anim_getup():
        # (frame, dz, pelv_rx, spine_rx, head_rx, arm_raise, leg_rx, sq)
        poses = [
            (1,  -0.055,  62,  14, -22,  -10,  22, 0.92),  # Face-down tumble
            (9,  -0.035,  34,   8, -14,   12,  32, 0.89),  # Pushing up
            (17,  0.068,  -6,  -8,  -6,  -55, -24, 1.09),  # Cheerful joyful hop-up!
            (23, -0.018,   5,   4,   3,   10,   6, 0.93),  # Cute landing squash
            (30,  0.000,   0,   0,   0,    0,   0, 1.00),  # Ready!
        ]
        for f, dz, prx, srx, hrx, arm_raise, lrx, sq in poses:
            st = 1.0 / math.sqrt(sq)
            key_bone("Pelvis", f, wloc=(0, 0, dz), wrot_deg=(prx, 0, 0), scale=(st, st, sq))
            key_bone("Spine", f, wrot_deg=(srx, 0, 0))
            key_bone("Head", f, wrot_deg=(hrx, 0, 0))
            key_bone("Arm_Upper.L", f, wrot_deg=(0, arm_raise, -16))
            key_bone("Arm_Upper.R", f, wrot_deg=(0, -arm_raise, 16))
            key_bone("Leg_Upper.L", f, wrot_deg=(lrx, -8, 0))
            key_bone("Leg_Upper.R", f, wrot_deg=(lrx, 8, 0))
            key_bone("Sprout_Base", f, wrot_deg=(-prx * 0.30, 0, 0))
            key_bone("Leaf_L", f, wrot_deg=(0, 14 if f == 17 else 0, 0))
            key_bone("Leaf_R", f, wrot_deg=(0, -14 if f == 17 else 0, 0))

    acts = {
        "Idle": create_clip("Idle", 40, anim_idle),
        "Run": create_clip("Run", 24, anim_run),
        "Grabbed_Struggle": create_clip("Grabbed_Struggle", 24, anim_grabbed),
        "Work": create_clip("Work", 30, anim_work),
        "Slack_Sleep": create_clip("Slack_Sleep", 60, anim_sleep),
        "GetUp": create_clip("GetUp", 30, anim_getup),
    }

    arm_obj.animation_data.action = acts["Idle"]
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = 40
    bpy.context.scene.frame_set(1)
    return acts


# ---------------------------------------------------------------------------
# 9. BALANCED STUDIO RENDERING (Reveals Soft Blind-Box Shading & Rosy Cheeks!)
# ---------------------------------------------------------------------------
def setup_studio_scene():
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.image_settings.file_format = 'PNG'
    scene.render.film_transparent = False

    world = bpy.data.worlds.new("StudioWorld")
    scene.world = world
    bg = get_node_by_type(world.node_tree, 'BACKGROUND')
    bg.inputs['Color'].default_value = (0.56, 0.74, 0.86, 1.0)  # Soft pastel sky backdrop
    bg.inputs['Strength'].default_value = 0.50

    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.exposure = -0.15

    bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=2.4, depth=0.04, location=(0, 0, -0.02))
    floor = bpy.context.active_object
    floor.name = "_Studio_Floor"
    mat_fl = bpy.data.materials.new("_Studio_Floor_Mat")
    bsdf = get_node_by_type(mat_fl.node_tree, 'BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = (0.52, 0.76, 0.54, 1.0)  # Fresh soft grass-meadow green!
    bsdf.inputs['Roughness'].default_value = 0.90
    floor.data.materials.append(mat_fl)

    def add_light(name, ltype, energy, loc, rot_deg, color=(1, 1, 1), size=2.2):
        ldata = bpy.data.lights.new(name, type=ltype)
        ldata.energy = energy
        ldata.color = color
        if ltype == 'AREA':
            ldata.size = size
        lobj = bpy.data.objects.new(name, ldata)
        scene.collection.objects.link(lobj)
        lobj.location = loc
        lobj.rotation_euler = [math.radians(a) for a in rot_deg]
        return lobj

    l1 = add_light("_KeyLight", 'AREA', 85, (1.9, -2.5, 2.6), (48, 0, 36), (1.0, 0.98, 0.94), size=2.2)
    l2 = add_light("_FillLight", 'AREA', 38, (-2.3, -1.8, 1.4), (66, 0, -52), (0.85, 0.93, 1.0), size=2.8)
    l3 = add_light("_RimLight", 'AREA', 70, (0.0, 2.3, 2.3), (128, 0, 0), (1.0, 0.97, 0.90), size=2.0)

    cam_data = bpy.data.cameras.new("_Studio_Cam")
    cam_data.lens = 55.0
    cam_obj = bpy.data.objects.new("_Studio_Cam", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    return [floor, l1, l2, l3, cam_obj], cam_obj


def aim_camera(cam_obj, cam_pos, target):
    cam_obj.location = Vector(cam_pos)
    direction = Vector(target) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()


def set_face_expression(mat_face, expr_idx):
    col = expr_idx % 4
    row = expr_idx // 4
    mapping = mat_face.node_tree.nodes.get("Expression_UV_Offset")
    if mapping:
        mapping.inputs['Location'].default_value = (col * 0.25, -row * 0.5, 0.0)


def render_to_numpy(cam_obj, res_x, res_y, tmp_path):
    scene = bpy.context.scene
    scene.render.resolution_x = res_x
    scene.render.resolution_y = res_y
    scene.render.resolution_percentage = 100
    scene.render.filepath = tmp_path
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(tmp_path)
    w, h = img.size
    arr = np.array(img.pixels[:], dtype=np.float32).reshape((h, w, 4))
    bpy.data.images.remove(img)
    return np.flipud(arr)


def save_sheet_png(arr_top_down, filepath):
    h, w, _ = arr_top_down.shape
    flipped = np.clip(np.flipud(arr_top_down), 0.0, 1.0).astype(np.float32)
    img = bpy.data.images.new(os.path.basename(filepath), width=w, height=h, alpha=True)
    img.colorspace_settings.name = 'sRGB'
    img.pixels.foreach_set(flipped.ravel())
    img.filepath_raw = filepath
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)


def render_all_previews(arm_obj, body, decal, mat_face, acts):
    studio_objs, cam_obj = setup_studio_scene()
    tmp_path = os.path.join(PREVIEW_DIR, "_tmp_shot.png")

    arm_obj.animation_data.action = None
    for pb in arm_obj.pose.bones:
        pb.location = (0, 0, 0)
        pb.rotation_euler = (0, 0, 0)
        pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()

    # 1. Turnaround 4-view sheet (Front, 3/4 Hero, Side, Back)
    set_face_expression(mat_face, 0)
    target = (0.0, 0.0, 0.57)
    views = [
        (0.0, -2.65, 0.72),
        (1.65, -2.10, 0.85),
        (2.65, 0.0, 0.70),
        (0.0, 2.65, 0.72),
    ]
    cell = 512
    sheet = np.zeros((cell, cell * 4, 4), dtype=np.float32)
    for i, pos in enumerate(views):
        aim_camera(cam_obj, pos, target)
        sheet[:, i * cell:(i + 1) * cell, :] = render_to_numpy(cam_obj, cell, cell, tmp_path)
    save_sheet_png(sheet, os.path.join(PREVIEW_DIR, "Preview_Turnaround.png"))

    # 2. All 8 Kaomoji Expressions live on 3D head
    aim_camera(cam_obj, (0.30, -1.72, 0.72), (0.0, 0.0, 0.67))
    ex_cell = 420
    ex_sheet = np.zeros((ex_cell * 2, ex_cell * 4, 4), dtype=np.float32)
    for idx in range(8):
        set_face_expression(mat_face, idx)
        puff_val = 1.0 if idx == 7 else 0.0
        for obj in (body, decal):
            obj.data.shape_keys.key_blocks["CheekPuff"].value = puff_val
        bpy.context.view_layer.update()
        r, c = idx // 4, idx % 4
        ex_sheet[r * ex_cell:(r + 1) * ex_cell, c * ex_cell:(c + 1) * ex_cell, :] = render_to_numpy(cam_obj, ex_cell, ex_cell, tmp_path)
    for obj in (body, decal):
        obj.data.shape_keys.key_blocks["CheekPuff"].value = 0.0
    set_face_expression(mat_face, 0)
    save_sheet_png(ex_sheet, os.path.join(PREVIEW_DIR, "Preview_Expressions.png"))

    # 3. All 6 Animations iconic poses (2x3 grid)
    anim_shots = [
        ("Idle",             11, 0, (1.10, -2.40, 0.80), (0, 0, 0.56)),
        ("Run",               7, 1, (1.45, -2.18, 0.82), (0, 0, 0.56)),
        ("Grabbed_Struggle",  7, 2, (0.95, -2.45, 0.85), (0, 0, 0.58)),
        ("Work",             16, 5, (1.45, -2.15, 0.82), (0, 0, 0.54)),
        ("Slack_Sleep",      16, 6, (1.10, -2.28, 0.76), (0, 0, 0.50)),
        ("GetUp",            17, 1, (1.35, -2.25, 0.84), (0, 0, 0.60)),
    ]
    a_cell = 440
    a_sheet = np.zeros((a_cell * 2, a_cell * 3, 4), dtype=np.float32)
    for idx, (aname, fr, expr, cpos, ctgt) in enumerate(anim_shots):
        arm_obj.animation_data.action = acts[aname]
        bpy.context.scene.frame_set(fr)
        set_face_expression(mat_face, expr)
        st_val = 0.35 if aname == "Grabbed_Struggle" else 0.0
        for obj in (body, decal):
            obj.data.shape_keys.key_blocks["Stretch"].value = st_val
        bpy.context.view_layer.update()
        aim_camera(cam_obj, cpos, ctgt)
        r, c = idx // 3, idx % 3
        a_sheet[r * a_cell:(r + 1) * a_cell, c * a_cell:(c + 1) * a_cell, :] = render_to_numpy(cam_obj, a_cell, a_cell, tmp_path)

    for obj in (body, decal):
        obj.data.shape_keys.key_blocks["Stretch"].value = 0.0
    set_face_expression(mat_face, 0)
    arm_obj.animation_data.action = acts["Idle"]
    bpy.context.scene.frame_set(1)

    if os.path.exists(tmp_path):
        os.remove(tmp_path)
    for o in studio_objs:
        bpy.data.objects.remove(o, do_unlink=True)
    save_sheet_png(a_sheet, os.path.join(PREVIEW_DIR, "Preview_Animations.png"))
    print("[Preview] Saved all 3 studio preview sheets")


# ---------------------------------------------------------------------------
# 10. SAVE .BLEND & EXPORT UNITY-READY .FBX
# ---------------------------------------------------------------------------
def save_and_export(arm_obj, body, decal, sprout):
    bpy.ops.file.pack_all()
    blend_path = os.path.join(ART_DIR, "Tuanzi_Base.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    print(f"[Save] Saved {blend_path}")

    for fname in ("T_Tuanzi_Body_Albedo.png", "T_Tuanzi_FaceAtlas.png", "T_Tuanzi_Sprout_Albedo.png"):
        shutil.copy2(os.path.join(TEX_DIR, fname), os.path.join(UNITY_TEX_DIR, fname))

    bpy.ops.object.select_all(action='DESELECT')
    for obj in (arm_obj, body, decal, sprout):
        obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

    for tr in arm_obj.animation_data.nla_tracks:
        tr.mute = False
    arm_obj.animation_data.action = None

    fbx_path = os.path.join(UNITY_DIR, "Tuanzi_Base.fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        object_types={'ARMATURE', 'MESH'},
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
        primary_bone_axis='Y',
        secondary_bone_axis='X',
        armature_nodetype='NULL',
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=True,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.5,
        path_mode='RELATIVE',
        embed_textures=False,
    )
    print(f"[Export] Exported Unity-ready FBX: {fbx_path}")


def main():
    clear_scene()
    body = build_tuanzi_body()
    decal = build_face_decal(body)
    sprout = build_sprout()
    add_blendshapes(body, decal)
    arm_obj = build_armature()
    bind_and_weight_meshes(arm_obj, body, decal, sprout)
    _, mat_face, _ = setup_materials(body, decal, sprout)
    acts = build_animations(arm_obj)

    total_tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in (body, decal, sprout))
    print(f"[Summary] Total Character Triangles: {total_tris}")

    render_all_previews(arm_obj, body, decal, mat_face, acts)
    save_and_export(arm_obj, body, decal, sprout)
    print("[Done] Tuanzi character asset build complete!")


if __name__ == "__main__":
    main()
