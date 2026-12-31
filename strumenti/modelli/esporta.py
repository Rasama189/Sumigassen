"""Porta corpo, manichino e completo in Unity come FBX: gioco/Assets/Sumigassen/Modelli."""
import sys, os; QUI = os.path.dirname(os.path.abspath(__file__)); RADICE = os.path.normpath(os.path.join(QUI, '..', '..'))
import bpy; bpy.ops.wm.open_mainfile(filepath=os.path.join(RADICE, 'modelli', 'sumigassen.blend')); dove = os.path.join(RADICE, 'gioco', 'Assets', 'Sumigassen', 'Modelli'); os.makedirs(dove, exist_ok=True)
for nome in ('Personaggio', 'Manichino'):
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.data.collections[nome].objects: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(dove, nome + '.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=False, apply_scale_options='FBX_SCALE_UNITS', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='OFF', use_mesh_modifiers=False, primary_bone_axis='Y', secondary_bone_axis='X')
    print(nome, os.path.getsize(os.path.join(dove, nome + '.fbx'))//1024, 'KB')
