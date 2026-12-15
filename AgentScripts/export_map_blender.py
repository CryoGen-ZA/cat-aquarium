"""Builds the map dumped by ExportMap.cs and saves it as .blend and .fbx.

blender --background --factory-startup --python AgentScripts/export_map_blender.py -- <dump folder> <output folder>
"""
import json
import os
import sys

import bpy
from mathutils import Vector

dump_dir, out_dir = sys.argv[sys.argv.index('--') + 1:]
os.makedirs(out_dir, exist_ok=True)
with open(os.path.join(dump_dir, 'map.json')) as file:
    dump = json.load(file)

bpy.ops.wm.read_factory_settings(use_empty=True)


def linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def rgb(colour):
    return [linear(c) for c in colour[:3]]


def make_material(data):
    material = bpy.data.materials.new(data['name'])
    material.use_nodes = True
    nodes = material.node_tree.nodes
    shader = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')
    colour = rgb(data['color'])
    alpha = data['color'][3] if data['transparent'] else 1.0
    material.diffuse_color = colour + [alpha]
    shader.inputs['Base Color'].default_value = colour + [1.0]
    shader.inputs['Roughness'].default_value = 1.0 - data['smoothness']
    shader.inputs['Metallic'].default_value = data['metallic']
    shader.inputs['Alpha'].default_value = alpha
    if alpha < 1.0:
        material.surface_render_method = 'BLENDED'
    if any(c > 0 for c in data['emission']):
        shader.inputs['Emission Color'].default_value = rgb(data['emission']) + [1.0]
        shader.inputs['Emission Strength'].default_value = 1.0
    if data['texture']:
        image = bpy.data.images.load(os.path.join(dump_dir, data['texture']), check_existing=True)
        image.pack()
        node = nodes.new('ShaderNodeTexImage')
        node.image = image
        if data['name'] == 'Terrain':
            node.extension = 'EXTEND'
        material.node_tree.links.new(node.outputs['Color'], shader.inputs['Base Color'])
    return material


materials = {m['name']: (make_material(m), m) for m in dump['materials']}
collections = {}

for item in dump['objects']:
    flat = item['vertices']
    points = [Vector(flat[i:i + 3]) for i in range(0, len(flat), 3)]
    # The origin goes to the middle of the bottom, so each object can be moved and reused by itself.
    low = [min(p[i] for p in points) for i in range(3)]
    high = [max(p[i] for p in points) for i in range(3)]
    origin = Vector(((low[0] + high[0]) / 2, (low[1] + high[1]) / 2, low[2]))

    faces, slots, used = [], [], []
    for part in item['parts']:
        used.append(part['material'])
        triangles = part['triangles']
        for i in range(0, len(triangles), 3):
            faces.append(triangles[i:i + 3])
            slots.append(len(used) - 1)

    # Only the vertices some face uses, so hidden submeshes leave nothing loose behind.
    kept = sorted({v for face in faces for v in face})
    index = {old: new for new, old in enumerate(kept)}
    faces = [[index[v] for v in face] for face in faces]

    mesh = bpy.data.meshes.new(item['name'])
    mesh.from_pydata([points[v] - origin for v in kept], [], faces)
    for name in used:
        mesh.materials.append(materials[name][0])
    mesh.polygons.foreach_set('material_index', slots)

    layer = mesh.uv_layers.new(name='UVMap')
    uvs = item['uvs']
    values = []
    for polygon in mesh.polygons:
        data = materials[used[polygon.material_index]][1]
        for v in polygon.vertices:
            old = kept[v]
            values.append(uvs[old * 2] * data['tiling'][0] + data['offset'][0])
            values.append(uvs[old * 2 + 1] * data['tiling'][1] + data['offset'][1])
    layer.uv.foreach_set('vector', values)

    normals = item['normals']
    mesh.shade_smooth()
    mesh.normals_split_custom_set_from_vertices([normals[v * 3:v * 3 + 3] for v in kept])

    obj = bpy.data.objects.new(item['name'], mesh)
    obj.location = origin
    group = item['group']
    if group not in collections:
        collections[group] = bpy.data.collections.new(group)
        bpy.context.scene.collection.children.link(collections[group])
    collections[group].objects.link(obj)

blend = os.path.join(out_dir, 'CatQuariumMap.blend')
bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out_dir, 'CatQuariumMap.fbx'), object_types={'MESH'},
                         path_mode='COPY', embed_textures=True, mesh_smooth_type='FACE')
print('EXPORTED', len(dump['objects']), 'objects')
