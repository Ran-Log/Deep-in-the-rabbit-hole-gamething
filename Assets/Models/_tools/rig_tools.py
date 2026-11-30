# Helpers used to rig the enemy models (run inside Blender).
import bpy, math
from mathutils import Vector, Matrix, Quaternion

D = math.radians
def Rx(a): return Quaternion((1, 0, 0), D(a))
def Ry(a): return Quaternion((0, 1, 0), D(a))
def Rz(a): return Quaternion((0, 0, 1), D(a))
I = Quaternion()


def merge_meshes(rotate_z90=False):
    """Joins every mesh object into one mesh 'Mesh'. Returns (obj, vsrc, fsrc) with source object names."""
    for o in list(bpy.data.objects):
        if o.type != 'MESH':
            bpy.data.objects.remove(o)
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    R = Matrix.Rotation(math.pi / 2, 4, 'Z') if rotate_z90 else Matrix.Identity(4)
    verts, faces, vsrc, fsrc = [], [], [], []
    for o in meshes:
        base = len(verts)
        M = R @ o.matrix_world
        for v in o.data.vertices:
            verts.append(M @ v.co); vsrc.append(o.name)
        for p in o.data.polygons:
            faces.append([base + i for i in p.vertices]); fsrc.append(o.name)
    me = bpy.data.meshes.new("Mesh")
    me.from_pydata([tuple(v) for v in verts], [], faces)
    me.update()
    for o in meshes:
        bpy.data.objects.remove(o)
    obj = bpy.data.objects.new("Mesh", me)
    bpy.data.scenes[0].collection.objects.link(obj)
    return obj, vsrc, fsrc


def make_material(name, color):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = color
    b.inputs["Roughness"].default_value = 0.85
    m.diffuse_color = color
    return m


def assign_materials(obj, fsrc, mats, pick):
    """mats: list of (name, color). pick(src, center, normal) -> name."""
    me = obj.data
    me.materials.clear()
    index = {}
    for name, col in mats:
        index[name] = len(me.materials)
        me.materials.append(make_material(name, col))
    for p, src in zip(me.polygons, fsrc):
        p.material_index = index[pick(src, p.center, p.normal)]
    # UVs: the "Face" polygons get the whole 0..1 square, seen from the front (-Y)
    uv = me.uv_layers.new(name="UVMap").data
    if "Face" in index:
        fi = index["Face"]
        pts = [me.vertices[v].co for p in me.polygons if p.material_index == fi for v in p.vertices]
        if pts:
            x0 = min(c.x for c in pts); x1 = max(c.x for c in pts)
            z0 = min(c.z for c in pts); z1 = max(c.z for c in pts)
            for p in me.polygons:
                if p.material_index != fi: continue
                for li in p.loop_indices:
                    c = me.vertices[me.loops[li].vertex_index].co
                    uv[li].uv = ((c.x - x0) / max(x1 - x0, 1e-6), (c.z - z0) / max(z1 - z0, 1e-6))
    return index


def normalize(obj, scale):
    """Centres x/y, puts the lowest point at z=0 and scales. Returns N(point) for bone positions."""
    me = obj.data
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    off = Vector(((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, min(zs)))
    me.transform(Matrix.Scale(scale, 4) @ Matrix.Translation(-off))
    me.update()
    return lambda p: (Vector(p) - off) * scale


def build_armature(obj, N, bones):
    """bones: list of (name, head, tail, parent) in source coordinates."""
    arm_data = bpy.data.armatures.new("Skeleton")
    arm = bpy.data.objects.new("Armature", arm_data)
    bpy.data.scenes[0].collection.objects.link(arm)
    vl = bpy.context.view_layer
    vl.objects.active = arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = {}
    for name, h, t, parent in bones:
        b = arm_data.edit_bones.new(name)
        b.head = N(h); b.tail = N(t); b.roll = 0
        if parent: b.parent = eb[parent]
        eb[name] = b
    bpy.ops.object.mode_set(mode='OBJECT')
    obj.parent = arm
    mod = obj.modifiers.new("Armature", 'ARMATURE'); mod.object = arm
    return arm


def assign_weights(obj, src_coords, vsrc, weigh):
    """weigh(src, co_in_source_coords) -> {bone: weight}"""
    groups = {}
    for v, co, src in zip(obj.data.vertices, src_coords, vsrc):
        for bone, w in weigh(src, co).items():
            g = groups.get(bone) or obj.vertex_groups.new(name=bone)
            groups[bone] = g
            g.add([v.index], w, 'REPLACE')
    return {k: 0 for k in groups}


def make_actions(arm, anims, root="Body"):
    """anims: list of (name, frames, fn, step); fn(t) -> (pose {bone: world_quat}, root_offset Vector in meters)."""
    rest = {b.name: b.matrix_local.to_quaternion() for b in arm.data.bones}
    arm.animation_data_create()
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    for name, length, fn, step in anims:
        old = bpy.data.actions.get(name)
        if old: bpy.data.actions.remove(old)
        act = bpy.data.actions.new(name); act.use_fake_user = True
        arm.animation_data.action = act
        prev = {}
        for f in range(0, length + 1, step):
            pose, off = fn(f / length)
            for pb in arm.pose.bones:
                M = rest[pb.name]
                q = M.inverted() @ pose.get(pb.name, I) @ M
                if pb.name in prev and prev[pb.name].dot(q) < 0: q.negate()
                prev[pb.name] = q
                pb.rotation_quaternion = q
                pb.keyframe_insert("rotation_quaternion", frame=f + 1)
                if pb.name == root:
                    pb.location = M.inverted() @ Vector(off)
                    pb.keyframe_insert("location", frame=f + 1)
        act.frame_range = (1, length + 1); act.use_frame_range = True
    arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)


def export(arm, obj, glb_path, blend_path):
    bpy.context.scene.render.fps = 30
    for o in bpy.context.view_layer.objects: o.select_set(False)
    arm.select_set(True); obj.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.gltf(filepath=glb_path, export_format='GLB', use_selection=True,
        export_animations=True, export_animation_mode='ACTIONS', export_skins=True,
        export_yup=True, export_apply=False, export_force_sampling=True, export_frame_range=False)
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)


def render_checks(arm, out_prefix, shots):
    """shots: list of (action, frame). Renders from the front-right and the side."""
    scene = bpy.context.scene
    cam_data = bpy.data.cameras.get("CheckCam") or bpy.data.cameras.new("CheckCam")
    cam = bpy.data.objects.get("CheckCam") or bpy.data.objects.new("CheckCam", cam_data)
    if cam.name not in scene.collection.objects: scene.collection.objects.link(cam)
    scene.camera = cam
    scene.render.engine = 'BLENDER_WORKBENCH'; scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'MATERIAL'
    scene.render.resolution_x = 360; scene.render.resolution_y = 300
    pts = [arm.matrix_world @ b.head_local for b in arm.data.bones]
    ctr = sum(pts, Vector()) / len(pts)
    files = []
    for i, (act, f, view) in enumerate(shots):
        d = Vector((1.0, -1.2, 0.7)) if view == "persp" else Vector((1, 0, 0.05))
        cam.location = ctr + d.normalized() * 4.0
        cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()
        cam_data.lens = 45
        arm.animation_data.action = bpy.data.actions[act] if act else None
        scene.frame_set(f)
        scene.render.filepath = f"{out_prefix}_{i}.png"
        bpy.ops.render.render(write_still=True)
        files.append(scene.render.filepath)
    arm.animation_data.action = None
    return files
