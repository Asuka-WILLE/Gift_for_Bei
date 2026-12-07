"""
Shared stylized chibi art pipeline for 《唐唐笨笨团团镇》 Art_Pack1 (S3).
- Generates a rich 512x512 8x4 gradient palette texture (T_Pack1_Palette.png) so all Pack1
  buildings, environment props, and accessories share 1-2 URP SoftToon materials (insane batching!)
  while looking richly hand-painted with subtle top-to-bottom warm/cool gradients.
- Provides tactile rounded/beveled chibi modeling helpers (zero sharp realistic edges!),
  exact UV swatch mapping, EEVEE studio 4-view + 1m Tuanzi scale photography, and Unity FBX export.
"""
import os
import math
import shutil
import numpy as np
import bpy
import bmesh
from mathutils import Vector, Euler, Matrix

VERSION = os.environ.get("PACK1_VERSION", "v1.0")

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "..", ".."))
PACK_DIR = os.path.join(PROJECT_ROOT, "ArtSource", "Pack1")
TEX_DIR = os.path.join(PACK_DIR, "Textures")
PREVIEW_DIR = os.path.join(PACK_DIR, "Previews")
VER_DIR = os.path.join(PACK_DIR, "Versions", VERSION)
UNITY_PACK_DIR = os.path.join(PROJECT_ROOT, "UnityExport", "Pack1")
TUANZI_BLEND_PATH = os.path.join(PROJECT_ROOT, "ArtSource", "Characters", "Tuanzi", "Tuanzi_Base.blend")

for d in (
    PACK_DIR, TEX_DIR, PREVIEW_DIR, VER_DIR,
    os.path.join(UNITY_PACK_DIR, "Textures"),
    os.path.join(UNITY_PACK_DIR, "Buildings"),
    os.path.join(UNITY_PACK_DIR, "Environment"),
    os.path.join(UNITY_PACK_DIR, "Accessories"),
):
    os.makedirs(d, exist_ok=True)


# ---------------------------------------------------------------------------
# 1. COZY PASTEL / CANDY-WOOD GRADIENT PALETTE (8 cols x 4 rows = 32 swatches)
#    Each entry: name -> (bottom_rgb_srgb, top_rgb_srgb)
# ---------------------------------------------------------------------------
SWATCH_LIST = [
    # Row 0: Warm Walls, Plasters, Woods
    ("cream_wall",      (0.92, 0.87, 0.77), (0.99, 0.96, 0.89)),  # 0  Milky cream stucco
    ("butter_wall",     (0.95, 0.84, 0.62), (1.00, 0.93, 0.76)),  # 1  Warm bakery butter cream
    ("wood_light",      (0.76, 0.56, 0.36), (0.88, 0.70, 0.48)),  # 2  Honey pine wood
    ("wood_mid",        (0.58, 0.38, 0.23), (0.72, 0.50, 0.33)),  # 3  Warm oak beams
    ("wood_dark",       (0.40, 0.25, 0.16), (0.53, 0.35, 0.23)),  # 4  Rich cocoa timber / doors
    ("bark_brown",      (0.45, 0.30, 0.20), (0.58, 0.41, 0.29)),  # 5  Tree bark & logs
    ("log_cut",         (0.84, 0.71, 0.52), (0.94, 0.84, 0.66)),  # 6  Fresh cut log end
    ("soil_warm",       (0.48, 0.34, 0.23), (0.60, 0.44, 0.31)),  # 7  Plump tilled farm soil

    # Row 1: Roofs, Accents, Textiles
    ("mushroom_red",    (0.84, 0.28, 0.27), (0.97, 0.42, 0.38)),  # 8  Cozy strawberry-red mushroom cap
    ("roof_caramel",    (0.68, 0.37, 0.24), (0.84, 0.52, 0.35)),  # 9  Warm caramel bakery roof
    ("awning_red",      (0.88, 0.32, 0.34), (0.98, 0.46, 0.46)),  # 10 Candy red stripe / ribbon
    ("white_clean",     (0.90, 0.91, 0.93), (0.99, 0.99, 0.99)),  # 11 Pure cream-white spots/chef hat/petals
    ("brick_warm",      (0.76, 0.46, 0.38), (0.88, 0.58, 0.48)),  # 12 Cozy chimney terracotta brick
    ("stone_light",     (0.76, 0.77, 0.79), (0.88, 0.89, 0.90)),  # 13 Pastel cobblestone light
    ("stone_mid",       (0.62, 0.65, 0.68), (0.76, 0.78, 0.81)),  # 14 Pastel boulder mid
    ("stone_warm",      (0.84, 0.80, 0.72), (0.94, 0.91, 0.84)),  # 15 Cream plaza paving stone

    # Row 2: Foliage, Grass, Wheat, Flowers
    ("grass_bright",    (0.46, 0.76, 0.38), (0.64, 0.89, 0.52)),  # 16 Sunny pastel grass
    ("pine_deep",       (0.24, 0.54, 0.36), (0.38, 0.70, 0.48)),  # 17 Lush pine lower tier
    ("pine_mid",        (0.32, 0.65, 0.40), (0.48, 0.80, 0.52)),  # 18 Lush pine mid tier
    ("pine_tip",        (0.46, 0.78, 0.42), (0.66, 0.91, 0.54)),  # 19 Fresh sunny leaf tip
    ("sprout_green",    (0.40, 0.78, 0.28), (0.68, 0.94, 0.42)),  # 20 Iconic Tuanzi sprout green
    ("clover_green",    (0.30, 0.74, 0.38), (0.56, 0.90, 0.52)),  # 21 Lucky clover vibrant green
    ("wheat_gold",      (0.86, 0.68, 0.25), (0.99, 0.86, 0.42)),  # 22 Ripe plump golden wheat
    ("straw_hat",       (0.88, 0.74, 0.42), (0.98, 0.87, 0.58)),  # 23 Woven farmer straw hat

    # Row 3: Props, Bakery Goods, Metals, Flags, Glow
    ("bread_crust",     (0.78, 0.48, 0.22), (0.94, 0.68, 0.34)),  # 24 Toasty golden croissant / loaf
    ("hardhat_yellow",  (0.95, 0.74, 0.14), (1.00, 0.88, 0.32)),  # 25 Cheerful safety hardhat yellow
    ("metal_soft",      (0.58, 0.64, 0.72), (0.78, 0.83, 0.90)),  # 26 Cartoon axe blade / bell metal
    ("gold_bell",       (0.88, 0.68, 0.22), (1.00, 0.86, 0.40)),  # 27 Town plaza golden bell / daisy center
    ("sky_pastel",      (0.46, 0.76, 0.95), (0.68, 0.89, 1.00)),  # 28 Pastel sky banner / water bucket
    ("sakura_pink",     (0.94, 0.60, 0.70), (1.00, 0.78, 0.85)),  # 29 Cozy pink flowers / banners
    ("window_frame",    (0.56, 0.38, 0.26), (0.68, 0.48, 0.34)),  # 30 Window trim
    ("window_glow",     (1.00, 0.88, 0.52), (1.00, 0.96, 0.78)),  # 31 Warm glowing window glass
]

SWATCH_INDEX = {name: i for i, (name, _, _) in enumerate(SWATCH_LIST)}
PALETTE_COLS = 8
PALETTE_ROWS = 4
PALETTE_PATH = os.path.join(TEX_DIR, "T_Pack1_Palette.png")


def ensure_palette_texture():
    """Generate the 512x512 stylized gradient palette PNG and copy to UnityExport."""
    w, h = 512, 512
    cw, ch = w // PALETTE_COLS, h // PALETTE_ROWS
    arr = np.ones((h, w, 4), dtype=np.float32)

    for idx, (_, c_bot, c_top) in enumerate(SWATCH_LIST):
        col = idx % PALETTE_COLS
        row = idx // PALETTE_COLS
        # Row 0 at TOP in image space -> in Blender bottom-up pixels, y_start = (ROWS - 1 - row) * ch
        y0 = (PALETTE_ROWS - 1 - row) * ch
        x0 = col * cw
        for dy in range(ch):
            t = dy / max(1, ch - 1)
            # Smooth gentle curve for soft painterly gradient
            ts = t * t * (3.0 - 2.0 * t)
            r = c_bot[0] * (1.0 - ts) + c_top[0] * ts
            g = c_bot[1] * (1.0 - ts) + c_top[1] * ts
            b = c_bot[2] * (1.0 - ts) + c_top[2] * ts
            arr[y0 + dy, x0:x0 + cw, 0] = r
            arr[y0 + dy, x0:x0 + cw, 1] = g
            arr[y0 + dy, x0:x0 + cw, 2] = b
            arr[y0 + dy, x0:x0 + cw, 3] = 1.0

    img = bpy.data.images.new("T_Pack1_Palette.png", width=w, height=h, alpha=True)
    img.colorspace_settings.name = 'sRGB'
    img.pixels.foreach_set(arr.ravel())
    img.filepath_raw = PALETTE_PATH
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)

    shutil.copy2(PALETTE_PATH, os.path.join(UNITY_PACK_DIR, "Textures", "T_Pack1_Palette.png"))
    return PALETTE_PATH


def get_or_create_pack1_materials():
    """Create shared M_Pack1_Palette (opaque soft-matte) and M_Pack1_WindowGlow (warm emissive)."""
    if not os.path.exists(PALETTE_PATH):
        ensure_palette_texture()

    def get_bsdf(mat):
        for n in mat.node_tree.nodes:
            if n.type == 'BSDF_PRINCIPLED':
                return n
        return None

    mat_main = bpy.data.materials.get("M_Pack1_Palette")
    if mat_main is None:
        mat_main = bpy.data.materials.new("M_Pack1_Palette")
        nt = mat_main.node_tree
        bsdf = get_bsdf(mat_main)
        tex = nt.nodes.new('ShaderNodeTexImage')
        img = bpy.data.images.load(PALETTE_PATH, check_existing=True)
        img.colorspace_settings.name = 'sRGB'
        tex.image = img
        tex.extension = 'EXTEND'
        nt.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
        bsdf.inputs['Roughness'].default_value = 0.62
        if 'Specular IOR Level' in bsdf.inputs:
            bsdf.inputs['Specular IOR Level'].default_value = 0.22

    mat_glow = bpy.data.materials.get("M_Pack1_WindowGlow")
    if mat_glow is None:
        mat_glow = bpy.data.materials.new("M_Pack1_WindowGlow")
        nt = mat_glow.node_tree
        bsdf = get_bsdf(mat_glow)
        bsdf.inputs['Base Color'].default_value = (1.0, 0.92, 0.64, 1.0)
        bsdf.inputs['Roughness'].default_value = 0.25
        if 'Emission Color' in bsdf.inputs:
            bsdf.inputs['Emission Color'].default_value = (1.0, 0.88, 0.52, 1.0)
            bsdf.inputs['Emission Strength'].default_value = 1.35

    return mat_main, mat_glow


def swatch_uv_box(swatch_name):
    """Return safe inner UV rect (u0, v0, u1, v1) inside the 8x4 palette swatch."""
    idx = SWATCH_INDEX[swatch_name]
    col = idx % PALETTE_COLS
    row = idx // PALETTE_COLS
    du = 1.0 / PALETTE_COLS
    dv = 1.0 / PALETTE_ROWS
    pad_u = du * 0.14
    pad_v = dv * 0.10
    u0 = col * du + pad_u
    u1 = (col + 1) * du - pad_u
    v0 = (PALETTE_ROWS - 1 - row) * dv + pad_v
    v1 = (PALETTE_ROWS - row) * dv - pad_v
    return u0, v0, u1, v1


# ---------------------------------------------------------------------------
# 2. CHIBI ROUNDED MODELING HELPERS (bmesh-based, clean UVs & smooth shading)
# ---------------------------------------------------------------------------
class ChibiBuilder:
    """Accumulates rounded stylized parts with per-part gradient palette UVs into one clean mesh."""

    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.uv_layer = self.bm.loops.layers.uv.new("UVMap")
        self.mat_main, self.mat_glow = get_or_create_pack1_materials()

    def _finish_faces(self, faces, swatch_name, mat_index=0, z_min=None, z_max=None):
        u0, v0, u1, v1 = swatch_uv_box(swatch_name)
        u_mid = 0.5 * (u0 + u1)

        if z_min is None or z_max is None:
            zs = [v.co.z for f in faces for v in f.verts]
            z_min = min(zs) if zs else 0.0
            z_max = max(zs) if zs else 1.0
        span = max(1e-4, z_max - z_min)

        for f in faces:
            f.smooth = True
            f.material_index = mat_index
            for loop in f.loops:
                tz = max(0.0, min(1.0, (loop.vert.co.z - z_min) / span))
                loop[self.uv_layer].uv = (u_mid, v0 + (v1 - v0) * tz)

    def _transform_verts(self, verts, loc=(0, 0, 0), rot_deg=(0, 0, 0), scale=(1, 1, 1)):
        m_rot = Euler([math.radians(a) for a in rot_deg], 'XYZ').to_matrix().to_4x4()
        m_sca = Matrix.Diagonal((scale[0], scale[1], scale[2], 1.0))
        m_loc = Matrix.Translation(Vector(loc))
        mat = m_loc @ m_rot @ m_sca
        bmesh.ops.transform(self.bm, matrix=mat, verts=verts)

    def add_rounded_box(self, size, loc=(0, 0, 0), rot_deg=(0, 0, 0), bevel=0.05, segments=3,
                        swatch="cream_wall", mat_index=0, taper_top=1.0):
        """Chunky pillowy rounded box (zero harsh 90-degree edges!)."""
        res = bmesh.ops.create_cube(self.bm, size=1.0)
        verts = res['verts']
        sx, sy, sz = size
        for v in verts:
            t_top = 1.0 if v.co.z > 0 else 0.0
            tp = 1.0 + (taper_top - 1.0) * t_top
            v.co = Vector((v.co.x * sx * tp, v.co.y * sy * tp, v.co.z * sz))

        edges = list({e for v in verts for e in v.link_edges})
        max_bev = min(sx, sy, sz) * 0.42
        bev_w = min(bevel, max_bev)
        if bev_w > 1e-4:
            bev = bmesh.ops.bevel(
                self.bm,
                geom=edges,
                offset=bev_w,
                offset_type='OFFSET',
                segments=segments,
                profile=0.55,
                affect='EDGES',
                clamp_overlap=True,
            )
            verts = [v for v in (set(verts) | set(bev['verts'])) if v.is_valid]

        faces = list({f for v in verts for f in v.link_faces})
        self._transform_verts(verts, loc=loc, rot_deg=rot_deg)
        bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        self._finish_faces(faces, swatch, mat_index=mat_index)
        return verts

    def add_sphere(self, radius=(0.5, 0.5, 0.5), loc=(0, 0, 0), rot_deg=(0, 0, 0),
                   u_segs=20, v_segs=14, swatch="cream_wall", mat_index=0):
        if isinstance(radius, (int, float)):
            radius = (radius, radius, radius)
        res = bmesh.ops.create_uvsphere(self.bm, u_segments=u_segs, v_segments=v_segs, radius=1.0)
        verts = res['verts']
        faces = list({f for v in verts for f in v.link_faces})
        self._transform_verts(verts, loc=loc, rot_deg=rot_deg, scale=radius)
        bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        self._finish_faces(faces, swatch, mat_index=mat_index)
        return verts

    def add_cylinder(self, r_bot=0.5, r_top=0.5, height=1.0, segs=20, loc=(0, 0, 0),
                     rot_deg=(0, 0, 0), bevel_caps=0.03, swatch="wood_mid", mat_index=0):
        res = bmesh.ops.create_cone(
            self.bm,
            cap_ends=True,
            cap_tris=False,
            segments=segs,
            radius1=r_bot,
            radius2=r_top,
            depth=height,
        )
        verts = res['verts']
        if bevel_caps > 1e-4 and r_bot > bevel_caps * 1.6 and r_top > bevel_caps * 1.6:
            cap_edges = [e for e in {e for v in verts for e in v.link_edges}
                         if abs(e.verts[0].co.z - e.verts[1].co.z) < 1e-3]
            if cap_edges:
                bev = bmesh.ops.bevel(
                    self.bm, geom=cap_edges, offset=min(bevel_caps, height * 0.3),
                    offset_type='OFFSET', segments=2, profile=0.55, affect='EDGES', clamp_overlap=True
                )
                verts = [v for v in (set(verts) | set(bev['verts'])) if v.is_valid]

        faces = list({f for v in verts for f in v.link_faces})
        self._transform_verts(verts, loc=loc, rot_deg=rot_deg)
        bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        self._finish_faces(faces, swatch, mat_index=mat_index)
        return verts

    def add_capsule(self, p0, p1, r0, r1, segs=16, hemi=4, swatch="wood_light", mat_index=0):
        """Plump rounded pill/capsule between p0 and p1."""
        p0, p1 = Vector(p0), Vector(p1)
        axis = p1 - p0
        length = axis.length
        if length < 1e-5:
            return self.add_sphere(r0, loc=p0, swatch=swatch, mat_index=mat_index)

        z_dir = axis / length
        ref = Vector((0, 1, 0)) if abs(z_dir.y) < 0.9 else Vector((1, 0, 0))
        x_dir = ref.cross(z_dir).normalized()
        y_dir = z_dir.cross(x_dir).normalized()

        def pt(center, z_off, rad, a):
            return center + z_dir * z_off + (x_dir * math.cos(a) + y_dir * math.sin(a)) * rad

        rings = []
        v_bot = self.bm.verts.new(p0 - z_dir * r0)
        for i in range(1, hemi):
            ang = -math.pi * 0.5 + (math.pi * 0.5) * (i / hemi)
            rings.append([self.bm.verts.new(pt(p0, r0 * math.sin(ang), r0 * math.cos(ang), 2 * math.pi * s / segs)) for s in range(segs)])
        for t in (0.0, 0.5, 1.0):
            c = p0.lerp(p1, t)
            r = r0 * (1.0 - t) + r1 * t
            rings.append([self.bm.verts.new(pt(c, 0.0, r, 2 * math.pi * s / segs)) for s in range(segs)])
        for i in range(1, hemi):
            ang = (math.pi * 0.5) * (i / hemi)
            rings.append([self.bm.verts.new(pt(p1, r1 * math.sin(ang), r1 * math.cos(ang), 2 * math.pi * s / segs)) for s in range(segs)])
        v_top = self.bm.verts.new(p1 + z_dir * r1)

        faces = []
        for s in range(segs):
            sn = (s + 1) % segs
            faces.append(self.bm.faces.new((v_bot, rings[0][sn], rings[0][s])))
        for i in range(len(rings) - 1):
            ra, rb = rings[i], rings[i + 1]
            for s in range(segs):
                sn = (s + 1) % segs
                faces.append(self.bm.faces.new((ra[s], ra[sn], rb[sn], rb[s])))
        for s in range(segs):
            sn = (s + 1) % segs
            faces.append(self.bm.faces.new((rings[-1][s], rings[-1][sn], v_top)))

        bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        self._finish_faces(faces, swatch, mat_index=mat_index)
        return [v for r in rings for v in r] + [v_bot, v_top]

    def add_lathe(self, profile_rz, segs=24, loc=(0, 0, 0), rot_deg=(0, 0, 0), scale=(1, 1, 1),
                  cap_bottom=True, cap_top=True, swatch="mushroom_red", mat_index=0):
        """Revolve a list of (radius, z) tuples into a plump rounded dome, roof, hat, or mushroom cap."""
        rings = []
        all_verts = []
        for r, z in profile_rz:
            if r < 1e-4:
                v = self.bm.verts.new((0.0, 0.0, z))
                rings.append([v])
                all_verts.append(v)
            else:
                ring = [self.bm.verts.new((r * math.cos(2 * math.pi * s / segs),
                                           r * math.sin(2 * math.pi * s / segs), z)) for s in range(segs)]
                rings.append(ring)
                all_verts.extend(ring)

        faces = []
        for i in range(len(rings) - 1):
            ra, rb = rings[i], rings[i + 1]
            if len(ra) == 1 and len(rb) == segs:
                for s in range(segs):
                    sn = (s + 1) % segs
                    faces.append(self.bm.faces.new((ra[0], rb[sn], rb[s])))
            elif len(ra) == segs and len(rb) == 1:
                for s in range(segs):
                    sn = (s + 1) % segs
                    faces.append(self.bm.faces.new((ra[s], ra[sn], rb[0])))
            elif len(ra) == segs and len(rb) == segs:
                for s in range(segs):
                    sn = (s + 1) % segs
                    faces.append(self.bm.faces.new((ra[s], ra[sn], rb[sn], rb[s])))

        if cap_bottom and len(rings[0]) == segs:
            faces.append(self.bm.faces.new(list(reversed(rings[0]))))
        if cap_top and len(rings[-1]) == segs:
            faces.append(self.bm.faces.new(rings[-1]))

        self._transform_verts(all_verts, loc=loc, rot_deg=rot_deg, scale=scale)
        bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        self._finish_faces(faces, swatch, mat_index=mat_index)
        return all_verts

    def add_torus(self, major_r=0.4, minor_r=0.08, major_segs=24, minor_segs=10,
                  loc=(0, 0, 0), rot_deg=(0, 0, 0), scale=(1, 1, 1), swatch="wood_mid", mat_index=0):
        rings = []
        all_verts = []
        for i in range(major_segs):
            a = 2.0 * math.pi * i / major_segs
            ca, sa = math.cos(a), math.sin(a)
            ring = []
            for j in range(minor_segs):
                b = 2.0 * math.pi * j / minor_segs
                r = major_r + minor_r * math.cos(b)
                z = minor_r * math.sin(b)
                v = self.bm.verts.new((r * ca, r * sa, z))
                ring.append(v)
                all_verts.append(v)
            rings.append(ring)

        faces = []
        for i in range(major_segs):
            ra, rb = rings[i], rings[(i + 1) % major_segs]
            for j in range(minor_segs):
                jn = (j + 1) % minor_segs
                faces.append(self.bm.faces.new((ra[j], rb[j], rb[jn], ra[jn])))

        self._transform_verts(all_verts, loc=loc, rot_deg=rot_deg, scale=scale)
        bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        self._finish_faces(faces, swatch, mat_index=mat_index)
        return all_verts

    def add_plump_leaf(self, origin, length, max_w, max_thick, tilt_deg, yaw_deg, roll_deg=0.0,
                       arch_h=0.04, swatch="sprout_green"):
        """Iconic jelly-bean rounded chibi leaf matching Tuanzi's head sprout style."""
        origin = Vector(origin)
        rot = Euler((math.radians(roll_deg), math.radians(tilt_deg), math.radians(yaw_deg)), 'XYZ').to_matrix()

        u_steps = 9
        c_sides = 10
        rings = []
        all_verts = []
        v_base = self.bm.verts.new(origin)
        all_verts.append(v_base)

        for i in range(1, u_steps):
            t = i / u_steps
            w = max_w * (math.sin(t * math.pi) ** 0.52) * (0.74 + 0.32 * t)
            th = max_thick * (math.sin(t * math.pi) ** 0.58)
            lx = t * length
            lz = arch_h * math.sin(t * math.pi * 0.85) - 0.01 * (t ** 2)
            ring = []
            for s in range(c_sides):
                ang = 2.0 * math.pi * s / c_sides
                py = w * math.cos(ang)
                pz = th * math.sin(ang)
                v = self.bm.verts.new(origin + (rot @ Vector((lx, py, lz + pz))))
                ring.append(v)
                all_verts.append(v)
            rings.append(ring)

        tip_local = Vector((length, 0.0, arch_h * math.sin(math.pi * 0.85) - 0.01))
        v_tip = self.bm.verts.new(origin + (rot @ tip_local))
        all_verts.append(v_tip)

        faces = []
        for s in range(c_sides):
            sn = (s + 1) % c_sides
            faces.append(self.bm.faces.new((v_base, rings[0][s], rings[0][sn])))
        for i in range(len(rings) - 1):
            ra, rb = rings[i], rings[i + 1]
            for s in range(c_sides):
                sn = (s + 1) % c_sides
                faces.append(self.bm.faces.new((ra[s], rb[s], rb[sn], ra[sn])))
        for s in range(c_sides):
            sn = (s + 1) % c_sides
            faces.append(self.bm.faces.new((rings[-1][s], v_tip, rings[-1][sn])))

        bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        self._finish_faces(faces, swatch, mat_index=0)
        return all_verts

    def build_object(self, ground_to_zero=True):
        """Finalize bmesh into a clean Blender Mesh Object with materials attached."""
        if ground_to_zero and len(self.bm.verts) > 0:
            min_z = min(v.co.z for v in self.bm.verts)
            if abs(min_z) > 1e-4:
                bmesh.ops.translate(self.bm, vec=(0.0, 0.0, -min_z), verts=self.bm.verts)

        mesh = bpy.data.meshes.new(f"{self.name}_Mesh")
        self.bm.to_mesh(mesh)
        self.bm.free()

        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        obj.data.materials.append(self.mat_main)
        obj.data.materials.append(self.mat_glow)

        n = len(mesh.polygons)
        if n > 0:
            mesh.polygons.foreach_set("use_smooth", [True] * n)
        mesh.update()

        tris = sum(len(p.vertices) - 2 for p in mesh.polygons)
        xs = [v.co.x for v in mesh.vertices]
        ys = [v.co.y for v in mesh.vertices]
        zs = [v.co.z for v in mesh.vertices]
        print(f"[Pack1] Built {self.name}: {tris} tris, size=({max(xs)-min(xs):.2f} x {max(ys)-min(ys):.2f} x {max(zs)-min(zs):.2f}m)")
        return obj


# ---------------------------------------------------------------------------
# 3. FBX EXPORT & STUDIO RENDERING HELPERS
# ---------------------------------------------------------------------------
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def export_unity_fbx(obj, category_folder):
    """Export single asset cleanly to UnityExport/Pack1/<category>/<name>.fbx (+ archive)."""
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    saved_loc = obj.location.copy()
    saved_rot = obj.rotation_euler.copy()
    obj.location = (0.0, 0.0, 0.0)
    obj.rotation_euler = (0.0, 0.0, 0.0)

    out_dir = os.path.join(UNITY_PACK_DIR, category_folder)
    os.makedirs(out_dir, exist_ok=True)
    fbx_path = os.path.join(out_dir, f"{obj.name}.fbx")

    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        object_types={'MESH'},
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
        bake_anim=False,
        path_mode='RELATIVE',
        embed_textures=False,
    )

    ver_cat = os.path.join(VER_DIR, category_folder)
    os.makedirs(ver_cat, exist_ok=True)
    shutil.copy2(fbx_path, os.path.join(ver_cat, f"{obj.name}_{VERSION}.fbx"))

    obj.location = saved_loc
    obj.rotation_euler = saved_rot
    return fbx_path


def append_tuanzi_reference(location=(0.0, 0.0, 0.0), rot_z_deg=0.0):
    """Load real v1.4 Tuanzi (1.0m tall) from Tuanzi_Base.blend for 1:1 scale & accessory fitting."""
    with bpy.data.libraries.load(TUANZI_BLEND_PATH, link=False) as (data_from, data_to):
        data_to.objects = [n for n in data_from.objects if n in ("Tuanzi_Rig", "Tuanzi_Body", "Tuanzi_FaceDecal", "Tuanzi_Sprout")]

    objs = []
    rig = None
    for o in data_to.objects:
        if o is None:
            continue
        bpy.context.scene.collection.objects.link(o)
        objs.append(o)
        if o.type == 'ARMATURE':
            rig = o
            if o.animation_data:
                o.animation_data.action = None
                for tr in o.animation_data.nla_tracks:
                    tr.mute = True
            for pb in o.pose.bones:
                pb.location = (0, 0, 0)
                pb.rotation_euler = (0, 0, 0)
                pb.scale = (1, 1, 1)

    if rig is not None:
        rig.location = Vector(location)
        rig.rotation_euler = Euler((0.0, 0.0, math.radians(rot_z_deg)), 'XYZ')
    bpy.context.view_layer.update()
    return rig, objs


def setup_studio(floor_radius=12.0, floor_color=(0.58, 0.85, 0.56, 1.0)):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.image_settings.file_format = 'PNG'
    scene.render.film_transparent = False

    world = bpy.data.worlds.new("Pack1StudioWorld")
    scene.world = world
    for n in world.node_tree.nodes:
        if n.type == 'BACKGROUND':
            n.inputs['Color'].default_value = (0.76, 0.89, 0.99, 1.0)
            n.inputs['Strength'].default_value = 0.82

    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.exposure = 0.36

    bpy.ops.mesh.primitive_cylinder_add(vertices=64, radius=floor_radius, depth=0.06, location=(0, 0, -0.03))
    floor = bpy.context.active_object
    floor.name = "_Studio_Floor"
    mat_fl = bpy.data.materials.new("_Studio_Floor_Mat")
    for n in mat_fl.node_tree.nodes:
        if n.type == 'BSDF_PRINCIPLED':
            n.inputs['Base Color'].default_value = floor_color
            n.inputs['Roughness'].default_value = 0.90
    floor.data.materials.append(mat_fl)

    def add_light(name, ltype, energy, loc, rot_deg, color=(1, 1, 1), size=6.0):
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

    l1 = add_light("_SunKey", 'SUN', 2.4, (4, -6, 8), (46, 0, 32), (1.0, 0.98, 0.94))
    l2 = add_light("_Fill", 'AREA', 380, (-6, -5, 4.5), (62, 0, -45), (0.88, 0.95, 1.0), size=8.0)
    l3 = add_light("_Rim", 'AREA', 420, (0, 7, 6.0), (130, 0, 0), (1.0, 0.97, 0.90), size=7.0)

    cam_data = bpy.data.cameras.new("_Studio_Cam")
    cam_data.lens = 58.0
    cam_obj = bpy.data.objects.new("_Studio_Cam", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj
    return [floor, l1, l2, l3, cam_obj], cam_obj


def aim_camera(cam_obj, cam_pos, target, lens=58.0):
    cam_obj.data.lens = lens
    cam_obj.location = Vector(cam_pos)
    direction = Vector(target) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()


def render_to_numpy(res_x, res_y, tmp_path):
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

    ver_copy = os.path.join(VER_DIR, os.path.basename(filepath).replace(".png", f"_{VERSION}.png"))
    shutil.copy2(filepath, ver_copy)
    print(f"[Preview] Saved {filepath} (+ archived {VERSION})")
