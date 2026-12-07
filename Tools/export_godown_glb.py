import bpy
sc=bpy.context.scene
# drop hidden variants, lights, camera
for o in list(sc.objects):
    if o.hide_render or o.type in ('LIGHT','CAMERA'): bpy.data.objects.remove(o,do_unlink=True)
# text -> mesh
for o in list(sc.objects):
    if o.type=='FONT':
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
        bpy.ops.object.convert(target='MESH')
# name middle shutter (bay x=0, scaled z 0.45)
for o in sc.objects:
    if o.type=='MESH' and o.name.startswith('rollershutter_door') and abs(o.scale.z-0.459)<0.02: o.name='SHUTTER_MAIN'; print('shutter',o.location)
loot=bpy.data.objects.new('LOOT',None); sc.collection.objects.link(loot)
for o in list(sc.objects):
    if o.parent is None and o!=loot:
        p=o.location
        if -1.6<p.x<1.6 and 0.4<p.y<3.0 and o.type!='EMPTY' and not o.name.startswith(('back','floor','ceil','side')):
            mw=o.matrix_world.copy(); o.parent=loot; o.matrix_world=mw
for im in bpy.data.images:
    if im.size[0]>512: im.scale(512,512)
bpy.ops.export_scene.gltf(filepath='/tmp/exp/godown_street.glb',export_format='GLB',export_image_format='JPEG',export_jpeg_quality=80,export_apply=True,export_lights=False,export_cameras=False)
