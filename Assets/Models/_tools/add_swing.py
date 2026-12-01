# Agrega la accion "Swing" (golpe con el brazo derecho) al rig del jugador, partiendo de Idle.
import bpy, math, sys
from mathutils import Matrix, Vector

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = ARGS[0]
EXPORT = len(ARGS) > 1 and ARGS[1] == "export"

arm = bpy.data.objects["PlayerArmature"]
scene = bpy.context.scene
LENGTH = 9  # frames a 30 fps = 0.3 s (el cooldown de minar)
BONES = ["Chest", "RightUpperArm", "RightLowerArm", "RightHand"]

def smooth(a, b, t):
    t = max(0.0, min(1.0, t)); t = t * t * (3 - 2 * t); return a + (b - a) * t

def curve(t, keys):
    # keys: [(t, value)], interpolacion suave entre claves
    for (t0, v0), (t1, v1) in zip(keys, keys[1:]):
        if t <= t1:
            return smooth(v0, v1, (t - t0) / (t1 - t0))
    return keys[-1][1]

SHOULDER = [(0.0, 0.0), (0.35, -150.0), (0.6, -40.0), (1.0, 0.0)]   # Rx del brazo (negativo = hacia adelante)
ELBOW    = [(0.0, 0.0), (0.35, 70.0), (0.6, 0.0), (1.0, 0.0)]       # codo doblado en la preparacion
CHEST    = [(0.0, 0.0), (0.35, 10.0), (0.6, -12.0), (1.0, 0.0)]     # giro del pecho (Rz)

def about(head, axis, deg):
    return Matrix.Translation(head) @ Matrix.Rotation(math.radians(deg), 4, axis) @ Matrix.Translation(-head)

# Pose de partida: frame 1 de Idle.
arm.animation_data.action = bpy.data.actions["Idle"]
scene.frame_set(1)
bpy.context.view_layer.update()
idle_local = {b: arm.pose.bones[b].rotation_quaternion.copy() for b in BONES}

old = bpy.data.actions.get("Swing")
if old: bpy.data.actions.remove(old)
act = bpy.data.actions.new("Swing"); act.use_fake_user = True
arm.animation_data.action = act

for f in range(LENGTH + 1):
    t = f / LENGTH
    for b in BONES:
        arm.pose.bones[b].rotation_mode = 'QUATERNION'
        arm.pose.bones[b].rotation_quaternion = idle_local[b]
    bpy.context.view_layer.update()

    chest = arm.pose.bones["Chest"]
    chest.matrix = about(chest.head.copy(), 'Z', curve(t, CHEST)) @ chest.matrix
    bpy.context.view_layer.update()

    upper = arm.pose.bones["RightUpperArm"]
    upper.matrix = about(upper.head.copy(), 'X', curve(t, SHOULDER)) @ upper.matrix
    bpy.context.view_layer.update()

    lower = arm.pose.bones["RightLowerArm"]
    lower.matrix = about(lower.head.copy(), 'X', curve(t, ELBOW)) @ lower.matrix
    bpy.context.view_layer.update()

    for b in BONES:
        arm.pose.bones[b].keyframe_insert("rotation_quaternion", frame=f + 1)

act.frame_range = (1, LENGTH + 1); act.use_frame_range = True

# Renders de revision: costado (mira hacia -Y, se ve desde +X) y frente.
cam_data = bpy.data.cameras.new("CheckCam"); cam = bpy.data.objects.new("CheckCam", cam_data)
scene.collection.objects.link(cam); scene.camera = cam
scene.render.engine = 'BLENDER_WORKBENCH'; scene.display.shading.light = 'STUDIO'; scene.display.shading.color_type = 'MATERIAL'
scene.render.resolution_x = 300; scene.render.resolution_y = 300
target = Vector((0, 0, 1.6))
for name, frame in [("t0", 1), ("windup", 4), ("strike", 6), ("end", 10)]:
    for view, d in [("side", Vector((-1, 0, 0.1))), ("persp", Vector((-0.8, -1, 0.4)))]:
        cam.location = target + d.normalized() * 6.0
        cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
        scene.frame_set(frame)
        scene.render.filepath = f"{OUT}/swing_{name}_{view}.png"
        bpy.ops.render.render(write_still=True)
bpy.data.objects.remove(cam); bpy.data.cameras.remove(cam_data)
arm.animation_data.action = None
for b in arm.pose.bones:
    b.rotation_quaternion = (1, 0, 0, 0); b.location = (0, 0, 0)
print("SWING_OK frames", LENGTH + 1)

if EXPORT:
    sys.path.append(ARGS[2])
    import rig_tools
    body = bpy.data.objects["Body"]
    rig_tools.export(arm, body, ARGS[3], ARGS[4])
    print("EXPORT_OK")
