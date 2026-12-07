
function generate(layout){
 const specs=[
 ["Main_Plateau",1,[0,0,2],[43,32,10],"Grass","WarmRock",0],
 ["Coastal_Terrace",2,[-25,-3.2,-3.5],[18,17,4],"Sand","WarmRock",1],
 ["Reef_Terrace",2,[-31,-8.5,-13.5],[19,17,4],"Water","Abyss",2],
 ["Crystal_Abyss",2,[-28,-16.5,-23],[20,15,5],"Abyss","Abyss",3],
 ["Windmill_Island",3,[19,11.5,20],[11,11,9],"SkyGrass","WarmRock",4],
 ["Twin_Island_Left",3,[27.5,16.5,27.5],[10,12,10],"SkyGrass","WarmRock",5],
 ["Twin_Island_Right",3,[36.5,16.5,29],[10,13,10],"SkyGrass","WarmRock",6],
 ["Astral_Island",3,[48,24.5,38],[13,13,10],"SkyGrass","WarmRock",7],
 ["Ruined_Plateau",4,[29,-8,-21],[22,20,8],"Slate","Slate",8]
 ];
 // Separate visual plot ledges; no new gameplay or physics.
 for(const [i,p] of layout.plots.entries())specs.push([p.id+"_Support",p.zone,[p.position.x,p.position.y,p.position.z],[p.size.x*1.62,p.size.z*1.62,1.8],p.zone===3?"SkyGrass":p.zone===2?"Sand":"Grass",p.zone===2?"Abyss":"WarmRock",i+9]);
 const meshes=specs.map(([name,zone,pos,size,top,rock,seed])=>{
  const n=16,vertices=[],topIndices=[],rockIndices=[],[w,d,h]=size;
  // Top-to-bottom taper, stronger inverted taper on sky islands.
  const profiles=[[0,1],[-.10,1.04],[-.40,.88],[-.75,zone===3?.52:.72],[-1,zone===3?.15:.42]];
  for(let j=0;j<profiles.length;j++)for(let i=0;i<n;i++){
   const a=i*2*Math.PI/n,wiggle=1+.045*Math.sin(a*3+seed*.71)+.028*Math.cos(a*5-seed*.5),[level,scale]=profiles[j];
   vertices.push({x:Math.fround(w*.5*Math.cos(a)*scale*wiggle),y:Math.fround(h*level),z:Math.fround(d*.5*Math.sin(a)*scale*wiggle)});
  }
  const t=vertices.length;vertices.push({x:0,y:0,z:0});const b=vertices.length;vertices.push({x:0,y:-h,z:0});
  for(let i=0;i<n;i++){const k=(i+1)%n;topIndices.push(t,k,i);rockIndices.push(b,(profiles.length-1)*n+i,(profiles.length-1)*n+k);
   for(let j=0;j<profiles.length-1;j++){const a=j*n+i,c=j*n+k,e=(j+1)*n+k,f=(j+1)*n+i;rockIndices.push(a,c,e,a,e,f);}
  }
  const edges=new Map();let volume=0,minArea=Infinity;
  for(const ids of [topIndices,rockIndices])for(let i=0;i<ids.length;i+=3){
   const [a,b,c]=ids.slice(i,i+3),v=[a,b,c].map(k=>Object.values(vertices[k])),sub=(p,q)=>p.map((x,i)=>x-q[i]),cross=(p,q)=>[p[1]*q[2]-p[2]*q[1],p[2]*q[0]-p[0]*q[2],p[0]*q[1]-p[1]*q[0]],dot=(p,q)=>p.reduce((s,x,i)=>s+x*q[i],0);
   const area=Math.hypot(...cross(sub(v[1],v[0]),sub(v[2],v[0])))/2;minArea=Math.min(minArea,area);volume+=dot(v[0],cross(v[1],v[2]))/6;
   for(const [x,y] of [[a,b],[b,c],[c,a]]){const key=Math.min(x,y)+":"+Math.max(x,y),e=edges.get(key)??[0,0];e[0]++;e[1]+=x<y?1:-1;edges.set(key,e);}
  }
  if(minArea<=1e-7||volume<=0||[...edges.values()].some(e=>e[0]!==2||e[1]!==0))throw Error("mesh topology "+name);
  return {name,zone,position:{x:pos[0],y:pos[1],z:pos[2]},topMaterial:top,rockMaterial:rock,vertices,topIndices,rockIndices,triangles:(topIndices.length+rockIndices.length)/3,volume,minArea};
 });
 // Footprint overlap uses rotated plot AABB; only a warning, not exact intersection.
 const warnings=[];
 for(const p of layout.plots)for(const l of layout.landmarks)if(p.zone===l.zone){
  const a=p.yaw*Math.PI/180,rx=(Math.abs(Math.cos(a))*p.size.x+Math.abs(Math.sin(a))*p.size.z)/2,rz=(Math.abs(Math.sin(a))*p.size.x+Math.abs(Math.cos(a))*p.size.z)/2;
  if(Math.abs(p.position.x-l.position.x)<rx+l.size.x/2&&Math.abs(p.position.z-l.position.z)<rz+l.size.z/2&&p.position.y+p.size.y>l.position.y&&p.position.y<l.position.y+l.size.y)warnings.push({plot:p.id,landmark:l.id});
 }
 return {version:1,meshes,checks:{meshCount:meshes.length,triangles:meshes.reduce((s,m)=>s+m.triangles,0),closedOrientedEdgeManifold:meshes.length,overlapWarnings:warnings}};
}

function fit(data){
 const rad=Math.PI/180,p=(data.anchors.find(a=>a.id==="Overview").pitch??data.pitch)*rad,y=data.yaw*rad,f=[Math.sin(y)*Math.cos(p),-Math.sin(p),Math.cos(y)*Math.cos(p)],r=[Math.cos(y),0,-Math.sin(y)],u=[Math.sin(y)*Math.sin(p),Math.cos(p),Math.cos(y)*Math.sin(p)],dot=(a,b)=>a.reduce((s,x,i)=>s+x*b[i],0);
 const o=data.anchors.find(a=>a.id==="Overview"),t=[o.target.x,o.target.y,o.target.z],aspect=16/9,margin=.05;
 const pts=[...data.landmarks,...data.plots].flatMap(b=>[-1,1].flatMap(i=>[0,1].flatMap(j=>[-1,1].map(k=>{const a=b.yaw*rad,x=i*b.size.x/2,z=k*b.size.z/2;return [b.position.x+x*Math.cos(a)+z*Math.sin(a),b.position.y+j*b.size.y,b.position.z-x*Math.sin(a)+z*Math.cos(a)].map((v,i)=>v-t[i]);}))));
 function bounds(distance,fov){
  const slope=Math.tan(fov*rad/2)*(1-2*margin),lo=[-Infinity,-Infinity],hi=[Infinity,Infinity];
  for(const q of pts){const d=distance+dot(q,f);if(d<data.nearClip||d>data.farClip)return null;for(let k=0;k<2;k++){const v=dot(q,k===0?r:u),span=d*slope*(k===0?aspect:1);lo[k]=Math.max(lo[k],v-span);hi[k]=Math.min(hi[k],v+span);}}
  return lo.every((v,i)=>v<=hi[i])?lo.map((v,i)=>(v+hi[i])/2):null;
 }
 const choices=[30,34,45,60].map(fov=>{let d=26;while(d<=300&&!bounds(d,fov))d+=.25;const shift=bounds(d,fov);if(!shift)throw Error("fit");const target=t.map((v,i)=>v+shift[0]*r[i]+shift[1]*u[i]);return {distance:d,fov,target:{x:target[0],y:target[1],z:target[2]},fitsSpecifiedMaxDistance:d<=72,inside:25};});
 return {aspect,margin,choices};
}

import {readFileSync,writeFileSync} from "node:fs";
const layout=JSON.parse(readFileSync("Assets/Dravio/Environment/WorldDiorama/Phase1Layout.json","utf8"));const out=process.argv[2];if(!out)throw Error("Usage: node build_world_diorama_phase1b.mjs <new-json-path>");writeFileSync(out,JSON.stringify(generate(layout))+"\n",{flag:"wx"});console.log(JSON.stringify(fit(layout),null,2));
