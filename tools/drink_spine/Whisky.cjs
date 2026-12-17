// The decanter, the fingers over the glass and the wrist turn as one.
// The rolled sleeve follows the shoulder, keeping the tasting glass still.
module.exports = ({ bone, part, event }) => {
  const start = 0.5, stop = 2.55;
  bone('sleeve', [697, 373], [
    [0,0,0,1.4], [.12,-1,0,1.7], [.36,0,0,.55], [.60,1,0,-.38],
    [.90,0,0,0], [1.65,1,-1,.52], [2.28,0,0,.32], [2.54,1,0,-.48],
    [2.81,0,0,.56], [3.04,-1,0,1.57], [3.20,0,0,1.4]
  ]);
  bone('bottle', [202, 365], [
    [0,0,0,-14], [.12,0,0,-14.8], [.24,0,0,-13.35], [.38,0,0,-8.1],
    [start,0,0,-3.4], [.65,0,0,.48], [.77,0,0,1.12], [.94,0,0,0],
    [1.21,0,0,.4], [1.74,0,0,1.9], [2.15,0,0,2.8], [2.29,0,0,2.55],
    [2.44,0,0,.58], [stop,0,0,-3.7], [2.74,0,0,-12.4], [2.9,0,0,-15.1],
    [3.06,0,0,-14.3], [3.20,0,0,-14]
  ], 'sleeve');

  // Trace the inside of the cuff, then the bottom and neck of the bottle.
  // The exposed shirt below the lifted decanter needs the largest overlap.
  part('wrist_decanter', 'bottle', [[
    [158,235],[182,130],[299,57],[488,55],[570,151],[582,225],
    [589,234],[598,251],[606,281],[612,319],[639,331],[655,327],
    [675,336],[691,340],[704,353],[710,370],[710,395],[705,410],
    [694,430],[667,453],[654,456],[639,451],[619,449],[605,436],
    [571,428],[504,489],[469,494],[266,427],[243,439],[222,448],
    [186,448],[160,435],[145,421],[134,398],[126,374],[125,348],
    [131,316],[144,285],[155,267],[170,242]
  ]], { expand: 115 });
  part('rolled_sleeve', 'sleeve', [[
    [40,42],[690,42],[690,204],[724,222],[743,235],[765,230],[750,272],
    [747,300],[758,337],[743,385],[719,434],[687,451],[659,464],
    [640,492],[594,540],[559,564],[533,574],[520,566],[510,550],
    [502,574],[36,574]
  ]], { expand: 14 });
  event(start, 'pour_start');
  event(stop, 'pour_stop');
  return { start, stop, tip: [673,414], target: [723,625], source: 'bottle' };
};

// A single ice cube displaces amber liquid as the pour progresses.
module.exports.level = t=>[724,710-Math.max(0,Math.min(1,(t-.64)/2))*10]
module.exports.fill=({src,add,W})=>{
 const frames=[]
 for(let i=0;i<=30;i++){
 const t=i?.62+i*2.08/30:0,p=i/30
 const x=585,y=681,w=282,h=139,data=Buffer.alloc(w*h*4)
 for(let v=0;v<h;v++)for(let u=0;u<w;u++){
 const X=x+u,Y=y+v,k=(Y*W+X)*4,q=(X-727)/138
 if(Math.abs(q)>1-(Y-681)*.00052||Y>803+11*(1-q*q)||X>841&&Y>745)continue
 const wave=Math.sin(t*13+q*10)*2.4*Math.sin(Math.PI*p)
 const line=795-95*p+wave,depth=12*Math.sqrt(1-q*q),d=Y-line
 if(d < -depth-1)continue
 let r=src[k],g=src[k+1],b=src[k+2],a=211
 if(Math.abs(d)<depth){
 r=240+g*.11;g=98+g*.42;b=16+b*.48;a=158
 }
 if(Math.abs(Math.abs(d)-depth)<2){r=255;g=226;b=119;a=234}
 data.set([Math.min(255,r),Math.min(255,g),Math.min(255,b),a],(v*w+u)*4)
 }
 frames.push([t,{x,y,w,h,data}])
 }
 add('whisky_level','root',frames)
}

