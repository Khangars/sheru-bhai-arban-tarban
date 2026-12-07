# system python: project 4 views with visibility onto the baked position map
import sys, numpy as np
from PIL import Image
from scipy import ndimage
npz,k,outpng=sys.argv[1],sys.argv[2],sys.argv[3]
D=np.load(npz); P=D['pos'][...,:3]; Nn=D['nrm'][...,:3]; M=D['mask']>0.5
pts=P[M]; nrm=Nn[M]; nrm/=np.linalg.norm(nrm,axis=1,keepdims=True)+1e-8
mn,mx=pts.min(0),pts.max(0)
def load(v):
    im=np.array(Image.open(f'/tmp/tv/{k}_{v}.png').convert('RGBA')).astype(np.float32)/255.
    return im
# view: (image, horiz coord fn, horiz range, depth fn, view dir(toward camera))
views={
 'front':(load('front'), pts[:,0], (mn[0],mx[0]), pts[:,1], np.array([0,-1,0])),
 'back': (load('back'), -pts[:,0], (-mx[0],-mn[0]), -pts[:,1], np.array([0,1,0])),
 'right':(load('side'), -pts[:,1], (-mx[1],-mn[1]), pts[:,0], np.array([-1,0,0])),
 'left': (load('left'), pts[:,1], (mn[1],mx[1]), -pts[:,0], np.array([1,0,0])),
}
acc=np.zeros((len(pts),3)); wsum=np.zeros(len(pts))
G=600
for name,(im,h,(h0,h1),dep,vd) in views.items():
    H,W=im.shape[:2]
    u=(h-h0)/(h1-h0); v=pts[:,2]  # height already 0..1
    # z-buffer by splatting
    gi=np.clip((u*(G-1)).astype(int),0,G-1); gj=np.clip((v*(G-1)).astype(int),0,G-1)
    zb=np.full((G,G),np.inf); np.minimum.at(zb,(gj,gi),dep)
    # small min-filter to close splat gaps
    zb=ndimage.minimum_filter(zb,size=3)
    vis=dep<=zb[gj,gi]+0.012
    px=np.clip((u*(W-1)).round().astype(int),0,W-1); py=np.clip(((1-v)*(H-1)).round().astype(int),0,H-1)
    col=im[py,px]; a=col[:,3]
    facing=np.clip(nrm@vd,0,1)
    w=vis*(a>0.5)*facing**2.2
    if name in('left','right'): w*=0.8
    acc+=col[:,:3]*w[:,None]; wsum+=w
    print(name,'visible',vis.mean().round(3))
ok=wsum>1e-3
col=np.zeros((len(pts),3)); col[ok]=acc[ok]/wsum[ok,None]
R=P.shape[0]
tex=np.zeros((R,R,3)); valid=np.zeros((R,R),bool)
idx=np.argwhere(M); good=idx[ok]
tex[good[:,0],good[:,1]]=col[ok]; valid[good[:,0],good[:,1]]=True
print('covered',ok.mean().round(3))
# fill holes + gutter from nearest valid texel
_,(iy,ix)=ndimage.distance_transform_edt(~valid,return_indices=True)
tex=tex[iy,ix]
img=Image.fromarray((np.clip(tex,0,1)**(1/1.0)*255).astype(np.uint8)[::-1])  # blender pixels are bottom-up
img.save(outpng)
