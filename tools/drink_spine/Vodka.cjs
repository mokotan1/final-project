module.exports = ({part, bone, event}) => {
  // Time, elbow translation, forearm angle and absolute bottle angle.
  // Lift the elbow as the wrist rolls to keep the cropped knuckles above frame.
  const poses = [
    [0,     1, -5,  1.0, -3.65],
    [0.16,  2, -5,  1.2, -4.1],
    [0.27,  2, -5,  1.1, -3.85],
    [0.44,  1, -6,  0.5, -1.8],
    [0.60,  0, -8, -0.4,  0.9],
    [0.78, -2,-11, -1.2,  2.75],
    [0.94, -2,-11, -1.3,  2.85],
    [1.18, -1, -9, -0.7,  1.85],
    [1.51,  1, -7, -0.2,  0.95],
    [1.78,  1, -7, -0.4,  1.2],
    [2.08, -1, -9, -0.9,  2.05],
    [2.28, -2,-11, -1.3,  2.85],
    [2.39, -2,-10, -1.2,  2.45],
    [2.55,  0, -7, -0.4, -0.55],
    [2.71,  2, -5,  0.8, -3.7],
    [2.82,  2, -4,  1.2, -4.25],
    [3.02,  1, -5,  1.0, -3.5],
    [3.20,  1, -5,  1.0, -3.65],
  ];
  bone('pouringArm', [192,372], poses.map(([t,x,y,a]) => [t,x,y,a]));
  bone('bottle', [310,176], poses.map(([t,,,a,b]) => [t,0,0,b-a]), 'pouringArm');

  // Keep the thumb, fingers and speed pourer rigid with the bottle. The
  // lower contour runs just beyond the ink so the underfill picks up gold.
  part('bottleGrip', 'bottle', [[
    [223,128],[277,-3],[582,-3],[582,30],[591,39],[598,44],[612,45],
    [623,52],[632,54],[646,60],[661,67],[670,74],[675,85],[675,107],
    [703,118],[724,125],[736,131],[743,141],[755,163],[779,173],
    [808,181],[834,191],[837,200],[846,204],[846,215],[872,224],
    [902,237],[922,246],[940,257],[949,265],[940,268],[935,281],
    [935,283],[919,277],[901,271],[877,265],[853,260],[831,257],
    [821,268],[805,268],[781,267],[757,255],[730,248],[719,248],
    [694,260],[673,269],[656,269],[631,264],[599,259],[595,266],
    [591,266],[588,255],[568,250],[542,244],[519,239],[505,232],
    [493,233],[483,245],[447,245],[421,239],
    [395,218],[387,209],[359,194],[331,184],[302,175],[267,161],
  ]], {expand:54,expandLeft:9,splitX:510});
  part('forearm', 'pouringArm', [[
    [109,275],[241,138],[386,199],[318,328],[300,337],[291,360],
    [276,388],[255,414],[237,430],[222,441],[199,453],[180,459],
    [160,448],[142,433],[132,421],[118,401],[109,381],[109,355],
    [119,335],[133,306],[139,295],
  ]], {expand:15});
  event(2.82, 'wristSettle');
  return {start:0.5, stop:2.55, tip:[940,274], target:[1068,608], source:'bottle'};
};

const clamp = n => Math.max(0, Math.min(1, n));
module.exports.level = t => {
  // Delay the rise until the stream lands. Reduce the rate as the glass widens.
  const u = clamp((t - 0.68) / 1.97);
  const volume = u * (1.12 - 0.12 * u);
  return [1045 + 21 * volume, 804 - 198 * volume];
};

module.exports.fill = ({add, src, W}) => {
  const frames = [], x = 982, y = 503, w = 142, h = 342;
  const pixel = (i,j) => {
    const k = 4 * (W * j + i);
    return [src[k],src[k+1],src[k+2]];
  };
  const mix = (a,b,u) => a.map((n,i) => Math.round(n + (b[i]-n) * u));
  // The right edge of the visible interior passes behind four fingers.
  const fingers = [[637,1120],[645,1096],[653,1091],[666,1091],[677,1098],
    [684,1112],[699,1112],[712,1090],[722,1069],[732,1064],[745,1064],
    [753,1069],[760,1077],[770,1067],[777,1064],[796,1064],[807,1076],
    [810,1092],[819,1086],[833,1086],[845,1096]];
  const edge = j => {
    const k = fingers.findIndex(([v]) => v > j);
    if (k <= 0) return 1120;
    const [a,b] = fingers[k-1], [c,d] = fingers[k];
    return b + (j-a)*(d-b)/(c-a);
  };
  // Mask the painted stream crossing the rim with the adjacent clean rim.
  const glass = [];
  for (let j=y; j<y+h; j++) {
    const left = 984 + (j-554)*0.057, right = 1120 - (j-554)*0.024;
    for (let i=x; i<x+w; i++) {
      if (j<539) {
        const center = 1060 + (j-503)*0.16;
        if (Math.abs(i-center)>10) continue;
        glass.push([i,j,pixel(i-22,j)]);
        continue;
      }
      if (i<left || i>right || i>=edge(j)) continue;
      let original = pixel(i,j);
      if (j>=637 && original[2] < 54) continue;
      const u = (i-left)/(right-left);
      // Continue the long specular bands from the empty top of the glass.
      const stripe = pixel(Math.round(984 + u * 136),553);
      const reflection = u<0.22 || (u>0.83 && stripe[2]>130);
      const base = mix([9,25,64],[52,92,154],clamp((j-570)/260+0.13*Math.sin(19*u)));
      const clear = reflection ? stripe : base;
      if (j<564 && i>1056 && i<1078) original = pixel(1040,j);
      const glassTop = clamp((558-j)/18);
      const retain = j<580 ? glassTop : clamp((j-728)/22);
      const air = mix(clear,original,retain * (j<580 ? 1 : 0.67));
      const wet = mix(mix(clear,[68,138,229],0.34),original,retain);
      glass.push([i,j,air,wet,u]);
    }
  }
  for (const t of [0,...Array.from({length:31},(_,k)=>+(0.68+k*0.08).toFixed(2))]) {
    const [hit,level] = module.exports.level(t), data = Buffer.alloc(w*h*4);
    const energy = clamp((t-0.65)*9)*clamp((3-t)*3);
    // An upper ice cube floats free as the surface clears the lower cube.
    const lift = Math.min(710, level+5) + 2*energy*Math.sin(t*12);
    const iceX = 1046 + 3*energy*Math.cos(t*11);
    const bubbles = Array.from({length:12},(_,m)=>[
      hit + Math.sin(m*13.3+t*4)*26, (m*29+400-t*(67+3*m))%89, 1+m%4
    ]);
    for (let [i,j,c,wet,u] of glass) {
      if (wet) {
        const wave = energy*(2*Math.sin(i*0.14+t*13)+1.4*Math.sin(i*0.23-t*19));
        const d = j-level-wave, depth = Math.sqrt(4*u*(1-u))*8;
        if (d>0) c = wet;
        const dx = i-iceX, dy = j-lift;
        // The smaller, deeper cube is revealed when the first one lifts.
        const ex = i-1057, ey = j-701;
        if (Math.abs(ex)/38+Math.abs(ey)/35 < 1)
          c = pixel(Math.round(1048-ex*1.2),Math.round(686+ey*1.2));
        if (Math.abs(dx)/47+Math.abs(dy)/44 < 1)
          c = pixel(Math.round(1048+dx),Math.round(686+dy));
        if (Math.abs(d)<depth) c=mix(c,[143,205,255],0.58+0.2*Math.cos(d*0.5));
        if (Math.abs(d-depth)<2 || Math.abs(d+depth)<1)
          c=mix(c,[233,253,255],0.95);
        // Entrained air rises along both sides of the impact point.
        if (d>3 && d<90) for (const [bx,by,radius] of bubbles) {
          const r = Math.hypot(i-bx,d-by);
          if (Math.abs(r-radius)<1) c=mix(c,[233,250,255],0.3+energy*0.58);
        }
      }
      data.set([...c,255],4*((j-y)*w+i-x));
    }
    frames.push([t,{x,y,w,h,data}]);
  }
  add('vodka_level','root',frames);
};
