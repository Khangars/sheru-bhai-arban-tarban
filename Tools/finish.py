import bpy, sys
a=sys.argv[sys.argv.index('--')+1:]; tex,out=a[0],a[1]
o=[x for x in bpy.context.scene.objects if x.type=='MESH'][0]
mat=o.data.materials[0]; N=mat.node_tree.nodes; L=mat.node_tree.links
for n in list(N): N.remove(n)
t=N.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(tex)
p=N.new('ShaderNodeBsdfPrincipled'); p.inputs['Roughness'].default_value=0.6
L.new(t.outputs['Color'],p.inputs['Base Color']); L.new(p.outputs[0],N.new('ShaderNodeOutputMaterial').inputs[0])
bpy.ops.object.select_all(action='DESELECT'); o.select_set(True)
bpy.ops.export_scene.gltf(filepath=out,export_format='GLB',use_selection=True,export_image_format='JPEG')
print('FINISH OK')
