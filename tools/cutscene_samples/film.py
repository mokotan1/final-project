"""Composite 12 Hz Spine performance and 24 Hz table, captions and existing game SFX."""
from functools import lru_cache
import math
import subprocess
import sys
import wave

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from bartender import ART, OUT, CACHE, LINES
from table_demo import RED, WHITE, YELLOW, PURPLE, CUE, render, events

BAR = Image.open(ART/'Menu/spr_mode_select_bg.png').convert('RGBA')
OPEN = Image.open(ART/'Opening/spr_story_opening.png').convert('RGBA')
REMOVE = Image.open(ART/'Items/spr_item_remove.png').convert('RGBA')
GOLD, MINT, RICE, PINK, DARK = '#ffda7c','#87f8da','#fff2cf','#ff8382','#0d1b23'
NEAR = Image.Resampling.NEAREST
FPS = 24


@lru_cache(None)
def font(n, bold=True):
    name='Galmuri11'+('-Bold' if bold else '')+'.ttf'
    return ImageFont.truetype(str(ART.parent/'Fonts'/name),n)


def label(im,x,y,text,n=24,fill=RICE,anchor='mm',bold=True):
    d=ImageDraw.Draw(im)
    d.text((x,y),text,fill=fill,font=font(n,bold),anchor=anchor)


def paste(im,s,x,y,width):
    w=round(width)
    if w<=0:
        return
    h=round(s.height*w/s.width)
    im.alpha_composite(s.resize((w,h),NEAR),(round(x-w/2),round(y-h/2)))


def ease(t):
    t=min(1,max(0,t))
    return t*t*(3-2*t)


def pulse(t):
    return 1+.17*math.sin(math.pi*min(1,max(0,t*3)))


def panel(im,x,y,w,h):
    d=ImageDraw.Draw(im)
    for k,col in [(0,'#0c0b18'),(4,'#bd7939'),(7,'#f8d580'),(10,'#132226'),
                  (14,'#337063'),(16,'#0b2c2c')]:
        a,b,r,s=x+k,y+k,x+w-k,y+h-k
        d.polygon([(a+8,b),(r-8,b),(r-8,b+4),(r-4,b+4),(r-4,b+8),
                   (r,b+8),(r,s-8),(r-4,s-8),(r-4,s-4),(r-8,s-4),(r-8,s),
                   (a+8,s),(a+8,s-4),(a+4,s-4),(a+4,s-8),(a,s-8),
                   (a,b+8),(a+4,b+8),(a+4,b+4),(a+8,b+4)],fill=col)
    for X in [x+11,x+w-11]:
        for Y in [y+11,y+h-11]:
            d.rectangle((X-3,Y-3,X+3,Y+3),fill=GOLD)


def caption(im,k,i,dt):
    text=LINES[k][i]
    guest=text.startswith('?')
    text=text.lstrip('?')
    shade=MINT if guest else GOLD
    x,y,w,h=(50,535,1180,163) if k=='lesson' else (78,508,1124,175)
    panel(im,x,y,w,h)
    label(im,x+47,y+46,'손님' if guest else '바텐더',26,shade,'lm')
    label(im,x+w-45,y+46,f'{i+1:02}  /  {len(LINES[k]):02}',20,shade,'rm')
    d=ImageDraw.Draw(im)
    d.line((x+44,y+73,x+w-44,y+73),fill='#427268',width=2)
    n=32
    while font(n,False).getlength(text)>w-137:
        n-=1
    # Reveal by word, leaving the complete sentence up for most of the shot.
    words=text.split()
    length=1+int(len(words)*dt/1.58)
    if k=='lesson' and i in (1,2,3) and dt<[0,2.25,2.79,2.125][i]:
        length=min(length,len(words)-1)
    label(im,x+44,y+111,' '.join(words[:length]),n,RICE,'lm',False)
    if dt>3.15:
        a,b=x+w-56,y+117+round(3*math.sin(dt*9))
        d.polygon([(a-9,b-5),(a+9,b-5),(a,b+5)],fill=shade)


def dots(im,points,fill,step=13,w=3):
    d=ImageDraw.Draw(im)
    for a,b in zip(points,points[1:]):
        length=math.dist(a,b)
        if length<1:
            continue
        for i in range(0,round(length),step):
            x,y=(round(m+(n-m)*i/length) for m,n in zip(a,b))
            d.rectangle((x,y,x+w,y+w),fill)


def chalk(i,t):
    c=Image.new('RGBA',(370,306))
    d=ImageDraw.Draw(c)
    title=['오늘의 내기','손님의 공','일반 샷','파울','50합 승부'][i]
    label(c,185,30,title,28,GOLD)
    dots(c,[(23,63),(345,63)],'#759888',9,2)
    if i==0:
        for j,(a,b) in enumerate([('승리','전액 할인'),('무승부','반값'),('패배','정가')]):
            if t>j*.29:
                y=108+72*j+int(12*(1-ease((t-j*.29)*4)))
                label(c,35,y,a,26,RICE,'lm')
                label(c,332,y,b,29,[GOLD,MINT,RICE][j],'rm')
    elif i==4:
        for j,(ball,x,title) in enumerate([(RED,99,'손님'),(PURPLE,271,'바텐더')]):
            if t>=j*.63:
                paste(c,ball,x,133,round(71*pulse(t-j*.63)))
                label(c,x,202,title,24)
        if t>1.3:
            label(c,185,264,'한 번씩 치면 1합',29,MINT)
    elif i==1:
        pull=ease((t-.55)*1.4)*(1-ease((t-1.55)*6))
        run=ease((t-1.72)*1.4)
        dots(c,[(166,155),(294,155)],MINT)
        if t<1.79:
            paste(c,CUE.transpose(Image.Transpose.FLIP_LEFT_RIGHT),94-34*pull,155,90)
        paste(c,RED,165+90*run,155,56)
        paste(c,YELLOW,305+28*ease((t-2.38)*3),155,56)
        label(c,185,248,'당기기' if t<1.68 else '놓기',32,MINT)
    elif i==2:
        for j,(a,b) in enumerate([('직격','100점'),('1쿠션','200점'),('2쿠션','400점')]):
            s=t-.92*j
            if s>=0:
                y=108+72*j
                label(c,35,y,a,27,RICE,'lm')
                label(c,332,y,b,round(32*pulse(s)),GOLD if j==2 else MINT,'rm')
    else:
        hit=ease((t-.38)*1.45)
        foul=ease((t-1.28)*1.3)
        # Symbolic sequence of contacts, not a second cue shot.
        for j,(ball,x) in enumerate([(RED,58),(YELLOW,185),(WHITE,312)]):
            paste(c,ball,x,151,64)
        dots(c,[(91,151),(91+61*hit,151)],GOLD)
        dots(c,[(218,151),(218+61*foul,151)],PINK)
        if hit==1:
            label(c,185,245,'이번 샷  0점' if foul==1 else '100점 ?',32,PINK if foul==1 else GOLD)
    return c


def meeting(actor,i,t):
    # No chalkboard or scores until the guest has asked for a game.
    frame=backdrop('meeting').copy()
    close=i in (4,5,6)
    paste(frame,actor,640,298 if close else 280,738 if close else 639)
    return frame


def counter(actor,i,t):
    frame=BAR.copy()
    # Reflect the figure so the open palm points to the board.
    paste(frame,actor.transpose(Image.Transpose.FLIP_LEFT_RIGHT),342,276,548)
    frame.alpha_composite(chalk(i,t),(701,94+round(15*(1-ease(t*4)))))
    return frame


@lru_cache(None)
def backdrop(k):
    if k=='lesson':
        s=BAR.crop((123,0,555,520)).resize((432,520),NEAR)
        frame=Image.new('RGBA',(1280,720),'#100f18')
        frame.alpha_composite(s,(0,0))
        frame.alpha_composite(Image.new('RGBA',frame.size,(5,12,25,72)))
        frame.alpha_composite(BAR.crop((0,441,312,474)),(0,443))
    else:
        frame=BAR.crop((0,0,635,357)).resize((1280,720),NEAR)
        frame.alpha_composite(Image.new('RGBA',frame.size,(10,9,24,105)))
        frame.alpha_composite(BAR.crop((0,441,636,563)).resize((1280,245),NEAR),(0,475))
    return frame


def lesson(actor,i,t):
    frame=backdrop('lesson').copy()
    paste(frame,actor.transpose(Image.Transpose.FLIP_LEFT_RIGHT),147,326,405)
    ImageDraw.Draw(frame).text((154,85),['공의 역할','직격','두 쿠션','파울','대결 시작'][i],
                               anchor='mm',font=font(31),fill=GOLD,stroke_width=5,stroke_fill=DARK)
    frame.alpha_composite(render(i*4+t),(309,8))
    if i==4:
        label(frame,789,300,'50합',68,GOLD)
        label(frame,789,370,'한 사람당 한 번씩',28)
        if t>1.75:
            # A rail-shaped wipe cuts to the project's actual break illustration.
            x=round(1280*(1-ease((t-1.75)/.46)))
            frame.alpha_composite(OPEN.crop((x,0,1280,720)),(x,0))
            if x:
                ImageDraw.Draw(frame).rectangle((x,0,x+6,720),GOLD)
    return frame


def receipt(i,t):
    ink='#30242a'
    red='#a5362d'
    paper='#f9e3aa'
    slip=Image.new('RGBA',(475,427))
    d=ImageDraw.Draw(slip)
    for dx,dy,col in [(7,8,'#281526'),(0,0,paper)]:
        d.rectangle((dx,dy+9,dx+462,dy+405),col)
        for x in range(0,461,22):
            d.polygon([(dx+x,dy+9),(dx+x+11,dy),(dx+x+22,dy+9)],fill=col)
            d.polygon([(dx+x,dy+405),(dx+x+11,dy+415),(dx+x+22,dy+405)],fill=col)
    label(slip,231,53,'CUSHION  CHALLENGE',26,ink)
    for y in [90,306]:
        dots(slip,[(29,y),(435,y)],'#9e714d',9,3)
    if i==0:
        label(slip,231,146,'오늘의 술값',34,ink)
        label(slip,170,219,'50합 승부',43,ink)
        label(slip,231,356,'이기면 전액 할인',31,red)
        if t>1.75:
            seal=Image.new('RGBA',(136,96))
            ImageDraw.Draw(seal).rectangle((5,5,130,90),outline=red,width=5)
            label(seal,68,48,'공짜',39,red)
            paste(slip,seal.rotate(12,expand=True),365,224,140*pulse(t-1.75))
    elif i==2:
        for j,(title,score) in enumerate([('직격','100점'),('한 번','200점'),('두 번','400점')]):
            if t>=j*.85:
                y=133+62*j
                label(slip,55,y,title,28,ink,'lm')
                label(slip,404,y,score,32,red if j==2 else ink,'rm')
        label(slip,231,355,'쿠션마다 두 배',31,ink)
    else:
        if i==1:
            top,bottom='목표 공','직격   +100점'
        elif i==3:
            top,bottom='흰 공에 닿으면','파울    0점'
        elif i==4:
            top,bottom='파울 제거','예시   800점 - 400점' if t<1.6 else '남은 점수   400점'
            paste(slip,REMOVE,364,142,52*pulse(t-1.3))
        else:
            top,bottom='다음 턴','흰 공 복귀'
        label(slip,231,142,top,32,ink)
        label(slip,231,354,bottom,32,red)
        dots(slip,[(79,234),(383,234)],'#815739',14,4)
        step=ease((t-1.05)/.88) if i==1 else 0
        paste(slip,RED,72+249*step,234,68)
        paste(slip,YELLOW,380+38*ease((t-1.9)*3),234,68)
        if i>=3:
            visible=1 if i==3 else 1-ease((t-1.3)*3) if i==4 else ease(t*3)
            for x in [183,275]:
                paste(slip,WHITE,x,234,64*visible)
            if i==4 and visible==0:
                dots(slip,[(96,234),(345,234)],'#207153',14,6)
    return slip


def tab(actor,i,t):
    frame=backdrop('tab').copy()
    paste(frame,actor,920,271,645)
    y=round(47+42*(1-ease(t*3))) if i==0 else 47
    frame.alpha_composite(receipt(i,t),(116,y))
    if i==5 and t>2.18:
        end=OPEN.copy()
        end.alpha_composite(Image.new('RGBA',end.size,(9,12,22,round(255*(1-ease((t-2.18)*4))))))
        frame=end
    return frame


def frame_at(k,f):
    i,sub=divmod(f,FPS*4)
    dt=sub/FPS
    with Image.open(CACHE/('rgba-'+k)/f'{f//2}.png') as actor:
        im={'meeting':meeting,'counter':counter,'lesson':lesson,'tab':tab}[k](actor,i,dt)
    caption(im,k,i,dt)
    return im.convert('RGB')


def sound(k):
    signals={'meeting':[],
             'lesson':events+[(18.14,'item')],
             'counter':[(5.72,'shot'),(6.4,'payout'),(8.92,'cushion'),
                        (9.84,'cushion'),(14.05,'foul')],
             'tab':[(1.78,'item'),(5.05,'shot'),(5.92,'payout'),
                    (8.85,'cushion'),(9.7,'cushion'),(12.2,'foul'),
                    (17.31,'item'),(20.16,'ui_click'),(22.35,'shot')]}
    mix=np.zeros((len(LINES[k])*4*44100,2),dtype='float32')
    for at,name in signals[k]+[(4*i+.02,'ui_click') for i in range(len(LINES[k]))]:
        with wave.open(str(ART.parent/f'Audio/snd_{name}.wav')) as w:
            assert w.getframerate()==44100 and w.getsampwidth()==2
            data=np.frombuffer(w.readframes(w.getnframes()),'<i2').reshape(-1,w.getnchannels())
            start=round(at*44100)
            mix[start:start+len(data)] += data*(.28 if name=='ui_click' else .68)
    out=CACHE/(k+'.wav')
    with wave.open(str(out),'wb') as w:
        w.setparams((2,2,44100,0,'NONE',''))
        w.writeframes(np.clip(mix,-32767,32767).astype('<i2').tobytes())
    return out


def encode(k):
    output=OUT/(k+'.mp4')
    cmd=['ffmpeg','-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgb24',
         '-s','1280x720','-r','24','-i','-','-i',str(sound(k)),
         '-c:v','libx264','-threads','4','-preset','fast','-crf','15','-pix_fmt','yuv420p',
         '-c:a','aac','-b:a','160k','-movflags','+faststart',str(output)]
    with subprocess.Popen(cmd,stdin=subprocess.PIPE) as proc:
        for f in range(96*len(LINES[k])):
            frame=frame_at(k,f)
            if f=={'meeting':628,'counter':252,'lesson':264,'tab':456}[k]:
                frame.save(OUT/(k+'.png'))
            proc.stdin.write(frame.tobytes())
        proc.stdin.close()
        assert proc.wait()==0


def proof():
    sheet=Image.new('RGB',(384*len(LINES),216*max(map(len,LINES.values()))))
    for j,k in enumerate(LINES):
        for i in range(len(LINES[k])):
            t=i*4+2.96
            im=frame_at(k,round(t*FPS))
            sheet.paste(im.resize((384,216),Image.Resampling.LANCZOS),(384*j,216*i))
    sheet.save(CACHE/'proof.png')


if __name__=='__main__':
    for name in sys.argv[1:] or LINES:
        if name=='proof':
            proof()
        else:
            encode(name)
