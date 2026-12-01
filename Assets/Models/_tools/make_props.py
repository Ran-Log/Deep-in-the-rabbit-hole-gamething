# Modelos de los props (spec 204b), hechos de cubos en el estilo de los modelos de Jorge.
# Cada uno tiene el origen en el piso, al centro; el frente es -Y (en Godot, +Z), como el jugador.
# Las medidas calzan con la colision que ya tienen las escenas.
import bpy, sys, os, math
from mathutils import Vector

ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT_DIR, SOURCE_DIR, CHECK_DIR = ARGS[0], ARGS[1], ARGS[2]

def material(name, color, emission=0.0, metallic=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Roughness"].default_value = 0.8
    bsdf.inputs["Metallic"].default_value = metallic
    if emission > 0:
        bsdf.inputs["Emission Color"].default_value = color
        bsdf.inputs["Emission Strength"].default_value = emission
    m.diffuse_color = color
    return m

WOOD = material("Wood", (0.45, 0.30, 0.17, 1))
WOOD_DARK = material("WoodDark", (0.33, 0.20, 0.10, 1))
STONE = material("Stone", (0.42, 0.42, 0.44, 1))
STONE_DARK = material("StoneDark", (0.30, 0.30, 0.32, 1))
METAL = material("Metal", (0.26, 0.26, 0.29, 1), metallic=0.5)
TRIM = material("Trim", (0.75, 0.60, 0.25, 1), metallic=0.4)
CLOTH = material("Cloth", (0.25, 0.18, 0.12, 1))
DIRT = material("Dirt", (0.30, 0.20, 0.12, 1))
DIRT_LIGHT = material("DirtLight", (0.38, 0.26, 0.15, 1))
HOLE = material("Hole", (0.06, 0.04, 0.03, 1))
EMBER = material("Ember", (1.00, 0.50, 0.12, 1), emission=2.0)
FLAME_LOW = material("FlameLow", (1.00, 0.42, 0.08, 1), emission=2.2)
FLAME_MID = material("FlameMid", (1.00, 0.65, 0.15, 1), emission=2.6)
FLAME_TOP = material("FlameTop", (1.00, 0.90, 0.45, 1), emission=3.0)
MATTRESS = material("Mattress", (0.85, 0.82, 0.72, 1))
BLANKET = material("Blanket", (0.55, 0.18, 0.16, 1))
BLANKET_FOLD = material("BlanketFold", (0.68, 0.26, 0.22, 1))
PILLOW = material("Pillow", (0.92, 0.90, 0.84, 1))
WATER = material("Water", (0.20, 0.45, 0.75, 1))

def box(size, center, mat, rot_z=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center, rotation=(0, 0, math.radians(rot_z)))
    o = bpy.context.active_object
    o.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    o.data.materials.append(mat)
    return o

def cylinder(radius, depth, center, mat, vertices=10):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=center)
    o = bpy.context.active_object
    o.data.materials.append(mat)
    return o

def join(parts, name):
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    return o

def torch_post():
    return join([
        box((0.36, 0.36, 0.08), (0, 0, 0.04), STONE),
        box((0.16, 0.16, 1.00), (0, 0, 0.55), WOOD_DARK),
        box((0.14, 0.14, 0.75), (0, 0, 1.40), WOOD_DARK),
        box((0.30, 0.30, 0.06), (0, 0, 1.76), WOOD),
        box((0.26, 0.26, 0.20), (0, 0, 1.88), CLOTH),
    ], "torch_post")

# La llama: se comparte entre la antorcha y la fogata (en la fogata va mas grande).
def flame():
    return join([
        box((0.30, 0.30, 0.28), (0, 0, 0.14), FLAME_LOW),
        box((0.22, 0.22, 0.22), (0.02, 0, 0.36), FLAME_MID, rot_z=25),
        box((0.13, 0.13, 0.15), (-0.02, 0.01, 0.54), FLAME_TOP, rot_z=45),
    ], "flame")

def chest_base():
    parts = [
        box((1.40, 0.90, 0.80), (0, 0, 0.40), WOOD),
        box((1.42, 0.92, 0.06), (0, 0, 0.26), WOOD_DARK),
        box((1.42, 0.92, 0.06), (0, 0, 0.56), WOOD_DARK),
        box((0.20, 0.06, 0.25), (0, -0.47, 0.68), TRIM),
        box((0.05, 0.02, 0.09), (0, -0.505, 0.66), HOLE),
    ]
    for x in (-0.68, 0.68):
        for y in (-0.43, 0.43):
            parts.append(box((0.08, 0.08, 0.80), (x, y, 0.40), TRIM))
    return join(parts, "chest_base")

# La tapa tiene el origen en la bisagra (borde de atras, arriba): asi se abre girando en X.
def chest_lid():
    return join([
        box((1.45, 0.95, 0.25), (0, -0.475, 0.125), WOOD),
        box((0.08, 0.97, 0.27), (-0.5, -0.475, 0.125), TRIM),
        box((0.08, 0.97, 0.27), (0.5, -0.475, 0.125), TRIM),
        box((0.18, 0.04, 0.12), (0, -0.965, 0.06), TRIM),
    ], "chest_lid")

def ant_nest():
    parts = []
    layers = [((3.0, 2.0), 0.40, 0.20), ((2.3, 1.5), 0.40, 0.60), ((1.6, 1.0), 0.35, 0.95), ((0.9, 0.9), 0.30, 1.25)]
    for i, ((a, b), h, z) in enumerate(layers):
        mat = DIRT if i % 2 == 0 else DIRT_LIGHT
        parts.append(box((a, b, h), (0, 0, z), mat))
        parts.append(box((b, a, h), (0, 0, z), mat))
    # Bultos de tierra y agujeros por donde salen las hormigas.
    for x, y, z in [(0.9, 0.6, 0.55), (-1.0, -0.4, 0.5), (0.3, -1.0, 0.6), (-0.4, 0.9, 0.9)]:
        parts.append(box((0.35, 0.35, 0.3), (x, y, z), DIRT_LIGHT))
    for x, y, z, rz in [(0, -1.16, 0.55, 0), (1.16, 0, 0.55, 90), (-0.82, 0, 0.92, 90), (0, 0.52, 1.25, 0)]:
        parts.append(box((0.38, 0.08, 0.26), (x, y, z), HOLE, rot_z=rz))
    # El corazon brillante del nido, arriba (romperlo es el objetivo).
    parts.append(box((0.42, 0.42, 0.26), (0, 0, 1.45), EMBER))
    parts.append(box((0.14, 0.14, 0.10), (0, -1.17, 0.52), EMBER))
    return join(parts, "ant_nest")

def campfire():
    parts = [box((0.9, 0.9, 0.05), (0, 0, 0.025), STONE_DARK)]
    for i in range(10):
        ang = i * 36
        x = 0.85 * math.cos(math.radians(ang)); y = 0.85 * math.sin(math.radians(ang))
        mat = STONE if i % 2 == 0 else STONE_DARK
        parts.append(box((0.32, 0.26, 0.24 + 0.04 * (i % 3)), (x, y, 0.13), mat, rot_z=ang))
    for ang in (0, 60, 120):
        parts.append(box((1.25, 0.16, 0.16), (0, 0, 0.18 + ang / 1200), WOOD_DARK, rot_z=ang))
    parts.append(box((0.30, 0.30, 0.10), (0, 0, 0.16), EMBER))
    return join(parts, "campfire")

def bed():
    parts = []
    for x in (-0.8, 0.8):
        for y in (-1.5, 1.5):
            parts.append(box((0.15, 0.15, 0.25), (x, y, 0.125), WOOD_DARK))
    parts += [
        box((1.80, 3.20, 0.15), (0, 0, 0.30), WOOD),
        box((1.80, 0.12, 0.80), (0, 1.56, 0.60), WOOD_DARK),
        box((1.80, 0.12, 0.45), (0, -1.56, 0.45), WOOD_DARK),
        box((1.60, 3.00, 0.20), (0, 0, 0.47), MATTRESS),
        box((1.68, 2.00, 0.10), (0, -0.45, 0.60), BLANKET),
        box((1.70, 0.20, 0.12), (0, 0.50, 0.62), BLANKET_FOLD),
        box((1.20, 0.50, 0.16), (0, 1.15, 0.63), PILLOW),
    ]
    return join(parts, "bed")

def workbench():
    parts = []
    for x in (-0.95, 0.95):
        for y in (-0.45, 0.45):
            parts.append(box((0.15, 0.15, 0.80), (x, y, 0.40), WOOD_DARK))
    parts += [
        box((2.00, 1.00, 0.06), (0, 0, 0.25), WOOD_DARK),
        box((2.20, 1.20, 0.12), (0, 0, 0.86), WOOD),
        box((2.22, 0.04, 0.13), (0, -0.2, 0.86), WOOD_DARK),
        box((2.22, 0.04, 0.13), (0, 0.2, 0.86), WOOD_DARK),
        # Yunque
        box((0.45, 0.35, 0.12), (0.1, 0, 0.98), METAL),
        box((0.25, 0.20, 0.15), (0.1, 0, 1.11), METAL),
        box((0.80, 0.32, 0.14), (0.15, 0, 1.25), METAL),
        box((0.22, 0.18, 0.10), (0.62, 0, 1.27), METAL),
        # Martillo
        box((0.50, 0.06, 0.06), (-0.65, 0.25, 0.95), WOOD_DARK, rot_z=15),
        box((0.10, 0.18, 0.11), (-0.42, 0.31, 0.95), METAL, rot_z=15),
    ]
    return join(parts, "workbench")

def water_barrel():
    return join([
        cylinder(0.50, 1.10, (0, 0, 0.55), WOOD),
        cylinder(0.52, 0.08, (0, 0, 0.20), METAL),
        cylinder(0.52, 0.08, (0, 0, 0.90), METAL),
        cylinder(0.44, 0.02, (0, 0, 1.105), WATER),
    ], "water_barrel")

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
    scene.render.resolution_x = 260; scene.render.resolution_y = 260
    size = max(obj.dimensions)
    target = Vector((0, 0, obj.dimensions.z * 0.45))
    cam.location = target + Vector((0.9, -1.3, 0.8)).normalized() * (size * 1.9 + 0.8)
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(CHECK_DIR, "prop_" + obj.name + ".png")
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam); bpy.data.cameras.remove(cam_data)

bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete()

made = [torch_post(), flame(), chest_base(), chest_lid(), ant_nest(), campfire(), bed(), workbench(), water_barrel()]
for o in made:
    for other in made: other.hide_render = other is not o
    export(o)
    render(o)
for i, o in enumerate(made):
    o.hide_render = False
    o.location = (i * 3.5, 0, 0)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SOURCE_DIR, "Props.blend"))
print("PROPS_OK", [o.name for o in made])
