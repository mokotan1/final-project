"""Build Spine 4.3 gestures from the full-pose drawings, then sample the official core.
Run python -B tools/cutscene_samples/chest_tap.py from the project root.
"""
import math
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
from zipfile import ZipFile, ZIP_DEFLATED

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
BASE = ROOT/'docs/devlog/2026-12-16-bartender-pride/spine'
OUT = ROOT/'docs/devlog/2026-12-16-bar-order/spine'
POSES = OUT.parent/'poses'
MODEL = OUT/'Bartender.json'
MENU = ROOT/'UnityPort/Assets/Resources/GameArt/Menu'
CLI = Path.home()/'.codex/skills/spine-rig-from-parts/scripts'
sys.path.insert(0, str(CLI))
import rig
from rigbuild import save, read, stamp
from rigmotion import sample
from capture43 import render

FPS, OFFSET, SCALE = 24, 12, .837
CLIPS = {'tap':'chestTap','offer':'menuOffer'}
POSE_FRAMES = {
    'tap': [(1,0),(3,1),(5,2),(8,3),(11,4),(16,3),(19,4),(24,3),(27,2),(30,1),(32,0)],
    'offer': [(3,0),(8,1),(16,2),(24,3),(29,4),(36,0)]
}
WRIST = {
    'tap':[(385,445),(373,423),(363,388),(366,350),(345,364)],
    'offer':[(380,440),(420,415),(472,443),(526,466),(446,462)]
}
GRIP = [(*point,scale) for point,scale in zip(WRIST["offer"][1:4],(.34,.48,.63))]
END = {'tap':33,'offer':37}


def local(x, y):
    return ((x-86)/SCALE-256, 512-(y-90)/SCALE)


def time(f):
    # A microsecond of lead avoids missed attachment keys on float32 boundaries.
    return max(0,round((f+OFFSET)/FPS-1e-6,6)) if f<60 else 3


def grid(xs, ys, point, texture, size):
    """Outline first. Coordinates relative to each influence's pivot, +Y up."""
    uv, vertices, tri = [], [], []
    w,h = len(xs),len(ys)
    border = ([(i,0) for i in range(w)] + [(w-1,j) for j in range(1,h)] +
              [(i,h-1) for i in reversed(range(w-1))] + [(0,j) for j in reversed(range(1,h-1))])
    indices = {p:i for i,p in enumerate(border + [(i,j) for j in range(h)
                                                 for i in range(w) if (i,j) not in border])}
    for (i,j) in indices:
        u,v,pins = point(xs[i],ys[j])
        uv.extend([u/size[0],v/size[1]])
        pins = [p for p in pins if p[3]>0]
        assert abs(sum(p[3] for p in pins)-1)<1e-5
        vertices.append(len(pins))
        for bone,x,y,weight in pins:
            vertices.extend([bone, round(x,5),round(y,5),round(weight,6)])
        if i+1<w and j+1<h:
            a,b,c,d = (indices[p] for p in [(i,j),(i,j+1),(i+1,j),(i+1,j+1)])
            tri.extend([a,b,c,c,b,d])
    return dict(type='mesh',path=texture,width=size[0],height=size[1],hull=len(border),
                uvs=uv,vertices=vertices,triangles=tri)



def captions():
    # A separate ink layer so the entire menu can flip at one shared pivot.
    page=Image.new('RGBA',(472,440))
    pen=ImageDraw.Draw(page)
    def text(x,y,line,pixels,fill,anchor='lm'):
        font=ImageFont.truetype(str(MENU.parents[1]/'Fonts/Galmuri11-Bold.ttf'),pixels)
        pen.text((x,y),line,font=font,fill=fill,anchor=anchor)
    text(236,75,'오늘의 한 잔',28,'#ffcf78','mm')
    for i,(drink,label) in enumerate(zip(['Cocktail','Beer','Whisky','Vodka','Gin'],
                                         ['칵테일','맥주','위스키','보드카','진'])):
        y=134+i*54
        text(99,y,str(i+1),18,'#ffcf78','mm')
        text(207,y,label,24,'#f8ebce')
        icon=Image.open(MENU/f'Drink{drink}.png')
        page.alpha_composite(icon.resize((35,42),Image.Resampling.NEAREST),(154,y-21))
    return page


def art():
    # Crop transparent margins only. Keep each full-pose silhouette intact.
    rest=OUT/'images/rest.png'
    images={'base':Image.open(POSES/'offer/base.png'),'rest':Image.open(rest),
            'cover':Image.open(MENU/'OrderCover.png'),'card':Image.open(MENU/'OrderCard.png'),
            'labels':captions()}
    for kind in CLIPS:
        for i in range(5):
            images[kind+str(i)]=Image.open(POSES/kind/f'{i:02d}-back.png')
            if kind=='offer' and i in (1,2,3):
                images['thumb'+str(i)]=Image.open(POSES/kind/f'{i:02d}-front.png')
    packed=Image.new('RGBA',(2048,2048))
    regions={}
    atlas=(BASE/'Bartender.atlas').read_text().rstrip() + """

Gestures.png
size: 2048, 2048
format: RGBA8888
filter: Nearest, Nearest
repeat: none
"""
    x,y,h=3,3,0
    for name,image in images.items():
        # Authoring scale is one texel per two screen pixels. Pack these cels
        # directly at game resolution so that the registered edge remains sharp.
        if image.size==(640,360):
            image=image.resize((1280,720),Image.Resampling.NEAREST)
        bounds=image.getbbox() if name not in ('cover','card','labels','rest') else (0,0,*image.size)
        tile=image.crop(bounds)
        w,height=tile.size
        if x+w>2045:
            y+=h+6
            x,h=3,0
        assert y+height<=2045
        packed.paste(tile,(x,y))
        if name!='rest':
            tile.save(OUT/'images'/f'{name}.png')
        regions[name]=(bounds[:2],tile.size,1280/image.width)
        atlas+=f'{name}\n  rotate: false\n  xy: {x}, {y}\n  size: {w}, {height}\n  orig: {w}, {height}\n  offset: 0, 0\n  index: -1\n'
        h=max(h,height)
        x+=w+6
    packed.save(OUT/'Gestures.png')
    MODEL.with_suffix('.atlas').write_text(atlas,encoding='utf8')
    return regions


def build():
    data=read(BASE/'Bartender.json')
    for file in BASE.glob('images/*.png'):
        shutil.copyfile(file,OUT/'images'/file.name)
    shutil.copyfile(BASE/'Bartender.png',OUT/'Bartender.png')
    regions=art()
    for bone in ['book']+[k+str(i) for k in CLIPS for i in range(5)]:
        anchor=(0,0) if bone=='book' else local(*WRIST[bone[:-1]][int(bone[-1])])
        data['bones'].append(dict(name=bone,parent='root',x=anchor[0],y=anchor[1]))
    ids={b['name']:i for i,b in enumerate(data['bones'])}
    skin=data['skins'][0]['attachments']
    for name in ['pose','book','ink','thumb']:
        data['slots'].append(dict(name=name,bone='book' if name in ('book','ink') else 'root'))
        skin[name]={}
    for name,((ox,oy),(w,h),unit) in regions.items():
        if name in ('cover','card','labels'):
            skin['ink' if name=='labels' else 'book'][name]=dict(type='region',width=472/SCALE,
                height=440/SCALE,x=(236-(452 if name=='cover' else 18))/SCALE,y=(188-220)/SCALE)
            continue
        torso=name in ('base','rest')
        thumb=name.startswith('thumb')
        target='offer'+name[-1] if thumb else name

        def at(u,v):
            x,y=(u+ox)*unit,(v+oy)*unit
            a,b=local(x,y)
            if torso:
                # Settle the head and hair above the shoulder. Keep the contour
                # of the replacement patch pinned to its drawn registration.
                t=min(1,max(0,(302-y)/48))
                return u,v,[(0,a,b,1-t),(ids['head'],a+3,b-269,t)]
            wx,wy=WRIST[target[:-1]][int(target[-1])]
            px,py=local(wx,wy)
            weight=max(0,min(1,(98-math.hypot(x-wx,y-wy))/68))
            if not thumb:
                # Keep the shoulder and the resting fingers fixed. Smooth the
                # horizontal mask to avoid folding triangles at the cuff.
                weight*=max(0,min(1,(y-306)/28))
                weight*=1-max(0,min(1,(402-x)/52))*max(0,min(1,(y-406)/42))
            return u,v,[(0,a,b,1-weight),(ids[target],a-px,b-py,weight)]
        slot='body' if torso else 'thumb' if thumb else 'pose'
        step=64 if torso else 20
        skin[slot][name]=grid([*range(0,w,step),w],[*range(0,h,step),h],at,name,(w,h))
    data['events'].update(knock={'int':0},passMenu={})
    for kind,clip in CLIPS.items():
        data['animations'][clip]=motion(kind)
    stamp(data)
    save(MODEL,data)


def motion(kind):
    bones,slots={},{}
    def key(bone,channel,f,**values):
        track=bones.setdefault(bone,{}).setdefault(channel,[])
        track.append(dict(time=time(f),**{k:round(v,6) for k,v in values.items()}))
    def attach(slot,*keys):
        slots[slot]={'attachment':[dict(time=time(f),name=n) for f,n in keys]}
    poses=POSE_FRAMES[kind]
    start=poses[0][0]
    stop=END[kind]
    def phase(f):
        for (a,i),(b,j) in zip(poses,poses[1:]):
            if f<=b: return i,j,max(0,(f-a)/(b-a))
        return 0,0,0
    def chosen(f):
        i,j,t=phase(f)
        return j if t>=.5 else i
    changes=[(f,chosen(f)) for f in range(start,stop) if f==start or chosen(f)!=chosen(f-1)]
    attach('body',(-12,'rest'),(start,'base'),(stop,'rest'))
    attach('pose',(-12,None),*((f,kind+str(i)) for f,i in changes),(stop,None))
    attach('blink',(-12,None),(42,'blink'),(45,None))
    attach('lip',(-12,None),(0,'round'),(3,None),(5,'smile'),(9,None),(12,'round'),
           (15,None),(18,'smile'),(23,None),(25,'smile'),(28,'round'),(31,None))
    if kind=='offer':
        attach('thumb',(-12,None),*((f,'thumb'+str(i)) for f,i in changes if i in (1,2,3)),(26,None))
        attach('book',(-12,None),(3,'cover'),(31,'card'))
        attach('ink',(-12,None),(31,'labels'))
        events=[dict(time=time(26),name='passMenu')]
    else:
        events=[dict(time=time(f),name='knock',int=i+1) for i,f in enumerate((11,19))]

    def ease(t):
        t=max(0,min(1,t))
        return t*t*(3-2*t)
    for f in range(-12,61):
        i,j,t=phase(f)
        t=ease(t)
        hit=math.sin(t*math.pi)
        key('head','rotate',f,value=hit*(1.8 if i<j else -1.1))
        for n in range(5):
            dx,dy=0,0
            if n in (i,j):
                a,b=WRIST[kind][i],WRIST[kind][j]
                fraction=t if n==i else t-1
                dx=(b[0]-a[0])*fraction
                dy=(b[1]-a[1])*fraction
            key(kind+str(n),'translate',f,x=dx/SCALE,y=-dy/SCALE)

        if kind!='offer': continue
        grip=ease((f-8)/8)
        reach=ease((f-16)/8)
        take=ease((f-24)/14.4)
        x,y,s=(np.array(GRIP[0]) + (np.array(GRIP[1])-GRIP[0])*grip
               + (np.array(GRIP[2])-GRIP[1])*reach)
        if f<8:
            x,y=np.array(WRIST[kind][0])*(1-ease((f-3)/5))+np.array([x,y])*ease((f-3)/5)
        x,y,s=(1-take)*np.array([x,y,s])+take*np.array([602,212,1])
        s*=max(.01,ease((f-1.92)/5.952))
        x,y=local(x,y)
        flip=ease((f-24.192)/11.712)
        key('book','translate',f,x=x,y=y)
        key('book','rotate',f,value=-5*math.sin(math.pi*flip))
        key('book','scale',f,x=s*max(.025,abs(math.cos(math.pi*flip))),y=s*(.934+.066*take))
    return dict(bones=bones,slots=slots,events=events)

def verify():
    core=rig.core_path()
    scratch=ROOT/'UnityPort/Builds/DoorQA/spine-work'
    scratch.mkdir(parents=True,exist_ok=True)
    pages={}
    for page in ['Bartender.png','Gestures.png']:
        tex=np.array(Image.open(OUT/page))
        tex[tex[:,:,3]==0]=0
        pages[page]=tex
    with tempfile.TemporaryDirectory(dir=scratch) as temp:
        probe=Path(temp)/'audit.json'
        subprocess.run(['node',CLI.parent.parent/'spine-large-motion/scripts/audit_spine43.cjs',
                        core,MODEL,probe,'60'],check=True,stdout=subprocess.DEVNULL)
        shutil.copyfile(probe,OUT/'audit.json')
    progress=OUT/'progress'
    progress.mkdir(exist_ok=True)
    report={}
    photos=[]
    strips=[]
    log=[]
    for kind,clip in CLIPS.items():
        audit=read(OUT/'audit.json')['clips'][clip]
        assert audit['peakFlipped']==0
        head,*frames=sample(core,MODEL,clip,FPS)
        width,height=(512,448) if kind=='tap' else (1088,640)
        ox,oy=(44,56) if kind=='tap' else (42,0)
        room=Image.open(MENU/'spr_mode_select_bg.png').convert('RGBA')
        window=Image.open(MENU/'BarRiverWindow.png').resize((468,408),Image.Resampling.NEAREST)
        room.alpha_composite(window,(650,32))
        back=np.array(room.convert('RGB'))
        back[473:]=np.array(Image.open(MENU/'BarCounter.png').resize((1280,248),Image.Resampling.NEAREST))[:247,:,:3]
        back=back[oy:oy+height,ox:ox+width].astype(float)
        movie=[]
        comparison=[]
        last=None
        swaps=[]
        error=0
        for number,frame in enumerate(frames):
            surfaces={s['id'][0]:s for s in frame['surfaces']}
            def bone(name):
                return np.asarray(frame['bones'][head['names'].index(name)][:2])
            if 'pose' in surfaces:
                current=surfaces['pose']['id'][1]
                if last and last!=current:
                    gap=float(np.linalg.norm(bone(last)-bone(current))*SCALE)
                    swaps.append(dict(frame=number,source=last,target=current,anchorError=gap))
                last=current
                if kind=='offer' and 8<=number-OFFSET<=24:
                    assert 'thumb' in surfaces and 'book' in surfaces
                    error=max(error,float(np.linalg.norm(bone(current)-bone('book'))*SCALE))
            origin=[86+256*SCALE-ox,90+512*SCALE-oy]
            rgba=render(frame,pages,SCALE,origin,(width,height))
            for f,n in POSE_FRAMES[kind][:5]:
                if number!=f+OFFSET: continue
                target=Image.open(POSES/kind/f'{n:02d}-full.png')
                target=target.resize((1280,720),Image.Resampling.NEAREST)
                # Exclude the independent expression and the rotating book face.
                left,top,right,bottom=235,304,(578 if kind=='offer' else 475),(544 if kind=='offer' else 473)
                expected=np.asarray(target)[top:bottom,left:right]
                got=rgba[top-oy:bottom-oy,left-ox:right-ox]
                different=((got[:,:,3]>=128)!=(expected[:,:,3]>=128))
                # Compare pixels painted on the actual exchange layers independently
                # of the static actor, which is authored at a different resolution.
                paint=Image.open(POSES/kind/f'{n:02d}-back.png')
                mask=np.asarray(paint.resize((1280,720),Image.Resampling.NEAREST))[top:bottom,left:right,3]>127
                comparison.append(dict(pose=n,changedSilhouettePixels=int(different.sum()),
                                       paintedArea=int(mask.sum()),uncovered=int((mask & different).sum())))
            scene=np.rint(rgba[:,:,:3].astype(float)+back*(1-rgba[:,:,3:]/255.))
            movie.append(scene.clip(0,255).astype('uint8'))
        assert len(movie)==73
        assert error<.001 and max(d['anchorError'] for d in swaps)<.001
        if kind=='tap': assert np.array_equal(movie[0],movie[-1])
        report[clip]=dict(registration=comparison,swaps=swaps,bookError=error,sourceFrames=POSE_FRAMES[kind],
                          offset=OFFSET,fps=FPS,samples=audit['samples'],flips=audit['peakFlipped'])
        print(clip,comparison)
        prefix='메뉴' if kind=='offer' else '가슴'
        for f,i in POSE_FRAMES[kind][:5]:
            frame=Image.fromarray(movie[f+OFFSET])
            frame.save(progress/f'{kind}-{i:02d}.png')
            log.append(f'{prefix} 동작 {i} · 원화 {i:02d}-full.png에서 분리한 포즈를 {f+OFFSET}프레임에 적용했다.')
        if kind=='tap':
            photos.extend([np.hstack([movie[f+OFFSET][200:430,180:430] for f in indices])
                           for indices in [[0,1,3,5,8],[11,16,19,24,27],[28,30,31,32,33]]])
        else:
            for indices in [[3,8,16],[20,24,29],[32,35,39]]:
                thumbs=[Image.fromarray(movie[f+OFFSET]).resize((408,240),Image.Resampling.LANCZOS) for f in indices]
                strips.append(np.hstack(thumbs))
        video=OUT/('chest-tap.mp4' if kind=='tap' else 'menu-offer.mp4')
        cmd=['ffmpeg','-y','-v','error','-f','rawvideo','-pixel_format','rgb24','-s',f'{width}x{height}',
             '-r','24','-i','-','-an','-c:v','libx264','-crf','14','-pix_fmt','yuv420p','-movflags','+faststart',video]
        subprocess.run(cmd,input=np.asarray(movie[:-1]).tobytes()*3,check=True)
    Image.fromarray(np.vstack(photos)).save(OUT/'poses.png')
    Image.fromarray(np.vstack(strips)).save(OUT/'swaps.png')
    save(OUT/'contact.json',report)
    (progress/'log.md').write_text('\n\n'.join(log)+'\n',encoding='utf8')
    with ZipFile(OUT/'Bartender-Spine43.zip','w',ZIP_DEFLATED) as z:
        for path in [MODEL, MODEL.with_suffix('.atlas'), OUT/'Bartender.png', OUT/'Gestures.png',
                     *sorted((OUT/'images').glob('*.png'))]:
            z.write(path,path.relative_to(OUT))
    (OUT/'STATUS.txt').write_text('PASS\nSpine 4.3 · chestTap / menuOffer · 24 fps · 60 Hz audit\n',encoding='utf8')


if __name__=='__main__':
    build()
    verify()

