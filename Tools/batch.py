import sys, time, os, gc, torch
sys.path.insert(0,'/tmp/Hunyuan3D-2')
from PIL import Image
from hy3dgen.shapegen import Hunyuan3DDiTFlowMatchingPipeline
torch.set_num_threads(4)
keys=sys.argv[1:]
pipe=Hunyuan3DDiTFlowMatchingPipeline.from_pretrained('tencent/Hunyuan3D-2mv',subfolder='hunyuan3d-dit-v2-mv-turbo',variant='fp16',device='cpu',dtype=torch.float32)
pipe.enable_flashvdm()
for k in keys:
    lp=f'/tmp/hyrun/{k}_mv.glb.latents.pt'
    if os.path.exists(lp): continue
    ims={'front':f'/tmp/tv/{k}_front.png','left':f'/tmp/tv/{k}_left.png','back':f'/tmp/tv/{k}_back.png','right':f'/tmp/tv/{k}_side.png'}
    ims={a:Image.open(b).convert('RGBA') for a,b in ims.items()}
    t=time.time()
    lat=pipe(image=ims,num_inference_steps=10,octree_resolution=256,num_chunks=20000,generator=torch.manual_seed(1234),output_type='latent')
    torch.save(lat,lp); print('LAT',k,time.time()-t,flush=True)
pipe.model=None; pipe.conditioner=None; gc.collect(); pipe.vae.float()
for k in keys:
    out=f'/tmp/hyrun/{k}_mv.glb'
    if os.path.exists(out): continue
    lat=torch.load(f'/tmp/hyrun/{k}_mv.glb.latents.pt')
    mesh=pipe._export(lat.float(),output_type='trimesh',octree_resolution=256,num_chunks=3000)[0]
    mesh.export(out); print('MESH',k,flush=True); gc.collect()
