import bpy, math, mathutils
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
T="/tmp/phtex/"
def pbr(name,tex,scale=1.0,tint=None):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; b=nt.nodes["Principled BSDF"]
    tc=nt.nodes.new("ShaderNodeTexCoord"); mp=nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value=(scale,scale,scale)
    nt.links.new(tc.outputs["Object"],mp.inputs["Vector"])
    def img(f,non=False):
        n=nt.nodes.new("ShaderNodeTexImage"); n.image=bpy.data.images.load(T+tex+"/"+f); n.projection='BOX'; n.projection_blend=0.2
        if non: n.image.colorspace_settings.name='Non-Color'
        nt.links.new(mp.outputs["Vector"],n.inputs["Vector"]); return n
    d=img("diff.jpg")
    if tint:
        mix=nt.nodes.new("ShaderNodeMix"); mix.data_type='RGBA'; mix.blend_type='MULTIPLY'; mix.inputs[0].default_value=1
        nt.links.new(d.outputs[0],mix.inputs[6]); mix.inputs[7].default_value=tint; nt.links.new(mix.outputs[2],b.inputs["Base Color"])
    else: nt.links.new(d.outputs[0],b.inputs["Base Color"])
    r=img("rough.jpg",True); nt.links.new(r.outputs[0],b.inputs["Roughness"])
    n=img("nor.jpg",True); nm=nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(n.outputs[0],nm.inputs["Color"]); nt.links.new(nm.outputs[0],b.inputs["Normal"])
    return m
def emit(name,col,st):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; nt.nodes.clear()
    e=nt.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value=(*col,1); e.inputs[1].default_value=st
    o=nt.nodes.new("ShaderNodeOutputMaterial"); nt.links.new(e.outputs[0],o.inputs[0]); return m
def box(name,loc,size,mat):
    bpy.ops.mesh.primitive_cube_add(location=loc); o=bpy.context.object; o.name=name; o.scale=(size[0]/2,size[1]/2,size[2]/2)
    bpy.ops.object.transform_apply(scale=True); o.data.materials.append(mat); return o
def imp(name,loc,rot=0,scale=1):
    before=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f"/tmp/ph/{name}/{name}.gltf")
    new=[o for o in bpy.data.objects if o not in before]; roots=[o for o in new if o.parent is None]
    for r in roots:
        r.location=Vector(loc)+r.location; r.rotation_euler.z+=math.radians(rot); r.scale=[s*scale for s in r.scale]
    return new
wall=pbr("wall","red_plaster_weathered",0.35,(1.0,0.85,0.75,1))
wall2=pbr("wall2","yellow_plaster_02",0.35)
road=pbr("road","worn_asphalt",0.25)
side=pbr("side","concrete_pavement",0.5)
dark=bpy.data.materials.new("dark"); dark.diffuse_color=(0.02,0.02,0.02,1); dark.use_nodes=True; dark.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value=(0.03,0.03,0.035,1)
# ground
box("road",(0,-8,-0.05),(40,16,0.1),road)
box("sidewalk",(0,-1.2,0.075),(40,2.4,0.15),side)
# building: 3 bays
bays=[-3.7,0,3.7]; W=3.08; H=2.45; top=7.0
xs=[-6.0]+sum([[c-W/2,c+W/2] for c in bays],[])+[6.0]
for i in range(0,len(xs),2):
    a,b=xs[i],xs[i+1]; 
    if b-a>0.01: box(f"pier{i}",((a+b)/2,0.2,top/2),(b-a,0.4,top),wall)
box("lintel",(0,0.2,(H+0.15+top)/2),(12,0.4,top-H-0.15),wall)
box("ledge",(0,-0.05,H+0.95),(12.2,0.3,0.12),wall2)
inner=pbr("inner","worn_cracked_plaster",0.5,(0.45,0.42,0.4,1))
for c in bays:
    box("back",(c,3.0,H/2),(W,0.1,H+0.3),inner); box("floor",(c,1.6,0.01),(W,2.8,0.02),side); box("ceil",(c,1.6,H+0.1),(W,2.8,0.1),inner)
    box("sideL",(c-W/2-0.05,1.6,H/2),(0.1,2.8,H+0.3),inner); box("sideR",(c+W/2+0.05,1.6,H/2),(0.1,2.8,H+0.3),inner)
box("upper_l",(-9,0.2,4.5),(6,0.4,9),wall2); box("upper_r",(9,0.6,5),(6,0.4,10),wall2)
# shutters: one variant per bay, scaled to bay width; middle one rolled half up
for idx,c in enumerate(bays):
    new=imp("rollershutter_door",(0,0,0))
    keep="rollershutter_door_graffiti" if idx==0 else "rollershutter_door"
    for o in new:
        if o.type!='MESH': continue
        base=o.name.split('.')[0]
        if base!=keep: o.hide_render=True; o.hide_viewport=True; continue
        off=2.0 if "graffiti" in base else 0.0
        zs=0.45 if idx==1 else 1.0
        o.scale=(2.85,1,zs*1.02); o.location=(c-off*2.85,0.0,(H+0.02)-2.4*zs*1.02)
# items peeking in middle godown
imp("treasure_chest",(0.55,1.1,0.0),rot=200,scale=1.0)
imp("Television_01",(-0.7,0.9,0.0),rot=170)
imp("boombox",(0.05,0.7,0.0),rot=185)
imp("vintage_grandfather_clock_01",(-1.25,2.2,0.0),rot=180)
imp("propane_tank",(1.25,0.8,0.0))
imp("covered_car",(0.3,2.6,0.0),rot=90,scale=0.55)
# signs
signs=[("RAILWAY KABAAD",(0.1,0.9,1.0)),("SHERU GODOWN",(1.0,0.2,0.6)),("SHAADI STORE",(1.0,0.75,0.1))]
for c,(txt,col) in zip(bays,signs):
    box("board",(c,-0.08,H+0.55),(2.9,0.08,0.62),dark)
    bpy.ops.object.text_add(location=(c,-0.13,H+0.42)); t=bpy.context.object; t.data.body=txt; t.data.align_x='CENTER'; t.data.size=0.36; t.data.extrude=0.01
    t.rotation_euler=(math.radians(90),0,0); t.data.materials.append(emit("neon"+txt,col,18))
    bpy.ops.object.light_add(type='AREA',location=(c,-0.6,H+0.5)); L=bpy.context.object; L.data.energy=60; L.data.color=col; L.data.size=2.5; L.rotation_euler=(math.radians(-90),0,0)
# lamps above shutters
for c in bays:
    imp("hanging_industrial_lamp",(c,-0.35,H+2.05))
    bpy.ops.object.light_add(type='SPOT',location=(c,-0.6,H+0.8)); L=bpy.context.object; L.data.energy=450; L.data.color=(1,0.62,0.3); L.data.spot_size=math.radians(95); L.rotation_euler=(math.radians(20),0,0)
# inner glow in middle godown
bpy.ops.object.light_add(type='POINT',location=(0,1.4,1.6)); L=bpy.context.object; L.data.energy=260; L.data.color=(1,0.8,0.4)
# street props
imp("street_lamp_01",(-6.6,-2.1,0.15),rot=0)
bpy.ops.object.light_add(type='POINT',location=(-6.6,-2.4,3.7)); L=bpy.context.object; L.data.energy=900; L.data.color=(1,0.55,0.25)
imp("concrete_road_barrier",(5.6,-3.2,0.0),rot=15)
imp("wooden_crate_01",(-5.6,-0.6,0.15),rot=10); imp("wooden_crate_01",(-5.5,-0.7,0.75),rot=-15)
imp("cardboard_box_01",(2.0,-0.7,0.15),rot=30); imp("trashbag",(5.4,-0.9,0.15)); imp("metal_trash_can",(-2.0,-0.5,0.15))
imp("utility_box_01",(5.6,-0.02,1.4),rot=0)
imp("plastic_monobloc_chair_01",(-1.6,-1.0,0.15),rot=25)
# world: night + fog
w=bpy.data.worlds.new("night"); sc.world=w; w.use_nodes=True; bg=w.node_tree.nodes["Background"]; bg.inputs[0].default_value=(0.01,0.015,0.04,1); bg.inputs[1].default_value=3.0
vol=w.node_tree.nodes.new("ShaderNodeVolumePrincipled"); vol.inputs["Density"].default_value=0.012; vol.inputs["Color"].default_value=(0.6,0.7,1,1)
w.node_tree.links.new(vol.outputs[0],w.node_tree.nodes["World Output"].inputs["Volume"])
bpy.ops.object.light_add(type='SUN',location=(0,0,10)); s=bpy.context.object; s.data.energy=0.25; s.data.color=(0.5,0.6,1); s.rotation_euler=(math.radians(55),0,math.radians(-30))
# camera
bpy.ops.object.light_add(type='AREA',location=(4,-6,4)); F=bpy.context.object; F.data.energy=250; F.data.size=6; F.data.color=(0.55,0.65,1); d0=Vector((0,0,1.2))-F.location; F.rotation_euler=d0.to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(0.6,-6.4,1.35)); cam=bpy.context.object; sc.camera=cam; cam.data.lens=22
d=Vector((0,0,1.7))-cam.location; cam.rotation_euler=d.to_track_quat('-Z','Y').to_euler()
cam.data.dof.use_dof=True; cam.data.dof.focus_distance=6.6; cam.data.dof.aperture_fstop=4
sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=48; sc.cycles.use_denoising=True
sc.render.resolution_x=1280; sc.render.resolution_y=720; sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Punchy'
sc.render.filepath="/tmp/godown_look.png"
bpy.ops.wm.save_as_mainfile(filepath="/tmp/godown_look.blend")
bpy.ops.render.render(write_still=True)
