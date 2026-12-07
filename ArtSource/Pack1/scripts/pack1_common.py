"""
Shared stylized chibi art pipeline for 《唐唐笨笨团团镇》 Art_Pack1 (S3 v2.0).
- Generates a rich 1024x1024 8x8 (64-swatch) gradient palette texture (T_Pack1_Palette.png) so all
  200+ Pack1 buildings, roads, lamps, greenery, flowers, street props, terrain, and profession
  accessories share just 3 URP SoftToon materials (M_Pack1_Palette, M_Pack1_WindowGlow,
  M_Pack1_FairyGlow) for blistering GPU Instancing batching while looking richly hand-painted!
- Provides tactile rounded/beveled chibi modeling & architectural helpers (doors, windows,
  shutters, chimneys, curved shepherd-hook tubes, scalloped domes, picket fences, flower tufts),
  exact UV swatch mapping, EEVEE studio multi-view + 1m Tuanzi scale photography, and Unity FBX export.
"""
import os
import math
import shutil
import numpy as np
import bpy
import bmesh
from mathutils import Vector, Euler, Matrix

VERSION = os.environ.get("PACK1_VERSION", "v2.0")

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
    os.path.join(UNITY_PACK_DIR, "Environment", "Roads"),
    os.path.join(UNITY_PACK_DIR, "Environment", "Lamps"),
    os.path.join(UNITY_PACK_DIR, "Environment", "Greenery"),
    os.path.join(UNITY_PACK_DIR, "Environment", "Flowers"),
    os.path.join(UNITY_PACK_DIR, "Environment", "StreetProps"),
    os.path.join(UNITY_PACK_DIR, "Environment", "Terrain"),
    os.path.join(UNITY_PACK_DIR, "Accessories"),
):
    os.makedirs(d, exist_ok=True)


# ---------------------------------------------------------------------------
# 1. COZY PASTEL / CANDY-WOOD GRADIENT PALETTE (8 cols x 8 rows = 64 swatches)
#    Each entry: name -> (bottom_rgb_srgb, top_rgb_srgb)
#    Rows 0..3 preserve ALL v1.x swatch names for 100% compatibility.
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

    # Row 1: Roofs, Accents, Textiles, Stones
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

    # Row 4: v2.0 Fairy Roofs & Pastel Cottage Walls
    ("mushroom_teal",   (0.24, 0.64, 0.68), (0.42, 0.82, 0.84)),  # 32 Fairy aqua-teal mushroom cap
    ("mushroom_amber",  (0.90, 0.52, 0.22), (0.99, 0.70, 0.36)),  # 33 Honey-apricot amber cap
    ("mushroom_berry",  (0.62, 0.38, 0.74), (0.80, 0.56, 0.90)),  # 34 Lavender-berry fairy cap
    ("roof_slate",      (0.36, 0.48, 0.64), (0.54, 0.66, 0.82)),  # 35 Cozy blue-slate shingles
    ("roof_sage",       (0.38, 0.60, 0.46), (0.56, 0.76, 0.62)),  # 36 Soft sage-green roof / shutters
    ("roof_peach",      (0.88, 0.54, 0.44), (0.98, 0.70, 0.58)),  # 37 Warm pastel peach roof
    ("wall_mint",       (0.78, 0.92, 0.84), (0.90, 0.98, 0.92)),  # 38 Pastel mint cream stucco
    ("wall_peach",      (0.96, 0.84, 0.78), (1.00, 0.93, 0.88)),  # 39 Soft blush cream stucco

    # Row 5: v2.0 Flowers, Seasonal Foliage & Garden Blooms
    ("sakura_deep",     (0.92, 0.44, 0.58), (0.99, 0.68, 0.78)),  # 40 Rich sakura blossom pink
    ("maple_orange",    (0.90, 0.44, 0.18), (0.99, 0.66, 0.28)),  # 41 Autumn maple orange
    ("maple_red",       (0.82, 0.24, 0.22), (0.96, 0.40, 0.32)),  # 42 Autumn crimson maple
    ("lavender_purple", (0.58, 0.44, 0.82), (0.76, 0.64, 0.96)),  # 43 Dreamy lavender purple
    ("tulip_coral",     (0.94, 0.38, 0.36), (1.00, 0.58, 0.52)),  # 44 Vibrant coral tulip
    ("tulip_yellow",    (0.94, 0.76, 0.16), (1.00, 0.90, 0.36)),  # 45 Sunny tulip / sunflower petal
    ("rose_red",        (0.84, 0.18, 0.28), (0.96, 0.34, 0.44)),  # 46 Cozy rose crimson
    ("hedge_dark",      (0.18, 0.44, 0.26), (0.30, 0.60, 0.38)),  # 47 Deep trimmed garden hedge

    # Row 6: v2.0 Roads, Pavings, Water & Natural Terrain
    ("sandstone",       (0.84, 0.70, 0.48), (0.95, 0.84, 0.64)),  # 48 Warm sandstone flagstone
    ("moss_green",      (0.36, 0.58, 0.26), (0.54, 0.74, 0.38)),  # 49 Velvety forest moss
    ("water_clear",     (0.40, 0.80, 0.90), (0.64, 0.92, 0.98)),  # 50 Crystal pond aqua
    ("water_deep",      (0.20, 0.56, 0.74), (0.36, 0.74, 0.88)),  # 51 Deeper pond center
    ("crystal_cyan",    (0.30, 0.84, 0.92), (0.68, 0.98, 1.00)),  # 52 Glowing aqua crystal ore
    ("crystal_pink",    (0.90, 0.48, 0.76), (1.00, 0.76, 0.92)),  # 53 Rose quartz crystal
    ("brick_red",       (0.74, 0.34, 0.26), (0.88, 0.48, 0.38)),  # 54 Classic warm red paving brick
    ("plaza_cream",     (0.92, 0.89, 0.82), (0.99, 0.97, 0.93)),  # 55 Bright ivory checkerboard tile

    # Row 7: v2.0 Street Ironwork, Lanterns & Profession Costumes
    ("iron_dark",       (0.22, 0.26, 0.32), (0.36, 0.41, 0.48)),  # 56 Stylized soft charcoal wrought iron
    ("copper_warm",     (0.74, 0.46, 0.28), (0.90, 0.64, 0.42)),  # 57 Warm antique bronze/copper trim
    ("postman_blue",    (0.24, 0.48, 0.82), (0.42, 0.66, 0.95)),  # 58 Cheerful courier blue
    ("merchant_velvet", (0.58, 0.22, 0.36), (0.76, 0.34, 0.50)),  # 59 Rich plum-burgundy velvet
    ("leather_tan",     (0.62, 0.38, 0.20), (0.78, 0.54, 0.32)),  # 60 Warm stitched leather satchel
    ("candy_mint",      (0.46, 0.84, 0.74), (0.68, 0.95, 0.86)),  # 61 Pastel mint awning / tote bag
    ("fairy_glow",      (0.68, 0.98, 0.88), (0.88, 1.00, 0.96)),  # 62 Magical mint-aqua fairy glow
    ("sunflower_brown", (0.34, 0.20, 0.12), (0.48, 0.30, 0.18)),  # 63 Deep cocoa / sunflower disc
]

SWATCH_INDEX = {name: i for i, (name, _, _) in enumerate(SWATCH_LIST)}
PALETTE_COLS = 8
PALETTE_ROWS = 8
PALETTE_PATH = os.path.join(TEX_DIR, "T_Pack1_Palette.png")


def ensure_palette_texture(force_rebuild=False):
    """Generate the 1024x1024 8x8 stylized gradient palette PNG and copy to UnityExport."""
    w, h = 1024, 1024
    cw, ch = w // PALETTE_COLS, h // PALETTE_ROWS
    arr = np.ones((h, w, 4), dtype=np.float32)

    for idx, (_, c_bot, c_top) in enumerate(SWATCH_LIST):
        col = idx % PALETTE_COLS
        row = idx // PALETTE_COLS
        y0 = (PALETTE_ROWS - 1 - row) * ch
        x0 = col * cw
        for dy in range(ch):
            t = dy / max(1, ch - 1)
            ts = t * t * (3.0 - 2.0 * t)
            r = c_bot[0] * (1.0 - ts) + c_top[0] * ts
            g = c_bot[1] * (1.0 - ts) + c_top[1] * ts
            b = c_bot[2] * (1.0 - ts) + c_top[2] * ts
            arr[y0 + dy, x0:x0 + cw, 0] = r
            arr[y0 + dy, x0:x0 + cw, 1] = g
            arr[y0 + dy, x0:x0 + cw, 2] = b
            arr[y0 + dy, x0:x0 + cw, 3] = 1.0

    # Remove stale cached image in Blender memory if any
    old_img = bpy.data.images.get("T_Pack1_Palette.png")
    if old_img is not None:
        bpy.data.images.remove(old_img)

    img = bpy.data.images.new("T_Pack1_Palette.png", width=w, height=h, alpha=True)
    img.colorspace_settings.name = 'sRGB'
    img.pixels.foreach_set(arr.ravel())
    img.filepath_raw = PALETTE_PATH
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)

    shutil.copy2(PALETTE_PATH, os.path.join(UNITY_PACK_DIR, "Textures", "T_Pack1_Palette.png"))
    ver_tex = os.path.join(VER_DIR, "Textures")
    os.makedirs(ver_tex, exist_ok=True)
    shutil.copy2(PALETTE_PATH, os.path.join(ver_tex, f"T_Pack1_Palette_{VERSION}.png"))
    return PALETTE_PATH


def get_or_create_pack1_materials():
    """
    Create shared stylized materials:
      0: M_Pack1_Palette    (opaque soft candy-matte using 8x8 T_Pack1_Palette.png)
      1: M_Pack1_WindowGlow (warm golden emissive windows & street lamps)
      2: M_Pack1_FairyGlow  (soft mint-aqua emissive fairy lamps & crystals)
    """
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
        bsdf = get_bsdf(mat_glow)
        bsdf.inputs['Base Color'].default_value = (1.0, 0.90, 0.56, 1.0)
        bsdf.inputs['Roughness'].default_value = 0.22
        if 'Emission Color' in bsdf.inputs:
            bsdf.inputs['Emission Color'].default_value = (1.0, 0.84, 0.42, 1.0)
            bsdf.inputs['Emission Strength'].default_value = 2.25

    mat_fairy = bpy.data.materials.get("M_Pack1_FairyGlow")
    if mat_fairy is None:
        mat_fairy = bpy.data.materials.new("M_Pack1_FairyGlow")
        bsdf = get_bsdf(mat_fairy)
        bsdf.inputs['Base Color'].default_value = (0.72, 0.99, 0.88, 1.0)
        bsdf.inputs['Roughness'].default_value = 0.20
        if 'Emission Color' in bsdf.inputs:
            bsdf.inputs['Emission Color'].default_value = (0.56, 0.98, 0.84, 1.0)
            bsdf.inputs['Emission Strength'].default_value = 2.35

    return mat_main, mat_glow, mat_fairy


def swatch_uv_box(swatch_name):
    """Return safe inner UV rect (u0, v0, u1, v1) inside the 8x8 palette swatch."""
    idx = SWATCH_INDEX[swatch_name]
    col = idx % PALETTE_COLS
    row = idx // PALETTE_COLS
    du = 1.0 / PALETTE_COLS
    dv = 1.0 / PALETTE_ROWS
    pad_u = du * 0.14
    pad_v = dv * 0.12
    u0 = col * du + pad_u
    u1 = (col + 1) * du - pad_u
    v0 = (PALETTE_ROWS - 1 - row) * dv + pad_v
    v1 = (PALETTE_ROWS - row) * dv - pad_v
    return u0, v0, u1, v1


# ---------------------------------------------------------------------------
# 2. CHIBI ROUNDED MODELING & ARCHITECTURAL HELPERS
# ---------------------------------------------------------------------------
class ChibiBuilder:
    """Accumulates rounded stylized parts with per-part gradient palette UVs into one clean mesh."""

    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.uv_layer = self.bm.loops.layers.uv.new("UVMap")
        self.mat_main, self.mat_glow, self.mat_fairy = get_or_create_pack1_materials()
        self._used_mat_indices = {0}

    def _finish_faces(self, faces, swatch_name, mat_index=0, z_min=None, z_max=None):
        self._used_mat_indices.add(mat_index)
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

    def add_rounded_box(self, size, loc=(0, 0, 0), rot_deg=(0, 0, 0), bevel=0.06, segments=2,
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
                   u_segs=16, v_segs=12, swatch="cream_wall", mat_index=0):
        if isinstance(radius, (int, float)):
            radius = (radius, radius, radius)
        res = bmesh.ops.create_uvsphere(self.bm, u_segments=u_segs, v_segments=v_segs, radius=1.0)
        verts = res['verts']
        faces = list({f for v in verts for f in v.link_faces})
        self._transform_verts(verts, loc=loc, rot_deg=rot_deg, scale=radius)
        bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        self._finish_faces(faces, swatch, mat_index=mat_index)
        return verts

    def add_cylinder(self, r_bot=0.5, r_top=0.5, height=1.0, segs=18, loc=(0, 0, 0),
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

    def add_capsule(self, p0, p1, r0, r1, segs=12, hemi=3, swatch="wood_light", mat_index=0):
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

    def add_curved_tube(self, points, radii, segs=10, cap_ends=True, swatch="iron_dark", mat_index=0):
        """Smooth swept rounded tube along a polyline of 3D points with per-point radii."""
        pts = [Vector(p) for p in points]
        n_pts = len(pts)
        if n_pts < 2:
            return []
        if isinstance(radii, (int, float)):
            radii = [radii] * n_pts

        rings = []
        all_verts = []
        prev_x = None
        for i, (p, r) in enumerate(zip(pts, radii)):
            if i == 0:
                t = (pts[1] - pts[0]).normalized()
            elif i == n_pts - 1:
                t = (pts[-1] - pts[-2]).normalized()
            else:
                t = (pts[i + 1] - pts[i - 1]).normalized()
            if prev_x is None:
                ref = Vector((0, 1, 0)) if abs(t.y) < 0.9 else Vector((1, 0, 0))
                x_dir = ref.cross(t).normalized()
            else:
                # Parallel transport frame to prevent twist!
                x_dir = prev_x - t * prev_x.dot(t)
                if x_dir.length < 1e-4:
                    ref = Vector((0, 1, 0)) if abs(t.y) < 0.9 else Vector((1, 0, 0))
                    x_dir = ref.cross(t).normalized()
                else:
                    x_dir.normalize()
            y_dir = t.cross(x_dir).normalized()
            prev_x = x_dir

            ring = []
            for s in range(segs):
                ang = 2.0 * math.pi * s / segs
                v = self.bm.verts.new(p + (x_dir * math.cos(ang) + y_dir * math.sin(ang)) * r)
                ring.append(v)
                all_verts.append(v)
            rings.append(ring)

        faces = []
        for i in range(len(rings) - 1):
            ra, rb = rings[i], rings[i + 1]
            for s in range(segs):
                sn = (s + 1) % segs
                faces.append(self.bm.faces.new((ra[s], ra[sn], rb[sn], rb[s])))
        if cap_ends:
            v_start = self.bm.verts.new(pts[0])
            v_end = self.bm.verts.new(pts[-1])
            all_verts.extend([v_start, v_end])
            for s in range(segs):
                sn = (s + 1) % segs
                faces.append(self.bm.faces.new((v_start, rings[0][sn], rings[0][s])))
                faces.append(self.bm.faces.new((rings[-1][s], rings[-1][sn], v_end)))

        bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        self._finish_faces(faces, swatch, mat_index=mat_index)
        return all_verts

    def add_bezier_tube(self, p0, p1, p2, r0, r1, steps=9, segs=10, swatch="iron_dark", mat_index=0):
        """Quadratic Bezier smooth curved tube (ideal for wrought-iron lamp hooks, arches, branches)."""
        p0, p1, p2 = Vector(p0), Vector(p1), Vector(p2)
        pts, rads = [], []
        for i in range(steps + 1):
            t = i / steps
            mt = 1.0 - t
            pts.append(p0 * (mt * mt) + p1 * (2.0 * mt * t) + p2 * (t * t))
            rads.append(r0 * mt + r1 * t)
        return self.add_curved_tube(pts, rads, segs=segs, swatch=swatch, mat_index=mat_index)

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

    def add_scalloped_lathe(self, profile_rzw, lobes=8, segs_per_lobe=5, phase_rad=0.0,
                            loc=(0, 0, 0), rot_deg=(0, 0, 0), scale=(1, 1, 1),
                            swatch="mushroom_red", mat_index=0):
        """
        Revolve (radius, z, wave_amp) with smooth cosine scallop lobes (zero intersecting-sphere seams!).
        Ideal for fairytale scalloped mushroom caps, layered pine canopies, and ornamental canopies.
        """
        segs = lobes * segs_per_lobe
        rings = []
        all_verts = []
        for r_base, z, wave_amp in profile_rzw:
            if r_base < 1e-4:
                v = self.bm.verts.new((0.0, 0.0, z))
                rings.append([v])
                all_verts.append(v)
            else:
                ring = []
                for s in range(segs):
                    ang = 2.0 * math.pi * s / segs + phase_rad
                    r = r_base * (1.0 + wave_amp * math.cos(lobes * ang))
                    v = self.bm.verts.new((r * math.cos(ang), r * math.sin(ang), z))
                    ring.append(v)
                    all_verts.append(v)
                rings.append(ring)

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
            else:
                for s in range(segs):
                    sn = (s + 1) % segs
                    faces.append(self.bm.faces.new((ra[s], ra[sn], rb[sn], rb[s])))

        self._transform_verts(all_verts, loc=loc, rot_deg=rot_deg, scale=scale)
        bmesh.ops.recalc_face_normals(self.bm, faces=faces)
        self._finish_faces(faces, swatch, mat_index=mat_index)
        return all_verts

    def add_torus(self, major_r=0.4, minor_r=0.08, major_segs=24, minor_segs=8,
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

        u_steps = 8
        c_sides = 8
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

    # -----------------------------------------------------------------------
    # 2B. ARCHITECTURAL CHIBI COMPONENTS (Tuanzi 1.0m Scale Calibrated!)
    # -----------------------------------------------------------------------
    def _local_to_world(self, origin, rot_z_deg, offset):
        ang = math.radians(rot_z_deg)
        ca, sa = math.cos(ang), math.sin(ang)
        ox, oy, oz = offset
        return (origin[0] + ox * ca - oy * sa,
                origin[1] + ox * sa + oy * ca,
                origin[2] + oz)

    def add_arched_door(self, loc, width=1.12, height=1.62, depth=0.28, rot_z_deg=0.0,
                        frame_sw="wood_mid", panel_sw="wood_dark", step_sw="stone_light",
                        has_window=True, has_awning=False, awning_sw="awning_red"):
        """
        Cozy 1.0m-Tuanzi-proportioned arched cottage door (default ~1.62m tall x 1.12m wide).
        loc is at bottom-center of doorway on the wall surface facing -Y (rotated by rot_z_deg).
        """
        arch_r = width * 0.5
        rect_h = max(0.35, height - arch_r)
        # Outer frame
        self.add_rounded_box((width, depth, rect_h),
                             loc=self._local_to_world(loc, rot_z_deg, (0, 0, rect_h * 0.5)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.06, swatch=frame_sw)
        self.add_cylinder(r_bot=arch_r, r_top=arch_r, height=depth, segs=18,
                          loc=self._local_to_world(loc, rot_z_deg, (0, 0, rect_h)),
                          rot_deg=(90, 0, rot_z_deg), bevel_caps=0.05, swatch=frame_sw)
        # Recessed wooden door leaf
        in_w = width * 0.78
        in_r = in_w * 0.5
        in_h = rect_h * 0.94
        self.add_rounded_box((in_w, depth * 0.65, in_h),
                             loc=self._local_to_world(loc, rot_z_deg, (0, -depth * 0.34, in_h * 0.5)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.04, swatch=panel_sw)
        self.add_cylinder(r_bot=in_r, r_top=in_r, height=depth * 0.65, segs=16,
                          loc=self._local_to_world(loc, rot_z_deg, (0, -depth * 0.34, in_h)),
                          rot_deg=(90, 0, rot_z_deg), bevel_caps=0.03, swatch=panel_sw)
        # Brass doorknob
        self.add_sphere(0.065,
                        loc=self._local_to_world(loc, rot_z_deg, (in_w * 0.28, -depth * 0.72, rect_h * 0.66)),
                        u_segs=10, v_segs=8, swatch="gold_bell")
        # Optional cozy glowing porthole window inside door
        if has_window:
            self.add_torus(major_r=0.16, minor_r=0.035, major_segs=14, minor_segs=6,
                           loc=self._local_to_world(loc, rot_z_deg, (0, -depth * 0.68, rect_h + 0.02)),
                           rot_deg=(90, 0, rot_z_deg), swatch=frame_sw)
            self.add_cylinder(r_bot=0.145, r_top=0.145, height=0.05, segs=12,
                              loc=self._local_to_world(loc, rot_z_deg, (0, -depth * 0.66, rect_h + 0.02)),
                              rot_deg=(90, 0, rot_z_deg), bevel_caps=0.01, swatch="window_glow", mat_index=1)
        # Welcoming stone doorstep
        if step_sw:
            self.add_rounded_box((width * 1.18, 0.52, 0.14),
                                 loc=self._local_to_world(loc, rot_z_deg, (0, -depth * 0.90, 0.06)),
                                 rot_deg=(0, 0, rot_z_deg), bevel=0.05, swatch=step_sw)
        # Optional striped mini canopy over door
        if has_awning:
            n_st = 5
            sw_step = (width * 1.15) / n_st
            for i in range(n_st):
                ax = -width * 0.575 + (i + 0.5) * sw_step
                sw = awning_sw if i % 2 == 0 else "white_clean"
                self.add_rounded_box((sw_step * 1.02, 0.58, 0.09),
                                     loc=self._local_to_world(loc, rot_z_deg, (ax, -0.34, height + 0.18)),
                                     rot_deg=(24, 0, rot_z_deg), bevel=0.03, swatch=sw)

    def add_round_window(self, loc, radius=0.34, rot_z_deg=0.0, frame_sw="window_frame",
                         has_mullions=True, has_flowerbox=False, flower_sw="sakura_pink"):
        """Plump glowing circular cottage window facing -Y (rotated by rot_z_deg)."""
        self.add_torus(major_r=radius, minor_r=radius * 0.22, major_segs=18, minor_segs=8,
                       loc=loc, rot_deg=(90, 0, rot_z_deg), swatch=frame_sw)
        self.add_cylinder(r_bot=radius * 0.92, r_top=radius * 0.92, height=0.08, segs=16,
                          loc=self._local_to_world(loc, rot_z_deg, (0, 0.02, 0)),
                          rot_deg=(90, 0, rot_z_deg), bevel_caps=0.01, swatch="window_glow", mat_index=1)
        if has_mullions:
            self.add_rounded_box((radius * 1.75, 0.06, 0.055),
                                 loc=self._local_to_world(loc, rot_z_deg, (0, -0.04, 0)),
                                 rot_deg=(0, 0, rot_z_deg), bevel=0.015, swatch=frame_sw)
            self.add_rounded_box((0.055, 0.06, radius * 1.75),
                                 loc=self._local_to_world(loc, rot_z_deg, (0, -0.04, 0)),
                                 rot_deg=(0, 0, rot_z_deg), bevel=0.015, swatch=frame_sw)
        if has_flowerbox:
            fb_w = radius * 2.15
            self.add_rounded_box((fb_w, 0.24, 0.20),
                                 loc=self._local_to_world(loc, rot_z_deg, (0, -0.14, -radius - 0.14)),
                                 rot_deg=(0, 0, rot_z_deg), bevel=0.04, swatch="wood_light")
            for fx in (-fb_w * 0.30, 0.0, fb_w * 0.30):
                b_pos = self._local_to_world(loc, rot_z_deg, (fx, -0.16, -radius - 0.01))
                self.add_sphere(0.085, loc=b_pos, u_segs=8, v_segs=6, swatch="grass_bright")
                self.add_sphere(0.060, loc=(b_pos[0], b_pos[1], b_pos[2] + 0.065),
                                u_segs=8, v_segs=6, swatch=flower_sw)

    def add_arched_window(self, loc, width=0.66, height=0.84, rot_z_deg=0.0,
                          frame_sw="window_frame", has_shutters=False, shutter_sw="roof_sage",
                          has_flowerbox=False, flower_sw="tulip_coral"):
        """Cozy arched cottage window with sill, mullions, optional shutters & flowerbox."""
        r = width * 0.5
        rect_h = max(0.20, height - r)
        # Frame
        self.add_rounded_box((width, 0.14, rect_h),
                             loc=self._local_to_world(loc, rot_z_deg, (0, 0, -height * 0.5 + rect_h * 0.5)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.035, swatch=frame_sw)
        self.add_cylinder(r_bot=r, r_top=r, height=0.14, segs=14,
                          loc=self._local_to_world(loc, rot_z_deg, (0, 0, -height * 0.5 + rect_h)),
                          rot_deg=(90, 0, rot_z_deg), bevel_caps=0.025, swatch=frame_sw)
        # Glow glass
        self.add_rounded_box((width * 0.78, 0.08, rect_h * 0.90),
                             loc=self._local_to_world(loc, rot_z_deg, (0, -0.045, -height * 0.5 + rect_h * 0.5)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.015, swatch="window_glow", mat_index=1)
        self.add_cylinder(r_bot=r * 0.78, r_top=r * 0.78, height=0.08, segs=14,
                          loc=self._local_to_world(loc, rot_z_deg, (0, -0.045, -height * 0.5 + rect_h)),
                          rot_deg=(90, 0, rot_z_deg), bevel_caps=0.01, swatch="window_glow", mat_index=1)
        # Sill
        self.add_rounded_box((width * 1.24, 0.22, 0.10),
                             loc=self._local_to_world(loc, rot_z_deg, (0, -0.07, -height * 0.5 - 0.03)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.03, swatch="wood_light")
        # Cross mullions
        self.add_rounded_box((width * 0.80, 0.05, 0.05),
                             loc=self._local_to_world(loc, rot_z_deg, (0, -0.09, -height * 0.5 + rect_h * 0.85)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.01, swatch=frame_sw)
        self.add_rounded_box((0.05, 0.05, height * 0.80),
                             loc=self._local_to_world(loc, rot_z_deg, (0, -0.09, 0)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.01, swatch=frame_sw)
        if has_shutters:
            sh_w = width * 0.44
            for side in (-1.0, 1.0):
                self.add_rounded_box((sh_w, 0.07, height * 0.86),
                                     loc=self._local_to_world(loc, rot_z_deg, (side * (width * 0.5 + sh_w * 0.52), -0.06, -0.02)),
                                     rot_deg=(0, 0, rot_z_deg + side * -12.0), bevel=0.02, swatch=shutter_sw)
        if has_flowerbox:
            self.add_rounded_box((width * 1.15, 0.24, 0.18),
                                 loc=self._local_to_world(loc, rot_z_deg, (0, -0.15, -height * 0.5 - 0.12)),
                                 rot_deg=(0, 0, rot_z_deg), bevel=0.035, swatch="wood_light")
            for fx in (-width * 0.34, 0.0, width * 0.34):
                p = self._local_to_world(loc, rot_z_deg, (fx, -0.16, -height * 0.5))
                self.add_sphere(0.08, loc=p, u_segs=8, v_segs=6, swatch="grass_bright")
                self.add_sphere(0.055, loc=(p[0], p[1], p[2] + 0.06), u_segs=8, v_segs=6, swatch=flower_sw)

    def add_chimney(self, loc, width=0.52, height=1.25, rot_deg=(0, 0, 0),
                    brick_sw="brick_warm", cap_sw="stone_warm", has_smoke_puff=False):
        """Chunky storybook brick chimney with stone rim cap and optional cute smoke clouds."""
        self.add_rounded_box((width, width, height), loc=loc, rot_deg=rot_deg,
                             bevel=0.06, swatch=brick_sw, taper_top=0.90)
        # Crown rim sits at top along rotated local Z
        rot_m = Euler([math.radians(a) for a in rot_deg], 'XYZ').to_matrix()
        top_pos = Vector(loc) + rot_m @ Vector((0, 0, height * 0.5 + 0.06))
        self.add_rounded_box((width * 1.24, width * 1.24, 0.18), loc=top_pos, rot_deg=rot_deg,
                             bevel=0.05, swatch=cap_sw)
        if has_smoke_puff:
            p1 = top_pos + Vector((0.06, 0.02, 0.32))
            p2 = top_pos + Vector((0.20, 0.08, 0.62))
            self.add_sphere(0.18, loc=p1, u_segs=10, v_segs=8, swatch="white_clean")
            self.add_sphere(0.24, loc=p2, u_segs=10, v_segs=8, swatch="white_clean")

    def add_picket_fence(self, p0, p1, height=0.66, spacing=0.38, swatch="wood_light", rail_sw="wood_mid"):
        """Adorable chunky cottage picket fence between p0=(x,y,z) and p1=(x,y,z)."""
        v0, v1 = Vector(p0), Vector(p1)
        delta = v1 - v0
        dist = delta.length
        if dist < 0.1:
            return
        n = max(2, int(round(dist / spacing)) + 1)
        for i in range(n):
            t = i / (n - 1)
            base = v0.lerp(v1, t)
            is_end = (i == 0 or i == n - 1)
            r = 0.068 if is_end else 0.048
            h = height * (1.12 if is_end else 1.0)
            self.add_capsule((base.x, base.y, base.z), (base.x, base.y, base.z + h),
                             r, r * 0.90, segs=8, hemi=2, swatch=rail_sw if is_end else swatch)
        for rz in (height * 0.32, height * 0.72):
            self.add_capsule((v0.x, v0.y, v0.z + rz), (v1.x, v1.y, v1.z + rz),
                             0.036, 0.036, segs=8, hemi=2, swatch=rail_sw)

    def add_flower_tuft(self, loc, scale=1.0, flower_sw="sakura_pink", leaf_sw="grass_bright", num_blooms=3):
        """Plump little shrub-and-flower tuft for cottage gardens & borders."""
        x, y, z = loc
        self.add_sphere((0.22 * scale, 0.20 * scale, 0.14 * scale), loc=(x, y, z + 0.10 * scale),
                        u_segs=10, v_segs=8, swatch=leaf_sw)
        for k in range(num_blooms):
            ang = 2.0 * math.pi * k / num_blooms + x * 1.7 + y * 1.1
            r = 0.11 * scale
            bx = x + math.cos(ang) * r
            by = y + math.sin(ang) * r
            bz = z + (0.22 + 0.04 * (k % 2)) * scale
            self.add_sphere(0.062 * scale, loc=(bx, by, bz), u_segs=8, v_segs=6, swatch=flower_sw)

    def add_hanging_lantern(self, loc, chain_len=0.22, scale=1.0, glow_idx=1, metal_sw="iron_dark"):
        """Cozy cottage porch hanging lantern with warm or fairy glow bulb."""
        x, y, z = loc
        self.add_capsule((x, y, z), (x, y, z - chain_len), 0.018 * scale, 0.018 * scale, segs=6, swatch=metal_sw)
        cz = z - chain_len - 0.06 * scale
        self.add_cylinder(r_bot=0.14 * scale, r_top=0.05 * scale, height=0.09 * scale, segs=10,
                          loc=(x, y, cz), bevel_caps=0.015, swatch=metal_sw)
        glow_sw = "window_glow" if glow_idx == 1 else "fairy_glow"
        self.add_cylinder(r_bot=0.095 * scale, r_top=0.11 * scale, height=0.20 * scale, segs=10,
                          loc=(x, y, cz - 0.13 * scale), bevel_caps=0.02, swatch=glow_sw, mat_index=glow_idx)
        self.add_cylinder(r_bot=0.08 * scale, r_top=0.11 * scale, height=0.06 * scale, segs=10,
                          loc=(x, y, cz - 0.25 * scale), bevel_caps=0.015, swatch=metal_sw)

    def build_object(self, ground_to_zero=True):
        """Finalize bmesh into a clean Blender Mesh Object with shared materials attached."""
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
        obj.data.materials.append(self.mat_fairy)

        n = len(mesh.polygons)
        if n > 0:
            mesh.polygons.foreach_set("use_smooth", [True] * n)
        mesh.update()

        tris = sum(len(p.vertices) - 2 for p in mesh.polygons)
        xs = [v.co.x for v in mesh.vertices]
        ys = [v.co.y for v in mesh.vertices]
        zs = [v.co.z for v in mesh.vertices]
        print(f"[Pack1 {VERSION}] Built {self.name}: {tris} tris, size=({max(xs)-min(xs):.2f} x {max(ys)-min(ys):.2f} x {max(zs)-min(zs):.2f}m)")
        return obj


# ---------------------------------------------------------------------------
# 3. FBX EXPORT & STUDIO RENDERING HELPERS
# ---------------------------------------------------------------------------
def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def export_unity_fbx(obj, category_folder):
    """Export single asset cleanly to UnityExport/Pack1/<category>/<name>.fbx (+ versioned archive)."""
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


def setup_studio(floor_radius=24.0, floor_color=(0.56, 0.84, 0.54, 1.0), night_mode=False):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.image_settings.file_format = 'PNG'
    scene.render.film_transparent = False

    world = bpy.data.worlds.new("Pack1StudioWorld")
    scene.world = world
    for n in world.node_tree.nodes:
        if n.type == 'BACKGROUND':
            if night_mode:
                n.inputs['Color'].default_value = (0.10, 0.14, 0.28, 1.0)
                n.inputs['Strength'].default_value = 0.45
            else:
                n.inputs['Color'].default_value = (0.76, 0.89, 0.99, 1.0)
                n.inputs['Strength'].default_value = 0.82

    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.exposure = 0.18 if night_mode else 0.34

    bpy.ops.mesh.primitive_cylinder_add(vertices=64, radius=floor_radius, depth=0.06, location=(0, 0, -0.03))
    floor = bpy.context.active_object
    floor.name = "_Studio_Floor"
    mat_fl = bpy.data.materials.new("_Studio_Floor_Mat")
    for n in mat_fl.node_tree.nodes:
        if n.type == 'BSDF_PRINCIPLED':
            n.inputs['Base Color'].default_value = (0.18, 0.28, 0.22, 1.0) if night_mode else floor_color
            n.inputs['Roughness'].default_value = 0.90
    floor.data.materials.append(mat_fl)

    def add_light(name, ltype, energy, loc, rot_deg, color=(1, 1, 1), size=8.0):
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

    if night_mode:
        l1 = add_light("_MoonKey", 'SUN', 0.65, (6, -8, 12), (48, 0, 32), (0.68, 0.78, 1.0))
        l2 = add_light("_Fill", 'AREA', 120, (-10, -8, 6.0), (62, 0, -45), (0.55, 0.68, 0.95), size=12.0)
        l3 = add_light("_Rim", 'AREA', 160, (0, 10, 8.0), (130, 0, 0), (0.95, 0.85, 0.70), size=10.0)
    else:
        l1 = add_light("_SunKey", 'SUN', 2.4, (6, -9, 12), (46, 0, 32), (1.0, 0.98, 0.94))
        l2 = add_light("_Fill", 'AREA', 450, (-10, -8, 6.5), (62, 0, -45), (0.88, 0.95, 1.0), size=12.0)
        l3 = add_light("_Rim", 'AREA', 480, (0, 10, 8.0), (130, 0, 0), (1.0, 0.97, 0.90), size=10.0)

    cam_data = bpy.data.cameras.new("_Studio_Cam")
    cam_data.lens = 54.0
    cam_obj = bpy.data.objects.new("_Studio_Cam", cam_data)
    scene.collection.objects.link(cam_obj)
    scene.camera = cam_obj
    return [floor, l1, l2, l3, cam_obj], cam_obj


def aim_camera(cam_obj, cam_pos, target, lens=54.0):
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
