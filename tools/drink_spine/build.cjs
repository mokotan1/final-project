// Run with Node 24 at repository root. Input is the two-layer artwork plus hand inserts.
const {W,H,load,blank,clamp,cut,crop,interpolate,scene}=require('./rig.cjs')
const flow=require('./flow.cjs')
const names=['Cocktail','Beer','Whisky','Vodka','Gin']
function build(name){
 if(!names.includes(name))throw Error(name)
 const context=scene(name),{add,event}=context
 const bg=load('layers/'+name+'/Background.png'),actor=load('layers/'+name+'/Character.png')
 const data=actor.data,src=Buffer.from(data),parts=[]
 const under=name==='Whisky'||name==='Vodka'?load('inserts/Under'+name+'.png',name==='Whisky'?1671:W):null
 function restore(x0,y0,x1,y1,test){
 for(let y=y0;y<y1;y++)for(let x=x0;x<x1;x++){
 const i=4*(y*W+x)
 if(test(x,y,i))data.writeUInt32LE(under.data.readUInt32LE(4*(y*under.w+x)),i)
 }
 }
 function part(id,bone,path,opt){
 parts.unshift([id,bone,cut(data,path,opt)])
 if(id==='wrist_decanter'){
 restore(65,243,751,552,(x,y,i)=>data[i+3]||x>198&&x<687&&y>300&&y<490)
 restore(642,456,749,548,()=>true)
 }
 if(id==='bottleGrip'){
 restore(431,0,1120,503,(x,y,i)=>data[i+3]&&x>Math.max(432,520-y*.35)&&(y<406||x>562)||x>598&&x<933&&y>90&&y<300)
 }
 }
 const api={...context,W,H,src,data,part,name}
 add('background','root',[[0,bg]])
 if(name==='Gin'||name==='Cocktail'){
 require('./inserts.cjs')({...api,actor,parts,flow})
 }else{
 let recipe=require('./'+name+'.cjs')
 // Take the painted stream out of the pose. Restore the small areas underneath.
 function band(y0,y1,points){
 for(let y=y0;y<y1;y++){
 let [l,r]=interpolate(points,y).map(Math.round)
 for(let x=l;x<=r;x++){
 data.writeUInt32LE(0,(y*W+x)*4)
 }
 }
 }
 if(name==='Whisky'){
 restore(606,450,757,817,()=>true)
 restore(586,556,888,819,(x,y,i)=>data[i+3]>0)
 for(let y=397;y<451;y++)for(let x=641;x<707;x++){
 let u=(x-669+.16*(y-400))/29,v=(y-397)/48
 if(u*u+v*v<1&&x>646&&src[(y*W+x)*4]>115)
 data.writeUInt32BE(v>.84?0xa8652aff:v>.71?0xf6ba61ff:0x431809ff,(y*W+x)*4)
 }
 }else if(name==='Vodka'){
 restore(937,265,1082,503,(x,y,i)=>data[i+3]&&x>=940-.36*(y-266))
 band(428,503,[[428,1030,1049],[465,1041,1063],[503,1046,1067]])
 }else{
 band(436,527,[[436,401,436],[502,414,455],[527,422,458]])
 for(let y=470;y<900;y++)for(let x=310;x<670;x++){
 const i=4*(y*W+x)
 if(recipe.hideFoam(x,y,src[i],src[i+1],src[i+2]))data.writeUInt32LE(0,i)
 }
 }
 const setup=recipe(api)
 add('character','root',[[0,crop(actor)]])
 for(const [id,bone,im] of parts)add(id,bone,[[0,im]])
 recipe.fill(api)
 flow({...api,...setup,level:recipe.level})
 }
 require('./blink.cjs')({name,src,add})
 context.save()
}
for(let name of process.argv.length>2?process.argv.slice(2):names)build(name)

