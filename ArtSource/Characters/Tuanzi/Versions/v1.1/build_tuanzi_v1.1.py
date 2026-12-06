"""
Build the complete 3D character asset for 长草颜团子 (Budding Pop / Tuanzi) — Base Protagonist
for 《唐唐笨笨团团镇》 (Blender 5.3.0 -> Unity/Tuanjie URP pipeline).

Supports versioned archiving via TUANZI_VERSION env var (e.g. v1.1, v1.2, ...).
Every run saves a complete archive copy under ArtSource/Characters/Tuanzi/Versions/<ver>/
AND updates the latest active files + UnityExport/.

Run via:
  $env:TUANZI_VERSION="v1.1"; D:\blender\blender.exe --background --python build_tuanzi.py
"""
import os
import math
import shutil
import numpy as np
import bpy
import bmesh
from mathutils import Vector, Euler, Matrix

VERSION = os.environ.get("TUANZI_VERSION", "v1.1")

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "..", "..", ".."))
ART_DIR = os.path.join(PROJECT_ROOT, "ArtSource", "Characters", "Tuanzi")
TEX_DIR = os.path.join(ART_DIR, "Textures")
PREVIEW_DIR = os.path.join(ART_DIR, "Previews")
VER_DIR = os.path.join(ART_DIR, "Versions", VERSION)
UNITY_DIR = os.path.join(PROJECT_ROOT, "UnityExport", "Characters", "Tuanzi")
UNITY_TEX_DIR = os.path.join(UNITY_DIR, "Textures")

for d in (ART_DIR, PREVIEW_DIR, VER_DIR, UNITY_DIR, UNITY_TEX_DIR):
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
# 1. GEOMETRY PRIMITIVES (Pristine QuadSphere Head + Clean Slim Pill Body)
# ---------------------------------------------------------------------------
def make_quadsphere_head():
    """
    Build a mathematically pristine, artifact-free oblate mochi QuadSphere head!
    Zero polar pinches, silky-smooth spherical silhouette in Front, Side, and Top views.
    Span: Z in [0.40, 1.00] (60% of total height!), Width=0.73m, Depth=0.63m, Height=0.60m.
    """
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0))
    head = bpy.context.active_object
    head.name = "_Part_Head"

    sub = head.modifiers.new("Subsurf", 'SUBSURF')
    sub.levels = 3
    sub.render_levels = 3
    bpy.ops.object.modifier_apply(modifier=sub.name)

    # Project cleanly onto exact unit sphere first, then sculpt gentle authentic oblate mochi head
    rx, ry, rz = 0.365, 0.315, 0.300
    cz = 0.700
    for v in head.data.vertices:
        n = v.co.normalized()
        # Subtle soft mochi roundness: tiny 2.5% extra cheek plumpness slightly below equator,
        # completely smooth & full top dome, clean round profile in side view!
        cheek = 1.0 + 0.028 * math.exp(-((n.z + 0.16) / 0.48) ** 2)
        vx = n.x * rx * cheek
        vy = n.y * ry * (1.0 + 0.015 * math.exp(-((n.z + 0.16) / 0.50) ** 2))
        vz = cz + n.z * rz
        v.co = Vector((vx, vy, vz))
    head.data.update()
    set_smooth_shading(head)
    return head


def make_smooth_capsule_mesh(name, p0, p1, r0, r1, rings=10, segs=24, sx_scale=1.0, sy_scale=1.0):
    """Build a silky-smooth tapered rounded capsule between p0 (r0) and p1 (r1)."""
    p0, p1 = Vector(p0), Vector(p1)
    axis = p1 - p0
    z_dir = axis.normalized()
    ref = Vector((0, 1, 0)) if abs(z_dir.y) < 0.9 else Vector((1, 0, 0))
    x_dir = ref.cross(z_dir).normalized()
    y_dir = z_dir.cross(x_dir).normalized()

    bm = bmesh.new()
    hemi = 6
    all_rings = []

    def pt_at(center, z_off, rad, a):
        return center + z_dir * z_off + (x_dir * math.cos(a) * sx_scale + y_dir * math.sin(a) * sy_scale) * rad

    v_bot = bm.verts.new(p0 - z_dir * r0)
    for i in range(1, hemi):
        ang = -math.pi * 0.5 + (math.pi * 0.5) * (i / hemi)
        r = r0 * math.cos(ang)
        z = r0 * math.sin(ang)
        all_rings.append([bm.verts.new(pt_at(p0, z, r, 2.0 * math.pi * s / segs)) for s in range(segs)])

    for i in range(rings + 1):
        t = i / rings
        c = p0.lerp(p1, t)
        r = r0 * (1.0 - t) + r1 * t
        all_rings.append([bm.verts.new(pt_at(c, 0.0, r, 2.0 * math.pi * s / segs)) for s in range(segs)])

    for i in range(1, hemi):
        ang = (math.pi * 0.5) * (i / hemi)
        r = r1 * math.cos(ang)
        z = r1 * math.sin(ang)
        all_rings.append([bm.verts.new(pt_at(p1, z, r, 2.0 * math.pi * s / segs)) for s in range(segs)])
    v_top = bm.verts.new(p1 + z_dir * r1)

    for s in range(segs):
        sn = (s + 1) % segs
        bm.faces.new((v_bot, all_rings[0][sn], all_rings[0][s]))
    for i in range(len(all_rings) - 1):
        ra, rb = all_rings[i], all_rings[i + 1]
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((ra[s], ra[sn], rb[sn], rb[s]))
    for s in range(segs):
        sn = (s + 1) % segs
        bm.faces.new((all_rings[-1][s], all_rings[-1][sn], v_top))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def build_tuanzi_body():
    """
    Build authentic 长草颜团子 (Budding Pop) 3D figurine geometry:
    - Pristine big oblate mochi QuadSphere head (60% height, width=0.73m, depth=0.63m)
    - Small, slim, clean symmetrical pill torso (width=0.34m = 47% of head width! depth=0.27m! ZERO potbelly!)
    - Crisp cute blind-box chin crease where the big head overhangs the small torso
    - Slim, neat, uniform rounded-pill chibi arms (NO bulky flippers!)
    - Simple, cute, straight stubby rounded-bottom legs with clean inverted-U arch (NO duck feet!)
    Returns (body_obj, head_vert_count) so head vertices get exact 100% crisp Head skinning!
    """
    # --- A. Small Clean Pill Torso + Slender Arms + Straight Stubby Legs ---
    parts = []

    # 1. Slim, symmetrical rounded pill torso (Z in [0.135, 0.445], tucked 4.5cm inside head!)
    # Completely clean in Front & Side views: Rx=0.168, Ry=0.132 (NO potbelly, NO butt bulge!)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=40, ring_count=28, radius=1.0, location=(0, 0, 0))
    torso = bpy.context.active_object
    torso.name = "_Part_Torso"
    for v in torso.data.vertices:
        x, y, z = v.co.x, v.co.y, v.co.z
        # Superellipsoid-like soft rounded pill: straight neat sides, soft rounded shoulders & hips
        # Subtle very slight taper upward (wider at hips by only ~5% for cute figurine stability)
        taper = 1.0 - 0.055 * z
        # Gently straighten the vertical cylindrical waist so it looks like a cute pill, not a fat sphere
        z_cyl = math.copysign(abs(z) ** 0.72, z)
        r_cyl = math.sqrt(max(0.0, 1.0 - (z_cyl * 0.92) ** 4))
        xy_len = math.hypot(x, y)
        if xy_len > 1e-6:
            ux, uy = x / xy_len, y / xy_len
        else:
            ux, uy = 0.0, 0.0
        vx = ux * r_cyl * 0.168 * taper
        vy = uy * r_cyl * 0.132 * taper
        vz = 0.295 + z * 0.160
        v.co = Vector((vx, vy, vz))
    torso.data.update()
    parts.append(torso)

    # 2. Cute slim uniform rounded-pill arms (attached high under the head overhang, relaxed ~44 deg A-pose)
    for sx, tag in ((+1.0, "L"), (-1.0, "R")):
        arm = make_smooth_capsule_mesh(
            f"_Part_Arm_{tag}",
            p0=(sx * 0.145, 0.000, 0.365),
            p1=(sx * 0.268, -0.004, 0.252),
            r0=0.048,
            r1=0.043,
            rings=10,
            segs=24,
        )
        parts.append(arm)

    # 3. Cute stubby straight rounded-pill legs (strictly Y=0 centered in Side View! Clean inverted-U arch! NO duck feet!)
    for sx, tag in ((+1.0, "L"), (-1.0, "R")):
        leg = make_smooth_capsule_mesh(
            f"_Part_Leg_{tag}",
            p0=(sx * 0.095, 0.000, 0.175),
            p1=(sx * 0.098, 0.000, 0.058),
            r0=0.064,
            r1=0.056,
            rings=8,
            segs=24,
        )
        parts.append(leg)

    # Join torso + arms + legs ONLY, remesh finely, light smooth to keep crisp limbs, QuadriFlow!
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = torso
    bpy.ops.object.join()
    lower_body = bpy.context.active_object
    lower_body.name = "_Part_LowerBody"

    lower_body.data.remesh_voxel_size = 0.0055
    bpy.ops.object.voxel_remesh()

    # Very light smoothing so shoulder & hip creases stay super neat & cute (NO mushy flippers!)
    mod_sm = lower_body.modifiers.new("Smooth", 'SMOOTH')
    mod_sm.factor = 0.45
    mod_sm.iterations = 3
    bpy.ops.object.modifier_apply(modifier=mod_sm.name)

    # Gently flatten sole bottom (lowest 8mm) so Tuanzi stands stably without looking flat-footed
    min_z = min(v.co.z for v in lower_body.data.vertices)
    for v in lower_body.data.vertices:
        v.co.z -= min_z
        if v.co.z < 0.010:
            t = v.co.z / 0.010
            v.co.z = 0.010 * (t ** 1.4) * 0.55
    lower_body.data.update()

    bpy.ops.object.quadriflow_remesh(use_mesh_symmetry=True, target_faces=520)

    # Re-snap lowest sole to Z = 0.000
    min_z2 = min(v.co.z for v in lower_body.data.vertices)
    for v in lower_body.data.vertices:
        v.co.z -= min_z2
    lower_body.data.update()
    set_smooth_shading(lower_body)

    # --- B. Pristine Oblate Mochi QuadSphere Head ---
    head = make_quadsphere_head()
    head_vert_count = len(head.data.vertices)

    # Join Head (first, indices 0..head_vert_count-1) + LowerBody into unified Tuanzi_Body mesh!
    # Intersecting pristine Head shell over small pill torso produces the EXACT iconic blind-box chin crease!
    bpy.ops.object.select_all(action='DESELECT')
    head.select_set(True)
    lower_body.select_set(True)
    bpy.context.view_layer.objects.active = head
    bpy.ops.object.join()

    body = bpy.context.active_object
    body.name = "Tuanzi_Body"
    body.data.name = "Tuanzi_Body_Mesh"

    create_body_uvs(body)
    set_smooth_shading(body)

    tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
    max_z = max(v.co.z for v in body.data.vertices)
    print(f"[Body] Built {body.name}: {len(body.data.polygons)} polys, {tris} tris, "
          f"head_verts={head_vert_count}, height={max_z:.3f}m")
    return body, head_vert_count


def create_body_uvs(body):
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
            u_coord = (0.25 + nx * 0.22) if is_front else (0.75 - nx * 0.22)
            uv_layer[loop_idx].uv = (float(u_coord), float(v_coord))


# ---------------------------------------------------------------------------
# 2. BUILD FACE DECAL PATCH (Big, Bold, Authentic Low-Mid Kawaii Face Ratio!)
# ---------------------------------------------------------------------------
def build_face_decal(body):
    """
    Project a crisp curved quad grid onto the pristine oblate mochi head.
    Centered slightly below the head equator (Z=0.668 vs equator Z=0.700) to preserve
    长草颜团子's iconic smooth tall forehead & wide-eyed adorable expression!
    """
    bm = bmesh.new()
    nx, nz = 12, 10
    half_ang_x = 0.84   # Generous wide wrap across the chubby cheeks (~48 deg each side)
    half_h = 0.255
    center_z = 0.668

    verts_grid = []
    for iz in range(nz + 1):
        row = []
        tz = iz / nz
        z = center_z + (tz - 0.5) * 2.0 * half_h
        for ix in range(nx + 1):
            tx = ix / nx
            ang = (tx - 0.5) * 2.0 * half_ang_x
            x = math.sin(ang) * 0.50
            y = -math.cos(ang) * 0.50
            row.append(bm.verts.new((x, y, z)))
        verts_grid.append(row)

    bm.verts.ensure_lookup_table()
    uv_lay = bm.loops.layers.uv.new("UVMap")

    for iz in range(nz):
        for ix in range(nx):
            v00, v10 = verts_grid[iz][ix], verts_grid[iz][ix + 1]
            v11, v01 = verts_grid[iz + 1][ix + 1], verts_grid[iz + 1][ix]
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
        axis_pt = Vector((0.0, 0.0, v.co.z * 0.50 + 0.700 * 0.50))
        dir_in = (axis_pt - v.co).normalized()
        origin = axis_pt - dir_in * 0.90
        hit, loc, norm, _ = body_eval.ray_cast(origin, dir_in)
        if hit:
            v.co = loc + norm.normalized() * 0.0038
        else:
            ok, loc2, norm2, _ = body_eval.closest_point_on_mesh(v.co)
            if ok:
                v.co = loc2 + norm2.normalized() * 0.0038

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
# 3. BUILD MODULAR HEAD SPROUT (Cute Short Stem + 2 Plump Rounded Bean Leaves!)
# ---------------------------------------------------------------------------
def build_sprout():
    """
    Matched to authentic official 3D 长草颜团子 sprout (`猎魂觉醒×长草颜团子` & blind-box statues):
    - Cute SHORT gently curved stem (~7.5cm tall, NOT a tall celery stalk!)
    - Two PLUMP, CHUBBY, ROUNDED-TIP teardrop/oval bean leaves arching left & right!
    """
    bm = bmesh.new()
    uv_lay = bm.loops.layers.uv.new("UVMap")

    # Cute short slim curved stem (Z = 0.985 .. 1.062)
    stem_steps = 7
    stem_sides = 10
    stem_rings = []
    for i in range(stem_steps + 1):
        t = i / stem_steps
        z = 0.985 + t * 0.077
        x = 0.008 * math.sin(t * math.pi * 0.9)
        y = -0.006 * math.sin(t * math.pi)
        r = 0.0165 * (1.0 - 0.22 * t) + 0.003 * (t ** 2)
        ring = [bm.verts.new((x + r * math.cos(2 * math.pi * s / stem_sides),
                              y + r * math.sin(2 * math.pi * s / stem_sides), z))
                for s in range(stem_sides)]
        stem_rings.append((t, ring))

    for i in range(stem_steps):
        t0, r0 = stem_rings[i]
        t1, r1 = stem_rings[i + 1]
        for s in range(stem_sides):
            sn = (s + 1) % stem_sides
            f = bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
            u0, u1 = s / stem_sides, (s + 1) / stem_sides
            v0, v1 = t0 * 0.32, t1 * 0.32
            for loop, uv in zip(f.loops, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]):
                loop[uv_lay].uv = uv
    bm.faces.new(list(reversed(stem_rings[0][1])))
    bm.faces.new(stem_rings[-1][1])

    def add_plump_leaf(side_sign, length, max_w, max_thick, tilt_deg, yaw_deg, arch_h):
        """Build a cute plump rounded-tip leaf (like an adorable squishy candy leaf, NOT a sharp spear!)."""
        origin = Vector((0.005, -0.002, 1.058))
        rot = Euler((math.radians(yaw_deg), math.radians(side_sign * tilt_deg), math.radians(side_sign * -8.0)), 'XYZ').to_matrix()

        u_steps = 10
        c_sides = 10
        rings = []
        v_base = bm.verts.new(origin)
        for i in range(1, u_steps):
            t = i / u_steps
            # Plump rounded oval/teardrop width: stays fuller near tip (rounded lobe!), NOT pointy spear!
            w = max_w * (math.sin(t * math.pi) ** 0.56) * (0.72 + 0.34 * t)
            th = max_thick * (math.sin(t * math.pi) ** 0.62)
            lx = side_sign * t * length
            lz = arch_h * math.sin(t * math.pi * 0.85) - 0.014 * (t ** 2.1)
            ring = []
            for s in range(c_sides):
                ang = 2.0 * math.pi * s / c_sides
                py = w * math.cos(ang)
                pz = th * math.sin(ang)
                world_p = origin + (rot @ Vector((lx, py, lz + pz)))
                ring.append(bm.verts.new(world_p))
            rings.append((t, ring))

        tip_local = Vector((side_sign * length, 0.0, arch_h * math.sin(math.pi * 0.85) - 0.014))
        v_tip = bm.verts.new(origin + (rot @ tip_local))

        t_first, r_first = rings[0]
        for s in range(c_sides):
            sn = (s + 1) % c_sides
            vt = (v_base, r_first[s], r_first[sn]) if side_sign > 0 else (v_base, r_first[sn], r_first[s])
            f = bm.faces.new(vt)
            for loop in f.loops:
                loop[uv_lay].uv = (0.5, 0.32)

        for i in range(len(rings) - 1):
            t0, r0 = rings[i]
            t1, r1 = rings[i + 1]
            v0_uv, v1_uv = 0.32 + t0 * 0.66, 0.32 + t1 * 0.66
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
            vt = (r_last[s], v_tip, r_last[sn]) if side_sign > 0 else (r_last[sn], v_tip, r_last[s])
            f = bm.faces.new(vt)
            for loop in f.loops:
                loop[uv_lay].uv = (0.5, 0.98)

    # Iconic plump asymmetrical rounded bean leaves!
    add_plump_leaf(side_sign=+1.0, length=0.145, max_w=0.056, max_thick=0.023, tilt_deg=-24.0, yaw_deg=6.0, arch_h=0.042)
    add_plump_leaf(side_sign=-1.0, length=0.125, max_w=0.050, max_thick=0.021, tilt_deg=-36.0, yaw_deg=-5.0, arch_h=0.038)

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
# 4. BLENDSHAPES (Synchronized Squash, Stretch, CheekPuff on Body & FaceDecal)
# ---------------------------------------------------------------------------
def add_blendshapes(body, decal):
    def deform_squash(co):
        z_new = co.z * 0.80
        bulge = 1.13 + 0.05 * math.sin(min(co.z / 1.00, 1.0) * math.pi)
        return Vector((co.x * bulge, co.y * bulge, z_new))

    def deform_stretch(co):
        z_new = co.z * 1.16
        narrow = 0.90
        return Vector((co.x * narrow, co.y * narrow, z_new))

    def deform_cheek_puff(co):
        out = co.copy()
        for sx in (-1.0, 1.0):
            center = Vector((sx * 0.24, -0.21, 0.625))
            d = (co - center).length
            w = math.exp(-(d / 0.165) ** 2)
            push_dir = Vector((sx * 0.85, -0.52, -0.05)).normalized()
            out += push_dir * (0.046 * w)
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
# 5. ARMATURE (Generic Q-Chibi Rig + Sprout Physics Chain + 6 Sockets)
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
    make_bone("Spine", (0, 0, 0.29), (0, 0, 0.41), "Pelvis", True)
    make_bone("Head", (0, 0, 0.41), (0, 0, 0.99), "Spine", True)

    make_bone("Sprout_Base", (0.0, 0.0, 0.988), (0.006, -0.003, 1.028), "Head", False)
    make_bone("Sprout_Tip", (0.006, -0.003, 1.028), (0.005, -0.002, 1.060), "Sprout_Base", True)
    make_bone("Leaf_R", (0.005, -0.002, 1.060), (0.135, -0.012, 1.135), "Sprout_Tip", False)
    make_bone("Leaf_L", (0.005, -0.002, 1.060), (-0.105, -0.010, 1.142), "Sprout_Tip", False)

    make_bone("Arm_Upper.L", (0.145, 0.000, 0.365), (0.212, -0.002, 0.305), "Spine", False)
    make_bone("Arm_Lower.L", (0.212, -0.002, 0.305), (0.285, -0.004, 0.238), "Arm_Upper.L", True)

    make_bone("Arm_Upper.R", (-0.145, 0.000, 0.365), (-0.212, -0.002, 0.305), "Spine", False)
    make_bone("Arm_Lower.R", (-0.212, -0.002, 0.305), (-0.285, -0.004, 0.238), "Arm_Upper.R", True)

    make_bone("Leg_Upper.L", (0.095, 0.000, 0.175), (0.097, 0.000, 0.095), "Pelvis", False)
    make_bone("Leg_Lower.L", (0.097, 0.000, 0.095), (0.098, 0.000, 0.020), "Leg_Upper.L", True)

    make_bone("Leg_Upper.R", (-0.095, 0.000, 0.175), (-0.097, 0.000, 0.095), "Pelvis", False)
    make_bone("Leg_Lower.R", (-0.097, 0.000, 0.095), (-0.098, 0.000, 0.020), "Leg_Upper.R", True)

    # 6 Modular Attachment Socket bones
    make_bone("Socket_Head", (0.0, 0.0, 1.000), (0.0, 0.0, 1.065), "Head", False, deform=False)
    make_bone("Socket_Sprout", (0.0, 0.0, 0.988), (0.0, 0.0, 1.045), "Head", False, deform=False)
    make_bone("Socket_Grab", (0.0, 0.04, 0.970), (0.0, 0.04, 1.040), "Head", False, deform=False)
    make_bone("Socket_Back", (0.0, 0.145, 0.295), (0.0, 0.220, 0.295), "Spine", False, deform=False)
    make_bone("Socket_Hand_L", (0.280, -0.004, 0.242), (0.340, -0.004, 0.242), "Arm_Lower.L", False, deform=False)
    make_bone("Socket_Hand_R", (-0.280, -0.004, 0.242), (-0.340, -0.004, 0.242), "Arm_Lower.R", False, deform=False)

    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in arm_obj.pose.bones:
        pb.rotation_mode = 'XYZ'

    print(f"[Rig] Built {arm_obj.name} with {len(arm_data.bones)} bones")
    return arm_obj


# ---------------------------------------------------------------------------
# 6. CLEAN ANALYTIC SKIN WEIGHTING (Zero Neck Tearing, Crisp Toy Deformation!)
# ---------------------------------------------------------------------------
def dist_point_to_segment(p: Vector, a: Vector, b: Vector) -> float:
    ab = b - a
    denom = ab.dot(ab)
    if denom < 1e-10:
        return (p - a).length
    t = max(0.0, min(1.0, (p - a).dot(ab) / denom))
    return (p - (a + ab * t)).length


def bind_and_weight_meshes(arm_obj, body, head_vert_count, decal, sprout):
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
        # Pristine Head QuadSphere shell (indices 0..head_vert_count-1) -> 100% rigid smooth Head bone!
        if v.index < head_vert_count:
            body.vertex_groups["Head"].add([v.index], 1.0, 'REPLACE')
            continue

        # Lower Body (Pill Torso + Slender Arms + Straight Stubby Legs)
        p = v.co
        w = {}
        arm_z_m = np.clip((p.z - 0.19) / 0.05, 0.0, 1.0) * np.clip((0.43 - p.z) / 0.04, 0.0, 1.0)
        arm_x_t = np.clip((abs(p.x) - 0.145) / 0.050, 0.0, 1.0)
        arm_m = arm_z_m * (arm_x_t * arm_x_t * (3.0 - 2.0 * arm_x_t))

        leg_t = np.clip((0.185 - p.z) / 0.055, 0.0, 1.0)
        leg_m = leg_t * leg_t * (3.0 - 2.0 * leg_t)

        if arm_m > 0.001:
            side = "L" if p.x >= 0.0 else "R"
            d_up = dist_point_to_segment(p, *bone_segs[f"Arm_Upper.{side}"])
            d_lo = dist_point_to_segment(p, *bone_segs[f"Arm_Lower.{side}"])
            wu = math.exp(-(d_up / 0.055) ** 2)
            wl = math.exp(-(d_lo / 0.055) ** 2)
            s_arm = wu + wl + 1e-8
            w[f"Arm_Upper.{side}"] = arm_m * 4.0 * (wu / s_arm)
            w[f"Arm_Lower.{side}"] = arm_m * 4.0 * (wl / s_arm)

        if leg_m > 0.001:
            side = "L" if p.x >= 0.0 else "R"
            x_iso = np.clip(abs(p.x) / 0.038, 0.0, 1.0)
            d_up = dist_point_to_segment(p, *bone_segs[f"Leg_Upper.{side}"])
            d_lo = dist_point_to_segment(p, *bone_segs[f"Leg_Lower.{side}"])
            wu = math.exp(-(d_up / 0.060) ** 2)
            wl = math.exp(-(d_lo / 0.055) ** 2)
            s_leg = wu + wl + 1e-8
            w[f"Leg_Upper.{side}"] = leg_m * x_iso * 4.0 * (wu / s_leg)
            w[f"Leg_Lower.{side}"] = leg_m * x_iso * 4.0 * (wl / s_leg)

        torso_m = max(0.0, 1.0 - max(arm_m, leg_m * 0.85))
        if torso_m > 0.001 or not w:
            sp_t = np.clip((p.z - 0.21) / 0.14, 0.0, 1.0)
            w["Spine"] = w.get("Spine", 0.0) + torso_m * (0.25 + 0.75 * sp_t) * 2.5
            w["Pelvis"] = w.get("Pelvis", 0.0) + torso_m * (1.0 - 0.75 * sp_t) * 2.5

        add_w(body, v.index, w)

    for v in sprout.data.vertices:
        p = v.co
        w = {}
        if p.z < 1.052:
            t = np.clip((p.z - 0.985) / 0.067, 0.0, 1.0)
            w["Head"] = max(0.0, 1.0 - t * 3.5)
            w["Sprout_Base"] = math.exp(-((t - 0.40) / 0.35) ** 2)
            w["Sprout_Tip"] = math.exp(-((t - 0.95) / 0.35) ** 2)
        else:
            dx = p.x - 0.005
            dist_from_fork = (p - Vector((0.005, -0.002, 1.058))).length
            leaf_t = np.clip(dist_from_fork / 0.048, 0.0, 1.0)
            leaf_bone = "Leaf_R" if dx >= 0.0 else "Leaf_L"
            w["Sprout_Tip"] = (1.0 - leaf_t) * 0.85 + 0.08
            w[leaf_bone] = leaf_t * 1.4
        add_w(sprout, v.index, w)

    print("[Skinning] Assigned crisp Head-shell & clean LowerBody/Sprout weights")


# ---------------------------------------------------------------------------
# 7. MATERIALS (Clean Bright Soft-Vinyl Matte Blind-Box Look)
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
    bsdf.inputs['Roughness'].default_value = 0.58
    if 'Specular IOR Level' in bsdf.inputs:
        bsdf.inputs['Specular IOR Level'].default_value = 0.25
    if 'Subsurface Weight' in bsdf.inputs:
        bsdf.inputs['Subsurface Weight'].default_value = 0.12
    if 'Subsurface Scale' in bsdf.inputs:
        bsdf.inputs['Subsurface Scale'].default_value = 0.018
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
    bsdf.inputs['Roughness'].default_value = 0.55
    if 'Specular IOR Level' in bsdf.inputs:
        bsdf.inputs['Specular IOR Level'].default_value = 0.04
    if hasattr(mat_face, 'surface_render_method'):
        mat_face.surface_render_method = 'BLENDED'
    decal.data.materials.append(mat_face)

    mat_sprout = bpy.data.materials.new("M_Tuanzi_Sprout")
    nt = mat_sprout.node_tree
    bsdf = get_node_by_type(nt, 'BSDF_PRINCIPLED')
    tex_sp = nt.nodes.new('ShaderNodeTexImage')
    tex_sp.image = load_tex("T_Tuanzi_Sprout_Albedo.png")
    nt.links.new(tex_sp.outputs['Color'], bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = 0.42
    if 'Specular IOR Level' in bsdf.inputs:
        bsdf.inputs['Specular IOR Level'].default_value = 0.30
    if 'Subsurface Weight' in bsdf.inputs:
        bsdf.inputs['Subsurface Weight'].default_value = 0.16
    if 'Subsurface Scale' in bsdf.inputs:
        bsdf.inputs['Subsurface Scale'].default_value = 0.012
    sprout.data.materials.append(mat_sprout)

    return mat_body, mat_face, mat_sprout


# ---------------------------------------------------------------------------
# 8. 6 CORE GAMEPLAY ANIMATIONS
# ---------------------------------------------------------------------------
def build_animations(arm_obj):
    bpy.context.scene.render.fps = 30
    arm_obj.animation_data_create()
    pbs = arm_obj.pose.bones
    rest_rot = {b.name: b.matrix_local.to_3x3() for b in arm_obj.data.bones}

    def world_to_bone_euler(bname, rx_deg, ry_deg, rz_deg):
        R_world = Euler((math.radians(rx_deg), math.radians(ry_deg), math.radians(rz_deg)), 'XYZ').to_matrix()
        B = rest_rot[bname]
        return (B.transposed() @ R_world @ B).to_euler('XYZ')

    def world_to_bone_loc(bname, dx, dy, dz):
        return rest_rot[bname].transposed() @ Vector((dx, dy, dz))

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
        return act

    def anim_idle():
        for f in (1, 11, 21, 31, 40):
            phase = (f - 1) / 39.0 * 2.0 * math.pi
            s, c = math.sin(phase), math.cos(phase)
            dip = (1.0 - c) * 0.5
            key_bone("Pelvis", f, wloc=(0, 0, -0.010 * dip), wrot_deg=(1.5 * s, 1.8 * s, 0),
                     scale=(1.0 + 0.02 * dip, 1.0 + 0.02 * dip, 1.0 - 0.025 * dip))
            key_bone("Spine", f, wrot_deg=(1.5 * s, 0, 0))
            key_bone("Head", f, wrot_deg=(-1.5 * s, 4.0 * s, 2.5 * c))
            key_bone("Arm_Upper.L", f, wrot_deg=(4.0 * s, 8.0 - 4.0 * dip, 0))
            key_bone("Arm_Upper.R", f, wrot_deg=(-4.0 * s, -8.0 + 4.0 * dip, 0))
            key_bone("Sprout_Base", f, wrot_deg=(5.0 * math.sin(phase - 0.5), 6.0 * math.cos(phase - 0.4), 0))
            key_bone("Leaf_L", f, wrot_deg=(0, 6.0 * math.sin(phase - 0.8), 0))
            key_bone("Leaf_R", f, wrot_deg=(0, -6.0 * math.sin(phase - 0.8), 0))

    def anim_run():
        for f in (1, 4, 7, 10, 13, 16, 19, 22, 24):
            t = (f - 1) / 23.0 * 2.0 * math.pi
            s, c = math.sin(t), math.cos(t)
            hop = abs(s) * 0.042
            key_bone("Pelvis", f, wloc=(0.012 * s, 0, hop - 0.008), wrot_deg=(8.0, 5.0 * s, -6.0 * s))
            key_bone("Spine", f, wrot_deg=(5.0, 0, 4.0 * s))
            key_bone("Head", f, wrot_deg=(-6.0, -4.0 * s, 3.0 * s))
            key_bone("Leg_Upper.L", f, wrot_deg=(-42.0 * s, 0, 0))
            key_bone("Leg_Lower.L", f, wrot_deg=(max(0.0, 28.0 * c), 0, 0))
            key_bone("Leg_Upper.R", f, wrot_deg=(42.0 * s, 0, 0))
            key_bone("Leg_Lower.R", f, wrot_deg=(max(0.0, -28.0 * c), 0, 0))
            key_bone("Arm_Upper.L", f, wrot_deg=(-6.0, -10.0, -35.0 * s))
            key_bone("Arm_Upper.R", f, wrot_deg=(-6.0, 10.0, -35.0 * s))
            key_bone("Sprout_Base", f, wrot_deg=(-12.0 + 10.0 * math.cos(2 * t - 0.5), 9.0 * s, 0))
            key_bone("Leaf_L", f, wrot_deg=(-8.0, 14.0 * math.sin(2 * t - 0.8), 0))
            key_bone("Leaf_R", f, wrot_deg=(-8.0, -14.0 * math.sin(2 * t - 0.8), 0))

    def anim_grabbed():
        for f in (1, 4, 7, 10, 13, 16, 19, 22, 24):
            t = (f - 1) / 23.0 * 2.0 * math.pi
            s, s2, c2 = math.sin(t), math.sin(2.0 * t), math.cos(2.0 * t)
            key_bone("Pelvis", f, wloc=(0.014 * s, 0, 0.03 + 0.01 * c2), wrot_deg=(-4.0, 10.0 * s, 7.0 * s))
            key_bone("Spine", f, wrot_deg=(3.0 * s2, -5.0 * s, -5.0 * s))
            key_bone("Head", f, wrot_deg=(-5.0 + 4.0 * s2, 4.0 * s, 0))
            key_bone("Arm_Upper.L", f, wrot_deg=(-10.0 * s2, -62.0 - 16.0 * c2, 16.0 * s2))
            key_bone("Arm_Lower.L", f, wrot_deg=(0, -12.0 * c2, 10.0))
            key_bone("Arm_Upper.R", f, wrot_deg=(10.0 * s2, 62.0 + 16.0 * c2, 16.0 * s2))
            key_bone("Arm_Lower.R", f, wrot_deg=(0, 12.0 * c2, -10.0))
            key_bone("Leg_Upper.L", f, wrot_deg=(-20.0 + 40.0 * s2, -12.0, 0))
            key_bone("Leg_Lower.L", f, wrot_deg=(20.0 + 18.0 * c2, 0, 0))
            key_bone("Leg_Upper.R", f, wrot_deg=(-20.0 - 40.0 * s2, 12.0, 0))
            key_bone("Leg_Lower.R", f, wrot_deg=(20.0 - 18.0 * c2, 0, 0))
            key_bone("Sprout_Base", f, wrot_deg=(10.0 * c2, 16.0 * s2, 0))
            key_bone("Leaf_L", f, wrot_deg=(0, 18.0 * s2, 0))
            key_bone("Leaf_R", f, wrot_deg=(0, -18.0 * s2, 0))

    def anim_work():
        poses = [
            (1,   0.000,   2,   3,  -2,  -15,  32,   4),
            (10,  0.018,  -7,  -9,  -5,  -68,  40, -20),
            (16, -0.024,  12,  12,  -5,    8,  55,  24),
            (21, -0.008,   5,   5,  -2,   -4,  42,  10),
            (30,  0.000,   2,   3,  -2,  -15,  32,   4),
        ]
        for f, dz, prx, srx, hrx, arm_raise, arm_fwd, sprx in poses:
            sq = 1.0 - 0.07 * max(0.0, -dz / 0.024)
            st = 1.0 / math.sqrt(sq)
            key_bone("Pelvis", f, wloc=(0, 0, dz), wrot_deg=(prx, 0, 0), scale=(st, st, sq))
            key_bone("Spine", f, wrot_deg=(srx, 0, 0))
            key_bone("Head", f, wrot_deg=(hrx, 0, 0))
            key_bone("Arm_Upper.L", f, wrot_deg=(0, arm_raise, -arm_fwd))
            key_bone("Arm_Lower.L", f, wrot_deg=(0, -8, -14))
            key_bone("Arm_Upper.R", f, wrot_deg=(0, -arm_raise, arm_fwd))
            key_bone("Arm_Lower.R", f, wrot_deg=(0, 8, 14))
            key_bone("Leg_Upper.L", f, wrot_deg=(-prx * 0.5, -5, 0))
            key_bone("Leg_Upper.R", f, wrot_deg=(-prx * 0.5, 5, 0))
            key_bone("Sprout_Base", f, wrot_deg=(sprx, 0, 0))
            key_bone("Leaf_L", f, wrot_deg=(sprx * 0.4, 8, 0))
            key_bone("Leaf_R", f, wrot_deg=(sprx * 0.4, -8, 0))

    def anim_sleep():
        for f in (1, 16, 31, 46, 60):
            phase = (f - 1) / 59.0 * 2.0 * math.pi
            br = math.sin(phase)
            key_bone("Pelvis", f, wloc=(0, 0, -0.065 - 0.005 * br), wrot_deg=(-6.0, 0, 0),
                     scale=(1.04 + 0.025 * br, 1.04 + 0.025 * br, 0.95 - 0.025 * br))
            key_bone("Spine", f, wrot_deg=(5.0 + 2.5 * br, 0, 0))
            key_bone("Head", f, wrot_deg=(6.0 + 4.5 * br, 10.0, 4.0 * math.cos(phase)))
            key_bone("Leg_Upper.L", f, wrot_deg=(-72.0, -14.0, 0))
            key_bone("Leg_Upper.R", f, wrot_deg=(-72.0, 14.0, 0))
            key_bone("Arm_Upper.L", f, wrot_deg=(0, 20.0 + 4.0 * br, -24.0))
            key_bone("Arm_Upper.R", f, wrot_deg=(0, -20.0 - 4.0 * br, 24.0))
            key_bone("Sprout_Base", f, wrot_deg=(14.0 + 5.0 * br, 10.0, 0))
            key_bone("Leaf_L", f, wrot_deg=(10.0, -10.0 - 4.0 * br, 0))
            key_bone("Leaf_R", f, wrot_deg=(10.0, 10.0 + 4.0 * br, 0))

    def anim_getup():
        poses = [
            (1,  -0.050,  58,  12, -20,  -10,  20, 0.92),
            (9,  -0.030,  32,   8, -12,   12,  30, 0.90),
            (17,  0.065,  -5,  -7,  -5,  -52, -22, 1.08),
            (23, -0.016,   4,   4,   3,    8,   5, 0.94),
            (30,  0.000,   0,   0,   0,    0,   0, 1.00),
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
            key_bone("Sprout_Base", f, wrot_deg=(-prx * 0.28, 0, 0))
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
# 9. BRIGHT CHEERFUL STUDIO RENDERING (Clean Snowy-White Blind-Box Lighting!)
# ---------------------------------------------------------------------------
def setup_studio_scene():
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.image_settings.file_format = 'PNG'
    scene.render.film_transparent = False

    world = bpy.data.worlds.new("StudioWorld")
    scene.world = world
    bg = get_node_by_type(world.node_tree, 'BACKGROUND')
    bg.inputs['Color'].default_value = (0.72, 0.86, 0.96, 1.0)  # Clean cheerful pastel sky
    bg.inputs['Strength'].default_value = 0.72

    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.exposure = 0.35  # Bright, clean snowy-white blind-box look without blowing out cheeks!

    bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=2.6, depth=0.04, location=(0, 0, -0.02))
    floor = bpy.context.active_object
    floor.name = "_Studio_Floor"
    mat_fl = bpy.data.materials.new("_Studio_Floor_Mat")
    bsdf = get_node_by_type(mat_fl.node_tree, 'BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = (0.58, 0.84, 0.56, 1.0)  # Bright cheerful spring grass!
    bsdf.inputs['Roughness'].default_value = 0.88
    floor.data.materials.append(mat_fl)

    def add_light(name, ltype, energy, loc, rot_deg, color=(1, 1, 1), size=2.4):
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

    l1 = add_light("_KeyLight", 'AREA', 115, (1.8, -2.5, 2.5), (50, 0, 34), (1.0, 0.99, 0.96), size=2.4)
    l2 = add_light("_FillLight", 'AREA', 65, (-2.2, -1.9, 1.5), (65, 0, -48), (0.90, 0.96, 1.0), size=2.8)
    l3 = add_light("_RimLight", 'AREA', 95, (0.0, 2.3, 2.3), (128, 0, 0), (1.0, 0.98, 0.92), size=2.0)

    cam_data = bpy.data.cameras.new("_Studio_Cam")
    cam_data.lens = 60.0  # Longer focal length = true undistorted orthographic-like turnaround!
    cam_obj = bpy.data.objects.new("_Studio_Cam", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    return [floor, l1, l2, l3, cam_obj], cam_obj


def aim_camera(cam_obj, cam_pos, target):
    cam_obj.location = Vector(cam_pos)
    direction = Vector(target) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()


def set_face_expression(mat_face, expr_idx):
    col, row = expr_idx % 4, expr_idx // 4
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
    target = (0.0, 0.0, 0.58)
    views = [
        (0.0, -2.95, 0.65),     # True Front
        (1.85, -2.30, 0.85),    # 3/4 Hero
        (2.95, 0.0, 0.65),      # True Side
        (0.0, 2.95, 0.65),      # True Back
    ]
    cell = 512
    sheet = np.zeros((cell, cell * 4, 4), dtype=np.float32)
    for i, pos in enumerate(views):
        aim_camera(cam_obj, pos, target)
        sheet[:, i * cell:(i + 1) * cell, :] = render_to_numpy(cam_obj, cell, cell, tmp_path)
    p_turn = os.path.join(PREVIEW_DIR, "Preview_Turnaround.png")
    save_sheet_png(sheet, p_turn)

    # 2. All 8 Kaomoji Expressions live on 3D head
    aim_camera(cam_obj, (0.30, -1.95, 0.72), (0.0, 0.0, 0.68))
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
    p_expr = os.path.join(PREVIEW_DIR, "Preview_Expressions.png")
    save_sheet_png(ex_sheet, p_expr)

    # 3. All 6 Animations iconic poses (2x3 grid)
    anim_shots = [
        ("Idle",             11, 0, (1.15, -2.65, 0.80), (0, 0, 0.58)),
        ("Run",               7, 1, (1.55, -2.40, 0.84), (0, 0, 0.58)),
        ("Grabbed_Struggle",  7, 2, (1.00, -2.70, 0.88), (0, 0, 0.60)),
        ("Work",             16, 5, (1.55, -2.40, 0.82), (0, 0, 0.56)),
        ("Slack_Sleep",      16, 6, (1.15, -2.50, 0.76), (0, 0, 0.52)),
        ("GetUp",            17, 1, (1.45, -2.50, 0.86), (0, 0, 0.62)),
    ]
    a_cell = 440
    a_sheet = np.zeros((a_cell * 2, a_cell * 3, 4), dtype=np.float32)
    for idx, (aname, fr, expr, cpos, ctgt) in enumerate(anim_shots):
        arm_obj.animation_data.action = acts[aname]
        bpy.context.scene.frame_set(fr)
        set_face_expression(mat_face, expr)
        st_val = 0.30 if aname == "Grabbed_Struggle" else 0.0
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
    p_anim = os.path.join(PREVIEW_DIR, "Preview_Animations.png")
    save_sheet_png(a_sheet, p_anim)

    # Save versioned copies into Versions/<VERSION>/
    shutil.copy2(p_turn, os.path.join(VER_DIR, f"Preview_Turnaround_{VERSION}.png"))
    shutil.copy2(p_expr, os.path.join(VER_DIR, f"Preview_Expressions_{VERSION}.png"))
    shutil.copy2(p_anim, os.path.join(VER_DIR, f"Preview_Animations_{VERSION}.png"))
    print(f"[Preview] Saved all 3 studio preview sheets (+ archived to Versions/{VERSION}/)")


# ---------------------------------------------------------------------------
# 10. SAVE .BLEND, ARCHIVE VERSION, & EXPORT UNITY-READY .FBX
# ---------------------------------------------------------------------------
def save_and_export(arm_obj, body, decal, sprout):
    bpy.ops.file.pack_all()
    blend_path = os.path.join(ART_DIR, "Tuanzi_Base.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    shutil.copy2(blend_path, os.path.join(VER_DIR, f"Tuanzi_Base_{VERSION}.blend"))
    shutil.copy2(os.path.join(SCRIPT_DIR, "build_tuanzi.py"), os.path.join(VER_DIR, f"build_tuanzi_{VERSION}.py"))
    shutil.copy2(os.path.join(SCRIPT_DIR, "generate_textures.py"), os.path.join(VER_DIR, f"generate_textures_{VERSION}.py"))
    print(f"[Save] Saved {blend_path} (+ archived {VERSION})")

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
    shutil.copy2(fbx_path, os.path.join(VER_DIR, f"Tuanzi_Base_{VERSION}.fbx"))
    print(f"[Export] Exported Unity-ready FBX ({VERSION}): {fbx_path}")


def main():
    print(f"=== Building Tuanzi {VERSION} ===")
    clear_scene()
    body, head_vert_count = build_tuanzi_body()
    decal = build_face_decal(body)
    sprout = build_sprout()
    add_blendshapes(body, decal)
    arm_obj = build_armature()
    bind_and_weight_meshes(arm_obj, body, head_vert_count, decal, sprout)
    _, mat_face, _ = setup_materials(body, decal, sprout)
    acts = build_animations(arm_obj)

    total_tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in (body, decal, sprout))
    print(f"[Summary] {VERSION} Total Character Triangles: {total_tris}")

    render_all_previews(arm_obj, body, decal, mat_face, acts)
    save_and_export(arm_obj, body, decal, sprout)
    print(f"[Done] Tuanzi {VERSION} complete!")


if __name__ == "__main__":
    main()
