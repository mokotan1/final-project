// Screen-space pivots and artwork paths refer to the original 1672 x 941 canvas.
module.exports = ({part, bone, event}) => {
  const start = 0.5, stop = 2.55;
  // Keep the brass faucet still. Rotate the black handle, fist and forearm
  // about the socket together so the grip never drifts during the pull.
  bone('tap', [390,296], [
    [0,0,0,-6.3], [.17,0,0,-6.3], [.26,0,0,-5.7], [.46,0,0,-.6],
    [.52,0,0,.6], [.63,0,0,0], [2.29,0,0,0], [2.36,0,0,-.7],
    [2.53,0,0,-5.9], [2.58,0,0,-6.7], [2.69,0,0,-6.3], [3.2,0,0,-6.3]
  ]);
  // Lower the elbow as the wrist turns upright so the foam clears the spout.
  const elbow = [1200,851], wrist = [855,824];
  const motion = [ // seconds, elbow angle, additional wrist angle
    [0,.3,5.6], [.14,.75,4.8], [.36,1,1.8], [.5,.45,.2], [.68,.35,0],
    [.96,.8,.5], [1.3,.55,.1], [1.58,.24,.45], [1.92,.45,1.2],
    [2.16,.12,2.5], [2.37,.36,3.4], [2.55,.55,4.2], [2.71,-.4,5.8],
    [2.92,-1.3,10.0], [3.04,-1.65,11.4], [3.2,-1.45,10.9]
  ];
  bone('forearm', elbow, motion.map(([t,a]) => [t,0,0,a]));
  bone('mug', wrist, motion.map(([t,,b]) => [t,0,0,b]), 'forearm');
  part('tankardGrip', 'mug', [[
    [290,541],[614,554],[651,566],[699,569],[731,596],[746,599],
    [767,608],[793,609],[806,614],
    [820,631],[845,669],[865,696],[887,723],[871,753],[865,785],[855,830],
    [830,831],[807,828],[778,816],[774,813],[767,864],[729,937],[697,941],
    [301,941]
  ]], {expand:10});
  part('servingArm', 'forearm', [[
    [762,584],[820,632],[854,676],[889,720],[931,737],[987,754],
    [1043,768],[1096,775],[1163,777],[1199,782],[1227,795],[1250,815],
    [1267,837],[1279,867],[1276,894],[1265,916],[1247,941],[1054,941],
    [996,900],[946,868],[899,850],[852,831],[793,828],[753,800]
  ]], {expand:17});
  part('tapArm', 'tap', [[
    [281,0],[571,0],[582,222],[582,240],[585,256],[608,277],[618,301],
    [623,329],[621,350],[612,375],[583,404],[557,418],[530,426],
    [497,422],[474,395],[455,346],[438,315],[430,273],
    [423,295],[398,284],[368,279],[344,278],[305,210]
  ]], {expand:27});

  // The ponytail follows the change of direction a beat after the lever.
  bone('ponytail', [1280,114], [
    [0,0,0,.3],[.28,0,0,0],[.6,0,0,-1.2],[.88,0,0,.65],
    [1.25,0,0,-.2],[1.7,0,0,.2],[2.31,0,0,0],[2.66,0,0,1.35],
    [2.94,0,0,-.65],[3.2,0,0,.25]
  ]);
  part('hairSwing', 'ponytail', [[
    [1256,0],[1282,23],[1288,39],[1305,55],[1316,107],[1310,151],
    [1283,180],[1285,221],[1271,267],[1275,305],[1246,339],[1273,349],
    [1261,361],[1230,364],[1218,414],[1262,423],[1297,438],[1328,467],
    [1345,509],[1353,572],[1356,620],[1396,675],[1614,675],[1614,0]
  ]], {expand:10});
  event(start, 'tap_open');
  event(stop, 'tap_close');
  return {start, stop, tip:[422,435], target:[448,571], mug:'mug'};
};

// Mug-space columns follow the flutes. v=0 is the rim, v=260 the thick base.
const C = Math.cos(.215), S = Math.sin(.215);
const toXY = (u,v) => [487+C*u+S*v,605-S*u+C*v];
const clamp = n => Math.max(0,Math.min(1,n));
const progress = t => clamp((t-.5)/2.05);
const rise = t => clamp((t-2.07)/.59);
function surface(t,u) {
  const p = progress(t);
  return 212-198*p + (.19-.08*p)*u;
}
function aboveHead(x,y) {
  if (x<512) return y<480;
  if (x<550) return y<481+(x-512)*.2;
  if (x<579) return y<488+(x-550)*.85;
  return y<514;
}
module.exports.level = t => {
  // Match the stepped attachment timing so splash rings sit on the foam.
  const hold = Math.floor(clamp((t-.5)/2.16)*29)*2.16/29+.5;
  const u = -49, h = rise(hold);
  return toXY(u, (surface(hold,u)-6)*(1-h)-87*h);
};
// Leave the base, handle and outside reflections in the original attachment.
// The beer stream itself belongs to the faucet and is masked independently.
function inside(x,y,u,v) {
  if (v>240 || aboveHead(x,y)) return false;
  if (v<0) return x>=316 && x<=622;
  if (v<84 && u<0) return u>=-169;
  return u>=-118 && u<=115;
}
module.exports.hideFoam = (x,y) => inside(x,y,(x-487)*C-(y-605)*S,(y-605)*C+(x-487)*S);

module.exports.fill = ({add,src,W}) => {
  const x0=315, y0=480, w=345, h=390;
  const pixel = (x,y) => 4*(Math.round(y)*W+Math.round(x));
  const read = (u,v) => pixel(...toXY(u,v));
  // Remove only the stream tip. Sample adjacent head where it covers the foam.
  function head(u,v) {
    let [x,y]=toXY(u,v);
    if (aboveHead(x,y)) return -1;
    if (y<531 && x>409 && x<461) {
      if (y<511-(x-410)*.22+3*Math.sin((x-410)*.14)) return -1;
      x+=39;
      y+=16;
    }
    return pixel(x,y);
  }
  const patches=[];
  for (let y=y0;y<y0+h;y++) for (let x=x0;x<x0+w;x++) {
    const u=(x-487)*C-(y-605)*S, v=(y-605)*C+(x-487)*S;
    if (!inside(x,y,u,v)) continue;
    const dst=4*((y-y0)*w+x-x0), original=pixel(x,y);
    const side = u < -118 || u > 115;
    let dry = 0, wet = original;
    if (v>=-13 && u>=-143 && u<=136) {
      // Continue the glass behind the missing head using the same glass ribs.
      const k = v<86 ? read(u+Math.min(0,(v-86)*.045),86+(86-v)*.37) : original;
      if (side) dry = src.readUInt32BE(k);
      else {
        const shine=clamp((src[k+2]-58)/150);
        dry=Buffer.from([34+211*shine,83+172*shine,105+150*shine,114+141*shine]).readUInt32BE();
        if (v<84) wet=k;
      }
      const rim=Math.sqrt(Math.max(0,1-(u/136)**2))*12;
      if (v < -rim-2) dry=0;
      else if (Math.abs(Math.abs(v)-rim)<2.6 && Math.abs(u)<136)
        dry=v<0?0x93c9ddd0:0xe4fcffff;
    }
    patches.push({u,v,dst,dry,wet,side,original});
  }
  const frames=[];
  for (let i=0;i<=29;i++) {
    const t=i===0?0:.5+i*(2.66-.5)/29, cap=rise(t), p=progress(t);
    const data=Buffer.alloc(4*w*h);
    for (const {u,v,dst,dry,wet,side,original} of patches) {
      const top = surface(t,u);
      let color=dry;
      if (!side && v>=top-1 && src[wet+3]) color=src.readUInt32BE(wet);
      // Translate the head up the inner wall, then let the hand-painted
      // overhang and drip unfurl outside the rim as the tap closes.
      const scale = .19+.12*p+.69*cap;
      const a = u/(.79+.21*cap), b = (v-(top+10)*(1-cap))/scale;
      if (i===29) {
        const k = v<0 ? head(u,v) : original;
        color=k<0?0:src.readUInt32BE(k);
      } else if (a>=-170 && a<145 && b>=-125 && b<83 &&
                 (!side || cap>0) && (b<15 || a<-90)) {
        const k=head(a,b);
        if (k>=0 && src[k+3] && (b<0 || src[k]>175)) color=src.readUInt32BE(k);
      }
      data.writeUInt32BE(color,dst);
    }
    frames.push([t,{x:x0,y:y0,w,h,data}]);
  }
  add('lager', 'mug', frames);
};
