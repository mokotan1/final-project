// node tools/cutscene_samples/pack_counter_poses.cjs from the repository root.
// The inked key poses stay in stage space until this last packing step.
const { execFileSync } = require("node:child_process")
const base = "docs/devlog/2026-12-16-bar-order/poses"
const dest = "UnityPort/Assets/Resources/GameArt/Menu/CounterPoses.png"
const atlas = Buffer.alloc(960 * 480 * 4)
const sources = [["tap","back"], ["offer","back"], ["offer","front"]]
for (const [row,[action,pass]] of sources.entries()) {
    for (let i = 0; i < 5; i++) {
        const name = base + "/" + action + "/0" + i + "-" + pass + ".png"
        const pixels = execFileSync("ffmpeg", ["-v","error","-i",name,
            "-frames:v","1","-pix_fmt","rgba","-f","rawvideo","-"], {maxBuffer: 4000000})
        if (pixels.length !== 640 * 360 * 4) throw Error(name + " expected 640x360")
        for (let y = 0; y < 360; y++) {
            for (let x = 0; x < 640; x++) {
                const p = (y * 640 + x) * 4
                if (!pixels[p + 3]) continue
                if (x < 100 || x >= 292 || y < 132 || y >= 292)
                    throw Error(name + " outside the pose bounds at " + [x,y])
                const offset = ((160 * row + y - 132) * 960 + 192 * i + x - 100) * 4
                atlas.writeUInt32BE(pixels.readUInt32BE(p), offset)
            }
        }
    }
}
execFileSync("ffmpeg", ["-v","error","-y","-f","rawvideo","-pix_fmt","rgba",
    "-s","960x480","-i","-","-frames:v","1",dest], {input:atlas})
