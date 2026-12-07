import bpy, sys, math, mathutils
a=sys.argv[sys.argv.index('--')+1:]
glb,front,back,bbs,out=a[0],a[1],a[2],a[3],a[4]
rotz=float(a[5]) if len(a)>5 else 0
bx0,by0,bx1,by1=map(float,bbs.split(','))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=glb)
ms=[o for o in bpy.context.scene.objects if o.type=='MESH']
bpy.ops.object.select_all(action='DESELECT')
for o in ms: o.select_set(True)
bpy.context.view_layer.objects.active=ms[0]
if len(ms)>1: bpy.ops.object.join()
o=bpy.context.view_layer.objects.active
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
o.rotation_mode='XYZ'; o.rotation_euler.z+=math.radians(rotz)
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
for e in [x for x in bpy.context.scene.objects if x!=o]: bpy.data.objects.remove(e)
# normalize: height 1.0 (scale later in Unity), feet at z=0, centered x/y
bb=[mathutils.Vector(c) for c in o.bound_box]
mn=mathutils.Vector([min(v[i] for v in bb) for i in range(3)]); mx=mathutils.Vector([max(v[i] for v in bb) for i in range(3)])
s=1.0/(mx.z-mn.z)
for v in o.data.vertices:
    v.co=mathutils.Vector(((v.co.x-(mn.x+mx.x)/2)*s,(v.co.y-(mn.y+mx.y)/2)*s,(v.co.z-mn.z)*s))
W=(mx.x-mn.x)*s
# decimate
d=o.modifiers.new('d','DECIMATE'); d.ratio=min(1.0,16000/len(o.data.polygons))
bpy.ops.object.modifier_apply(modifier='d')
bpy.ops.object.shade_smooth()
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=0.003)
bpy.ops.object.mode_set(mode='OBJECT')
mat=bpy.data.materials.new('m'); mat.use_nodes=True; o.data.materials.clear(); o.data.materials.append(mat)
nt=mat.node_tree; N=nt.nodes; L=nt.links
for n in list(N): N.remove(n)
tc=N.new('ShaderNodeTexCoord'); sep=N.new('ShaderNodeSeparateXYZ'); L.new(tc.outputs['Object'],sep.inputs[0])
comb=N.new('ShaderNodeCombineXYZ'); L.new(sep.outputs['X'],comb.inputs['X']); L.new(sep.outputs['Z'],comb.inputs['Y'])
mp=N.new('ShaderNodeMapping')
# u = bx0 + (x+W/2)/W*(bx1-bx0) ; v = by0 + z*(by1-by0)
sx=(bx1-bx0)/W; sy=(by1-by0)/1.0
mp.inputs['Scale'].default_value=(sx,sy,1); mp.inputs['Location'].default_value=(bx0+W/2*sx,by0,0)
L.new(comb.outputs[0],mp.inputs[0])
def img(p):
    t=N.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(p); t.extension='EXTEND'; L.new(mp.outputs[0],t.inputs[0]); return t
tf=img(front); tb=img(back)
# mirror back texture u? back view: left-right swap is natural since same x
geo=N.new('ShaderNodeNewGeometry'); sn=N.new('ShaderNodeSeparateXYZ'); L.new(geo.outputs['Normal'],sn.inputs[0])
mr=N.new('ShaderNodeMapRange'); mr.inputs['From Min'].default_value=-0.45; mr.inputs['From Max'].default_value=-0.05; mr.interpolation_type='SMOOTHSTEP'
L.new(sn.outputs['Y'],mr.inputs['Value'])
mix=N.new('ShaderNodeMix'); mix.data_type='RGBA'
L.new(mr.outputs[0],mix.inputs['Factor']); L.new(tf.outputs['Color'],mix.inputs[6]); L.new(tb.outputs['Color'],mix.inputs[7])
em=N.new('ShaderNodeEmission'); L.new(mix.outputs[2],em.inputs[0])
outn=N.new('ShaderNodeOutputMaterial'); L.new(em.outputs[0],outn.inputs[0])
bk=bpy.data.images.new('bake',1024,1024); tn=N.new('ShaderNodeTexImage'); tn.image=bk; N.active=tn
sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=4; sc.cycles.device='CPU'
sc.render.bake.margin=8
o.select_set(True)
bpy.ops.object.bake(type='EMIT')
bk.filepath_raw=out+'.png'; bk.file_format='PNG'; bk.save()
# final material: principled with baked tex
for n in list(N): N.remove(n)
t=N.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(out+'.png')
p=N.new('ShaderNodeBsdfPrincipled'); p.inputs['Roughness'].default_value=0.6
L.new(t.outputs['Color'],p.inputs['Base Color']); outn=N.new('ShaderNodeOutputMaterial'); L.new(p.outputs[0],outn.inputs[0])
bpy.ops.export_scene.gltf(filepath=out+'.glb',export_format='GLB',use_selection=True)
print('DONE',len(o.data.polygons),'W',W)
