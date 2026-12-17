// Adapt the prepare rigs to JsonUtility. Keep the Spine keys, hierarchy, draw order
// and atlas. No rendered animation frames or full-canvas sprite sheets are exported.
const fs = require('node:fs')
const path = require('node:path')
const {createHash} = require('node:crypto')
const assert = require('node:assert/strict')
const {root} = require('./rig.cjs')
const dest = 'UnityPort/Assets/Resources/GameArt/DrinkPreparation'
const guid = file => createHash('md5').update(file).digest('hex')
function meta(file, data) {
    if (!fs.existsSync(file+'.meta'))
        fs.writeFileSync(file+'.meta', 'fileFormatVersion: 2\nguid: '+guid(file)+'\n'+data)
}
fs.mkdirSync(dest,{recursive:true})
meta(dest,'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
const texture = fs.readFileSync(path.join(dest,'../Menu/CounterPoses.png.meta'),'utf8')
    .split(/\r?\n/).slice(2).join('\n').replace('maxTextureSize: 2048','maxTextureSize: 4096')

for (const name of ['Cocktail','Beer','Whisky','Vodka','Gin']) {
    const src = path.join(root,'spine',name,name)
    const rig = JSON.parse(fs.readFileSync(src+'.json'))
    const clip = rig.animations.prepare
    const atlas = fs.readFileSync(src+'.atlas','utf8')
    const [,width,height] = atlas.match(/size: (\d+),(\d+)/).map(Number)
    assert(width<=4096 && height<=4096 && atlas.match(/\.png/g).length===1)
    const uv = new Map()
    for (const [,id,values] of atlas.matchAll(/^(\w+)\r?\n +bounds: ([0-9,]+)/gm)) {
        const [x,y,w,h] = values.split(',').map(Number)
        uv.set(id,{u:x/width,v:1-(y+h)/height,du:w/width,dv:h/height})
    }
    const index = name => rig.bones.findIndex(b=>b.name===name)
    const bones = rig.bones.map(({name,parent,x=0,y=0},i)=>{
        const track = clip.bones[name]
        assert(!i || (index(parent)>=0 && index(parent)<i))
        const keys = track ? track.rotate.map(({time,value,curve},k)=>{
            const move = track.translate[k]
            assert(move.time===time && !curve && !move.curve)
            return {time,x:move.x,y:move.y,angle:value}
        }) : []
        return {parent:index(parent),x,y,keys}
    })
    const slots = rig.slots.map(({name,bone,attachment})=>{
        const timeline = clip.slots[name]?.attachment || [{time:0,name:attachment}]
        const keys = timeline.map(({time,name:id})=>{
            if (!id) return {time}
            const a = rig.skins[0].attachments[name][id]
            assert(uv.has(id) && !a.rotation && !a.type)
            return {time,x:a.x,y:a.y,w:a.width*a.scaleX,h:a.height*a.scaleY,...uv.get(id)}
        })
        return {name,bone:index(bone),keys}
    })
    assert(slots.some(s=>s.name==='blink'))
    const {width:w,height:h} = rig.skeleton
    const exported = {width:w,height:h,bones,slots,events:clip.events}
    const file = dest+'/'+name
    fs.writeFileSync(file+'.json',JSON.stringify(exported)+'\n')
    meta(file+'.json','TextScriptImporter:\n  externalObjects: {}\n')
    fs.copyFileSync(src+'.png',file+'.png')
    meta(file+'.png',texture)
    console.log(name,width,height,bones.length,'bones',slots.length,'slots')
}
