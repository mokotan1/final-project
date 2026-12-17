const fs=require('node:fs'), {execFileSync}=require('node:child_process'), z=require('node:zlib')
const W=1672,H=941,N=W*H, root='assets/art/drink-preparation'
const cat=(...a)=>Buffer.concat(a), b=Buffer.from.bind(Buffer), u32=n=>b([n>>24,n>>16,n>>8,n])
function png(file,{data,w,h}){
 const chunk=(t,p)=>{const r=cat(b(t),p);return cat(u32(p.length),r,u32(z.crc32(r)))}
 const a=Buffer.alloc(data.length+h)
 for(let y=0;y<h;y++) data.copy(a,y*(1+w*4)+1,y*w*4,(y+1)*w*4)
 fs.writeFileSync(file,cat(b('89504e470d0a1a0a','hex'),chunk('IHDR',cat(u32(w),u32(h),b([8,6,0,0,0]))),chunk('IDAT',z.deflateSync(a)),chunk('IEND',b([]))))
}
function load(file,w=W,h=H){
 const data=execFileSync('ffmpeg',['-loglevel','error','-i',root+'/'+file,'-f','rawvideo','-pix_fmt','rgba','-'],{maxBuffer:32e6})
 if(data.length!==w*h*4)throw Error(file+' size')
 return {x:0,y:0,w,h,data}
}
function blank(x,y,w,h){return {x,y,w,h,data:Buffer.alloc(w*h*4)}}
function crop(s){
 let l=s.w,r=0,t=s.h,b=0
 for(let i=0;i<s.w*s.h;i++)if(s.data[i*4+3]){
 const x=i%s.w,y=Math.floor(i/s.w)
 l=Math.min(l,x);t=Math.min(t,y);r=Math.max(r,x+1);b=Math.max(b,y+1)
 }
 if(l>=r)throw Error('Empty region')
 const out=blank(s.x+l,s.y+t,r-l,b-t)
 for(let y=t;y<b;y++)s.data.copy(out.data,(y-t)*out.w*4,(y*s.w+l)*4,(y*s.w+r)*4)
 return out
}
function draw(a,poly,op=-1){
 for(let path of poly){
 let yy=path.map(p=>p[1])
 for(let y=Math.max(0,Math.min(...yy));y<Math.min(H,Math.max(...yy));y++){
 let points=[]
 for(let i=0;i<path.length;i++){
 let [x0,y0]=path[i],[x1,y1]=path[(i+1)%path.length]
 if((y0>y)!=(y1>y))points.push(Math.round(x0+(x1-x0)*(y+.5-y0)/(y1-y0)))
 }
 points.sort((a,b)=>a-b)
 for(let i=0;i<points.length;i+=2)for(let x=points[i];x<points[i+1];x++)if(x>=0&&x<W){let p=y*W+x;a[p]=op<0?1-a[p]:op}
 }
 }
}

// Pull seam pixels into the occlusion only. Never extend the outside silhouette.
function cut(data,paths,{expand=0,expandLeft=expand,splitX=0}={}){
 let mask=new Uint8Array(N),s=blank(0,0,W,H),q=[]
 draw(mask,paths)
 for(let i=0;i<N;i++)if(mask[i]&&data[4*i+3]){
 s.data.writeUInt32LE(data.readUInt32LE(4*i),4*i)
 data.writeUInt32LE(0,4*i)
 }
 if(expand)for(let i=0;i<N;i++)if(s.data[4*i+3]&&[i-1,i+1,i+W,i-W].some(j=>data[4*j+3]))q.push(i)
 for(let d=1;d<=expand&&q.length;d++){
 const next=[]
 for(let i of q){
 if(data[4*i+3]||i%W<splitX&&d>expandLeft)continue
 const near=[i+W,i-W,i-1,i+1].find(j=>data[4*j+3])
 if(near===undefined)continue
 data.writeUInt32LE(data.readUInt32LE(4*near),4*i)
 for(const j of [i-1,i+1,i+W,i-W])if(s.data[4*j+3]&&!data[4*j+3])next.push(j)
 }
 q=next
 }
 return crop(s)
}
const clamp=x=>Math.max(0,Math.min(1,x))
function interpolate(keys,t){
 let i=0
 while(i<keys.length-1&&keys[i+1][0]<t)i++
 let a=keys[i],b=keys[i+1]||a
 return a.slice(1).map((v,k)=>v+(b[k+1]-v)*clamp((t-a[0])/(b[0]-a[0]||1)))
}
function scene(name){
 const folder=root+'/spine/'+name,clip={bones:{},slots:{},events:[]},att={},images=new Map()
 const rig={skeleton:{spine:'4.3.27',images:'images/',x:-W/2,y:-H/2,width:W,height:H,fps:30},bones:[{name:'root'}],slots:[],skins:[{name:'default',attachments:att}],events:{},animations:{prepare:clip}}
 const B={root:{p:[W/2,H/2]}}
 function bone(id,p,keys,parent='root'){
 const [x,y]=B[parent].p
 B[id]={p,keys,parent}
 rig.bones.push({name:id,parent,x:p[0]-x,y:y-p[1]})
 clip.bones[id]={rotate:keys.map(([time,,,v])=>({time,value:-v})),translate:keys.map(([time,x,y])=>({time,x,y:-y}))}
 }
 function world(id='root',p,t){
 if(id==='root')return p
 let {p:[x,y],keys,parent}=B[id],[dx,dy,a]=interpolate(keys,t)
 let c=Math.cos(a*Math.PI/180),s=Math.sin(a*Math.PI/180)
 return world(parent,[x+dx+c*(p[0]-x)-s*(p[1]-y),y+dy+s*(p[0]-x)+c*(p[1]-y)],t)
 }
 function event(time,id){
 if(clip.events.some(e=>e.name===id&&e.time===time))return
 rig.events[id]={};clip.events.push({name:id,time})
 }
 function add(id,bone,frames){
 const [px,py]=B[bone].p,items=att[id]={},keys=[],refs=new Map()
 for(const [time,img] of frames){
 let key=refs.get(img)
 if(img&&!key){
 key=id+'_'+String(refs.size).padStart(2,'0');refs.set(img,key)
 if(images.has(key))throw Error(key)
 images.set(key,img)
 let {x,y,w,h,scale=1}=img
 items[key]={x:x+w*scale/2-px,y:py-y-h*scale/2,width:w,height:h,scaleX:scale,scaleY:scale}
 }
 keys.push({time,name:key||null})
 }
 let slot={name:id,bone}
 if(keys[0].time===0&&keys[0].name)slot.attachment=keys[0].name
 rig.slots.push(slot)
 if(keys.length>1||keys[0].time>0)clip.slots[id]={attachment:keys}
 }
 function save(){
 fs.mkdirSync(folder+'/images',{recursive:true})
 let pages=[],page,atlas=''
 // Tallest first, tightly packed rows. Editor and runtime have the same source.
 for(const [key,img] of [...images].sort((a,b)=>b[1].h-a[1].h)){
 let {w,h}=img
 if(!page||page.x+w+2>4096&&page.bottom+h+4>4096){
 page={list:[],x:2,y:2,bottom:0,right:0};pages.push(page)
 }
 if(page.x+w+2>4096){page.x=2;page.y=page.bottom+4}
 page.list.push({key,img,x:page.x,y:page.y})
 page.right=Math.max(page.right,page.x+w);page.bottom=Math.max(page.bottom,page.y+h)
 page.x+=w+4
 png(folder+'/images/'+key+'.png',img)
 }
 for(const [i,p] of pages.entries()){
 const tex=blank(0,0,p.right+2,p.bottom+2),file=name+(i||'')+'.png'
 atlas+=file+'\nsize: '+tex.w+','+tex.h+'\nformat: RGBA8888\nfilter: Nearest, Nearest\nrepeat: none\n'
 for(let {key,img:{data,w,h},x,y} of p.list){
 for(let j=0;j<h;j++)data.copy(tex.data,4*((y+j)*tex.w+x),4*j*w,4*(j+1)*w)
 atlas+=key+'\n  bounds: '+[x,y,w,h].join(',')+'\n'
 }
 png(folder+'/'+file,tex);atlas+='\n'
 }
 event(3.2,'ready')
 clip.events.sort((a,b)=>a.time-b.time)
 fs.writeFileSync(folder+'/'+name+'.atlas',atlas)
 fs.writeFileSync(folder+'/'+name+'.json',JSON.stringify(rig))
 console.log(name,rig.bones.length,'bones',rig.slots.length,'slots',images.size,'images')
 }
 return {bone,world,event,add,save}
}
module.exports={W,H,N,root,png,load,blank,crop,draw,cut,clamp,interpolate,scene}

