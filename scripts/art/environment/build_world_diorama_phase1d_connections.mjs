
const v=(x,y,z)=>[x,y,z],a=o=>[o.x,o.y,o.z],obj=p=>({x:p[0],y:p[1],z:p[2]}),add=(p,q)=>p.map((x,i)=>x+q[i]),sub=(p,q)=>p.map((x,i)=>x-q[i]),mul=(p,k)=>p.map(x=>x*k),dot=(p,q)=>p.reduce((s,x,i)=>s+x*q[i],0),cross=(p,q)=>v(p[1]*q[2]-p[2]*q[1],p[2]*q[0]-p[0]*q[2],p[0]*q[1]-p[1]*q[0]),rad=Math.PI/180;
function box(id,c,s,rz=0,ry=0){
 const z=rz*rad,y=ry*rad,cz=Math.cos(z),sz=Math.sin(z),cy=Math.cos(y),sy=Math.sin(y),h=mul(s,.5);
 return {id,c,h,axis:[[cy*cz,sz,-sy*cz],[-cy*sz,cz,sy*sz],[sy,0,cy]]};
}
function local(b,p){return b.axis.map(q=>dot(sub(p,b.c),q));}
function rayBox(b,p,d,max=1){
 const q=local(b,p),u=b.axis.map(x=>dot(d,x));let lo=0,hi=max;
 for(let i=0;i<3;i++){if(Math.abs(u[i])<1e-10){if(Math.abs(q[i])>b.h[i])return Infinity;continue;}
 let x=(-b.h[i]-q[i])/u[i],y=(b.h[i]-q[i])/u[i];if(x>y)[x,y]=[y,x];lo=Math.max(lo,x);hi=Math.min(hi,y);if(lo>hi)return Infinity;}return lo;
}
function triangle(p,d,t){
 const [x,e,f]=t,h=cross(d,f),det=dot(e,h);if(Math.abs(det)<1e-10)return Infinity;
 const s=sub(p,x),u=dot(s,h)/det;if(u< -1e-8||u>1+1e-8)return Infinity;const q=cross(s,e),w=dot(d,q)/det;if(w< -1e-8||u+w>1+1e-8)return Infinity;const z=dot(f,q)/det;return z>=0?z:Infinity;
}
function makeTerrain(terrain){
 return terrain.meshes.map(m=>{
  const vs=m.vertices.map(x=>add(a(x),a(m.position))),min=[0,1,2].map(k=>Math.min(...vs.map(p=>p[k]))),max=[0,1,2].map(k=>Math.max(...vs.map(p=>p[k])));
  const triangles=[];for(const ids of [m.topIndices,m.rockIndices])for(let i=0;i<ids.length;i+=3){const [x,y,z]=ids.slice(i,i+3).map(k=>vs[k]);triangles.push([x,sub(y,x),sub(z,x)]);}
  return {name:m.name,zone:m.zone,position:a(m.position),poly:vs.slice(0,16),bounds:box(m.name,mul(add(min,max),.5),sub(max,min)),triangles};
 });
}
function inside(m,x,z){
 let hit=false;for(let i=0,j=m.poly.length-1;i<m.poly.length;j=i++){const p=m.poly[i],q=m.poly[j];if((p[2]>z)!==(q[2]>z)&&x<(q[0]-p[0])*(z-p[2])/(q[2]-p[2])+p[0])hit=!hit;}return hit;
}
function topAt(meshes,x,z,zone){
 const a=meshes.filter(m=>(zone===undefined||m.zone===zone)&&inside(m,x,z)).sort((a,b)=>b.position[1]-a.position[1]);return a[0]??null;
}

function propose(layout,terrain,sil,report){
 const meshes=makeTerrain(terrain),parts=sil.landmarks.flatMap(g=>g.parts.map(p=>box(g.id+"/"+p.name,add(a(g.position),a(p.position)),a(p.size),p.rz)));
 const plots=layout.plots.map(p=>box(p.id,add(a(p.position),[0,1.295,0]),[p.size.x+.3,2.61,p.size.z+.3],0,p.yaw));
 function clear(p,q,omit=[]){
  const d=sub(q,p);for(const m of meshes){if(omit.includes(m.name)||rayBox(m.bounds,p,d,1)===Infinity)continue;for(const t of m.triangles)if(triangle(p,d,t)<1-1e-6)return false;}
  return ![...parts,...plots].some(b=>rayBox(b,p,d,1)!==Infinity);
 }
 const connections=[],held=[];
 for(const [id,source,target,zone] of [["Cascade_01_Revised","Coastal_Terrace","Reef_Terrace",2],["Cascade_02_Revised","Reef_Terrace","Crystal_Abyss",2]]){
  const s=meshes.find(m=>m.name===source),t=meshes.find(m=>m.name===target),candidates=[];
  const width=1.2,sy=s.position[1]+.08,ty=t.position[1]+.08;
  for(let i=0;i<s.poly.length;i++){
   const p=s.poly[i],q=s.poly[(i+1)%s.poly.length],d=sub(q,p),len=Math.hypot(d[0],d[2]);if(len<width+.25)continue;
   const tangent=[d[0]/len,0,d[2]/len],normal=[tangent[2],0,-tangent[0]];
   // Ring CCW in XZ, outward normal is right of segment.
   for(let frac=.25;frac<=.75;frac+=.125){
    const mid=add(p,mul(d,frac));
    for(const extension of [.5,.85,1.2,1.55]){
     const insidePt=add(mid,mul(normal,-.45)),fall=add(mid,mul(normal,extension));let ok=true;
     const rays=[];
     for(const w of [-.5,-.375,-.25,-.125,0,.125,.25,.375,.5]){
      const off=mul(tangent,width*w),start=add(insidePt,off),lip=add(fall,off);
      if(!inside(s,start[0],start[2])||inside(s,lip[0],lip[2])||!inside(t,lip[0],lip[2])){ok=false;break;}
      const A=[start[0],sy,start[2]],B=[lip[0],sy,lip[2]],C=[lip[0],ty,lip[2]];
      if(!clear(A,B)||!clear(B,C)){ok=false;break;}
      rays.push([A,B,C]);
     }
     if(ok)candidates.push({id,zone,source,target,width,rays:9,points:[0,1,2].map(k=>obj(rays[4][k])),side:obj(tangent),score:extension+.05*Math.abs(mid[0]-s.position[0])});
    }
   }
  }
  candidates.sort((a,b)=>a.score-b.score);if(candidates.length)connections.push({...candidates[0],candidateCount:candidates.length});else held.push({id,reason:"no sampled clear lip and basin path"});
 }
 held.push({id:"Lotus_Waterfall",reason:"no explicit lower basin at pond edge; do not invent destination"},{id:"Cascade_03",reason:"no lower cap in supplied terrain"},{id:"Twin_Waterfall",reason:"no specified receiving basin; decorative falling into clouds requires review"});
 // Build an actual strip mesh from approved candidate centerline, with continuous
 // UV along path. No flow shader or claim of liquid simulation.
 const strips=connections.map(c=>{
  const vertices=[],uv=[],indices=[],side=mul(a(c.side),c.width/2),p=c.points.map(a);let distance=0,total=Math.hypot(...sub(p[1],p[0]))+Math.hypot(...sub(p[2],p[1]));
  for(let i=0;i<p.length;i++){if(i)distance+=Math.hypot(...sub(p[i],p[i-1]));for(const sign of [-1,1]){vertices.push(obj(add(p[i],mul(side,sign))));uv.push({x:(sign+1)/2,y:distance/total});}}
  for(let i=0;i<2;i++){const k=i*2;indices.push(k,k+2,k+1,k+1,k+2,k+3,k,k+1,k+2,k+1,k+3,k+2);}
  return {name:c.id,zone:c.zone,vertices,uv,indices};
 });
 return {version:1,bridge:report.bridge.selected,connections,held,strips,scope:"9 sampled paths across width, triangle checks and proxy OBB clearance; strip double-sided via duplicate winding (separate vertex normals in Unity builder); no continuous volume guarantee or Unity render"};
}

import {readFileSync,writeFileSync} from "node:fs";
const root="Assets/Dravio/Environment/WorldDiorama/",read=n=>JSON.parse(readFileSync(root+n,"utf8")),out=process.argv[2];if(!out)throw Error("Usage: node build_world_diorama_phase1d_connections.mjs <new-json>");writeFileSync(out,JSON.stringify(propose(read("Phase1Layout.json"),read("Phase1bTerrain.json"),read("Phase1cSilhouettes.json"),read("phase1d-connectivity-report.json")),null,2)+"\n",{flag:"wx"});
