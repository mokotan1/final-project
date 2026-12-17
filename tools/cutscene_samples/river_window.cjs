// First-visit river view. One texel spans two screen pixels at (650,32).
// Run node tools/cutscene_samples/river_window.cjs with ffmpeg available.
const {execFileSync}=require('node:child_process')
const path=require('node:path')
const dst=path.resolve(__dirname,'../../UnityPort/Assets/Resources/GameArt/Menu/BarRiverWindow.png')
const W=234,H=204,p=Buffer.alloc(4*W*H)
let seed=8419
function pick(n) {
    seed=(Math.imul(seed,1664525)+1013904223)>>>0
    return Math.floor(n*seed/4294967296)
}
function rect(x,y,w,h,color) {
    for(let j=Math.max(0,y);j<Math.min(H,y+h);j++)
        for(let i=Math.max(0,x);i<Math.min(W,x+w);i++)
            p.writeUInt32BE(color===null ? 0 : color*256+255,4*(W*j+i))
}
const ink=0x0a0a0f, night=0x001436, pool=0x071c41, brass=0xd3a94d
// Night, thin clouds over the far bank and a waxing moon.
rect(6,9,221,188,night)
for(let i=0;i<45;i++) {
    const x=pick(218)+8,y=pick(46)+25
    rect(x,y,1,1,[0x3272ae,0x174087,0x114585,brass][pick(4)])
}
for(const [x,y] of [[65,44],[151,32],[176,56],[30,61]]) {
    rect(x-1,y,3,1,0x4773a1);rect(x,y-1,1,3,0x4773a1);rect(x,y,1,1,0xe2ba64)
}
for(const [x,y,c] of [[139,64,0x042965],[34,66,0x032662],[1,45,0x03245a],[77,77,0x042c72],[195,39,0x03245a]]) {
    rect(x,y,41,2,c)
    for(let i=0;i<8;i++) {
        const z=pick(6)
        rect(x+pick(24),y-z,5+pick(10),z+1,c)
    }
}
for(let i=-8;i<=8;i++) {
    const w=Math.round(Math.sqrt(72-i*i))
    rect(143-w,47+i,2*w,1,0xd6cf99)
    if(i<5) {
        const r=Math.round(Math.sqrt(65-(i+3)**2))
        rect(147-r,47+i,2*r,1,night)
    }
}
// Three bands of roofs. A few towers have red obstruction lights.
for(let layer=0;layer<3;layer++) {
    for(let x=3;x<219;) {
        const w=7+pick(12)+layer*2
        const y=layer===0?79+pick(19):layer===1?61+pick(42):97+pick(15)
        const wall=[0x072455,0x0b1c38,0x0b1325][layer]
        if(layer===1 && x>54 && x<91){ x+=w; continue }
        rect(x,y,w,125-y,0x020c1d)
        rect(x+1,y+2,w-3,123-y,wall)
        rect(x+w-4,y+1,3,124-y,0x041125)
        rect(x+2,y-2,4,2,0x061631)
        if(y<78) {
            rect(x+3,y-7,1,6,0x010919);rect(x+3,y-8,1,2,0xe33447)
            rect(x+w-4,y-4,1,4,0x02091b)
        }
        const step=4+layer
        for(let j=y+4;j<121;j+=step)
            for(let i=x+2;i<x+w-2;i+=step) {
                if(pick(10)<5) continue
                const color=[0x224769,0x926135,0xb98043,0xe7b961,0x518ac7,0x375887][pick(6)]
                rect(i,j,step-2,layer+1,layer===0 ? 0x1f4c83:color)
            }
        x+=w+pick(4)
    }
}
// An unlit blue rooftop sign on two stilts.
for(const x of [74,94]) rect(x,83,2,17,ink)
rect(70,75,30,14,ink);rect(71,76,28,12,0x245184);rect(72,77,26,10,0x0b2b57)
for(let i=0;i<3;i++) {
    rect(75+7*i,79,5,1,0x265288)
    rect(75+7*i,79,1,6,0x265288)
    rect(75+7*i,84,5,1,0x265288)
}
rect(79,80,1,4,0x265288);rect(83,81,3,1,0x265288);rect(90,81,3,1,0x265288)
rect(83,84,11,1,0x0b2b57)
// Riverside promenade.
rect(6,124,221,65,night)
for(let x=9;x<227;x+=5) rect(x,119,1,6,0x172f4f)
rect(6,118,221,1,0x315581);rect(6,123,221,2,0x173b69)
rect(6,125,221,3,0x020d29)
for(let i=0;i<230;i++) {
    const x=pick(217)+5,y=128+pick(61)
    rect(x,y,2+pick(13),1,[pool,0x072451,0x0a2c5a,0x0e3973][pick(4)])
}
for(const x of [36,90,145,199]) {
    rect(x-1,112,2,14,ink);rect(x-4,108,8,8,ink)
    rect(x-2,107,4,1,ink);rect(x-3,109,6,6,0xbc6b28)
    rect(x-2,110,4,4,0xffdc80);rect(x-1,110,2,3,0xeee6c4)
    rect(x-4,123,8,1,0xa76434)
    for(let i=0;i<50;i++) {
        const y=pick(52), w=1+pick(8)
        rect(x+pick(13)-6-(w>>1),128+y,w,1,y>27?0x594146:0x715041)
    }
    for(let y=128;y<188;y+=2+pick(3)) {
        const w=3+pick(7)
        rect(x+pick(5)-2-(w>>1),y,w,1,y<136?0xe7b45e:y<153?0xc98037:0x825238)
    }
}
// Glancing reflections on the three panes of glass.
for(let y=20;y<180;y++)
    for(const x of [53,126,211]) {
        const i=x-Math.floor((y-20)/3)
        for(const k of [0,1,2,5]) {
            if(i+k<10||y>80+pick(40)) continue
            const idx=4*(W*y+i+k)
            for(let n=0;n<3;n++) p[idx+n]=Math.min(255,p[idx+n]+[5,10,16][n])
        }
    }
// Sashes and jambs, with a dark shadow falling across the lower sill.
const wood=0x442314, deep=0x2a1a12, edge=0x652817, light=0x975025
function post(x,w) {
    rect(x,8,w,190,ink);rect(x+1,10,w-3,185,deep)
    rect(x+1,17,w-5,171,wood);rect(x+1,23,1,165,edge)
    rect(x+w-3,23,1,165,0x191514);rect(x+1,22,1,42,light)
    for(let i=0;i<12;i++) rect(x+2+pick(w-4),30+pick(146),1,1+pick(7),deep)
}
rect(0,0,3,H,null);rect(231,0,3,H,null)
post(3,14);post(58,9);post(167,9);post(217,14)
rect(4,5,226,19,ink);rect(5,6,224,15,deep)
rect(5,7,224,7,wood);rect(6,7,222,1,light);rect(6,13,222,1,edge)
rect(6,15,222,1,ink);rect(6,17,222,1,0x75301a)
rect(4,188,226,14,ink);rect(5,190,223,11,deep)
rect(1,191,232,8,ink);rect(2,192,230,5,edge)
rect(3,192,229,1,light);rect(3,196,229,1,wood)
for(let x of [8,39,87,136,186]) rect(x,192,7+pick(14),1,0xbd7434)
for(const x of [58,167]) {
    rect(x-1,143,11,4,ink);rect(x,144,9,2,0xa0602f)
    rect(x+2,144,4,1,brass);rect(x+3,146,2,5,ink);rect(x+3,146,1,4,brass)
}
// Brass pendant meets the existing stem at screen x=883.
rect(111,0,11,6,ink);rect(112,0,9,4,edge);rect(115,0,3,4,brass)
rect(71,5,92,10,ink);rect(72,6,90,8,0x955322)
rect(76,2,82,16,ink);rect(77,3,80,14,0x6d311a)
rect(79,4,76,11,0xb46726);rect(81,6,72,9,0xe99236)
rect(82,7,70,8,0xf7c568);rect(85,8,64,3,0xffda80)
rect(104,9,23,1,0xffe8a4)
for(let x of [73,78,154,159]) rect(x,7,2,4,0xf7c568)
// Cut out the foreground shelf and jars at the lower right.
for(const [x,y] of [[225,171],[222,172],[214,183],[185,194]]) rect(x,y,W-x,H-y,null)
execFileSync('ffmpeg',['-v','error','-y','-f','rawvideo','-pix_fmt','rgba','-s',W+'x'+H,'-i','-','-frames:v','1',dst],{input:p})
