"""Porta il manichino in Unity come FBX: gioco/Assets/Sumigassen/Modelli."""
import sys, os; QUI = os.path.dirname(os.path.abspath(__file__)); RADICE = os.path.normpath(os.path.join(QUI, '..', '..'))
import bpy; bpy.ops.wm.open_mainfile(filepath=os.path.join(RADICE, 'modelli', 'sumigassen.blend')); dove = os.path.join(RADICE, 'gioco', 'Assets', 'Sumigassen', 'Modelli'); os.makedirs(dove, exist_ok=True)

def togli_percorso(file):
    """Blender scrive nel modello il percorso del .blend, con il nome utente del PC: il repository è pubblico, resta solo il nome del file.
    La lunghezza non cambia, perché il formato FBX tiene il conto dei byte."""
    with open(file, 'rb') as f: dati = f.read()
    percorso = bpy.data.filepath.encode('utf-8')
    dati = dati.replace(percorso, os.path.basename(bpy.data.filepath).encode('utf-8').ljust(len(percorso)))
    for resto in (RADICE, os.path.expanduser('~')):
        for forma in (resto, resto.replace(os.sep, '/')):
            if forma.lower().encode('utf-8') in dati.lower(): os.remove(file); raise SystemExit('Nel modello è rimasto un percorso del PC: ' + file)
    with open(file, 'wb') as f: f.write(dati)

for nome in ('Manichino',):
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.data.collections[nome].objects: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(dove, nome + '.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=False, apply_scale_options='FBX_SCALE_UNITS', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='OFF', use_mesh_modifiers=False, primary_bone_axis='Y', secondary_bone_axis='X')
    togli_percorso(os.path.join(dove, nome + '.fbx'))
    print(nome, os.path.getsize(os.path.join(dove, nome + '.fbx'))//1024, 'KB')
