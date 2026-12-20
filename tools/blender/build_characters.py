"""Builds Unity-ready character FBX files from the Quaternius CC0 kits (glTF).

One FBX per sex, all parts on ONE shared 65-bone skeleton (same as the Universal Animation
Library, so every UAL clip plays on it):
  Outfit_Peasant_*, Outfit_Ranger_*   clothing meshes
  Head, Eyes, Eyebrows                cut from the Universal Base Characters body (head+neck only)
  Body_Full                           the whole base body (used for monsters such as the troll)
  Hair_*                              every hairstyle; the game enables one
Base-colour textures are downscaled (the ASCII shader only needs colour) and embedded.

Run:  blender -b --factory-startup --python build_characters.py -- <kits_root> <out_dir>
"""
import bpy, sys, os

argv = sys.argv[sys.argv.index("--") + 1:]
KITS, OUT = argv[0], argv[1]
OUTFITS = os.path.join(KITS, "outfits/x/Modular Character Outfits - Fantasy[Standard]/Exports/glTF (Godot-Unreal)/Outfits")
UBC = os.path.join(KITS, "ubc/x/Universal Base Characters[Standard]")
HAIR = os.path.join(UBC, "Hairstyles/Rigged to Head Bone/glTF (Godot -Unreal)")
TEX_SIZE = 512

SETS = {
    "M": {"outfits": ["Male_Peasant", "Male_Ranger"], "base": "Superhero_Male_FullBody",
          "hair": ["Hair_SimpleParted", "Hair_Long", "Hair_Buzzed", "Hair_Beard", "Eyebrows_Regular"]},
    "F": {"outfits": ["Female_Peasant", "Female_Ranger"], "base": "Superhero_Female_FullBody",
          "hair": ["Hair_Buns", "Hair_Long", "Hair_BuzzedFemale", "Eyebrows_Female"]},
}
KEEP_HEAD = {"Head", "neck_01"}


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def import_gltf(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    return [o for o in bpy.data.objects if o not in before]


def alive(objs):
    out = []
    for o in objs:
        try:
            if o.name in bpy.data.objects:
                out.append(o)
        except ReferenceError:
            pass
    return out


def rebind(objs, arm, prefix):
    """Move every mesh of a freshly imported file onto the master armature, drop the rest."""
    for o in alive(objs):
        if o.type == 'MESH' and o.name.startswith("Icosphere"):
            bpy.data.objects.remove(o, do_unlink=True)
    for o in alive(objs):
        if o.type != 'MESH':
            continue
        mw = o.matrix_world.copy()
        o.parent = arm
        o.matrix_world = mw
        for m in o.modifiers:
            if m.type == 'ARMATURE':
                m.object = arm
        if prefix:
            o.name = prefix + o.name
    for o in alive(objs):
        if o.type == 'ARMATURE' and o != arm:
            bpy.data.objects.remove(o, do_unlink=True)
    for o in alive(objs):
        if o.type == 'EMPTY':
            bpy.data.objects.remove(o, do_unlink=True)


def keep_head_only(obj):
    """Delete every vertex whose strongest bone weight is not the head or neck."""
    names = {g.index: g.name for g in obj.vertex_groups}
    me = obj.data
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(me)
    deform = bm.verts.layers.deform.active
    kill = []
    for v in bm.verts:
        best, bw = None, -1
        for gi, w in v[deform].items():
            if w > bw:
                best, bw = names.get(gi), w
        if best not in KEEP_HEAD:
            kill.append(v)
    bmesh.ops.delete(bm, geom=kill, context='VERTS')
    bm.to_mesh(me)
    bm.free()


def export_textures(texdir, mapping):
    """Save each material's base-colour texture, downscaled, as a PNG; record material -> file."""
    os.makedirs(texdir, exist_ok=True)
    for mat in bpy.data.materials:
        if not mat.use_nodes:
            continue
        imgs = [n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image
                and any(k in n.image.name for k in ("BaseColor", "Dark", "Eye_Brown"))]
        if not imgs:
            continue
        img = imgs[0]
        if img.size[0] == 0:
            continue
        base = mat.name.split(".")[0]
        fname = img.name.split(".")[0].replace("_png", "")
        out = os.path.join(texdir, fname + ".png")
        if not os.path.exists(out):
            copy = img.copy()
            if copy.size[0] > TEX_SIZE:
                copy.scale(TEX_SIZE, TEX_SIZE)
            copy.filepath_raw = out
            copy.file_format = 'PNG'
            copy.save()
        mapping[base] = fname


def build(tag, cfg):
    reset()
    base_objs = import_gltf(os.path.join(UBC, "Base Characters/Godot - UE", cfg["base"] + ".gltf"))
    arm = next(o for o in base_objs if o.type == 'ARMATURE')
    arm.name = "Armature"
    meshes = [o for o in base_objs if o.type == 'MESH' and not o.name.startswith("Icosphere")]
    body = max(meshes, key=lambda o: len(o.data.vertices))
    # duplicate the body: one full copy for monsters, one cut to head+neck for outfits
    full = body.copy(); full.data = body.data.copy(); full.name = "Body_Full"
    bpy.context.collection.objects.link(full)
    body.name = "Part_Head"
    keep_head_only(body)
    for o in meshes:
        if o.name.startswith("Eyes"):
            o.name = "Part_Eyes"
        elif o.name.startswith("Eyebrows"):
            bpy.data.objects.remove(o, do_unlink=True)   # the hair kit's eyebrows are used instead
    rebind(base_objs, arm, "")

    for outfit in cfg["outfits"]:
        kind = outfit.split("_")[1]
        objs = import_gltf(os.path.join(OUTFITS, outfit + ".gltf"))
        for o in objs:
            if o.type == 'MESH' and not o.name.startswith("Icosphere"):
                o.name = "Outfit_" + kind + "_" + o.name.split("_", 2)[-1]
        rebind(objs, arm, "")
    for h in cfg["hair"]:
        objs = import_gltf(os.path.join(HAIR, h + ".gltf"))
        for o in objs:
            if o.type == 'MESH' and not o.name.startswith("Icosphere"):
                o.name = h
        rebind(objs, arm, "")

    export_textures(os.path.join(OUT, 'Textures'), MAPPING)
    for o in bpy.data.objects:
        o.select_set(o.type in {'MESH', 'ARMATURE'})
    out = os.path.join(OUT, f"Devour_Character_{tag}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=out, use_selection=True, object_types={'ARMATURE', 'MESH'},
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        add_leaf_bones=False, bake_anim=False, path_mode='STRIP', embed_textures=False,
        mesh_smooth_type='FACE', use_armature_deform_only=False)
    print("WROTE", out, [o.name for o in bpy.data.objects if o.type == 'MESH'])


import json
MAPPING = {}
os.makedirs(OUT, exist_ok=True)
for tag, cfg in SETS.items():
    build(tag, cfg)
with open(os.path.join(OUT, "Textures", "material_textures.json"), "w") as f:
    json.dump({"entries": [{"material": k, "texture": v} for k, v in sorted(MAPPING.items())]}, f, indent=1)
print("MAPPING", MAPPING)
