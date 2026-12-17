const {blank,crop,clamp}=require('./rig.cjs')
const colors={
 Beer:[0x904008ff,0xff9910ff,0xffdd51ff,0xfffbcfff],
 Whisky:[0x77220aff,0xdc5201ff,0xffae10ff,0xfff3adff],
 Vodka:[0x1a428dee,0x4185efdd,0x9fe7ffff,0xfcffffff],
 Cocktail:[0x901433ff,0xe42e59ff,0xff7384ff,0xffefd8ff],
 Gin:[0x236e52ee,0x89cb56dd,0xd6f599ff,0xffffefff]
}
// Time of flight depends on the changing distance to the liquid surface.
// Sample consecutive jets, releasing the tail as the wrist turns away.
module.exports=function flow({name,add,event,world,start,stop,tip,source,mug,level}){
 const frames=[],pal=colors[name],radius={Beer:16,Whisky:12,Vodka:7,Gin:9,Cocktail:11}[name]
 const f0=Math.round(start*30),end=stop+.24
 for(let f=f0;f<=end*30;f++){
 const t=f/30,s=Math.min(t,stop),[x0,y0]=world(source,tip,s),[x1,y1]=world(mug,level(t),t)
 const dy=y1-y0,flight=Math.sqrt(2*dy/27000),a=clamp((t-stop)/flight),b=clamp((t-start+.016)/flight)
 if(a>=1)continue
 const left=Math.floor(Math.min(x0,x1)-60),top=Math.floor(y0-25)
 const img=blank(left,top,Math.ceil(Math.abs(x1-x0)+120),Math.ceil(dy+84))
 function dot(x,y,r,col,sy=1){
 for(let i=Math.round(y-r*sy);i<=y+r*sy;i++){
 let half=Math.sqrt(Math.max(0,r*r-((i-y)/sy)**2))
 for(let j=Math.round(x-half);j<=x+half;j++)if(!(name==="Vodka"&&i>637&&j>1065)&&i>=top&&i<top+img.h&&j>=left&&j<left+img.w)
 img.data.writeUInt32BE(col,4*((i-top)*img.w+j-left))
 }
 }
 const speed=clamp((stop-s)*6+.16)*clamp((t-start)*8+.28)
 const n=Math.ceil(2*dy+Math.abs(x1-x0))
 for(let pass=0;pass<5;pass++)for(let j=0;j<=n;j++){
 const u=a+(b-a)*j/n, v=u*(.18+.82*u)
 const x=x0+(x1-x0)*u+Math.sin(u*14-33*t)*1.3*u
 const y=y0+dy*v,r=radius*(1.18-.36*u)*(.36+speed*.64)*(1+.075*Math.sin(u*27-t*34))
 if(pass===0)dot(x,y,r+1,pal[0]);if(pass===1)dot(x,y,r-.1,pal[1])
 if(pass===2)dot(x-r*.35,y,r*.54,pal[2]);if(pass===3)dot(x-r*.64,y,r*.23,pal[3])
 if(pass===4&&Math.sin(55*u-t*39)>.35)dot(x+.64*r,y,r*.23,pal[3])
 }
 if(b===1){
 for(let k=0;k<4;k++){
 let p=(t*4.4+k*.25)%1
 for(let i=0;i<40;i++){
 let q=Math.PI*2*i/40
 dot(x1+(10+p*23)*Math.cos(q),y1+(3+p*5)*Math.sin(q),1.9-p,pal[k%2+2])
 }
 const dx=(k%2?1:-1)*(7+p*(28+k*4)),h=p*(1-p)*(85+k*15)
 dot(x1+dx,y1-h,3.6-2*p,pal[2],1.4);dot(x1+dx-1,y1-h-1,1.8,pal[3])
 }
 }
 frames.push([+t.toFixed(6),crop(img)])
 }
 frames.push([+(frames.at(-1)[0]+1/30).toFixed(6),null])
 add('stream','root',frames)
 event(start,'pour_start');event(stop,'pour_stop')
}

