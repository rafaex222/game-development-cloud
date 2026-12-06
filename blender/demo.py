import bpy
import json
import math
from pathlib import Path

out = Path("output")
out.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

def material(name, color, metallic=0.0, roughness=0.45):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1.0)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    return m

def cube(name, loc, scale, mat, bevel=0.08):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(mat)
    mod = obj.modifiers.new("Rounded edges", "BEVEL")
    mod.width = bevel
    mod.segments = 3
    obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    return obj

white = material("Ceramic white", (0.85, 0.92, 0.96))
blue = material("Ocean blue", (0.025, 0.32, 0.65), 0.25)
green = material("Fresh green", (0.12, 0.55, 0.20))
cube("Platform", (0, 0, -0.2), (7, 6, 0.4), white)
cube("Water surface", (0, 0, 0.02), (4.4, 3.4, 0.08), blue)
for x in (-2.8, 2.8):
    cube("Planter", (x, 0, 0.2), (0.8, 4, 0.4), white)
    for y in (-1.3, 0, 1.3):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=0.48, location=(x,y,0.75))
        obj = bpy.context.object
        obj.name = "Plant"
        obj.scale.z = 1.5
        obj.data.materials.append(green)
        for poly in obj.data.polygons:
            poly.use_smooth = True

meshes = [o for o in scene.objects if o.type == "MESH"]
bpy.ops.object.select_all(action="DESELECT")
for obj in meshes:
    obj.select_set(True)
bpy.ops.export_scene.gltf(filepath=str(out / "demo.glb"), export_format="GLB", use_selection=True)
bpy.ops.object.select_all(action="DESELECT")

from mathutils import Vector
def aim(obj, point):
    obj.rotation_euler = (Vector(point)-obj.location).to_track_quat("-Z","Y").to_euler()

bpy.ops.object.camera_add(location=(8,-10,8))
scene.camera = bpy.context.object
aim(scene.camera, (0,0,0.15))
scene.camera.data.type = "ORTHO"
scene.camera.data.ortho_scale = 10.5
for loc, power, size in [((1,-4,8),1500,5),((-5,4,5),1000,4)]:
    bpy.ops.object.light_add(type="AREA", location=loc)
    light = bpy.context.object
    light.data.energy = power
    light.data.shape = "DISK"
    light.data.size = size
    aim(light, (0,0,0))
scene.world = bpy.data.worlds.new("Studio")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.35,0.45,0.55,1)
scene.world.node_tree.nodes["Background"].inputs[1].default_value = 0.5
scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 16
# Ubuntu Blender package lacks OpenImageDenoise; disable it for CPU smoke test.
scene.cycles.use_denoising = False
for layer in scene.view_layers:
    if hasattr(layer.cycles, "use_denoising"):
        layer.cycles.use_denoising = False
print("Cycles CPU: denoising disabled")
scene.render.resolution_x = 960
scene.render.resolution_y = 720
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.filepath = "//preview.png"
bpy.ops.wm.save_as_mainfile(filepath=str((out/"demo.blend").resolve()))
bpy.ops.render.render(write_still=True)

for name in ("demo.blend", "demo.glb", "preview.png"):
    p = out / name
    assert p.is_file() and p.stat().st_size > 100, name
assert (out/"demo.glb").read_bytes()[:4] == b"glTF"
assert (out/"preview.png").read_bytes()[:8] == bytes.fromhex("89504e470d0a1a0a")
report = {"blender": bpy.app.version_string, "mesh_count": len(meshes), "files": {name: (out/name).stat().st_size for name in ("demo.blend","demo.glb","preview.png")}, "passed": True}
(out/"report.json").write_text(json.dumps(report, indent=2))
print(json.dumps(report))
