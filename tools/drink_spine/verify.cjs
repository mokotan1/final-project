const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')
const {W, H, N, root, load} = require('./rig.cjs')
const scripts = path.join(require('node:os').homedir(),'.codex/skills/spine-rig-from-parts/scripts')
const {runtime} = require(path.join(scripts,'runtime43.cjs'))
const core = process.env.SPINE43_CORE || path.join(scripts,'vendor/spine-core-4.3.14/spine-core.js')
const report = {}
// The exported two-layer PSDs have empty resource sections and raw channel data.
function checkLayers(raw, bg, fg) {
    assert.equal(raw.toString('ascii',0,4),'8BPS')
    assert.equal(raw.readUInt16BE(42),2,'PSD layer count')
    let pos = 44
    const planes = []
    for (const [rgba, count] of [[bg,3],[fg,4]]) {
        pos += 16
        assert.equal(raw.readUInt16BE(pos),count)
        pos += 2
        for (let channel=0; channel<count; channel++,pos+=6) {
            assert.equal(raw.readInt16BE(pos),channel===3 ? -1 : channel)
            assert.equal(raw.readUInt32BE(pos+2),N+2)
            planes.push([rgba,channel])
        }
        pos += 12
        pos += 4+raw.readUInt32BE(pos)
    }
    for (const [rgba, channel] of planes) {
        assert.equal(raw.readUInt16BE(pos),0,'raw compression')
        pos += 2
        for (let i=0; i<N; i++) {
            if (raw[pos+i]!==rgba[4*i+channel]) assert.fail('PSD channel mismatch at pixel '+i)
        }
        pos += N
    }
    assert.equal(pos,42+raw.readUInt32BE(38))
}
for (const name of ['Cocktail','Beer','Whisky','Vodka','Gin']) {
    const folder = 'layers/'+name+'/'
    const source = load(name+'.png').data
    const {data:fg} = load(folder+'Character.png')
    const {data:bg} = load(folder+'Background.png')
    const {data:psd} = load(folder+name+'.psd')
    const raw = fs.readFileSync(root+'/'+folder+name+'.psd')
    checkLayers(raw,bg,fg)
    let opaque = 0
    for (let i=0; i<4*N; i+=4) {
        const active = fg[i+3]===255
        if (active) {
            opaque++
            assert.equal(source.readUInt32LE(i), fg.readUInt32LE(i),'character color')
        } else assert.equal(fg[i+3],0)
        assert.equal(psd.readUInt32LE(i), (active?fg:bg).readUInt32LE(i),'PSD flattened pixels')
    }

    const dir = root+'/spine/'+name
    const file = dir+'/'+name+'.json'
    const rawRig = JSON.parse(fs.readFileSync(file))
    const {load:read,player} = runtime(core,file)
    const play = player(read(),'prepare')
    const used = new Set()
    const stream = []
    const blink = []
    const timeline = rawRig.animations.prepare.events
    const start = timeline.find(e=>e.name==='pour_start').time
    const stop = timeline.find(e=>e.name==='pour_stop').time
    for (let tick=0; tick<=192; tick++) {
        const t = tick/60
        const {surfaces} = play.pose(t)
        assert.equal(surfaces[0].id[0], 'background')
        assert(surfaces.length>=3)
        for (const s of surfaces) {
            used.add(s.id[1]+'.png')
            assert(s.v.every(Number.isFinite))
            if(s.id[0]==='stream')stream.push(t)
            if(s.id[0]==='blink')blink.push([t,s.id[1]])
        }
    }
    assert(Math.abs(play.duration-3.2)<1e-5)
    assert(Math.abs(stream[0]-start)<.05 && stream.at(-1)>=stop-.02 && stream.at(-1)<3.2)
    assert.equal(stream.length, Math.round((stream.at(-1)-stream[0])*60)+1)
    assert(blink.length >= 9 && blink.length <= 11)
    assert.deepEqual(blink.filter(([,id],i)=>!i||blink[i-1][1]!==id).map(([,id])=>id),
        ['blink_00','blink_01','blink_00'])
    assert.deepEqual(new Set(fs.readdirSync(dir+'/images')),used)
    report[name]={width:W,height:H,psdLayers:2,foregroundPixels:opaque,portraitRgbDiff:0,
        layerChannelDiff:0,compositeDiff:0,samples:193,bones:rawRig.bones.length,regions:used.size,
        blinkStart:blink[0][0],blinkEnd:blink.at(-1)[0],
        firstStream:stream[0],lastStream:stream.at(-1),events:timeline}
    console.log(name, opaque, 'exact source pixels,', used.size, 'attachments, 193 frames checked')
}
fs.mkdirSync('output/drink-preview',{recursive:true})
fs.writeFileSync('output/drink-preview/verification.json',JSON.stringify(report,null,2)+'\n')

