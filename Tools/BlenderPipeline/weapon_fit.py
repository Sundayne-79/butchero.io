# Butcher Hero - đo tư thế vũ khí chuẩn (Blender) để Unity tự chỉnh lại khi import FBX lệch trục.
#   blender -b -P Tools/BlenderPipeline/weapon_fit.py -- <Models dir> <models_manifest.json>
# Với mỗi nhân vật có Weapon_*: ở khung đầu clip Idle, ghi (trong hệ trục nhân vật kiểu Unity: +Z trước, +Y lên, +X phải)
#   - vector từ xương tay tới tâm hộp bao vũ khí, kích thước hộp bao,
#   - khoảng cách tay -> đầu (để quy đổi tỉ lệ),
# vào models_manifest.json (field weaponFits). RpgModels.FitWeapons dùng số này để xoay/đặt lại vũ khí lúc spawn.
import json
import os
import sys

import bpy
import mathutils

argv = sys.argv[sys.argv.index("--") + 1:]
MODELS, MANIFEST = argv[0], argv[1]


def to_unity(v):
    # nhân vật Blender nhìn -Y, Z lên, bên trái nhân vật = +X  ->  Unity: nhìn +Z, Y lên, bên phải = +X
    return [-v.x, v.z, -v.y]


def measure(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path, axis_forward="-Z", axis_up="Y")
    arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    weapons = [o for o in bpy.data.objects if o.type == "MESH" and o.name.startswith("Weapon_")]
    if not arms or not weapons:
        return []
    arm = arms[0]
    idle = next((a for a in bpy.data.actions if a.name.endswith("Idle")), None)
    if idle is not None:
        arm.animation_data_create()
        arm.animation_data.action = idle
        bpy.context.scene.frame_set(int(idle.frame_range[0]))
    bpy.context.view_layer.update()
    head = arm.matrix_world @ arm.pose.bones["head"].head if "head" in arm.pose.bones else None
    fits = []
    for w in weapons:
        bone = w.parent_bone
        if not bone or bone not in arm.pose.bones or head is None:
            continue
        hand = arm.matrix_world @ arm.pose.bones[bone].head
        pts = [w.matrix_world @ mathutils.Vector(c) for c in w.bound_box]
        mn = mathutils.Vector([min(p[i] for p in pts) for i in range(3)])
        mx = mathutils.Vector([max(p[i] for p in pts) for i in range(3)])
        # hộp bao chính xác theo đỉnh (bound_box là hộp trong trục object, xoay ra thế giới sẽ phình)
        vs = [w.matrix_world @ v.co for v in w.data.vertices]
        if vs:
            mn = mathutils.Vector([min(p[i] for p in vs) for i in range(3)])
            mx = mathutils.Vector([max(p[i] for p in vs) for i in range(3)])
        c = (mn + mx) * 0.5
        size = mx - mn
        fits.append({
            "weapon": w.name,
            "bone": bone,
            "handToCenter": [round(x, 5) for x in to_unity(c - hand)],
            "size": [round(abs(x), 5) for x in to_unity(size)],
            "handToHead": round((head - hand).length, 5),
        })
    return fits


def main():
    with open(MANIFEST, encoding="utf-8") as f:
        man = json.load(f)
    for m in man["models"]:
        if m.get("kind") != "character":
            continue
        path = os.path.join(MODELS, m["name"] + ".fbx")
        if not os.path.exists(path):
            continue
        fits = measure(path)
        m["weaponFits"] = fits
        print("FIT", m["name"], json.dumps(fits))
    with open(MANIFEST, "w", encoding="utf-8") as f:
        json.dump(man, f, ensure_ascii=False, indent=1)


main()
