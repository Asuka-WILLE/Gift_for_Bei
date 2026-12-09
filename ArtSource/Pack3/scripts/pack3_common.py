"""
Shared stylized chibi art pipeline for 《唐唐笨笨团团镇》 Art_Pack3 (4★~5★ High-Tier & Endgame Wonder).

Strictly preserves Art_Pack1 & Art_Pack2 GPU-Instancing invariants:
  - Reuses the exact 64-swatch candy palette (T_Pack1_Palette.png, read-only from Pack1)
    and exact 3 shared material names:
      0: M_Pack1_Palette
      1: M_Pack1_WindowGlow
      2: M_Pack1_FairyGlow
    Zero unshared materials across all Pack3 buildings, wonder sub-meshes, and accessories.
  - Supports both single-mesh FBX exports (4★ buildings & accessories) and hierarchical
    multi-mesh FBX exports (5★ B_DreamFerrisWheel with separate pivoted WheelRotor & Gondola_00..11).
"""
import os
import sys
import math
import shutil
import numpy as np
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "..", ".."))
PACK1_SCRIPTS_DIR = os.path.join(PROJECT_ROOT, "ArtSource", "Pack1", "scripts")
PACK2_SCRIPTS_DIR = os.path.join(PROJECT_ROOT, "ArtSource", "Pack2", "scripts")
for _p in (PACK1_SCRIPTS_DIR, PACK2_SCRIPTS_DIR):
    if _p not in sys.path:
        sys.path.insert(0, _p)

from pack1_common import (  # noqa: E402
    SWATCH_LIST,
    SWATCH_INDEX,
    PALETTE_PATH as PACK1_PALETTE_PATH,
    ChibiBuilder,
    clear_scene,
    append_tuanzi_reference,
    setup_studio,
    aim_camera,
    render_to_numpy,
)
from pack2_common import Pack2Builder  # noqa: E402

VERSION = os.environ.get("PACK3_VERSION", "v1.0")
ALLOWED_MATS = {"M_Pack1_Palette", "M_Pack1_WindowGlow", "M_Pack1_FairyGlow"}

PACK3_DIR = os.path.join(PROJECT_ROOT, "ArtSource", "Pack3")
PACK3_TEX_DIR = os.path.join(PACK3_DIR, "Textures")
PACK3_PREVIEW_DIR = os.path.join(PACK3_DIR, "Previews")
PACK3_VER_DIR = os.path.join(PACK3_DIR, "Versions", VERSION)
UNITY_PACK3_DIR = os.path.join(PROJECT_ROOT, "UnityExport", "Pack3")

for _d in (
    PACK3_DIR,
    PACK3_TEX_DIR,
    PACK3_PREVIEW_DIR,
    PACK3_VER_DIR,
    os.path.join(UNITY_PACK3_DIR, "Textures"),
    os.path.join(UNITY_PACK3_DIR, "Buildings"),
    os.path.join(UNITY_PACK3_DIR, "Accessories"),
):
    os.makedirs(_d, exist_ok=True)


def sync_pack3_palette_texture():
    """Copy Pack1's canonical T_Pack1_Palette.png (read-only) into Pack3 & UnityExport/Pack3."""
    if not os.path.exists(PACK1_PALETTE_PATH):
        raise FileNotFoundError(f"Canonical Pack1 palette missing: {PACK1_PALETTE_PATH}")
    for dst in (
        os.path.join(PACK3_TEX_DIR, "T_Pack1_Palette.png"),
        os.path.join(UNITY_PACK3_DIR, "Textures", "T_Pack1_Palette.png"),
    ):
        if not os.path.exists(dst) or os.path.getsize(dst) != os.path.getsize(PACK1_PALETTE_PATH):
            shutil.copy2(PACK1_PALETTE_PATH, dst)
    return PACK1_PALETTE_PATH


class Pack3Builder(Pack2Builder):
    """Pack2Builder extended with Pack3 luxury architecture, glow lanterns & Japanese/festive motifs."""

    def add_lantern_orb(self, loc, radius=0.18, cap_sw="iron_dark", glow_mat=1):
        """Warm glowing hanging paper/glass orb lantern."""
        x, y, z = loc
        glow_sw = "window_glow" if glow_mat == 1 else "fairy_glow"
        self.add_sphere((radius, radius, radius * 1.12), loc=(x, y, z), u_segs=12, v_segs=8,
                        swatch=glow_sw, mat_index=glow_mat)
        self.add_cylinder(radius * 0.55, radius * 0.42, 0.06, segs=10,
                          loc=(x, y, z + radius * 1.05), swatch=cap_sw)
        self.add_cylinder(radius * 0.48, radius * 0.52, 0.05, segs=10,
                          loc=(x, y, z - radius * 1.02), swatch=cap_sw)

    def add_festoon_lights(self, p0, p1, count=7, sag=0.35, radius=0.075, alt_fairy=True):
        """Draped festival string lights between two 3D points."""
        x0, y0, z0 = p0
        x1, y1, z1 = p1
        prev = p0
        for i in range(1, count + 2):
            t = i / (count + 1)
            px = x0 + (x1 - x0) * t
            py = y0 + (y1 - y0) * t
            pz = z0 + (z1 - z0) * t - 4.0 * sag * t * (1.0 - t)
            cur = (px, py, pz)
            self.add_capsule(prev, cur, 0.018, 0.018, segs=5, swatch="iron_dark")
            if i <= count:
                m_idx = 2 if (alt_fairy and i % 2 == 0) else 1
                sw = "fairy_glow" if m_idx == 2 else "window_glow"
                self.add_sphere(radius, loc=(px, py, pz - radius * 0.8), u_segs=8, v_segs=6,
                                swatch=sw, mat_index=m_idx)
            prev = cur

    def add_garden_tree(self, loc, trunk_h=1.45, canopy_r=0.92, leaf_sw="sakura_pink",
                        leaf_sw2="sakura_deep", lean=(0.0, 0.0)):
        """Charming storybook garden/onsen tree with curved trunk and fluffy blossom clusters."""
        x, y, z = loc
        lx, ly = lean
        mid = (x + lx * 0.45, y + ly * 0.45, z + trunk_h * 0.52)
        top = (x + lx, y + ly, z + trunk_h)
        self.add_capsule((x, y, z + 0.04), mid, 0.16, 0.12, segs=10, swatch="bark_brown")
        self.add_capsule(mid, top, 0.12, 0.085, segs=10, swatch="bark_brown")
        clusters = [
            (0.0, 0.0, 0.25, 1.0, leaf_sw),
            (0.45, -0.25, 0.08, 0.72, leaf_sw2),
            (-0.42, 0.22, 0.10, 0.75, leaf_sw),
            (0.18, 0.42, 0.18, 0.65, leaf_sw2),
            (-0.24, -0.36, 0.12, 0.68, leaf_sw),
        ]
        for ox, oy, oz, sc, sw in clusters:
            r = canopy_r * sc
            self.add_sphere((r, r * 0.94, r * 0.74),
                            loc=(top[0] + ox * canopy_r, top[1] + oy * canopy_r, top[2] + oz * canopy_r),
                            u_segs=12, v_segs=8, swatch=sw)

    def add_arched_window(self, loc, width=1.10, height=1.35, rot_z_deg=0.0,
                          frame_sw="wood_dark", glow_mat=1):
        """Arched storybook window with glowing glass and gothic/fairy mullions."""
        def wpos(off):
            return self._local_to_world(loc, rot_z_deg, off)

        glow_sw = "window_glow" if glow_mat == 1 else "fairy_glow"
        rect_h = height - width * 0.5
        self.add_rounded_box((width, 0.18, rect_h), loc=wpos((0, 0, -width * 0.25)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.04, swatch=frame_sw)
        self.add_cylinder(width * 0.5, width * 0.5, 0.18, segs=18,
                          loc=wpos((0, 0, rect_h * 0.5 - width * 0.25)),
                          rot_deg=(90, 0, rot_z_deg), swatch=frame_sw)
        # Inner glowing pane
        iw = width - 0.18
        ih = rect_h - 0.10
        self.add_rounded_box((iw, 0.12, ih), loc=wpos((0, -0.05, -width * 0.25)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch=glow_sw, mat_index=glow_mat)
        self.add_cylinder(iw * 0.5, iw * 0.5, 0.12, segs=16,
                          loc=wpos((0, -0.05, rect_h * 0.5 - width * 0.25)),
                          rot_deg=(90, 0, rot_z_deg), swatch=glow_sw, mat_index=glow_mat)
        # Mullions
        self.add_rounded_box((0.05, 0.06, height - 0.20), loc=wpos((0, -0.10, 0)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.012, swatch=frame_sw)
        self.add_rounded_box((iw, 0.06, 0.05), loc=wpos((0, -0.10, rect_h * 0.5 - width * 0.25)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.012, swatch=frame_sw)


def export_pack3_fbx(obj, category_folder):
    """Export single asset cleanly to UnityExport/Pack3/<category>/<name>.fbx (+ versioned archive)."""
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    saved_loc = obj.location.copy()
    saved_rot = obj.rotation_euler.copy()
    obj.location = (0.0, 0.0, 0.0)
    obj.rotation_euler = (0.0, 0.0, 0.0)

    out_dir = os.path.join(UNITY_PACK3_DIR, category_folder)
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

    ver_cat = os.path.join(PACK3_VER_DIR, category_folder)
    os.makedirs(ver_cat, exist_ok=True)
    shutil.copy2(fbx_path, os.path.join(ver_cat, f"{obj.name}_{VERSION}.fbx"))

    obj.location = saved_loc
    obj.rotation_euler = saved_rot
    return fbx_path


def export_pack3_hierarchy_fbx(root_obj, export_stem, category_folder):
    """Export a root Empty/Mesh and its entire child hierarchy cleanly (for rotating Ferris Wheel)."""
    def collect_tree(node, out):
        out.append(node)
        for ch in node.children:
            collect_tree(ch, out)

    nodes = []
    collect_tree(root_obj, nodes)

    bpy.ops.object.select_all(action='DESELECT')
    for n in nodes:
        n.select_set(True)
    bpy.context.view_layer.objects.active = root_obj

    saved_loc = root_obj.location.copy()
    saved_rot = root_obj.rotation_euler.copy()
    root_obj.location = (0.0, 0.0, 0.0)
    root_obj.rotation_euler = (0.0, 0.0, 0.0)
    bpy.context.view_layer.update()

    out_dir = os.path.join(UNITY_PACK3_DIR, category_folder)
    os.makedirs(out_dir, exist_ok=True)
    fbx_path = os.path.join(out_dir, f"{export_stem}.fbx")

    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        object_types={'EMPTY', 'MESH'},
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
        bake_anim=False,
        path_mode='RELATIVE',
        embed_textures=False,
    )

    ver_cat = os.path.join(PACK3_VER_DIR, category_folder)
    os.makedirs(ver_cat, exist_ok=True)
    shutil.copy2(fbx_path, os.path.join(ver_cat, f"{export_stem}_{VERSION}.fbx"))

    root_obj.location = saved_loc
    root_obj.rotation_euler = saved_rot
    bpy.context.view_layer.update()
    return fbx_path


def save_pack3_blend(blend_filename):
    """Pack textures & save .blend under ArtSource/Pack3/ + Versions/<VERSION>/."""
    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK3_DIR, blend_filename)
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    stem, ext = os.path.splitext(blend_filename)
    shutil.copy2(blend_path, os.path.join(PACK3_VER_DIR, f"{stem}_{VERSION}{ext}"))
    print(f"[Pack3 {VERSION}] Saved blend {blend_path}")
    return blend_path


def save_pack3_sheet_png(arr_top_down, filename):
    """Save preview PNG under ArtSource/Pack3/Previews/ + Versions/<VERSION>/."""
    filepath = os.path.join(PACK3_PREVIEW_DIR, filename)
    h, w, _ = arr_top_down.shape
    flipped = np.clip(np.flipud(arr_top_down), 0.0, 1.0).astype(np.float32)
    img = bpy.data.images.new(os.path.basename(filepath), width=w, height=h, alpha=True)
    img.colorspace_settings.name = 'sRGB'
    img.pixels.foreach_set(flipped.ravel())
    img.filepath_raw = filepath
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)

    ver_copy = os.path.join(PACK3_VER_DIR, os.path.basename(filepath).replace(".png", f"_{VERSION}.png"))
    shutil.copy2(filepath, ver_copy)
    print(f"[Pack3 Preview] Saved {filepath}")
    return filepath


def audit_mesh_object(obj, max_width=None, max_depth=None):
    """Verify shared 3-material invariant and strict centered footprint bounds for single mesh."""
    mat_names = {m.name for m in obj.data.materials if m is not None}
    bad_mats = mat_names - ALLOWED_MATS
    assert not bad_mats, f"{obj.name} uses unauthorized materials: {bad_mats}"

    xs = [v.co.x for v in obj.data.vertices]
    ys = [v.co.y for v in obj.data.vertices]
    zs = [v.co.z for v in obj.data.vertices]
    min_x, max_x = min(xs), max(xs)
    min_y, max_y = min(ys), max(ys)
    min_z, max_z = min(zs), max(zs)
    dx, dy, dz = max_x - min_x, max_y - min_y, max_z - min_z

    if max_width is not None:
        assert dx <= max_width + 0.02, f"{obj.name} width {dx:.2f}m exceeds {max_width:.2f}m"
        assert abs(min_x) <= max_width * 0.5 + 0.02 and abs(max_x) <= max_width * 0.5 + 0.02, (
            f"{obj.name} X extent [{min_x:.2f}, {max_x:.2f}] exceeds centered +/-{max_width*0.5:.2f}m"
        )
    if max_depth is not None:
        assert dy <= max_depth + 0.02, f"{obj.name} depth {dy:.2f}m exceeds {max_depth:.2f}m"
        assert abs(min_y) <= max_depth * 0.5 + 0.02 and abs(max_y) <= max_depth * 0.5 + 0.02, (
            f"{obj.name} Y extent [{min_y:.2f}, {max_y:.2f}] exceeds centered +/-{max_depth*0.5:.2f}m"
        )

    return {
        "name": obj.name,
        "dx": dx, "dy": dy, "dz": dz, "min_z": min_z,
        "tris": sum(len(p.vertices) - 2 for p in obj.data.polygons),
    }


def audit_hierarchy(root_obj, max_width=None, max_depth=None):
    """Verify shared 3-material invariant and world-space bounds across an entire hierarchy."""
    bpy.context.view_layer.update()
    inv_root = root_obj.matrix_world.inverted()
    xs, ys, zs = [], [], []
    tris = 0

    def walk(node):
        nonlocal tris
        if node.type == 'MESH' and node.data is not None:
            mat_names = {m.name for m in node.data.materials if m is not None}
            bad_mats = mat_names - ALLOWED_MATS
            assert not bad_mats, f"{node.name} uses unauthorized materials: {bad_mats}"
            m = inv_root @ node.matrix_world
            for v in node.data.vertices:
                p = m @ v.co
                xs.append(p.x)
                ys.append(p.y)
                zs.append(p.z)
            tris += sum(len(poly.vertices) - 2 for poly in node.data.polygons)
        for ch in node.children:
            walk(ch)

    walk(root_obj)
    min_x, max_x = min(xs), max(xs)
    min_y, max_y = min(ys), max(ys)
    min_z, max_z = min(zs), max(zs)
    dx, dy, dz = max_x - min_x, max_y - min_y, max_z - min_z

    if max_width is not None:
        assert dx <= max_width + 0.03, f"{root_obj.name} width {dx:.2f}m exceeds {max_width:.2f}m"
        assert abs(min_x) <= max_width * 0.5 + 0.03 and abs(max_x) <= max_width * 0.5 + 0.03, (
            f"{root_obj.name} X extent [{min_x:.2f}, {max_x:.2f}] exceeds +/-{max_width*0.5:.2f}m"
        )
    if max_depth is not None:
        assert dy <= max_depth + 0.03, f"{root_obj.name} depth {dy:.2f}m exceeds {max_depth:.2f}m"
        assert abs(min_y) <= max_depth * 0.5 + 0.03 and abs(max_y) <= max_depth * 0.5 + 0.03, (
            f"{root_obj.name} Y extent [{min_y:.2f}, {max_y:.2f}] exceeds +/-{max_depth*0.5:.2f}m"
        )
    assert min_z >= -0.02, f"{root_obj.name} not grounded: min_z={min_z:.3f}m"

    return {"name": root_obj.name, "dx": dx, "dy": dy, "dz": dz, "min_z": min_z, "tris": tris}


def render_pack3_4views(entries, filename, cell=440, night_mode=False):
    """Render Front / 3/4 Hero / Side / Back sheet for Pack3 objects or hierarchy roots."""
    studio_objs, cam_obj = setup_studio(floor_radius=46.0, night_mode=night_mode)
    tmp_path = os.path.join(PACK3_PREVIEW_DIR, "_tmp_shot.png")
    rows = len(entries)
    sheet = np.zeros((cell * rows, cell * 4, 4), dtype=np.float32)

    def set_tree_hidden(node, hidden):
        node.hide_render = hidden
        for ch in node.children:
            set_tree_hidden(ch, hidden)

    studio_set = set(studio_objs)
    for o in bpy.context.scene.objects:
        if o not in studio_set and o != cam_obj:
            o.hide_render = True

    for r_idx, (obj, dist, tz) in enumerate(entries):
        set_tree_hidden(obj, False)
        obj.location = (0, 0, 0)
        obj.rotation_euler = (0, 0, 0)
        bpy.context.view_layer.update()
        views = [
            (0.0,         -dist,        tz + dist * 0.24),
            (dist * 0.64, -dist * 0.78, tz + dist * 0.34),
            (dist,         0.0,         tz + dist * 0.24),
            (0.0,          dist,        tz + dist * 0.24),
        ]
        for c_idx, pos in enumerate(views):
            aim_camera(cam_obj, pos, (0.0, 0.0, tz), lens=48.0)
            sheet[r_idx * cell:(r_idx + 1) * cell, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
        set_tree_hidden(obj, True)

    save_pack3_sheet_png(sheet, filename)
    for so in studio_objs:
        if so.name in bpy.data.objects:
            bpy.data.objects.remove(so, do_unlink=True)
    if os.path.exists(tmp_path):
        os.remove(tmp_path)
