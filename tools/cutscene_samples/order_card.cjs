// Node 22+. node tools/cutscene_samples/order_card.cjs UnityPort/Assets/Resources/GameArt/Menu
// Authoring scale is 1:2. The game draws text, drink icons, and selection states separately.
const fs = require('node:fs')
const path = require('node:path')
const zlib = require('node:zlib')
const output = process.argv[2]
if (!output) throw new Error('Pass the destination directory for the menu faces and spine')

const W = 236, H = 220
const blank = Buffer.alloc((W*4+1)*H)
const ink = 0x0f0a18, shade = 0x210f16, hide = 0x51221c, edge = 0x7b3523
const umber = 0x773b20, bronze = 0xae622d, gold = 0xd79846, brass = 0xffcc6b, gleam = 0xffef9f
function pixel(x, y, rgb) {
    blank.writeUInt32BE(rgb*256+255, y*(4*W+1)+4*x+1)
}
function box(x, y, w, h, color) {
    for (let i=x; i<x+w; i++)
        for (let j=y; j<y+h; j++) pixel(i,j,color)
}
function plate(x,y,w,h,r,color) {
    for (let i=0; i<h; i++) {
        const margin = Math.max(0,r-Math.min(i,h-1-i))
        box(x+margin,y+i,w-2*margin,1,color)
    }
}
function disc(x,y,r,c) {
    for (let i=-r; i<=r; i++) {
        const k=Math.round(Math.sqrt((r+.14)**2-i*i))
        box(x-k,y+i,k*2+1,1,c)
    }
}
function line(x,y,X,Y,c) {
    const n=Math.max(1,Math.abs(x-X),Math.abs(y-Y))
    for (let i=0; i<=n; i++)
        pixel(Math.round(x+(X-x)*i/n),Math.round(y+(Y-y)*i/n),c)
}
function diamond(x,y,r,c) {
    plate(x-r,y-r,r*2+1,r*2+1,r,c)
}
function bands(x,w) {
    for (const y of [31,43,164,176]) {
        plate(x,y,w,8,2,ink)
        plate(x+1,y+1,w-2,5,1,edge)
        box(x+2,y+1,w-4,1,gold)
        box(x+3,y+2,5,3,bronze)
        box(x+3,y+2,3,1,gleam)
        box(x+w-4,y+2,2,3,umber)
        box(x+2,y+5,w-4,1,shade)
    }
}
// Thin profile of the same leather case, with folded caps at either end.
function spine() {
    plate(1,1,16,218,3,ink)
    plate(2,2,14,215,2,shade)
    for(const [x,w,c] of [[3,2,edge],[5,1,bronze],[6,2,0x863826],[8,5,hide],[13,1,edge]]) {
        box(x,6,w,205,c)
    }
    for(let y=15;y<201;y+=5)
        if(Math.abs(y-106)>10) box(8,y,1,3,bronze)
    for(const [r,c] of [[6,shade],[5,gold],[3,hide],[1,brass]]) diamond(8,106,r,c)
    for(const s of [1,-1]) {
        const y=s===1?3:214
        for(let i=0;i<4;i++)
            box(5-i,y+s*i,8+2*i,1,[gleam,gold,bronze,umber][i])
        line(3,y+4*s,3,y+8*s,gold)
        line(14,y+4*s,14,y+8*s,brass)
        box(5,y+2*s,4,1,brass)
    }
    bands(0,18)
}
function binding(cover) {
    // Page edges between two thick leather boards.
    plate(9,1,218,218,6,ink)
    plate(11,4,214,213,5,0x38151a)
    plate(14,5,210,210,4,0x94603e)
    plate(14,4,210,209,5,0xe8b875)
    box(24,214,190,1,0xb17d47)
    plate(9,1,218,212,6,ink)
    plate(11,3,214,208,5,0x4b1b1a)
    plate(11,3,213,206,5,0x9f4925)
    plate(12,5,211,204,4,edge)
    plate(13,6,209,202,4,hide)
    box(32,4,94,1,0xbf6433)
    box(141,4,20,1,0xbf6433)
    box(12,9,1,192,0x9c492a)
    box(19,7,1,198,shade)
    box(20,7,1,198,0x9b4928)

    // Broken top grain, leather stitches and embossed registration marks.
    let seed=14703
    const rand=n=>Math.floor(((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296)*n)
    for(let i=0; i<1600; i++)
        box(23+rand(193),9+rand(196),1+rand(3),1,rand(2)?0x5b291f:0x481e1a)
    for(let x=25; x<213; x+=5) {
        box(x,7,3,1,0xb76637)
        box(x,205,3,1,0x9b5531)
    }
    for(let y=22; y<192; y+=5){
        box(15,y,1,3,0xc7773d)
        box(219,y,1,3,0xb9693a)
    }
    bands(8,13)
    // Die-cut inset with an aged brass lip.
    plate(22,10,195,193,5,shade)
    plate(23,11,193,191,5,bronze)
    plate(23,11,193,189,5,brass)
    plate(24,12,191,188,5,ink)
    plate(25,13,189,186,5,cover?0x351117:0x061d1e)
    plate(26,14,187,184,5,cover?0x54231d:0x083032)
    if (cover) {
        for(let i=0; i<2800; i++)
            box(30+rand(177),18+rand(176),1+rand(3),1,rand(2)?0x59261c:0x4b1f1a)
    }

    // Cast corner protectors, folded edges and single recessed brass rivets.
    for (const sx of [1,-1]) for (const sy of [1,-1]) {
        const p=(x,y,c)=>pixel(sx===1?x:235-x,sy===1?y:212-y,c)
        for(let y=0; y<19; y++) for(let x=0; x<19; x++) {
            if(x+y<4 || x+y>19 || (x>4 && y>4 && x+y>15)) continue
            const k=Math.min(x,y)
            const border=k===0 || x+y===4
            let c=border?umber:(k===1 || x+y===5?gleam:gold)
            if(x+y>12 || k===4) c=bronze
            if(x+y===15 || x+y===19) c=brass
            p(x+10,y+2,c)
        }
        const x=sx===1?16:219, y=sy===1?8:204
        diamond(x,y,3,umber)
        diamond(x,y,2,brass)
        pixel(x-1,y-1,gleam)
        pixel(x+1,y+1,bronze)
    }
}
function foil() {
    for (const s of [1,-1]) {
        const y=s===1?19:193
        for (const dx of [-1,1]) {
            const pt=(u,v,c)=>pixel(118+dx*u,y+s*v,c)
            for(let x=14; x<=74; x++) pt(x,0,x<35?gold:bronze)
            for(let x=39; x<=54; x++) pt(x,0,brass)
            for(let x=62; x<=69; x++) pt(x,-2,bronze)
            for(let i=0; i<7; i++){
                pt(5+i,-3+Math.floor(i/2),brass)
                pt(5+i,3-Math.floor(i/2),gold)
                pt(70+i,-2,bronze)
                pt(76+i,-2+Math.floor(i*.8),gold)
                pt(81+i,3,bronze)
                pt(88,3+Math.floor(i/4),gold)
            }
            for(let i=6; i<28; i++) pt(91,i,bronze)
            diamond(118+dx*83,y+s*3,2,brass)
            diamond(118+dx*12,y,2,brass)
            diamond(118+dx*6,y,1,gold)
        }
        diamond(118,y,5,gold)
        diamond(118,y,3,shade)
        diamond(118,y,2,brass)
        pixel(118,y-1,gleam)
    }
    for (const x of [30,206]) {
        box(x,52,1,115,bronze)
        for (const y of [63,106,149]){
            diamond(x,y,2,brass)
            pixel(x,y,umber)
        }
    }
}
function seal() {
    const ox=118, oy=106
    for (const [r,c] of [[63,shade],[62,bronze],[61,gold],[60,shade],[57,bronze],[56,0x53201b],[49,shade],[48,brass],[46,ink],[45,0x063234]])
        disc(ox,oy,r,c)
    for(let i=0;i<32;i++) {
        const a=Math.PI*i/16
        diamond(ox+Math.round(Math.sin(a)*53),oy+Math.round(Math.cos(a)*53),i%4?1:3,i%4?bronze:brass)
    }
    for(const x of [42,194]){
        diamond(x,oy,5,gold)
        diamond(x,oy,3,shade)
        diamond(x,oy,1,gleam)
        box(x,oy-17,1,10,bronze)
        box(x,oy+8,1,10,bronze)
    }
    // Opposing tapered cues, butts wrapped with gold wire.
    for(const dx of [1,-1]){
        for(let i=-55; i<=56; i++){
            const width=i>12?4:i>-16?3:2
            const base=i<-52?0x619db3:i<-50?0xffebbc:i<10?brass:i<15?bronze:i<48?edge:shade
            for(let k=-width-1; k<=width+1; k++){
                let c=Math.abs(k)>=width?ink:base
                if(k===1-width) c=i<10?gleam:0xc57636
                if(k===width-1) c=i<10?bronze:0x34111a
                if(Math.abs(k)<width && [18,19,23,44,48,53].includes(i)) c=gold
                pixel(ox+dx*(Math.round(.92*i)+Math.ceil(k/2)),oy+i-Math.floor(k/2),c)
            }
        }
    }
    function ball(x,y,r,dark,mid,light){
        disc(x,y,r+2,ink)
        disc(x,y,r+1,brass)
        disc(x,y,r,dark)
        disc(x-1,y-2,r-2,mid)
        disc(x-4,y-5,r-6,light)
        box(x-9,y-8,7,3,0xfff7d7)
        box(x-7,y-10,5,2,0xfff7d7)
        box(x-10,y-5,2,3,0xfff7d7)
        box(x+6,y+8,4,2,mid)
        box(x+10,y+5,2,3,mid)
    }
    ball(118,86,17,0x7d1b24,0xc43431,0xff6245)
    ball(99,119,17,0xa85817,0xe89524,0xffd952)
    ball(137,119,17,0x608584,0xc1ceac,0xf4e5bd)
}
function save(name,width=W) {
    const u32=n=>{ const b=Buffer.alloc(4); b.writeUInt32BE(n); return b }
    const chunk=(id,data)=>{
        const payload=Buffer.concat([Buffer.from(id),data])
        return Buffer.concat([u32(data.length),payload,u32(zlib.crc32(payload))])
    }
    const data=Buffer.concat(Array.from({length:H},(_,y)=>{
        const start=y*(W*4+1)
        return blank.subarray(start,start+width*4+1)
    }))
    fs.writeFileSync(path.join(output,name), Buffer.concat([
        Buffer.from('89504e470d0a1a0a','hex'),
        chunk('IHDR',Buffer.concat([u32(width),u32(H),Buffer.from([8,6,0,0,0])])),
        chunk('IDAT',zlib.deflateSync(data)),
        chunk('IEND',Buffer.alloc(0))
    ]))
}

for (const cover of [false,true]) {
    blank.fill(0)
    binding(cover)
    foil()
    if(cover) seal()
    else {
        box(57,52,123,1,0x936032)
        diamond(55,52,1,gold)
        diamond(181,52,1,gold)
        diamond(118,52,2,brass)
        pixel(118,52,bronze)
    }
    if (!cover) {
        // The reverse has its binding on the right. The live labels and icons
        // are separate UI children, so their reading direction never changes.
        for (let y=0;y<H;y++) for(let x=0;x<W/2;x++){
            const a=y*(W*4+1)+4*x+1, b=a+4*(W-1-2*x)
            const left=blank.readUInt32BE(a)
            blank.writeUInt32BE(blank.readUInt32BE(b),a)
            blank.writeUInt32BE(left,b)
        }
        for (const [left,top,right,bottom] of [[28,25,208,49],[33,55,203,188]])
            for (let y=top; y<bottom; y++)
                for (let x=left; x<right; x++)
                    if (blank.readUInt32BE(y*(4*W+1)+4*x+1)!==0x083032ff)
                        throw new Error('Ornament overlaps menu content at '+x+','+y)
    }
    save(cover?'OrderCover.png':'OrderCard.png')
}
blank.fill(0)
spine()
save('OrderSpine.png',18)
