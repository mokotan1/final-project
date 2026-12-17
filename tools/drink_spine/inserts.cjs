const {W,H,load,blank,cut,crop,clamp}=require('./rig.cjs')

// The two recipes with a second action use a detail shot of the pour.
module.exports=function detail({name,bone,part,parts,actor,src,data,add,event,flow,world}){
 const clean=load('inserts/Clean'+name+'.png').data
 const gin=name==='Gin',change=gin?1.97:1.20
 const show=s=>gin?[[change,s]]:[[0,s],[change,null]]
 const close=s=>gin?[[0,s],[change,null]]:[[change,s]]
 if(!gin){
 const beats=[[0,0,0,0]]
 for(let i=0;i<9;i++){
 const side=i%2===0?1:-1
 beats.push([.08+i*.12,side*10,-side*9-2,side*4.6])
 if(side===1)event(.08+i*.12,'shake')
 }
 beats.push([1.14,-9,0,-1],[1.2,0,0,0])
 bone('shake',[704,818],beats)
 // Both hands grip the same rigid shaker. The near elbow follows the stroke.
 part('shakerGrip','shake',[[[148,48],[669,48],[674,285],[714,288],[721,401],[636,417],[606,439],[562,426],[544,458],[540,555],[577,609],[632,656],[709,707],[757,731],[750,774],[722,841],[687,879],[661,897],[460,756],[357,673],[320,591],[169,569]]],{expand:74})
 // Sleeve underpainting covers the newly visible wedge behind the shaker.
 for(let y=414;y<722;y++)for(let x=440;x<687;x++){
 const i=4*(W*y+x)
 if((x>=535||y>451)&&(y<627||x>548)&&clean[i+3]&&clean[i]>70)data.writeUInt32LE(clean.readUInt32LE(i),i)
 }
 bone('tail',[1191,181],beats.map(([t,x,y,a])=>[t+.057,0,0,-a*.57]))
 part('pony','tail',[[[1157,0],[1207,94],[1214,178],[1194,332],[1214,437],[1235,529],[1219,625],[1590,624],[1590,0]]],{expand:12})
 }else{
 const spin=[]
 for(let i=0;i<=36;i++){
 const a=i*Math.PI/9,amp=Math.min(1,(36-i)/5)
 spin.push([change+i/30,amp*3*Math.cos(a),amp*1.8*Math.sin(2*a),amp*Math.sin(a)*2.75])
 }
 bone('stir',[263,539],spin)
 bone('spoon',[605,359],spin.map(([t],i)=>[t,0,0,Math.sin(i*Math.PI/9-1.3)*6.5*Math.min(1,(36-i)/5)]),'stir')
 event(change,'stir')
 part('barSpoon','spoon',[[[594,357],[614,357],[677,662],[661,662]]],{expand:14})
 part('stirringHand','stir',[[[174,404],[326,224],[451,168],[556,142],[611,141],[601,218],[620,217],[659,256],[632,299],[643,313],[617,320],[619,360],[600,373],[576,353],[536,359],[527,353],[483,367],[420,379],[384,436],[350,541],[310,582],[272,596],[231,580],[208,537],[206,475]]],{expand:22})
 // Continue the sleeve's folds under the hand, then restore the unobstructed bowl.
 for(let y=218;y<736;y++)for(let x=415;x<777;x++){
 const i=4*(W*y+x)
 if(y>=378){
 if(src[i+3])data.writeUInt32LE(clean.readUInt32LE(i),i)
 continue
 }
 const edge= x<485?371-.22*(x-425):x<625?356-.06*(x-485):x<680?348-.7*(x-625):305
 if(x>694&&y<264)continue
 if(y<edge&&x<741)data.writeUInt32LE(0,i)
 else if(x<741&&y<edge+4)data.writeUInt32BE(0x130a1aff,i)
 else if(x<742)data.writeUInt32LE(clean.readUInt32LE(4*(W*Math.max(y,Math.round(edge+7))+x)),i)
 }
 // The moving hand uncovers a strip of folded sleeve inside the cuff.
 for(let y=379;y<593;y++)for(let x=201;x<451;x++){
 const i=4*(W*y+x)
 if(src[i]>167&&src[i+2]<187&&data[i+3]&&src[i+1]<213){
 data.writeUInt32BE(y>485?0xc8bbdcff:0xe6d8ecff,i)
 }
 }
 }
 add('portrait','root',show(crop(actor)))
 for(let [id,b,img] of parts)add(id,b,show(img))

 const start=gin?.32:1.48,stop=gin?1.56:2.8
 const tip=gin?[561,275]:[530,310],pivot=[1084,149]
 bone('pourWrist',pivot,[[start-.27,62,0,7],[start-.16,44,-2,6],[start,0,-5,-3],
 [start+.21,-15,-11,-9],[start+.46,-12,-10,-8],[stop-.27,-20,-12,-11],[stop-.12,-8,-6,-8],
 [stop,0,0,-2],[stop+.17,38,-4,6],[stop+.32,79,0,8]])
 const palm=gin?load('inserts/Gin.png',2172,724):load('inserts/Cocktail.png',1942,809)
 palm.scale=gin?.60:.635
 palm.x=tip[0]-(gin?36:94)*palm.scale
 palm.y=tip[1]-(gin?597:548)*palm.scale
 // Reuse the original glass at a macro angle. Remove the spoon for the pour.
 const scale=gin?1.12:1.61
 const mx=x=>(x-(gin?644:213))*scale+(gin?522:485)
 const my=y=>(y-(gin?503:654))*scale+(gin?436:476)
 const plate=gin?clean:Buffer.from(src)
 const empty=gin?load("inserts/UnderGin.png").data:null
 // Reconstruct the hidden half of the foot and coaster from the visible half.
 if(gin)for(let y=772;y<940;y++)for(let x=639;x<810;x++){
 const i=4*(W*y+x)
 empty.writeUInt32LE(empty.readUInt32LE(4*(W*y+1276-x)),i)
 }
 const vessel=gin?cut(empty,[[[479,506],[494,489],[522,481],[507,439],[529,437],[553,446],[568,461],[579,439],[596,428],[602,459],[598,473],[618,467],[632,473],[612,490],[672,491],[687,462],[713,445],[748,445],[777,458],[798,484],[802,514],[791,545],[775,565],[784,587],[788,622],[783,659],[765,686],[740,710],[707,728],[661,754],[657,822],[725,827],[764,835],[792,851],[803,869],[799,897],[779,911],[736,927],[685,936],[638,939],[586,936],[539,927],[493,912],[476,893],[474,871],[486,852],[510,839],[563,827],[619,823],[618,752],[562,729],[520,696],[502,662],[499,622],[504,589],[530,518],[505,516]]]):cut(plate,[[[64,596],[317,596],[332,715],[363,941],[67,941]]])
 function place(s){return {...s,x:mx(s.x),y:my(s.y),scale}}
 add('glass','root',close(place(vessel)))
 add('pourHand','pourWrist',close(palm))
 const progress=t=>clamp((t-start-.14)/(stop-start))
 const level=t=>gin?704-137*progress(t):757-83*Math.cbrt(progress(t))
 const fill=[]
 for(let j=0;j<=26;j++){
 let t=start+.14+j*(stop-start)/26,p=j/26
 const s=gin?blank(510,554,273,178):blank(128,660,169,105)
 for(let y=s.y;y<s.y+s.h;y++)for(let x=s.x;x<s.x+s.w;x++){
 const k=4*(W*y+x),r=plate[k],g=plate[k+1],b=plate[k+2],u=x-(gin?644:213)
 const limit=gin?Math.sqrt(Math.max(0,1-((y-617)/113)**2))*131:(766-y)*.83
 if(Math.abs(u)>limit||!gin&&x>245&&y<678)continue
 const d=y-level(t)+Math.sin(x*.114+t*15)*Math.sin(p*Math.PI)*2
 const rim=(gin?7:4)*Math.sqrt(1-(u/limit)**2)
 const i=4*((y-s.y)*s.w+x-s.x)
 if(d < -rim)continue
 if(Math.abs(d)<=rim){
 s.data.set(gin?[226,253,154,226]:[255,142,134,242],i)
 if(Math.abs(d)-rim>-1.8)s.data.set([255,244,187,255],i)
 }else if(gin){
 s.data.set([r,g,b,245],i)
 }else{
 let a=Math.abs(u)/limit
 s.data.set([196+55*a,25+53*a,68+42*a,222],i)
 if(r>178&&b>150)s.data.set([255,180,151,170],i)
 }
 }
 fill.push([j?t:gin?0:change,place(s)])
 }
 if(gin)fill.push([change,null])
 add('level','root',fill)
 flow({name,start,stop,tip,source:'pourWrist',world,event,add,level:t=>[gin?475:470,my(level(t))]})
}

