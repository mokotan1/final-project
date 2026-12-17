"""Capture in Spine's official core. Check topology and the original hair gaps."""
from pathlib import Path
import tempfile
import subprocess
import sys
import json
import cv2
import numpy as np
from PIL import Image
from bartender import BOOK, CACHE, CLI, LINES, rig, save, read
from rigmotion import sample
from capture43 import render

MODEL = BOOK/'spine/Bartender.json'


def validate(clip):
    cache=CACHE/('rgba-'+clip)
    cache.mkdir(parents=True,exist_ok=True)
    qa=BOOK/'verification'
    qa.mkdir(exist_ok=True)
    core=rig.core_path()
    assert core, 'Spine 4.3 core not found'
    with tempfile.TemporaryDirectory(dir=CACHE) as tmp:
        w=Path(tmp)
        # Painted gaps under the side locks reach 226 source pixels. Check each
        # against the actual moving UVs below, retaining 12px for ANY other gap.
        save(w/'camera.json',dict(kind='move',center=[0,273],viewport=[448,410],
                                 scale=.75,returnToStart=True))
        run=subprocess.run([sys.executable,'-B',CLI/'rig.py','capture',MODEL,w/'test',
                            '--clip',clip,'--fps','12','--config',w/'camera.json'])
        result=read(w/'test/gate.json')
        for test in result['checks']:
            if test['id']!='holeMaxAreaPx':
                assert test['pass'],test
        audit=read(w/'test/audit.json')['clips'][clip]
        assert audit['peakFlipped']==0
        # Inspect mesh orientation at 60 samples/s as well.
        subprocess.run(['node',CLI.parent.parent/'spine-large-motion/scripts/audit_spine43.cjs',
                        core,MODEL,w/'dense.json','60',clip],check=True,stdout=subprocess.DEVNULL)
        dense=read(w/'dense.json')['clips'][clip]
        assert dense['peakFlipped']==0
        report={'clip':clip,'gate':result,'capture':audit,'dense':dense}
    page=np.array(Image.open(MODEL.with_suffix('.png')))
    page[page[:,:,3]==0]=0
    head,*frames=sample(core,MODEL,clip,12)
    assert len(frames)==len(LINES[clip])*48+1
    tex=read(MODEL)['skins'][0]['attachments']['body']
    report['maxUnexpectedHole']=0
    report['maxOriginalGap']=0
    report['silentGuestFrames']=0
    for i,f in enumerate(frames):
        body=f['surfaces'][0]
        if i//48 < len(LINES[clip]) and LINES[clip][i//48].startswith('?'):
            assert f['surfaces'][1]['id']==['lip','lip']
            report['silentGuestFrames']+=1
        xy=np.array(body['v']).reshape(-1,2)*[1,-1]+[304,536]
        tri=np.array(body['tri']).reshape(-1,3)
        uv=np.array(tex[body['id'][1]]['uvs']).reshape(-1,2)*[512,468]
        pix=render(f,{'Bartender.png':page},1,[304,536],(608,544))
        alpha=pix[:,:,3]
        mask=(alpha>=128).astype('uint8')
        n,labels,stats,centers=cv2.connectedComponentsWithStats(1-mask,connectivity=4)
        assert mask.any() and not (mask[0].any() or mask[-1].any() or mask[:,[0,-1]].any())
        for label in range(1,n):
            x,y,width,height,area=map(int,stats[label])
            if x==0 or y==0 or x+width==608 or y+height==544:
                continue
            # Project the hole's centre back into its rest attachment.
            p=xy[tri]
            basis=np.stack([p[:,1]-p[:,0],p[:,2]-p[:,0]],axis=-1)
            co=np.linalg.solve(basis,(centers[label]+.5-p[:,0])[...,None])[...,0]
            bary=np.c_[1-co.sum(axis=1),co]
            idx=np.argmax(bary.min(axis=1))
            u,v=bary[idx]@uv[tri[idx]]
            original=((191<=u<=220 and 223<=v<=252) or
                      (288<=u<=345 and 222<=v<=255) or
                      (416<=u<=434 and 175<=v<=205))
            key='maxOriginalGap' if original else 'maxUnexpectedHole'
            report[key]=max(report[key],area)
            assert area <= (275 if original else 12),(clip,i,u,v,area)
        # Straight alpha for the movie compositor.
        rgb=pix[:,:,:3].astype('float32')*255/np.maximum(1,alpha[:,:,None])
        pix[:,:,:3]=np.clip(np.rint(rgb),0,255)
        Image.fromarray(pix).save(cache/f'{i}.png',compress_level=1)
    save(qa/(clip+'.json'),report)
    print(clip,'topology and UV checks passed',report['maxOriginalGap'],report['maxUnexpectedHole'])


if __name__=='__main__':
    for name in sys.argv[1:] or LINES:
        validate(name)
