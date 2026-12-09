# Butcher Hero - render ảnh kiểm tra các FBX đã xuất (nhập lại FBX -> xếp hàng -> render).
#   blender -b -P Tools/BlenderPipeline/render_preview.py -- --dir <Models> --names a,b,c --out preview.png [--clip Idle --frame 8]
import argparse
import math
import os
import sys

import bpy
import mathutils


def args():
    argv = sys.argv[sys.argv.index("--") + 1:]
    p = argparse.ArgumentParser()
    p.add_argument("--dir", required=True)
    p.add_argument("--names", required=True)
    p.add_argument("--out", required=True)
    p.add_argument("--clip", default="Idle")
    p.add_argument("--frame", type=int, default=8)
    p.add_argument("--yaw", type=float, default=25.0)
    return p.parse_args(argv)


def vc_material():
    m = bpy.data.materials.new("VC")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    attr = nt.nodes.new("ShaderNodeVertexColor")
    attr.layer_name = "Col"
    nt.links.new(attr.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.8
    return m


def main():
    a = args()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    mat = vc_material()
    names = [n for n in a.names.split(",") if n]
    spacing = 1.3
    for i, n in enumerate(names):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(a.dir, n + ".fbx"))
        new = [o for o in bpy.data.objects if o not in before]
        holder = bpy.data.objects.new("H_" + n, None)
        sc.collection.objects.link(holder)
        for o in new:
            if o.parent is None:
                o.parent = holder
            if o.type == "MESH":
                o.data.materials.clear()
                o.data.materials.append(mat)
            if o.type == "ARMATURE":
                acts = [x for x in bpy.data.actions if x.name.endswith("|" + a.clip) or x.name == a.clip]
                if acts:
                    o.animation_data_create()
                    o.animation_data.action = acts[-1]
        holder.location = ((i - (len(names) - 1) / 2) * spacing, 0, 0)
        holder.rotation_euler = (0, 0, math.radians(a.yaw))
    sc.frame_set(a.frame)

    # nền + đèn + camera nhìn từ trước (-Y) hơi cao
    bpy.ops.mesh.primitive_plane_add(size=40)
    sc.world = bpy.data.worlds.new("W")
    sc.world.color = (0.03, 0.08, 0.1)
    sun = bpy.data.lights.new("Sun", "SUN")
    sun.energy = 3.5
    so = bpy.data.objects.new("Sun", sun)
    so.rotation_euler = (math.radians(50), 0, math.radians(-35))
    sc.collection.objects.link(so)
    cam = bpy.data.cameras.new("Cam")
    cam.type = "ORTHO"
    cam.ortho_scale = max(2.0, len(names) * spacing + 0.4)
    co = bpy.data.objects.new("Cam", cam)
    co.location = (0, -8, 2.6)
    co.rotation_euler = (math.radians(78), 0, 0)
    sc.collection.objects.link(co)
    sc.camera = co
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 12
    sc.cycles.device = "CPU"
    sc.cycles.use_denoising = False
    sc.cycles.samples = 24
    sc.render.resolution_x = int(260 * len(names))
    sc.render.resolution_y = 420
    sc.render.filepath = a.out
    bpy.ops.render.render(write_still=True)
    print("[preview] wrote", a.out)


main()
