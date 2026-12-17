const {W, H, N, blank, crop, draw} = require('./rig.cjs')

// Local portrait origin, first fully closed tick at 24 Hz and eyelid colour.
// Eyes are traced at 2x. Each contour runs around the lashes below the brow.
// The stroke runs from the outer corner to the tear duct, with a curved lid.
const portraits = {
    Cocktail: [756, 250, 15, 0xffb293ff, [
        [[160,172, 188,148, 213,154, 226,152, 227,131, 246,145, 310,155, 370,179, 405,229,
          377,272, 336,284, 274,282, 222,257, 186,225], [148,177, 391,243, 13]],
        [[548,222, 585,171, 650,128, 704,112, 721,101, 721,124, 739,113, 755,130, 772,136,
          697,229, 646,263, 584,270], [779,136, 560,247, 16]]
    ]],
    Beer: [795, 245, 35, 0xffb293ff, [
        [[52,64, 67,49, 63,27, 95,44, 106,22, 169,72, 234,158, 222,229, 192,251, 145,239,
          93,192, 74,122], [32,54, 226,216, 13]],
        [[368,222, 407,177, 481,151, 518,149, 578,128, 580,159, 628,163, 614,180, 650,196,
          654,215, 607,268, 538,319, 461,322, 394,295], [672,207, 379,259, 25]]
    ]],
    Whisky: [840, 200, 22, 0xfda283ff, [
        [[52,164, 67,168, 64,143, 95,157, 94,143, 137,167, 273,233, 296,284, 258,316, 184,315,
          129,297, 77,243], [22,163, 286,293, 11]],
        [[466,310, 495,267, 576,258, 642,249, 697,232, 690,249, 727,237, 721,258, 746,266,
          655,345, 595,371, 510,364, 480,352], [753,270, 480,336, 15]]
    ]],
    Vodka: [515, 218, 48, 0xffaf90ff, [
        // Preserve the original wink on the viewer's left.
        [[710,346, 751,300, 822,270, 864,263, 901,250, 892,273, 914,268, 920,309,
          858,371, 806,407, 734,396, 717,377], [937,306, 722,377, 23]]
    ]],
    Gin: [800, 200, 62, 0xffb495ff, [
        [[65,53, 73,36, 94,47, 111,35, 139,64, 214,120, 248,182, 226,214, 180,208,
          116,179, 81,130], [44,50, 242,191, 12]],
        [[370,247, 397,213, 451,213, 543,221, 587,211, 573,232, 615,232, 600,248,
          604,268, 516,315, 455,309, 391,287], [632,263, 385,269, 24]]
    ]]
}

module.exports = function blink({name, src, add}) {
    const [ox, oy, tick, skin, eyes] = portraits[name]
    const half = blank(0,0,W,H), shut = blank(0,0,W,H)
    for (const [points, [outer, top, inner, bottom, lift]] of eyes) {
        const path = Array.from({length:points.length / 2}, (_,i) =>
            [ox + Math.round(points[2*i]/2), oy + Math.round(points[2*i+1]/2)])
        const mask = new Uint8Array(N)
        draw(mask,[path],1)
        for (const cel of [half,shut]) {
            // Use a stepped lash edge. The half lid masks only the upper iris.
            for (let x=Math.min(outer,inner)-8; x<=Math.max(outer,inner)+8; x+=2) {
                const t = Math.max(0, Math.min(1, (x-outer)/(inner-outer)))
                const bow = 4*t*(1-t)
                const mid = top + (bottom-top)*t + (cel===shut ? lift : -24)*bow
                const width = 2 + 13 * Math.pow(bow,.7) * (1.35-t*.75)
                const lash = Math.max(0,1-Math.abs(t-.17)*17, .7-Math.abs(t-.27)*18)
                const edge = Math.floor((mid-width)/4)*4
                for (let y=0; y<=415; y+=2) {
                    const p = (oy+y/2)*W + ox+(x>>1)
                    if (t>0 && t<1 && y>=edge && y<=mid+width+lash*15) {
                        cel.data.writeUInt32BE(0x06020cff,4*p)
                    } else if (mask[p] && (cel===shut || y<edge || t<.25 || t>.95)) {
                        // Leave the cheek gradients and the painted crease intact.
                        const [r,g,b] = src.subarray(4*p,4*p+3)
                        if (r>247 && g>146 && g<188 && b<157 && b>119) continue
                        cel.data.writeUInt32BE(skin,4*p)
                    }
                }
            }
        }
    }
    const easing = crop(half)
    add('blink','root',[[0,null],[(tick-1)/24,easing],[tick/24,crop(shut)],
                        [(tick+2)/24,easing],[(tick+3)/24,null]])
}
