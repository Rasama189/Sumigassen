"""Materiali a colori pieni con un solo gradino d'ombra e contorno, come nel gioco, e le fotografie."""
import bpy, numpy as np
from mathutils import Vector
_m = {}
def colore(h):
    c = [(h >> s & 255)/255 for s in (16, 8, 0)]; return tuple(((q + .055)/1.055)**2.4 if q > .04045 else q/12.92 for q in c) + (1,)

def materiale(nome, h, ombra=0x9A8FB0, luce=0.0, contorno=True, venature=None):
    """Lo stesso conto dello shader Inchiostro: colore pieno, moltiplicato per il colore d'ombra dove la luce non arriva."""
    if nome in _m: return _m[nome]
    m = bpy.data.materials.new(nome); m.diffuse_color = colore(h); m['contorno'] = contorno; m['colore'] = h; m['ombra'] = ombra; m['luce'] = luce
    m.use_nodes = True; t = m.node_tree; t.nodes.clear(); n = t.nodes.new; L = t.links.new
    out, em = n('ShaderNodeOutputMaterial'), n('ShaderNodeEmission'); L(em.outputs[0], out.inputs[0])
    base = n('ShaderNodeRGB'); base.outputs[0].default_value = colore(h); base = base.outputs[0]
    if venature is not None:
        co, mp, no, r, mx = n('ShaderNodeTexCoord'), n('ShaderNodeMapping'), n('ShaderNodeTexNoise'), n('ShaderNodeValToRGB'), n('ShaderNodeMix')
        mp.inputs['Scale'].default_value = (34, 34, 3.2); no.inputs['Detail'].default_value = 3; no.inputs['Distortion'].default_value = .5
        L(co.outputs['Object'], mp.inputs[0]); L(mp.outputs[0], no.inputs['Vector']); L(no.outputs[0], r.inputs[0]); e = r.color_ramp.elements; e[0].position, e[1].position = .50, .58
        mx.data_type = 'RGBA'; L(r.outputs[0], mx.inputs[0]); L(base, mx.inputs[6]); mx.inputs[7].default_value = colore(venature); base = mx.outputs[2]
    if luce >= 1: L(base, em.inputs[0]); _m[nome] = m; return m
    df, sr, bw, rp, mul, mx = n('ShaderNodeBsdfDiffuse'), n('ShaderNodeShaderToRGB'), n('ShaderNodeRGBToBW'), n('ShaderNodeValToRGB'), n('ShaderNodeMix'), n('ShaderNodeMix')
    df.inputs[0].default_value = (1, 1, 1, 1); L(df.outputs[0], sr.inputs[0]); L(sr.outputs[0], bw.inputs[0]); L(bw.outputs[0], rp.inputs[0])
    e = rp.color_ramp.elements; e[0].position, e[1].position = .10, .14
    mul.data_type = mx.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = 1; L(base, mul.inputs[6]); mul.inputs[7].default_value = colore(ombra)
    L(rp.outputs[0], mx.inputs[0]); L(mul.outputs[2], mx.inputs[6]); L(base, mx.inputs[7]); L(mx.outputs[2], em.inputs[0]); _m[nome] = m; return m

def contorno():
    if '_contorno' in _m: return _m['_contorno']
    m = bpy.data.materials.new('contorno'); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); em, o = t.nodes.new('ShaderNodeEmission'), t.nodes.new('ShaderNodeOutputMaterial')
    em.inputs[0].default_value = colore(0x14161C); t.links.new(em.outputs[0], o.inputs[0]); m.use_backface_culling = True; m.use_backface_culling_shadow = True; _m['_contorno'] = m; return m

def con_contorno(oggetti, spesso=.0032):
    for o in oggetti:
        if o.type != 'MESH' or not o.data.materials or not o.data.materials[0].get('contorno', True) or 'contorno' in o.modifiers: continue
        n = len(o.data.materials); o.data.materials.append(contorno()); q = o.modifiers.new('contorno', 'SOLIDIFY'); q.thickness = spesso; q.offset = 1; q.use_flip_normals = True; q.use_rim = False; q.material_offset = n

def togli_contorno(oggetti):
    for o in oggetti:
        if o.type == 'MESH' and 'contorno' in o.modifiers: o.modifiers.remove(o.modifiers['contorno']); o.data.materials.pop(index=len(o.data.materials) - 1)

def scena(sfondo=0xEFE7D6, sole=(50, 0, -38)):
    s = bpy.context.scene; s.render.engine = 'BLENDER_EEVEE'; s.view_settings.view_transform = 'Standard'; s.eevee.taa_render_samples = 32; s.eevee.use_shadows = True
    w = bpy.data.worlds.new('carta'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
    s.render.film_transparent = True
    l = bpy.data.lights.new('sole', 'SUN'); l.energy = 3.14; l.angle = .01; o = bpy.data.objects.new('sole', l); s.collection.objects.link(o); o.rotation_euler = [np.radians(q) for q in sole]
    c = bpy.data.cameras.new('camera'); k = bpy.data.objects.new('camera', c); s.collection.objects.link(k); s.camera = k; s['sfondo'] = sfondo
    return k

def scatta(file, da, a, larga=700, alta=1000, mm=85, orto=None):
    s = bpy.context.scene; k = s.camera; k.location = da; k.rotation_euler = (Vector(a) - Vector(da)).to_track_quat('-Z', 'Y').to_euler(); k.data.lens = mm
    k.data.type = 'ORTHO' if orto else 'PERSP'
    if orto: k.data.ortho_scale = orto
    s.render.resolution_x, s.render.resolution_y = larga, alta; s.render.filepath = file; s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'; bpy.ops.render.render(write_still=True)

def foglio(file, foto, righe=1, sfondo=0xEFE7D6):
    """Mette le fotografie una accanto all'altra su un foglio."""
    A = []
    for f in foto:
        i = bpy.data.images.load(f, check_existing=False); w, h = i.size; p = np.empty(w*h*4, dtype=np.float32); i.pixels.foreach_get(p); A.append(p.reshape(h, w, 4)); bpy.data.images.remove(i)
    n = (len(A) + righe - 1)//righe; h, w = max(a.shape[0] for a in A), max(a.shape[1] for a in A); T = np.zeros((h*righe, w*n, 4), dtype=np.float32)
    T[..., :3] = [(sfondo >> q & 255)/255 for q in (16, 8, 0)]; T[..., 3] = 1
    for j, a in enumerate(A):
        r, c = righe - 1 - j//n, j % n; q = T[r*h:r*h + a.shape[0], c*w:c*w + a.shape[1], :3]; k = a[..., 3:4]; q[:] = q*(1 - k) + a[..., :3]*k
    i = bpy.data.images.new('foglio', w*n, h*righe); i.pixels.foreach_set(T.ravel()); i.filepath_raw = file; i.file_format = 'PNG'; i.save(); bpy.data.images.remove(i)
