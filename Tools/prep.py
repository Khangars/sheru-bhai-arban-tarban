# Blender: normalize + decimate + UV, bake object-space position & normal maps to .npy
import bpy, sys, math, mathutils, numpy as np
a=sys.argv[sys.argv.index('--')+1:]; glb,outp,rotz=a[0],a[1],float(a[2]) if len(a)>2 else 0
R=1024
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
vs=np.array([v.co[:] for v in o.data.vertices]); mn,mx=vs.min(0),vs.max(0); s=1.0/(mx[2]-mn[2])
for v in o.data.vertices:
    v.co=mathutils.Vector(((v.co.x-(mn[0]+mx[0])/2)*s,(v.co.y-(mn[1]+mx[1])/2)*s,(v.co.z-mn[2])*s))
d=o.modifiers.new('d','DECIMATE'); d.ratio=min(1.0,18000/len(o.data.polygons)); bpy.ops.object.modifier_apply(modifier='d')
bpy.ops.object.shade_smooth()
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(60),island_margin=0.004)
bpy.ops.object.mode_set(mode='OBJECT')
mat=bpy.data.materials.new('m'); mat.use_nodes=True; o.data.materials.clear(); o.data.materials.append(mat)
N=mat.node_tree.nodes; L=mat.node_tree.links
for n in list(N): N.remove(n)
geo=N.new('ShaderNodeNewGeometry'); em=N.new('ShaderNodeEmission'); out=N.new('ShaderNodeOutputMaterial'); L.new(em.outputs[0],out.inputs[0])
img=bpy.data.images.new('b',R,R,float_buffer=True); img.colorspace_settings.name='Non-Color'
tn=N.new('ShaderNodeTexImage'); tn.image=img; N.active=tn
sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=1; sc.cycles.device='CPU'; sc.render.bake.margin=0
o.select_set(True)
res={}
for name,sock in (('pos','Position'),('nrm','Normal')):
    for l in list(em.inputs[0].links): L.remove(l)
    L.new(geo.outputs[sock],em.inputs[0])
    img.pixels.foreach_set(np.zeros(R*R*4,dtype=np.float32))
    bpy.ops.object.bake(type='EMIT')
    px=np.empty(R*R*4,dtype=np.float32); img.pixels.foreach_get(px); res[name]=px.reshape(R,R,4)
# coverage mask: bake constant 1
for l in list(em.inputs[0].links): L.remove(l)
em.inputs[0].default_value=(1,1,1,1)
img.pixels.foreach_set(np.zeros(R*R*4,dtype=np.float32)); bpy.ops.object.bake(type='EMIT')
px=np.empty(R*R*4,dtype=np.float32); img.pixels.foreach_get(px); res['mask']=px.reshape(R,R,4)[...,0]
np.savez(outp+'.npz',**res)
bpy.ops.wm.save_as_mainfile(filepath=outp+'.blend')
print('PREP OK', len(o.data.polygons))
