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
# weld UV-seam duplicates so skinning can't open cracks (UVs live on loops, so they survive)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=0.00001); bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
for e in [x for x in bpy.context.scene.objects if x not in (body,rig) and x.parent is None and x.type!='ARMATURE']: bpy.data.objects.remove(e)
V=np.array([v.co[:] for v in body.data.vertices]); mn,mx=V.min(0),V.max(0); s=H/(mx[2]-mn[2])
for v in body.data.vertices: v.co=Vector(((v.co.x-(mn[0]+mx[0])/2)*s,(v.co.y-(mn[1]+mx[1])/2)*s,(v.co.z-mn[2])*s))
# dense surface samples (low-poly meshes have too few vertices for slicing)
Vv=np.array([v.co[:] for v in body.data.vertices])
body.data.calc_loop_triangles()
T=np.array([t.vertices[:] for t in body.data.loop_triangles])
A,B,C=Vv[T[:,0]],Vv[T[:,1]],Vv[T[:,2]]
area=np.linalg.norm(np.cross(B-A,C-A),axis=1)/2
rng=np.random.default_rng(0); idx=rng.choice(len(T),400000,p=area/area.sum())
r1=np.sqrt(rng.random(len(idx)))[:,None]; r2=rng.random(len(idx))[:,None]
V=(1-r1)*A[idx]+r1*(1-r2)*B[idx]+r1*r2*C[idx]

def segs(z,front=False,tol=0.012,xmax=None,gap=0.025):
    m=np.abs(V[:,2]-z)<tol
    if xmax is not None: m&=np.abs(V[:,0])<xmax
    if front: m&=V[:,1]<0.02*H
    xs=np.sort(V[m,0]);
    if len(xs)==0: return []
    g=np.where(np.diff(xs)>gap*H)[0]; out=[]; st=0
    for i in g: out.append((xs[st],xs[i])); st=i+1
    out.append((xs[st],xs[-1])); return out
# armpit: highest z where an arm is a separate slab on both sides (small gaps allowed)
armpit=None
for z in np.arange(0.85*H,0.3*H,-0.005*H):
    sg=[g for g in segs(z,gap=0.005,tol=0.006) if g[1]-g[0]>0.015*H]
    if len(sg)>=3 and sg[0][0]<-0.1*H and sg[-1][1]>0.1*H:
        armpit=z; torso=(sg[1][0],sg[-2][1]); break
torsoHalf=max(abs(torso[0]),abs(torso[1]))
def halfw(z):
    m=np.abs(V[:,2]-z)<0.006*H; return float(np.abs(V[m,0]).max()) if m.any() else 0
w0=halfw(armpit+0.02*H); shTop=armpit+0.06*H
for z in np.arange(armpit+0.02*H,0.95*H,0.005*H):
    if halfw(z)<0.8*w0: shTop=z; break
shZ=max(armpit+0.04*H,shTop-0.035*H); shX=torsoHalf*0.8
# crotch: scan up from the feet; the front centre line stays empty until the legs join
def frontcount(z):
    m=np.abs(V[:,2]-z)<0.01*H
    if m.sum()==0: return 0
    ymed=np.median(V[m,1]); mm=m&(np.abs(V[:,0])<0.02*H)&(V[:,1]<ymed); return int(mm.sum())
crotch=0.4*H; miss=0
for z in np.arange(0.08*H,0.55*H,0.005*H):
    if frontcount(z)==0: crotch=z; miss=0
    else:
        miss+=1
        if miss>4 and crotch>0.15*H: break
legs=[g for g in segs(crotch*0.5,xmax=torsoHalf*1.05) if g[1]-g[0]>0.02*H]
legX=np.mean([abs((g[0]+g[1])/2) for g in (legs[0],legs[-1])]); legOuter=max(abs(legs[0][0]),abs(legs[-1][1]))
hipZ=crotch+0.06*H
# hand tips: the arm vertex farthest from the shoulder (works for A-pose and arms-down)
def tip(sgn):
    ymid=np.median(V[np.abs(V[:,2]-armpit)<0.02*H][:,1]); m=(sgn*V[:,0]>legOuter+0.03*H)&(V[:,2]<armpit)&(V[:,2]>crotch*0.6)&(np.abs(V[:,1]-ymid)<0.07*H)
    P=V[m]; sh=np.array([sgn*shX,0,shZ]); d=np.linalg.norm(P-sh,axis=1); return Vector(P[d.argmax()])
tipL=tip(1); tipR=tip(-1)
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
def armline(sgn,tipv):
    # centre line of the arm from the outermost slab of each slice between the hand and the armpit
    pts=[]
    z0=float(tipv[2])+0.03*H
    for z in np.arange(z0,armpit,0.01*H):
        sg=[g for g in segs(z,gap=0.005,tol=0.006) if g[1]-g[0]>0.015*H]
        if len(sg)<2: continue
        g=sg[-1] if sgn>0 else sg[0]
        m=(np.abs(V[:,2]-z)<0.006*H)&(V[:,0]>=g[0])&(V[:,0]<=g[1])
        pts.append((float(np.mean(V[m,0])),float(np.median(V[m,1])),z))
    P=np.array(pts)
    A=np.c_[P[:,2],np.ones(len(P))]
    cx=np.linalg.lstsq(A,P[:,0],rcond=None)[0]
    low=P[:max(3,int(len(P)*0.6))]; ymed=float(np.median(low[:,1]))   # upper slices pick up the torso, so use the forearm depth
    at=lambda z:Vector((cx[0]*z+cx[1],ymed,z))
    return at
for side,sg,tip in (('L',1,tipL),('R',-1,tipR)):
    line=armline(sg,tip)
    sh=line(shZ); sh.x=sg*max(abs(sh.x)-0.015*H,0.08*H)
    handTop=float(tip[2])+handLen if tip[2]<shZ-0.3*H else None
    if handTop is not None:  # arms hanging down
        wrist=line(handTop); elbow=line((shZ+handTop)/2)+Vector((0,0.015*H,0)); d=(Vector(tip)-wrist).normalized()
    else:                    # A-pose: straight line shoulder->tip
        d=(tip-sh).normalized(); wrist=tip-d*handLen; elbow=(sh+wrist)/2+Vector((0,0.01*H,0))
    setb('DEF-shoulder.'+side,(sg*0.02*H,sh.y-0.01*H,shZ+0.01*H),sh)
    setb('DEF-upper_arm.'+side,sh,elbow); setb('DEF-forearm.'+side,elbow,wrist)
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
rig.data.bones['root'].use_deform=False
def bind(clean_arms=False):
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
    # drop weights from bones that are far from the vertex (stops coat/mane strands being dragged)
    segs_={}
    for b in rig.data.bones: segs_[b.name]=(np.array(b.head_local),np.array(b.tail_local))
    gname={g.index:g.name for g in body.vertex_groups}
    def dseg(p,a,b):
        ab=b-a; t=np.clip(np.dot(p-a,ab)/max(np.dot(ab,ab),1e-9),0,1); return np.linalg.norm(p-(a+t*ab))
    for v in body.data.vertices:
        p=np.array(v.co)
        for g in v.groups:
            n=gname[g.group]
            if n in segs_ and g.weight>0:
                lim=0.10*H if any(k in n for k in ('hand','f_','thumb','forearm')) else 0.22*H
                if dseg(p,*segs_[n])>lim: g.weight=0.0
    # AI meshes fuse arms to the coat and the mane to the shoulders; cut those fused seams so a raised
    # arm or turned head doesn't drag a web of coat along
    import bmesh
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import dijkstra
    def chain(v):
        live=[g for g in v.groups if g.weight>0]
        if not live: return 'torso'
        n=gname[max(live,key=lambda g:g.weight).group]
        if any(k in n for k in ('upper_arm','forearm','hand','f_','thumb')): return 'arm'+n[-1]
        if 'head' in n or 'neck' in n: return 'head'
        return 'torso'
    ch=[chain(v) for v in body.data.vertices]
    bm=bmesh.new(); bm.from_mesh(body.data); bm.verts.ensure_lookup_table()
    cutE=[]
    for e in bm.edges:
        a_,b_=e.verts; ca,cb=ch[a_.index],ch[b_.index]
        if ca==cb: continue
        zmax=max(a_.co.z,b_.co.z)
        if (ca.startswith('arm') or cb.startswith('arm')) and zmax<armpit-0.02*H: cutE.append(e)
        elif ('head' in (ca,cb)) and ('torso' in (ca,cb)) and zmax<neckZ-0.01*H: cutE.append(e)
    bmesh.ops.split_edges(bm,edges=cutE); bm.to_mesh(body.data); bm.free(); body.data.update()
    print('CUT EDGES',len(cutE))
    # geodesic gate: arm weights only where the surface path from the hand is short
    co=np.array([v.co[:] for v in body.data.vertices]); ed=np.array([e.vertices[:] for e in body.data.edges])
    w=np.linalg.norm(co[ed[:,0]]-co[ed[:,1]],axis=1)+1e-9; n=len(co)
    from scipy.spatial import cKDTree
    # AI meshes come as many loose shells (hand, sleeve, cuff): bridge shells that touch so the gate can walk across
    pr=np.array(list(cKDTree(co).query_pairs(0.012*H)))
    if len(pr): ed=np.r_[ed,pr]; w=np.r_[w,np.linalg.norm(co[pr[:,0]]-co[pr[:,1]],axis=1)+1e-9]
    G=coo_matrix((np.r_[w,w],(np.r_[ed[:,0],ed[:,1]],np.r_[ed[:,1],ed[:,0]])),shape=(n,n)).tocsr()
    for side in ('L','R'):
        hb=rig.data.bones['DEF-hand.'+side]; eb=rig.data.bones['DEF-forearm.'+side]; ub=rig.data.bones['DEF-upper_arm.'+side]
        src=int(np.argmin(np.linalg.norm(co-np.array(hb.head_local),axis=1)))
        dist=dijkstra(G,indices=src)
        lims={'hand':0.9*eb.length,'forearm':1.4*eb.length,'upper_arm':1.2*(eb.length+ub.length)}
        for v in body.data.vertices:
            for g in v.groups:
                nme=gname[g.group]
                if not nme.endswith('.'+side): continue
                key='hand' if ('hand' in nme or 'f_' in nme or 'thumb' in nme) else 'forearm' if 'forearm' in nme else 'upper_arm' if 'upper_arm' in nme else None
                if key and dist[v.index]>lims[key]: g.weight=0.0
    for side in ('L','R'):
        hg=body.vertex_groups.get('DEF-hand.'+side)
        fg=[g for g in body.vertex_groups if g.name.endswith('.'+side) and ('f_' in g.name or 'thumb' in g.name)]
        fi={g.index for g in fg}
        for v in body.data.vertices:
            add=sum(g.weight for g in v.groups if g.group in fi)
            if add>0:
                for g in v.groups:
                    if g.group in fi: g.weight=0.0
                hg.add([v.index],float(add),'ADD')
    bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); bpy.context.view_layer.objects.active=body
    bpy.ops.object.mode_set(mode='WEIGHT_PAINT')
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    bpy.ops.object.vertex_group_smooth(group_select_mode='ALL',factor=0.5,repeat=2)
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    # fill vertices left with no weight from their neighbours (otherwise they stay behind as shards)
    nb=[[] for _ in body.data.vertices]
    for e in body.data.edges: a_,b_=e.vertices; nb[a_].append(b_); nb[b_].append(a_)
    for it in range(60):
        empty=[v.index for v in body.data.vertices if sum(g.weight for g in v.groups)<1e-4]
        if not empty: break
        upd={}
        for i in empty:
            acc={}
            for j in nb[i]:
                for g in body.data.vertices[j].groups:
                    if g.weight>0: acc[g.group]=acc.get(g.group,0)+g.weight
            if acc: upd[i]=acc
        for i,acc in upd.items():
            t=sum(acc.values())
            for gi,wv in acc.items(): body.vertex_groups[gi].add([i],wv/t,'REPLACE')
    print('UNWEIGHTED LEFT',sum(1 for v in body.data.vertices if sum(g.weight for g in v.groups)<1e-4))
    from scipy.spatial import cKDTree as _KD
    from scipy.sparse import coo_matrix as _coo
    from scipy.sparse.csgraph import connected_components
    me=body.data; co=np.array([v.co[:] for v in me.vertices]); nV=len(co)
    wsum=np.array([sum(g.weight for g in v.groups) for v in me.vertices]); ok=np.where(wsum>1e-4)[0]
    def wd(i): return {g.group:g.weight for g in me.vertices[i].groups if g.weight>0}
    def setw(i,d):
        for g in list(me.vertices[i].groups): g.weight=0.0
        for k,wv in d.items(): body.vertex_groups[k].add([int(i)],float(wv),'REPLACE')
    kd=_KD(co[ok])
    for i in np.where(wsum<=1e-4)[0]: setw(i,wd(ok[kd.query(co[i])[1]]))
    # small loose shells (buttons, chain links, cuffs, fang) move rigidly so they never shred
    ed=np.array([e.vertices[:] for e in me.edges])
    ncomp,lab=connected_components(_coo((np.ones(len(ed)),(ed[:,0],ed[:,1])),shape=(nV,nV)),directed=False)
    sz=np.bincount(lab); rig_n=0
    for c in np.where(sz<=0.02*nV)[0]:
        idx=np.where(lab==c)[0]; acc={}
        for i in idx:
            for k,wv in wd(i).items(): acc[k]=acc.get(k,0)+wv
        top=sorted(acc.items(),key=lambda x:-x[1])[:1]; t=sum(wv for _,wv in top) or 1
        d={k:wv/t for k,wv in top}
        for i in idx: setw(i,d)
        rig_n+=1
    print('RIGID SHELLS',rig_n,'of',ncomp)
    if clean_arms:
        # arms hang close to the body: keep arm weights only on vertices that are really arm
        armg={g.index for g in body.vertex_groups if any(k in g.name for k in ('upper_arm','forearm','hand','f_','thumb'))}
        ymid2=np.median(Vv[:,1])
        for v in body.data.vertices:
            x,y,z=v.co
            isarm=(abs(x)>legOuter+0.03*H and z<shZ-0.02*H and abs(y-ymid2)<0.09*H) or abs(x)>torsoHalf*1.05
            if isarm: continue
            for g in list(v.groups):
                if g.group in armg: g.weight=0.0
        bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    bpy.ops.object.select_all(action='DESELECT'); body.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active=rig
    bpy.ops.object.parent_set(type='ARMATURE_NAME')
    print('BODY weighted', sum(1 for v in body.data.vertices if len(v.groups)>0), len(body.data.vertices))
bind()
# Retarget: the mesh stays in its own pose (rig rest = mesh pose). A T-pose copy of the rig plays the
# Quaternius clips and the real rig copies its world rotations; bake the clips we need.
KEEP=['Idle_Loop','Idle_Talking_Loop','Spell_Simple_Shoot','Punch_Cross','Hit_Chest','Dance_Loop','Hit_Head','Walk_Formal_Loop','Interact','Death01','Jump_Start']
bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active=rig
bpy.ops.object.duplicate(); rigT=bpy.context.view_layer.objects.active; rigT.name='RigT'
bpy.ops.object.mode_set(mode='EDIT'); E=rigT.data.edit_bones
for side,sg in (('L',1),('R',-1)):
    prev=E['DEF-upper_arm.'+side].head.copy()
    for n in ['DEF-upper_arm.','DEF-forearm.','DEF-hand.']:
        b=E[n+side]; L=(b.tail-b.head).length; r=b.roll; d=Vector((sg,0,0))
        b.head=prev; b.tail=prev+d*L; b.roll=r; prev=b.tail.copy()
    hand=E['DEF-hand.'+side]
bpy.ops.object.mode_set(mode='OBJECT')
# fingers follow their hand in T rig (re-parented geometry is fine for retarget of the main chain)
for pb in rig.pose.bones:
    c=pb.constraints.new('COPY_ROTATION'); c.target=rigT; c.subtarget=pb.name
    if pb.name in ('DEF-hips','root'):
        c2=pb.constraints.new('COPY_LOCATION'); c2.target=rigT; c2.subtarget=pb.name
baked=[]
for name in KEEP:
    act=bpy.data.actions.get(name+'_Rig')
    if not act: continue
    rigT.animation_data_create(); rigT.animation_data.action=act
    f0,f1=[int(x) for x in act.frame_range]
    bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True); bpy.context.view_layer.objects.active=rig
    rig.animation_data_create(); rig.animation_data.action=None
    bpy.ops.object.mode_set(mode='POSE'); bpy.ops.pose.select_all(action='SELECT')
    bpy.ops.nla.bake(frame_start=f0,frame_end=f1,only_selected=False,visual_keying=True,clear_constraints=False,use_current_action=False,bake_types={'POSE'})
    bpy.ops.object.mode_set(mode='OBJECT')
    nb=rig.animation_data.action; nb.name=name; nb.use_fake_user=True; baked.append(nb)
rig.animation_data.action=None
for pb in rig.pose.bones:
    for c in list(pb.constraints): pb.constraints.remove(c)
bpy.data.objects.remove(rigT)
for a in list(bpy.data.actions):
    if a not in baked: bpy.data.actions.remove(a)
for pb in rig.pose.bones: pb.matrix_basis.identity()
print('BAKED',[a.name for a in baked])
for o in [x for x in bpy.data.objects if x.type=='MESH' and x!=body]: bpy.data.objects.remove(o)
rig.animation_data_create(); rig.animation_data.action=None
bpy.ops.export_scene.gltf(filepath=out,export_format='GLB',export_animation_mode='ACTIONS',export_image_format='JPEG')
bpy.ops.wm.save_as_mainfile(filepath=out.replace('.glb','.blend'))
print('RIG OK')
