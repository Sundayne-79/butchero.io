# Butcher Hero - Blender pipeline: glTF (ArtSource/glutton_gltf) -> FBX cho Unity.
#
# Chạy (Blender 4.x, không cần mở giao diện):
#   blender -b -P Tools/BlenderPipeline/convert_models.py -- \
#       --src ArtSource/glutton_gltf \
#       --out Assets/ButcherHeroArt/Resources/ButcherHeroArt/Models \
#       --manifest Assets/ButcherHeroArt/Resources/ButcherHeroArt/models_manifest.json
#
# Mỗi model được sửa trước khi xuất:
#   1. Gom toàn bộ cây node vào một empty "ModelRoot": chân chạm y=0, cao đúng 1m,
#      tâm XZ ở gốc (Unity scale theo chiều cao mong muốn, giống kayProp(h) của bản web).
#   2. Đặt tên action gọn (Idle, Running_A...), bỏ hậu tố importer, giữ fake user.
#   3. Màu đỉnh: đổi tên layer thành "Col". Với quái xương sk_*: đỉnh gần trắng
#      (mắt, vết nứt) được đánh dấu alpha=0 -> shader Unity cho phát sáng (emission).
#   4. Rương: tách gốc của nắp về bản lề phía sau để mở nắp xoay đúng.
#   5. Xoá dữ liệu thừa (camera, light, mesh mồ côi), tính normal, xuất FBX
#      kèm mọi animation, màu đỉnh sRGB, không leaf bone.
import argparse
import json
import math
import os
import sys

import bpy
import mathutils


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    p = argparse.ArgumentParser()
    p.add_argument("--src", required=True)
    p.add_argument("--out", required=True)
    p.add_argument("--manifest", required=True)
    p.add_argument("--only", default="", help="danh sách tên, cách nhau dấu phẩy")
    return p.parse_args(argv)


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def world_bounds(objs):
    """Bounds thế giới của các mesh sau khi đã evaluate (có tính pose của armature)."""
    deps = bpy.context.evaluated_depsgraph_get()
    mn = mathutils.Vector((1e9, 1e9, 1e9))
    mx = mathutils.Vector((-1e9, -1e9, -1e9))
    found = False
    for o in objs:
        if o.type != "MESH":
            continue
        ev = o.evaluated_get(deps)
        me = ev.to_mesh()
        mw = ev.matrix_world
        for v in me.vertices:
            w = mw @ v.co
            mn = mathutils.Vector(map(min, mn, w))
            mx = mathutils.Vector(map(max, mx, w))
            found = True
        ev.to_mesh_clear()
    return (mn, mx) if found else (mathutils.Vector((0, 0, 0)), mathutils.Vector((1, 1, 1)))


def clean_action_name(name, anim_names):
    # importer glTF thêm hậu tố tên object ("Idle_Object_281", "Idle_Rig", ".001"):
    # lấy tên animation gốc dài nhất là tiền tố của action.
    best = ""
    for a in anim_names:
        if (name == a or name.startswith(a + "_") or name.startswith(a + ".")) and len(a) > len(best):
            best = a
    return best or name.split(".")[0]


def fix_vertex_colors(mesh_obj, emissive_whites):
    me = mesh_obj.data
    attrs = me.color_attributes
    if len(attrs) == 0:
        return 0
    col = attrs.active_color or attrs[0]
    col.name = "Col"
    marked = 0
    if emissive_whites:
        for item in col.data:
            c = item.color  # linear RGBA
            if min(c[0], c[1], c[2]) > 0.8:
                item.color = (c[0], c[1], c[2], 0.0)
                marked += 1
            else:
                item.color = (c[0], c[1], c[2], 1.0)
    return marked


def set_lid_hinge(lid_obj):
    """Đưa origin của nắp rương về cạnh sau-dưới (bản lề) để xoay mở nắp."""
    mn, mx = world_bounds([lid_obj])
    hinge = mathutils.Vector(((mn.x + mx.x) * 0.5, mx.y, mn.z))  # glTF +Z (trước) -> Blender -Y, nên phía sau là +Y
    bpy.context.scene.cursor.location = hinge
    for o in bpy.context.selected_objects:
        o.select_set(False)
    lid_obj.select_set(True)
    bpy.context.view_layer.objects.active = lid_obj
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.context.scene.cursor.location = (0, 0, 0)


# Vũ khí gắn sẵn vào xương tay (giống KMAP của bản web). Khung xương bị importer glTF
# xoay lại (bone heuristic) nên không thể gắn ở Unity theo trục gốc: gắn ở đây theo
# vị trí bind-pose tính trực tiếp từ JSON glTF.
COMBOS = {
    "butcher": [("w_cleaver", "handslot.r")],
    "sk_runner": [("w_skeleton_blade", "handslot.r")],
    "sk_fighter": [("w_skeleton_axe", "handslot.r")],
    "sk_tank": [("w_skeleton_axe", "handslot.r"), ("w_skeleton_shield_large_a", "handslot.l")],
    "sk_spitter": [("w_skeleton_staff", "handslot.r")],
}
# glTF (Y lên) -> Blender (Z lên): (x, y, z) -> (x, -z, y)
C = mathutils.Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))


def node_local(n):
    if "matrix" in n:
        m = n["matrix"]
        return mathutils.Matrix([[m[c * 4 + r] for c in range(4)] for r in range(4)])
    t = n.get("translation", [0, 0, 0])
    r = n.get("rotation", [0, 0, 0, 1])
    sc = n.get("scale", [1, 1, 1])
    return mathutils.Matrix.LocRotScale(mathutils.Vector(t), mathutils.Quaternion((r[3], r[0], r[1], r[2])),
                                        mathutils.Vector(sc))


def gltf_bind_world(g, bone_name):
    """Ma trận thế giới (không gian glTF) của node xương ở bind pose."""
    parent = {}
    for i, n in enumerate(g["nodes"]):
        for c in n.get("children", []):
            parent[c] = i

    def chain(i):
        m = node_local(g["nodes"][i])
        while i in parent:
            i = parent[i]
            m = node_local(g["nodes"][i]) @ m
        return m

    idx = next(i for i, n in enumerate(g["nodes"]) if n.get("name") == bone_name)
    return chain(idx)


def attach_weapons(name, src_dir, g, arm):
    attached = []
    for wname, bone in COMBOS.get(name, []):
        if arm is None or bone not in arm.data.bones:
            continue
        before = set(bpy.data.objects)
        bpy.ops.import_scene.gltf(filepath=os.path.join(src_dir, wname + ".gltf"))
        new = [o for o in bpy.data.objects if o not in before]
        H = C @ gltf_bind_world(g, bone) @ C.inverted()
        arm.data.pose_position = "REST"
        bpy.context.view_layer.update()
        for o in new:
            if o.type != "MESH":
                continue
            want = H @ o.matrix_world
            o.parent = arm
            o.parent_type = "BONE"
            o.parent_bone = bone
            bpy.context.view_layer.update()
            o.matrix_world = want
            o.name = ("Weapon_R_" if bone.endswith(".r") else "Weapon_L_") + wname
            fix_vertex_colors(o, emissive_whites=False)
            attached.append(o)
        for o in new:
            if o.type != "MESH":
                bpy.data.objects.remove(o, do_unlink=True)
        arm.data.pose_position = "POSE"
        bpy.context.view_layer.update()
    return attached


def process(name, src_path, out_dir):
    reset_scene()
    with open(src_path, encoding="utf-8") as f:
        g = json.load(f)
    anim_names = [a.get("name", "") for a in g.get("animations", [])]
    bpy.ops.import_scene.gltf(filepath=src_path)

    # xoá rác: camera/light, và mesh hiển thị xương (Icosphere) importer tạo làm custom shape
    shapes = set()
    for o in bpy.data.objects:
        if o.type == "ARMATURE" and o.pose:
            for pb in o.pose.bones:
                if pb.custom_shape is not None:
                    shapes.add(pb.custom_shape.name)
                    pb.custom_shape = None
    for o in list(bpy.data.objects):
        if o.type in {"CAMERA", "LIGHT"} or o.name in shapes or o.name.startswith("Icosphere"):
            bpy.data.objects.remove(o, do_unlink=True)

    objs = list(bpy.context.scene.objects)
    arms = [o for o in objs if o.type == "ARMATURE"]
    meshes = [o for o in objs if o.type == "MESH"]
    is_char = len(arms) > 0 and len(bpy.data.actions) > 0

    # action: tên gọn + fake user, gán Idle làm pose đo kích thước
    clips = []
    for act in bpy.data.actions:
        act.name = clean_action_name(act.name, anim_names)
        act.use_fake_user = True
        clips.append(act.name)
    clips = sorted(set(clips))
    if is_char:
        arm = arms[0]
        if arm.animation_data is None:
            arm.animation_data_create()
        # NLA do importer tạo -> bỏ, chỉ giữ action (FBX xuất theo "all actions")
        for tr in list(arm.animation_data.nla_tracks):
            arm.animation_data.nla_tracks.remove(tr)
        idle = bpy.data.actions.get("Idle")
        arm.animation_data.action = idle
        bpy.context.scene.frame_set(0)

    # màu đỉnh + emission mask
    marked = 0
    for m in meshes:
        marked += fix_vertex_colors(m, emissive_whites=name.startswith("sk_"))
        m.data.update()

    # rương: bản lề nắp
    lid = next((m for m in meshes if "lid" in m.name.lower()), None)
    if lid is not None:
        set_lid_hinge(lid)

    # đo chiều cao thân (chưa tính vũ khí), rồi gắn vũ khí
    mn, mx = world_bounds(meshes)
    height = max(1e-4, mx.z - mn.z)
    weapons = attach_weapons(name, os.path.dirname(src_path), g, arms[0] if arms else None)
    objs = list(bpy.context.scene.objects)

    # gom vào ModelRoot, chuẩn hoá cao 1m, chân y=0, tâm XZ (vũ khí rời: giữ nguyên tỉ lệ/gốc cầm)
    root = bpy.data.objects.new("ModelRoot", None)
    bpy.context.scene.collection.objects.link(root)
    for o in objs:
        if o.parent is None and o.name in bpy.context.scene.objects:
            mw = o.matrix_world.copy()
            o.parent = root
            o.matrix_world = mw
    s = 1.0 / height
    cx = (mn.x + mx.x) * 0.5
    cy = (mn.y + mx.y) * 0.5
    if is_char:
        cx = cy = 0.0  # nhân vật: giữ gốc xương ở tâm để root motion/quay đúng
    if name.startswith("w_"):
        s, cx, cy, mn.z = 1.0, 0.0, 0.0, 0.0
    root.scale = (s, s, s)
    root.location = (-cx * s, -cy * s, -mn.z * s)
    bpy.context.view_layer.update()

    # kiểm tra lại
    mn2, mx2 = world_bounds(meshes)
    width = max(mx2.x - mn2.x, mx2.y - mn2.y)

    # dọn dữ liệu mồ côi
    for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
        for b in list(coll):
            if b.users == 0:
                coll.remove(b)

    out_path = os.path.join(out_dir, name + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=out_path,
        use_selection=False,
        object_types={"ARMATURE", "MESH", "EMPTY"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        colors_type="SRGB",
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        armature_nodetype="NULL",
        bake_anim=is_char,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=1.0,
        path_mode="STRIP",
        embed_textures=False,
    )
    info = {
        "name": name,
        "kind": "character" if is_char else ("weapon" if name.startswith("w_") else ("nature" if name.startswith("n_") else "prop")),
        "sourceHeight": round(height, 4),
        "width": round(width, 4),
        "height": round(mx2.z - mn2.z, 4),
        "clips": clips if is_char else [],
        "emissiveVerts": marked,
        "hasLid": lid is not None,
        "weapons": [o.name for o in weapons],
        "fbxBytes": os.path.getsize(out_path),
    }
    print("[convert]", json.dumps(info))
    return info


def main():
    a = parse_args()
    os.makedirs(a.out, exist_ok=True)
    only = set(x for x in a.only.split(",") if x)
    entries = []
    for fn in sorted(os.listdir(a.src)):
        if not fn.endswith(".gltf"):
            continue
        name = fn[:-5]
        if name.startswith("w_"):
            continue  # vũ khí chỉ dùng để gắn vào nhân vật (COMBOS)
        if only and name not in only:
            continue
        entries.append(process(name, os.path.abspath(os.path.join(a.src, fn)), os.path.abspath(a.out)))
    if not only:
        with open(a.manifest, "w", encoding="utf-8") as f:
            json.dump({"models": entries}, f, indent=1, ensure_ascii=False)
        print("[convert] manifest:", a.manifest, len(entries), "models")


main()
