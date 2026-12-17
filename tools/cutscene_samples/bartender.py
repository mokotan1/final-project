"""Build the bartender's Spine 4.3 data from the existing counter cels."""
import json
import math
from pathlib import Path
import sys
import shutil
import subprocess
import tempfile

import cv2
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / 'UnityPort/Assets/Resources/GameArt'
BOOK = ROOT / 'docs/devlog/2026-12-16-bartender-pride'
OUT = BOOK / 'after'
CACHE = ROOT / 'output/cutscenes'
CLI = Path.home() / '.codex/skills/spine-rig-from-parts/scripts'
sys.path.insert(0, str(CLI))
import rig
from rigbuild import save, read, stamp

# Each turn lasts four seconds. A leading ? marks the guest.
def first_meeting():
    # This sample has a fixed 8-beat performance. Its lines predate the
    # interactive order, which has multiple mutually exclusive branches.
    opening = json.loads((BOOK/'dialogue.json').read_text(encoding='utf8'))['meeting']
    assert len(opening) == 8
    return opening


LINES = {
    'meeting': first_meeting(),
    'counter': [
        '좋아요. 절 이기시면 오늘 술값은 제가 낼게요.',
        '빨간 게 손님 공이에요. 큐를 쭉 당겼다 놔 보세요.',
        '노란 공을 바로 맞히면 100점, 한 번 튕기면 두 배예요.',
        '그 뒤에 흰 공까지 건드리면 그 샷은 0점이에요.',
        '한 번씩 치면 한 합이에요. 50합 뒤에 앞선 쪽이 이겨요.'
    ],
    'lesson': [
        '좋아요. 빨간 공으로 노란 공을 맞혀 볼게요.',
        '큐를 당겼다 놓고… 바로 맞히면 100점!',
        '전 두 번 돌릴게요. 두 배씩 두 번… 400점!',
        '흰 공에 닿으면요? 저라도 0점이에요.',
        '한 번씩 치면 한 합. 50합 뒤에 누가 앞서나 볼까요?'
    ],
    'tab': [
        '좋죠. 50합 쳐서 저보다 앞서면 술값은 공짜예요.',
        '이 빨간 공으로 노란 공을 딱 맞히면 100점이에요.',
        '쿠션에 한 번 튕기면 두 배, 두 번이면 네 배예요.',
        '?흰 공에 닿으면 0점이죠? 그럼 이건 어떻게 쳐요?',
        '400점이면 제가 흰 공을 다 치워 드려요.',
        '다음 차례엔 돌아와요. 전 그냥 돌아서 칠게요.'
    ]
}
PALMS = {'meeting':[(16.62,19.61)],
         'counter':[(4.12,11.88),(16.22,19.45)],
         'lesson':[(.55,3.55),(7.95,12.2),(16.6,19.6)],
         'tab':[(.82,3.58),(7.98,11.65),(16.35,20.08)]}
# Screen-space pivots in a 512px source cell. Elbows are anchored to the bar.
JOINTS = {'chest':('root',254,425), 'head':('chest',253,243),
          'ponytail':('head',342,78), 'elbow':('root',131,412),
          'wrist':('elbow',119,319), 'restArm':('root',392,430),
          'restHand':('restArm',266,432)}


def animation(name):
    lines = LINES[name]
    end = len(lines)*4
    slots, bones = {}, {}
    def attach(slot, keys):
        slots[slot] = {'attachment':[{'time': round(t,4), 'name':n} for t,n in keys]}
    def rotate(b, keys):
        bones[b] = {'rotate':[{'time':round(t,4), 'value':round(v,3)} for t,v in keys]}
    poses = [(0,'body')]
    elbows, hands = [(0,0)], [(0,0)]
    for a,b in PALMS[name]:
        poses += [(a,'present'),(b,'body')]
        elbows += [(a,0),(a+.23,-4),(a+.55,1.4),(a+.95,-1.5),
                   (b-.58,-2),(b-.32,-4.5),(b-.09,2),(b,0)]
        hands += [(a,0),(a+.20,-6),(a+.47,4),(a+.75,-2),
                  (b-.5,4),(b-.26,-3),(b-.08,5),(b,0)]
    attach('body',poses)
    rotate('elbow',elbows)
    rotate('wrist',hands)
    blink = [(0,None)]
    for t in {'meeting':[1.7,4.7,7.2,10.6,12.3,15.9,19.4,23.1,24.28,27.7,30.6],
              'counter':[1.8,5.2,9.8,12.09,15.8,19.1],
              'lesson':[2.05,4.25,7.58,11.7,12.7,16.1,18.9],
              'tab':[1.55,4.4,8.55,12.1,14.95,16.18,19.7,22.7]}[name]:
        blink += [(t,'blink'),(t+.158,None)]
    attach('blink',blink)
    lips, head, braid, spine, breath = [(0,'lip')], [], [], [], []
    for i,line in enumerate(lines):
        # The guest's question gets a held listening pose and a silent smile.
        start = i*4
        if not line.startswith('?'):
            # Give the correction a small pause. Short replies finish before the next cut.
            delay = .58 if line.startswith('…') else .16
            duration = min(3.55-delay, .15*len(line))
            for j,c in enumerate(line):
                shape = ('round' if c in '오요공점손우노' or j%3==1 else 'smile')
                if not c.isalnum() or j%4==3:
                    shape = 'lip'
                if lips[-1][1] != shape:
                    lips.append((start+delay+j*duration/len(line),shape))
            if lips[-1][1]!='lip':
                lips.append((start+delay+duration,'lip'))
        tilt = {'meeting':[3,-2,4,-4,3,-3,2,-3],
                'counter':[3,-3,-1,4,-2], 'lesson':[-3,2,-4,5,3],
                'tab':[-3,2,3,-5,3,-2]}[name][i]
        for t,r in [(0,0),(.3,.78),(.61,1),(.95,.60),(1.43,.8),
                    (1.92,.36),(2.25,-.55),(2.56,-.1),(3.44,.35),(3.79,0)]:
            head.append((start+t,tilt*r))
            braid.append((start+t+.16,-1.16*tilt*r+1.9*math.sin(t*3)))
        for t,r,h in [(0,0,0),(.49,.46,-2),(1.14,.32,1),(1.73,.21,2),
                      (2.36,-.25,-2),(2.9,-.14,0),(3.49,.21,2)]:
            spine.append((start+t,r*tilt))
            breath.append({'time':start+t,'y':h})
    attach('lip',lips)
    rotate('head',head+[(end,0)])
    rotate('chest',spine+[(end,0)])
    rotate('ponytail',[(0,0)]+braid+[(end,0)])
    bones['chest']['translate'] = breath+[{'time':end,'y':0}]
    rotate('restHand',[(i*.5,math.sin(i*math.pi/4)*1.5) for i in range(2*end+1)])
    rotate('restArm',[(i*.5,.36*math.sin(i*math.pi/2)) for i in range(2*end+1)])
    return {'bones':bones,'slots':slots,
            'events':[{'time':i*4,'name':'line','int':i+1,'string':s.lstrip('?')}
                      for i,s in enumerate(lines)]}


def cell(sheet,n):
    """Bake the game's palette rules and exclude the old blue desktop at atlas packing."""
    x,y = n%3*512,n//3*512
    rgba = np.array(sheet.crop((x,y,x+512,y+512)))
    r,g,b,a = rgba.astype('i').transpose(2,0,1)
    row = np.arange(512)[:,None]
    active = (a>127)&(row<460)&~((row>419)&(b>r+6)&(g>r+6)&(b<146))
    blue = (b>=r-9)&(b>=g-8)
    gold = (g-b>52)&(g>r*.39)
    ink = (15,10,24)
    rgba[:] = (*ink,0)
    # Inverted painter's order, corresponding to BartenderPalette.shader.
    for mask,color in [
        ((r>105)&(r>1.7*g),(112,32,40)), ((r>157)&(r>1.7*g),(184,53,54)),
        ((r>=197)&(g>=72),(234,106,91)), ((r>=211)&(g>=120),(251,153,128)),
        ((r>=218)&(g>=162),(255,196,164)),(gold,ink),(gold&(g>=79),(150,82,31)),
        (gold&(g>=123),(227,149,41)),(gold&(g>=173),(255,195,61)),
        (gold&(g>=219),(255,233,155)),(blue,ink),(blue&(b>70),(27,49,101)),
        (blue&(b>125)&(row<212),(28,77,150)),(blue&(b>186)&(row<212),(46,123,215)),
        (blue&(b>186)&(g>150)&(row<212),(132,191,249)),
        (blue&(b-r<40),ink),(blue&(b-r<40)&(b>163),(190,189,220)),
        (blue&(r>167)&(g>170),(220,217,239)),(np.minimum(np.minimum(r,g),b)>=232,(255,253,249)),
        (np.maximum(np.maximum(r,g),b)<60,ink)]:
        rgba[mask,:3] = color
    # Keep only the figure's connected pixels, including the black sleeve outline.
    _,label,stats,_=cv2.connectedComponentsWithStats(active.astype('uint8'))
    mask=(label==1+np.argmax(stats[1:,4])).astype('uint8')
    edge=cv2.dilate(mask,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(7,7)))
    rgba[mask==0,:3]=ink
    rgba[:,:,3]=edge*255
    return Image.fromarray(rgba)


def skin(ids,raised):
    """Ordered hull and weighted inner lattice. No cuts through the sleeve or neck."""
    xs = [0,64,110,138,158,183,212,252,285,315,337,365,399,452,512]
    ys = [0,74,116,162,210,236,247,270,286,309,335,363,395,418,443,468]
    w,h = len(xs),len(ys)
    grid=[(i,j) for j in range(h) for i in range(w)]
    border=([(i,0) for i in range(w)]+[(w-1,j) for j in range(1,h)]+
            [(i,h-1) for i in reversed(range(w-1))]+[(0,j) for j in reversed(range(1,h-1))])
    order=border+[p for p in grid if p not in border]
    index={p:i for i,p in enumerate(order)}
    verts,tri,uv = [],[],[]
    def ramp(v,a,b):
        return min(1,max(0,(v-a)/(b-a)))
    for i,j in order:
        x,y=xs[i],ys[j]
        uv.extend([x/512,round(y/468,8)])
        if i+1<w and j+1<h:
            a,b,c,d=[index[p] for p in [(i,j),(i,j+1),(i+1,j),(i+1,j+1)]]
            tri.extend([a,b,c,c,b,d])
        tail=ramp(x,337,388)*ramp(y,73,145)
        face=max(ramp(y,286,247),ramp(x,337,392)*ramp(y,335,278))
        weights={'chest':1-face,'head':face*(1-tail),'ponytail':face*tail}
        def mix(pair,f):
            for k in weights:
                weights[k]*=1-f
            for k,v in pair.items():
                weights[k]=v*f
        if raised:
            wrist=ramp(y,348,309)
            # Keep transparent vertices above the fingertips with the hand too.
            # A horizontal seam here folds the mesh when the wrist rolls forward.
            forearm = ramp(x,184,138)*ramp(y,154+81*ramp(x,64,138),270)
            mix({'elbow':1-wrist,'wrist':wrist},forearm)
        far=ramp(x,175,212) if raised else ramp(x,305,345)
        palm=ramp(x,305,240)
        mix({'restArm':1-palm,'restHand':palm},far*ramp(y,363,418))
        mix({'root':1},ramp(y,418,443))
        pts=[(k,v) for k,v in weights.items() if v>1e-6]
        verts.append(len(pts))
        for k,v in pts:
            _,px,py=JOINTS.get(k,(None,256,512))
            verts.extend([ids[k],x-px,py-y,round(v,7)])
    return dict(type='mesh',width=512,height=468,hull=len(border),uvs=uv,
                vertices=verts,triangles=tri)


def build():
    CACHE.mkdir(parents=True,exist_ok=True)
    model=BOOK/'spine'
    model.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=CACHE) as tmp:
        work=Path(tmp)
        sheet=Image.open(ART/'Opening/spr_assistant_desk_talk.png').convert('RGBA')
        cels=[cell(sheet,i) for i in range(4)]
        def region(key,n,box,dx=0):
            x,y,r,b=box
            cels[n].crop((x+dx,y,r+dx,b)).save(work/(key+'.png'))
            return dict(file=key+'.png',bbox=box)
        body=(0,0,512,468)
        mouth=(231,207,277,234)
        parts={n:dict(parent=p,pivot_image=[x,y]) for n,(p,x,y) in JOINTS.items()}
        layers=[dict(name='body',master='chest',**region('body',0,body)),
                dict(name='lip',master='head',**region('lip',0,mouth)),
                dict(name='blink',master='head',**region('blink',1,(182,145,324,196)))]
        save(work/'pivots.json',dict(canvas=[512,512],parts=parts,render_layers=layers))
        variants={'body':{'present':region('present',3,body)},
                  'lip':{'round':region('round',2,mouth,-11),'smile':region('smile',3,mouth)}}
        save(work/'build.json',dict(name='Bartender',auto=False,variants=variants,
             animations={k:animation(k) for k in LINES},events={'line':{'int':0,'string':''}}))
        base=work/'base'
        subprocess.run([sys.executable,'-B',CLI/'rig.py','build',work/'pivots.json',
                        base,'--config',work/'build.json'],check=True)
        data=read(base/'Bartender.json')
        data['slots'][2].pop('attachment')
        data['skeleton']['images']='images/'
        ids={b['name']:i for i,b in enumerate(data['bones'])}
        for name in ['body','present']:
            data['skins'][0]['attachments']['body'][name]=skin(ids,name=='present')
        stamp(data)
        (model/'images').mkdir(exist_ok=True)
        for part in work.glob('*.png'):
            shutil.copyfile(part,model/'images'/part.name)
        shutil.copyfile(base/'Bartender.png',model/'Bartender.png')
        (model/'Bartender.atlas').write_text((base/'Bartender.atlas').read_text().replace(
            'Linear, Linear','Nearest, Nearest'),encoding='utf8')
        save(model/'Bartender.json',data)
        save(BOOK/'dialogue.json',LINES)


if __name__=='__main__':
    build()
