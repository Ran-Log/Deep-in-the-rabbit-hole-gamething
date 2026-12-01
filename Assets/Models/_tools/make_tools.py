# Modelos de las herramientas en la mano (spec 202e): 3 picos y 2 espadas, hechos de cubos.
# El origen es el punto donde la mano agarra; el mango va a lo largo de +Z (en Godot, +Y).
import bpy, sys, os, math
from mathutils import Vector

ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT_DIR, SOURCE_DIR, CHECK_DIR = ARGS[0], ARGS[1], ARGS[2]

WOOD = (0.45, 0.30, 0.16, 1)
DARK = (0.25, 0.22, 0.20, 1)
# Los mismos colores que los iconos de la hotbar (UI/ItemDisplay.cs).
PICK_HEADS = {"basic": (0.50, 0.42, 0.34, 1), "reinforced": (0.60, 0.60, 0.60, 1), "advanced": (0.82, 0.84, 0.90, 1)}
BLADES = {"iron": (0.82, 0.84, 0.90, 1), "gold": (0.95, 0.78, 0.25, 1)}

def material(name, color, metallic=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Roughness"].default_value = 0.7
    bsdf.inputs["Metallic"].default_value = metallic
    m.diffuse_color = color
    return m

def box(name, size, center, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(mat)
    return o

def join(parts, name):
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    # El origen queda en el agarre (0, 0, 0).
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    return o

def pickaxe(tier):
    head = material(f"PickHead_{tier}", PICK_HEADS[tier], 0.3 if tier != "basic" else 0.0)
    wood = material("Handle", WOOD)
    parts = [box("handle", (0.07, 0.07, 1.0), (0, 0, 0.25), wood)]
    # Cabeza curva: un bloque central y brazos que bajan hacia las puntas.
    parts.append(box("hc", (0.16, 0.13, 0.15), (0, 0, 0.78), head))
    for side in (-1, 1):
        parts.append(box("h1", (0.16, 0.10, 0.11), (side * 0.16, 0, 0.77), head))
        parts.append(box("h2", (0.14, 0.09, 0.09), (side * 0.30, 0, 0.72), head))
        parts.append(box("h3", (0.10, 0.07, 0.07), (side * 0.41, 0, 0.65), head))
    return join(parts, f"pickaxe_{tier}")

def sword(tier):
    blade = material(f"Blade_{tier}", BLADES[tier], 0.4)
    wood = material("Handle", WOOD)
    dark = material("Guard", DARK)
    parts = [
        box("grip", (0.07, 0.07, 0.26), (0, 0, 0.02), wood),
        box("pommel", (0.11, 0.11, 0.08), (0, 0, -0.15), dark),
        box("guard", (0.40, 0.10, 0.08), (0, 0, 0.19), dark),
        box("blade", (0.12, 0.04, 0.86), (0, 0, 0.66), blade),
        box("tip", (0.07, 0.04, 0.08), (0, 0, 1.13), blade),
    ]
    return join(parts, f"sword_{tier}")

def clear():
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete()

def export(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.ops.export_scene.gltf(filepath=os.path.join(OUT_DIR, obj.name + ".glb"), export_format='GLB',
        use_selection=True, export_yup=True, export_apply=True, export_animations=False)

def render(obj):
    scene = bpy.context.scene
    cam_data = bpy.data.cameras.new("Cam"); cam = bpy.data.objects.new("Cam", cam_data)
    scene.collection.objects.link(cam); scene.camera = cam
    scene.render.engine = 'BLENDER_WORKBENCH'; scene.display.shading.light = 'STUDIO'; scene.display.shading.color_type = 'MATERIAL'
    scene.render.resolution_x = 220; scene.render.resolution_y = 220
    target = Vector((0, 0, 0.5))
    cam.location = target + Vector((0.6, -1.4, 0.4)).normalized() * 2.6
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(CHECK_DIR, obj.name + ".png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam); bpy.data.cameras.remove(cam_data)

clear()
made = []
for t in PICK_HEADS: made.append(pickaxe(t))
for t in BLADES: made.append(sword(t))
for i, o in enumerate(made):
    for other in made: other.hide_render = other is not o
    o.location = (0, 0, 0)
    export(o)
    render(o)
for i, o in enumerate(made):
    o.hide_render = False
    o.location = (i * 1.2, 0, 0)  # en el .blend quedan uno al lado del otro
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SOURCE_DIR, "Tools.blend"))
print("TOOLS_OK", [o.name for o in made])
