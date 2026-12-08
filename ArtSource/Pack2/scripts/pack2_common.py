"""
Shared stylized chibi art pipeline for 《唐唐笨笨团团镇》 Art_Pack2 (2★~3★ Mid-Tier Assets).

Strictly preserves Art_Pack1 compatibility & GPU-Instancing invariants:
  - Reuses the exact 64-swatch candy palette (T_Pack1_Palette.png, read-only from Pack1)
    and exact 3 shared material names:
      0: M_Pack1_Palette
      1: M_Pack1_WindowGlow
      2: M_Pack1_FairyGlow
    Zero unshared materials across all Pack2 buildings, accessories, and street props.
  - Strictly enforces 2.0m x 2.0m primary grid / 1.0m x 1.0m sub-grid centered footprints
    (3x3 = 6x6m, 4x3 = 8x6m, 4x4 = 8x8m) and 1.0m Tuanzi scale & socket alignment.
  - Archives sources, renders, and versioned backups under ArtSource/Pack2/ and
    exports Unity-ready FBXs to UnityExport/Pack2/.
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
if PACK1_SCRIPTS_DIR not in sys.path:
    sys.path.insert(0, PACK1_SCRIPTS_DIR)

# Reuse Pack1's exact palette, ChibiBuilder, studio lighting, and Tuanzi reference loader
# so geometry conventions, UVs, and materials match 100% with zero duplicated math.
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

VERSION = os.environ.get("PACK2_VERSION", "v1.0")

PACK2_DIR = os.path.join(PROJECT_ROOT, "ArtSource", "Pack2")
PACK2_TEX_DIR = os.path.join(PACK2_DIR, "Textures")
PACK2_PREVIEW_DIR = os.path.join(PACK2_DIR, "Previews")
PACK2_VER_DIR = os.path.join(PACK2_DIR, "Versions", VERSION)
UNITY_PACK2_DIR = os.path.join(PROJECT_ROOT, "UnityExport", "Pack2")

for _d in (
    PACK2_DIR,
    PACK2_TEX_DIR,
    PACK2_PREVIEW_DIR,
    PACK2_VER_DIR,
    os.path.join(UNITY_PACK2_DIR, "Textures"),
    os.path.join(UNITY_PACK2_DIR, "Buildings"),
    os.path.join(UNITY_PACK2_DIR, "Environment", "Lamps"),
    os.path.join(UNITY_PACK2_DIR, "Environment", "StreetProps"),
    os.path.join(UNITY_PACK2_DIR, "Accessories"),
):
    os.makedirs(_d, exist_ok=True)


def sync_pack2_palette_texture():
    """Copy Pack1's canonical T_Pack1_Palette.png (read-only) into Pack2 & UnityExport/Pack2."""
    if not os.path.exists(PACK1_PALETTE_PATH):
        raise FileNotFoundError(f"Canonical Pack1 palette missing: {PACK1_PALETTE_PATH}")

    for dst in (
        os.path.join(PACK2_TEX_DIR, "T_Pack1_Palette.png"),
        os.path.join(UNITY_PACK2_DIR, "Textures", "T_Pack1_Palette.png"),
    ):
        if not os.path.exists(dst) or os.path.getsize(dst) != os.path.getsize(PACK1_PALETTE_PATH):
            shutil.copy2(PACK1_PALETTE_PATH, dst)
    return PACK1_PALETTE_PATH


class Pack2Builder(ChibiBuilder):
    """ChibiBuilder extended with Pack2 mid-tier architectural & commercial building blocks."""

    def add_plot_base(self, cells_x, cells_y, lv, grass_margin=0.26,
                      terrace_sw="stone_warm", accent_sw="plaza_cream", has_steps=True):
        """
        Grounded courtyard pad centered at (0,0) strictly inside (cells_x*2m, cells_y*2m).
        Supports 3x3 (6x6m), 4x3 (8x6m), and 4x4 (8x8m) Pack2 plots cleanly.
        """
        plot_w = cells_x * 2.0
        plot_d = cells_y * 2.0
        gx = min(plot_w - 0.14, plot_w - grass_margin + (lv - 1) * 0.03)
        gy = min(plot_d - 0.14, plot_d - grass_margin + (lv - 1) * 0.03)
        self.add_rounded_box((gx, gy, 0.10), loc=(0, 0, 0.05), bevel=0.04, segments=1, swatch="grass_bright")

        # Stepped stone courtyard terrace escalating with level while keeping front steps inside grass pad
        tx = min(gx - 0.28, gx - 0.72 + (lv - 1) * 0.10)
        ty = min(gy - 0.48, gy - 0.88 + (lv - 1) * 0.10)
        th = 0.14 + (lv - 1) * 0.04
        ty_off = 0.12
        self.add_rounded_box((tx, ty, th), loc=(0, ty_off, 0.06 + th * 0.5), bevel=0.07, swatch=terrace_sw)
        z_top = 0.06 + th

        if lv >= 2:
            ix = tx - 0.45
            iy = ty - 0.45
            ih = 0.08 + (lv - 2) * 0.02
            self.add_rounded_box((ix, iy, ih), loc=(0, ty_off, z_top + ih * 0.45), bevel=0.05, swatch=accent_sw)
            z_top += ih * 0.85

        if has_steps and lv >= 2:
            step_y = max(-gy * 0.5 + 0.26, ty_off - ty * 0.5 - 0.14)
            self.add_rounded_box((min(2.35, tx * 0.42), 0.44, 0.14),
                                 loc=(0, step_y, 0.11), bevel=0.04, swatch="stone_light")
        return z_top

    def add_chibi_wing(self, loc, size_xyz, wall_sw="cream_wall", roof_sw="roof_slate",
                       roof_style="gable", trim_sw="wood_mid", base_sw="stone_light"):
        """Rounded mid-tier building volume with stone plinth, corner timber posts, and distinct roof."""
        sx, sy, sz = size_xyz
        x, y, z = loc
        self.add_rounded_box((sx, sy, sz), loc=(x, y, z + sz * 0.5), bevel=0.14, swatch=wall_sw, taper_top=0.97)
        self.add_rounded_box((sx + 0.16, sy + 0.16, 0.30), loc=(x, y, z + 0.15), bevel=0.07, swatch=base_sw)

        for cx in (-sx * 0.46, sx * 0.46):
            for cy in (-sy * 0.46, sy * 0.46):
                self.add_cylinder(0.11, 0.10, sz, segs=10, loc=(x + cx, y + cy, z + sz * 0.5),
                                  bevel_caps=0.025, swatch=trim_sw)

        if roof_style == "gable":
            rise = sy * 0.40
            ang = math.degrees(math.atan2(rise, sy * 0.5))
            self.add_rounded_box((sx * 0.94, sy * 0.94, rise * 1.12), loc=(x, y, z + sz + rise * 0.42),
                                 bevel=0.06, swatch=wall_sw, taper_top=0.08)
            self.add_rounded_box((sx + 0.56, sy * 0.64 + 0.34, 0.24),
                                 loc=(x, y - sy * 0.28, z + sz + rise * 0.54),
                                 rot_deg=(ang, 0, 0), bevel=0.07, swatch=roof_sw)
            self.add_rounded_box((sx + 0.56, sy * 0.64 + 0.34, 0.24),
                                 loc=(x, y + sy * 0.28, z + sz + rise * 0.54),
                                 rot_deg=(-ang, 0, 0), bevel=0.07, swatch=roof_sw)
            self.add_capsule((x - sx * 0.5 - 0.28, y, z + sz + rise * 1.05),
                             (x + sx * 0.5 + 0.28, y, z + sz + rise * 1.05),
                             0.10, 0.10, segs=10, swatch="cream_wall")
            return z + sz + rise * 1.08

        if roof_style == "mansard":
            h = 1.18
            self.add_rounded_box((sx + 0.50, sy + 0.50, h), loc=(x, y, z + sz + h * 0.48),
                                 bevel=0.16, swatch=roof_sw, taper_top=0.68)
            self.add_rounded_box((sx * 0.74, sy * 0.74, 0.16), loc=(x, y, z + sz + h + 0.04),
                                 bevel=0.05, swatch="cream_wall")
            return z + sz + h + 0.12

        if roof_style == "hip":
            h = 1.38
            self.add_rounded_box((sx + 0.52, sy + 0.52, h), loc=(x, y, z + sz + h * 0.46),
                                 bevel=0.20, swatch=roof_sw, taper_top=0.16)
            return z + sz + h

        if roof_style == "flat_parapet":
            self.add_rounded_box((sx + 0.32, sy + 0.32, 0.24), loc=(x, y, z + sz + 0.10),
                                 bevel=0.07, swatch=roof_sw)
            self.add_rounded_box((sx + 0.14, sy + 0.14, 0.16), loc=(x, y, z + sz + 0.26),
                                 bevel=0.05, swatch="plaza_cream")
            return z + sz + 0.34

        # 'dome'
        r = max(sx, sy) * 0.54
        prof = [(0, 0), (r * 1.04, 0), (r * 1.06, 0.22), (r * 0.90, 0.72), (r * 0.50, 1.20), (0, 1.40)]
        self.add_lathe(prof, segs=24, loc=(x, y, z + sz - 0.04),
                       scale=(sx / max(sx, sy), sy / max(sx, sy), 1.0), swatch=roof_sw)
        return z + sz + 1.36

    def add_tall_shop_window(self, loc, width=1.45, height=1.22, rot_z_deg=0.0,
                             frame_sw="wood_dark", has_sill=True, sill_sw="wood_light"):
        """Tall warm-glowing storefront picture window with wooden muntins."""
        def wpos(off):
            return self._local_to_world(loc, rot_z_deg, off)

        self.add_rounded_box((width, 0.18, height), loc=wpos((0, 0, 0)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.045, swatch=frame_sw)
        self.add_rounded_box((width - 0.20, 0.12, height - 0.20), loc=wpos((0, -0.05, 0)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.02, swatch="window_glow", mat_index=1)
        # Muntin divider bars
        self.add_rounded_box((0.06, 0.06, height - 0.18), loc=wpos((0, -0.10, 0)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.015, swatch=frame_sw)
        self.add_rounded_box((width - 0.18, 0.06, 0.06), loc=wpos((0, -0.10, height * 0.14)),
                             rot_deg=(0, 0, rot_z_deg), bevel=0.015, swatch=frame_sw)
        if has_sill:
            self.add_rounded_box((width + 0.18, 0.28, 0.10), loc=wpos((0, -0.12, -height * 0.52)),
                                 rot_deg=(0, 0, rot_z_deg), bevel=0.03, swatch=sill_sw)

    def add_striped_canopy(self, loc, width=2.2, depth=0.92, stripes=7, rot_z_deg=0.0,
                           sw_a="awning_red", sw_b="white_clean"):
        """Scalloped two-tone striped shop awning."""
        def wpos(off):
            return self._local_to_world(loc, rot_z_deg, off)

        step = width / stripes
        for i in range(stripes):
            ax = -width * 0.5 + (i + 0.5) * step
            sw = sw_a if i % 2 == 0 else sw_b
            self.add_rounded_box((step * 1.02, depth, 0.11), loc=wpos((ax, -depth * 0.42, 0.0)),
                                 rot_deg=(24, 0, rot_z_deg), bevel=0.035, swatch=sw)
            self.add_sphere((step * 0.46, 0.095, 0.095), loc=wpos((ax, -depth * 0.84, -0.17)),
                            u_segs=8, v_segs=6, swatch=sw)

    def add_cafe_umbrella_set(self, loc, umbrella_sw="candy_mint", stripe_sw="white_clean",
                              has_chairs=True, scale=1.0):
        """Reusable outdoor cafe bistro table, coffee mugs, cake plate, chairs & striped parasol."""
        x, y, z = loc
        s = scale
        # Pedestal table
        self.add_cylinder(0.18 * s, 0.14 * s, 0.08 * s, segs=12, loc=(x, y, z + 0.04 * s), swatch="iron_dark")
        self.add_cylinder(0.065 * s, 0.055 * s, 0.54 * s, segs=10, loc=(x, y, z + 0.31 * s), swatch="iron_dark")
        self.add_cylinder(0.48 * s, 0.48 * s, 0.08 * s, segs=18, loc=(x, y, z + 0.60 * s), bevel_caps=0.025, swatch="plaza_cream")
        # Two tiny coffee cups & cake slice on table
        for ox, oy, mug_sw in ((-0.18 * s, -0.06 * s, "sakura_pink"), (0.17 * s, 0.05 * s, "sky_pastel")):
            self.add_cylinder(0.065 * s, 0.070 * s, 0.10 * s, segs=10, loc=(x + ox, y + oy, z + 0.69 * s),
                              bevel_caps=0.015, swatch=mug_sw)
            self.add_cylinder(0.055 * s, 0.055 * s, 0.018 * s, segs=10, loc=(x + ox, y + oy, z + 0.74 * s), swatch="sunflower_brown")
        self.add_cylinder(0.12 * s, 0.12 * s, 0.035 * s, segs=12, loc=(x, y - 0.16 * s, z + 0.65 * s), swatch="white_clean")
        self.add_sphere((0.065 * s, 0.065 * s, 0.05 * s), loc=(x, y - 0.16 * s, z + 0.70 * s), u_segs=8, v_segs=6, swatch="bread_crust")

        if has_chairs:
            for side in (-1.0, 1.0):
                cx = x + side * 0.62 * s
                self.add_cylinder(0.16 * s, 0.16 * s, 0.34 * s, segs=12, loc=(cx, y, z + 0.17 * s), bevel_caps=0.03, swatch="wood_mid")
                self.add_rounded_box((0.28 * s, 0.28 * s, 0.07 * s), loc=(cx, y, z + 0.36 * s), bevel=0.025, swatch="wood_light")
                self.add_rounded_box((0.07 * s, 0.26 * s, 0.30 * s), loc=(cx + side * 0.12 * s, y, z + 0.52 * s), bevel=0.025, swatch="wood_light")

        # Striped cafe parasol
        self.add_capsule((x, y, z + 0.62 * s), (x, y, z + 2.18 * s), 0.042 * s, 0.036 * s, segs=8, swatch="wood_mid")
        lobes = 8
        prof_w = [
            (0.0,        z + 2.30 * s, 0.0),
            (0.46 * s,   z + 2.22 * s, 0.03),
            (0.96 * s,   z + 1.94 * s, 0.07),
            (1.06 * s,   z + 1.84 * s, 0.08),
            (0.0,        z + 1.96 * s, 0.0),
        ]
        self.add_scalloped_lathe(prof_w, lobes=lobes, segs_per_lobe=4, loc=(x, y, 0), swatch=umbrella_sw)
        self.add_sphere(0.07 * s, loc=(x, y, z + 2.34 * s), u_segs=8, v_segs=6, swatch=stripe_sw)


def export_pack2_fbx(obj, category_folder):
    """Export single asset cleanly to UnityExport/Pack2/<category>/<name>.fbx (+ versioned archive)."""
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    saved_loc = obj.location.copy()
    saved_rot = obj.rotation_euler.copy()
    obj.location = (0.0, 0.0, 0.0)
    obj.rotation_euler = (0.0, 0.0, 0.0)

    out_dir = os.path.join(UNITY_PACK2_DIR, category_folder)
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

    ver_cat = os.path.join(PACK2_VER_DIR, category_folder)
    os.makedirs(ver_cat, exist_ok=True)
    shutil.copy2(fbx_path, os.path.join(ver_cat, f"{obj.name}_{VERSION}.fbx"))

    obj.location = saved_loc
    obj.rotation_euler = saved_rot
    return fbx_path


def save_pack2_blend(blend_filename):
    """Pack textures & save .blend under ArtSource/Pack2/ + Versions/<VERSION>/."""
    bpy.ops.file.pack_all()
    blend_path = os.path.join(PACK2_DIR, blend_filename)
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    stem, ext = os.path.splitext(blend_filename)
    shutil.copy2(blend_path, os.path.join(PACK2_VER_DIR, f"{stem}_{VERSION}{ext}"))
    print(f"[Pack2 {VERSION}] Saved blend {blend_path}")
    return blend_path


def save_pack2_sheet_png(arr_top_down, filename):
    """Save preview PNG under ArtSource/Pack2/Previews/ + Versions/<VERSION>/."""
    filepath = os.path.join(PACK2_PREVIEW_DIR, filename)
    h, w, _ = arr_top_down.shape
    flipped = np.clip(np.flipud(arr_top_down), 0.0, 1.0).astype(np.float32)
    img = bpy.data.images.new(os.path.basename(filepath), width=w, height=h, alpha=True)
    img.colorspace_settings.name = 'sRGB'
    img.pixels.foreach_set(flipped.ravel())
    img.filepath_raw = filepath
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)

    ver_copy = os.path.join(PACK2_VER_DIR, os.path.basename(filepath).replace(".png", f"_{VERSION}.png"))
    shutil.copy2(filepath, ver_copy)
    print(f"[Pack2 Preview] Saved {filepath}")
    return filepath


def audit_mesh_object(obj, max_width=None, max_depth=None):
    """Verify shared 3-material invariant and strict centered footprint bounds."""
    allowed_mats = {"M_Pack1_Palette", "M_Pack1_WindowGlow", "M_Pack1_FairyGlow"}
    mat_names = {m.name for m in obj.data.materials if m is not None}
    bad_mats = mat_names - allowed_mats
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
        "dx": dx,
        "dy": dy,
        "dz": dz,
        "min_z": min_z,
        "tris": sum(len(p.vertices) - 2 for p in obj.data.polygons),
    }


def render_4views_sheet(entries, filename, cell=420):
    """
    Render a 4-column (Front, 3/4 Hero, Side, Back) verification sheet for selected (obj, dist, tz) entries.
    """
    studio_objs, cam_obj = setup_studio(floor_radius=34.0)
    tmp_path = os.path.join(PACK2_PREVIEW_DIR, "_tmp_shot.png")
    rows = len(entries)
    sheet = np.zeros((cell * rows, cell * 4, 4), dtype=np.float32)

    for r_idx, (obj, dist, tz) in enumerate(entries):
        obj.hide_render = False
        obj.location = (0, 0, 0)
        obj.rotation_euler = (0, 0, 0)
        bpy.context.view_layer.update()
        views = [
            (0.0,         -dist,        tz + 2.4),  # Front (-Y)
            (dist * 0.65, -dist * 0.76, tz + 3.6),  # 3/4 Hero
            (dist,         0.0,         tz + 2.4),  # Side (+X)
            (0.0,          dist,        tz + 2.4),  # Back (+Y)
        ]
        for c_idx, pos in enumerate(views):
            aim_camera(cam_obj, pos, (0.0, 0.0, tz), lens=50.0)
            sheet[r_idx * cell:(r_idx + 1) * cell, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
        obj.hide_render = True

    save_pack2_sheet_png(sheet, filename)
    for so in studio_objs:
        if so.name in bpy.data.objects:
            bpy.data.objects.remove(so, do_unlink=True)
    if os.path.exists(tmp_path):
        os.remove(tmp_path)


def render_16matrix_sheet(grid_objs, all_objs, filename, tuanzi_y_fn, dist_fn, tz_fn, cell=420):
    """Render 4x4 (Lv1..Lv4 x A..D) sheet with a real 1.0m Tuanzi standing at the entrance."""
    studio_objs, cam_obj = setup_studio(floor_radius=34.0)
    tmp_path = os.path.join(PACK2_PREVIEW_DIR, "_tmp_shot.png")
    for o in all_objs:
        o.hide_render = True

    rig, t_objs = append_tuanzi_reference((0.75, -2.5, 0.10), -10.0)
    sheet = np.zeros((cell * 4, cell * 4, 4), dtype=np.float32)

    for r_idx, lv in enumerate((1, 2, 3, 4)):
        for c_idx, var in enumerate(("A", "B", "C", "D")):
            obj = grid_objs[(lv, var)]
            obj.hide_render = False
            obj.location = (0, 0, 0)
            obj.rotation_euler = (0, 0, 0)
            rig.location = (0.78, tuanzi_y_fn(lv), 0.10)
            bpy.context.view_layer.update()

            dist = dist_fn(lv)
            tz = tz_fn(lv)
            aim_camera(cam_obj, (dist * 0.56, -dist * 0.84, tz + 3.5), (0.0, 0.0, tz), lens=48.0)
            sheet[r_idx * cell:(r_idx + 1) * cell, c_idx * cell:(c_idx + 1) * cell, :] = render_to_numpy(cell, cell, tmp_path)
            obj.hide_render = True

    save_pack2_sheet_png(sheet, filename)
    for so in studio_objs + t_objs:
        if so.name in bpy.data.objects:
            bpy.data.objects.remove(so, do_unlink=True)
    if os.path.exists(tmp_path):
        os.remove(tmp_path)
