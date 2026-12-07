# Fit the Quaternius CC0 rig (T-pose rest) to an A-pose character mesh, straighten the arms to T,
# skin with automatic weights and export with all Quaternius actions.
import bpy, sys, math, numpy as np
from mathutils import Vector, Matrix
a=sys.argv[sys.argv.index('--')+1:]; src,out=a[0],a[1]
H=1.75
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath="/tmp/qt/x/Animation Library[Standard]/Godot/AnimationLibrary_Godot_Standard.glb")
for n in ('Mannequin','Icosphere'):
    if n in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[n])
rig=bpy.data.objects['Rig']; rig.animation_data.action=None
bpy.ops.import_scene.gltf(filepath=src)
ms=[o for o in bpy.context.scene.objects if o.type=='MESH']
bpy.ops.object.select_all(action='DESELECT')
for o in ms: o.select_set(True)
bpy.context.view_layer.objects.active=ms[0]
if len(ms)>1: bpy.ops.object.join()
body=bpy.context.view_layer.objects.active; body.name='Body'
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
for e in [x for x in bpy.context.scene.objects if x not in (body,rig) and x.parent is None and x.type!='ARMATURE']: bpy.data.objects.remove(e)
V=np.array([v.co[:] for v in body.data.vertices]); mn,mx=V.min(0),V.max(0); s=H/(mx[2]-mn[2])
for v in body.data.vertices: v.co=Vector(((v.co.x-(mn[0]+mx[0])/2)*s,(v.co.y-(mn[1]+mx[1])/2)*s,(v.co.z-mn[2])*s))
V=np.array([v.co[:] for v in body.data.vertices])

def segs(z,front=False,tol=0.012,xmax=None):
    m=np.abs(V[:,2]-z)<tol
    if xmax is not None: m&=np.abs(V[:,0])<xmax
    if front: m&=V[:,1]<0.02*H
    xs=np.sort(V[m,0]);
    if len(xs)==0: return []
    g=np.where(np.diff(xs)>0.025*H)[0]; out=[]; st=0
    for i in g: out.append((xs[st],xs[i])); st=i+1
    out.append((xs[st],xs[-1])); return out
# wrists = lateral extremes
iL=V[:,0].argmax(); iR=V[:,0].argmin(); tipL=Vector(V[iL]); tipR=Vector(V[iR])
# armpit: highest z where the arm is a separate segment on both sides
armpit=None
for z in np.arange(0.85*H,0.3*H,-0.005*H):
    sg=segs(z)
    if len(sg)>=3 and sg[0][1]<sg[1][0] and sg[-1][0]>sg[-2][1]:
        armpit=z; torso=(sg[1][0],sg[-2][1]); break
torsoHalf=max(abs(torso[0]),abs(torso[1]))
shZ=armpit+0.05*H; shX=torsoHalf*0.78
# crotch: highest z (front half) where the legs are separate
crotch=0.45*H; legs=None; gapz=[]
for z in np.arange(0.06*H,min(0.47*H,armpit*0.8),0.005*H):
    sg=[g for g in segs(z,front=True,xmax=torsoHalf*1.05) if g[1]-g[0]>0.02*H]
    if len(sg)>=2 and sg[0][1]<0.01*H and sg[-1][0]>-0.01*H:
        gapz.append(z)
        if legs is None or z<0.2*H: legs=sg
if gapz: crotch=max(gapz)
legX=np.mean([abs((g[0]+g[1])/2) for g in (legs[0],legs[-1])])
hipZ=crotch+0.06*H
# neck: just above the shoulders
neckZ=shZ+0.04*H
top=H
ym=lambda z:float(np.median(V[np.abs(V[:,2]-z)<0.02*H][:,1]))
handLen=0.085*H
print('LANDMARKS armpit',round(armpit,3),'shZ',round(shZ,3),'shX',round(shX,3),'crotch',round(crotch,3),'legX',round(legX,3),'tipL',tipL)

bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT'); E=rig.data.edit_bones
orig={b.name:(b.head.copy(),b.tail.copy()) for b in E}
def setb(n,h,t):
    b=E[n]; r=b.roll; b.head=Vector(h); b.tail=Vector(t); b.roll=r
yc=ym(hipZ)
setb('DEF-hips',(0,yc,hipZ),(0,yc,hipZ+0.06*H))
sp=[hipZ+0.06*H,None,None,neckZ]; sp[1]=sp[0]+(sp[3]-sp[0])/3; sp[2]=sp[0]+2*(sp[3]-sp[0])/3
for i,n in enumerate(['DEF-spine.001','DEF-spine.002','DEF-spine.003']): setb(n,(0,ym(sp[i]),sp[i]),(0,ym(sp[i+1]),sp[i+1]))
headBase=neckZ+0.05*H
setb('DEF-neck',(0,ym(neckZ),neckZ),(0,ym(headBase),headBase)); setb('DEF-head',(0,ym(headBase),headBase),(0,ym(headBase),top*0.98))
for side,sg,tip in (('L',1,tipL),('R',-1,tipR)):
    sh=Vector((sg*shX,ym(shZ),shZ))
    setb('DEF-shoulder.'+side,(sg*0.02*H,ym(shZ)-0.02*H,shZ+0.01*H),sh)
    d=(tip-sh).normalized(); wrist=tip-d*handLen; elbow=(sh+wrist)/2+Vector((0,0.01*H,0))
    setb('DEF-upper_arm.'+side,sh,elbow); setb('DEF-forearm.'+side,elbow,wrist); 
    oh,ot=orig['DEF-hand.'+side]; setb('DEF-hand.'+side,wrist,wrist+d*(ot-oh).length*H/1.65)
    # fingers: carry along with the hand (map original hand frame -> new hand frame)
    ohd=(ot-oh).normalized(); q=ohd.rotation_difference(d); sc=handLen/((ot-oh).length*2.2)
    for b in E:
        if b.name.endswith('.'+side) and ('f_' in b.name or 'thumb' in b.name):
            h0,t0=orig[b.name]; r=b.roll
            b.head=wrist+q@((h0-oh)*sc*1.0); b.tail=wrist+q@((t0-oh)*sc*1.0); b.roll=r
    lx=sg*legX; ankle=0.06*H; footFront=float(V[(np.abs(V[:,0]-lx)<0.06*H)&(V[:,2]<0.08*H)][:,1].min())
    setb('DEF-thigh.'+side,(lx,yc,hipZ-0.02*H),(lx,ym(hipZ*0.5),(hipZ+ankle)/2))
    setb('DEF-shin.'+side,(lx,ym(hipZ*0.5),(hipZ+ankle)/2),(lx,yc+0.02*H,ankle))
    setb('DEF-foot.'+side,(lx,yc+0.02*H,ankle),(lx,(yc+footFront)/2,0.01*H))
    setb('DEF-toe.'+side,(lx,(yc+footFront)/2,0.01*H),(lx,footFront,0.01*H))
bpy.ops.object.mode_set(mode='OBJECT')
def bind():
    # heat weighting fails on AI meshes (self-intersections), so weight a voxel-remeshed proxy and transfer
    bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); bpy.context.view_layer.objects.active=body
    bpy.ops.object.duplicate(); px=bpy.context.view_layer.objects.active; px.name='Proxy'
    px.vertex_groups.clear()
    for m in list(px.modifiers): px.modifiers.remove(m)
    r=px.modifiers.new('r','REMESH'); r.mode='VOXEL'; r.voxel_size=0.012
    bpy.ops.object.modifier_apply(modifier='r')
    d=px.modifiers.new('d','DECIMATE'); d.ratio=min(1.0,20000/max(1,len(px.data.polygons))); bpy.ops.object.modifier_apply(modifier='d')
    bpy.ops.object.select_all(action='DESELECT'); px.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active=rig
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    print('PROXY weighted', sum(1 for v in px.data.vertices if len(v.groups)>0), len(px.data.vertices))
    body.vertex_groups.clear()
    for g in px.vertex_groups: body.vertex_groups.new(name=g.name)
    bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); bpy.context.view_layer.objects.active=body
    dt=body.modifiers.new('dt','DATA_TRANSFER'); dt.object=px; dt.use_vert_data=True; dt.data_types_verts={'VGROUP_WEIGHTS'}
    dt.vert_mapping='POLYINTERP_NEAREST'; dt.layers_vgroup_select_src='ALL'; dt.layers_vgroup_select_dst='NAME'
    bpy.ops.object.modifier_apply(modifier='dt')
    bpy.data.objects.remove(px)
    bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active=rig
    bpy.ops.object.parent_set(type='ARMATURE_NAME')
    print('BODY weighted', sum(1 for v in body.data.vertices if len(v.groups)>0), len(body.data.vertices))
bind()
# straighten arms to T: rotate upper_arm, forearm, hand to point along +-X
bpy.context.view_layer.objects.active=rig; bpy.ops.object.mode_set(mode='POSE')
for side,sg in (('L',1),('R',-1)):
    for n in ('DEF-upper_arm.','DEF-forearm.','DEF-hand.'):
        pb=rig.pose.bones[n+side]; bpy.context.view_layer.update()
        M=pb.matrix.copy(); h=M.translation.copy(); cur=(M.to_3x3()@Vector((0,1,0))).normalized()
        q=cur.rotation_difference(Vector((sg,0,0)))
        pb.matrix=Matrix.Translation(h)@q.to_matrix().to_4x4()@Matrix.Translation(-h)@M
bpy.context.view_layer.update(); bpy.ops.object.mode_set(mode='OBJECT')
# bake the T-pose into the mesh, then make the rest pose T as well
bpy.context.view_layer.objects.active=body; body.select_set(True)
bpy.ops.object.modifier_apply(modifier=[m.name for m in body.modifiers if m.type=='ARMATURE'][0])
body.vertex_groups.clear(); bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
bpy.context.view_layer.objects.active=rig; bpy.ops.object.mode_set(mode='POSE'); bpy.ops.pose.armature_apply(selected=False); bpy.ops.object.mode_set(mode='OBJECT')
bind()
print('WEIGHTED', len(body.vertex_groups))
# export with every Quaternius action
for o in [x for x in bpy.data.objects if x.type=='MESH' and x!=body]: bpy.data.objects.remove(o)
rig.animation_data_create(); rig.animation_data.action=None
bpy.ops.export_scene.gltf(filepath=out,export_format='GLB',export_animation_mode='ACTIONS',export_image_format='JPEG')
bpy.ops.wm.save_as_mainfile(filepath=out.replace('.glb','.blend'))
print('RIG OK')
