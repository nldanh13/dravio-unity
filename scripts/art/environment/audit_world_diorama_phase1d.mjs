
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
function build(layout,terrain,sil){
 const meshes=makeTerrain(terrain),plots=layout.plots.map(p=>box(p.id,add(a(p.position),[0,.6+1,0]),[p.size.x+.3,2.01,p.size.z+.3],0,p.yaw));
 // use a full 2m overhead PLUS original .6m height, starting .01m below plot base
 for(let i=0;i<plots.length;i++){plots[i].c[1]=layout.plots[i].position.y+1.295;plots[i].h[1]=1.305;}
 const parts=sil.landmarks.flatMap(g=>g.parts.map(p=>box(g.id+"/"+p.name,add(a(g.position),a(p.position)),a(p.size),p.rz)));
 const plotSolids=layout.plots.map(p=>box(p.id,add(a(p.position),[0,.3,0]),a(p.size),0,p.yaw));
 function hitTerrain(p,d,max=.99999,omit=[]){
  let best=max,id=null;for(const m of meshes){if(omit.includes(m.name)||rayBox(m.bounds,p,d,best)===Infinity)continue;for(const t of m.triangles){const h=triangle(p,d,t);if(h<best){best=h;id=m.name;}}}return id?{id,t:best}:null;
 }
 // Ground contacts: lowest component(s) per group only, sample underside AABB
 // center and four corners; signed gap to highest horizontal terrain cap.
 const support=sil.landmarks.filter(g=>g.parts.length).map(g=>{
  const items=parts.filter(b=>b.id.startsWith(g.id+"/")).map(b=>{const e=[0,1,2].map(k=>b.axis.reduce((s,q,i)=>s+Math.abs(q[k])*b.h[i],0));return {b,e,bottom:b.c[1]-e[1]};});
  const floor=Math.min(...items.map(x=>x.bottom)),samples=[];
  for(const {b,e,bottom} of items.filter(x=>x.bottom<=floor+.15)){
   for(const [x,z] of [[0,0],[-.8,-.8],[-.8,.8],[.8,-.8],[.8,.8]]){
    const m=topAt(meshes,b.c[0]+x*e[0],b.c[2]+z*e[2],g.zone);samples.push({part:b.id.split("/")[1],terrain:m?.name??null,gap:m?bottom-m.position[1]:null});
   }
  }
  const gaps=samples.filter(s=>s.gap!==null).map(s=>s.gap),missing=samples.length-gaps.length;
  return {id:g.id,samples:samples.length,missing,minGap:gaps.length?Math.min(...gaps):null,maxGap:gaps.length?Math.max(...gaps):null,status:!missing&&gaps.every(x=>Math.abs(x)<=.15)?"contact-estimate":"review",details:samples};
 });
 // A slender bridge may join opposite island rims, not plot centers.
 // Search common Z, endpoints at y=16.5, require supported endpoints and
 // no expanded plot or landmark bounds along the deck's swept AABB.
 const left=meshes.find(m=>m.name==="Twin_Island_Left"),right=meshes.find(m=>m.name==="Twin_Island_Right");
 const bridgeCandidates=[];for(let z=23;z<=34;z+=.1){
  const l=[],r=[];for(let x=27.5;x<=36.5;x+=.05){if(inside(left,x,z))l.push(x);if(inside(right,x,z))r.push(x);}
  if(!l.length||!r.length)continue;const x1=l.at(-1)-.35,x2=r[0]+.35,len=x2-x1;
  if(len<1||len>6)continue;
  const halfWidth=.55,deck=box("Bridge",[(x1+x2)/2,16.55,z],[len,.25,halfWidth*2]);
  if(![x1,x2].every((x,i)=>[-halfWidth,halfWidth].every(d=>inside(i===0?left:right,x,z+d))))continue;
  // conservative expanded ray against rotated obstacles: grow each local extent
  // by projection of deck cross section, test centerline across length.
  const start=[x1,16.55,z],dir=[len,0,0];
  if([...plots,...parts].some(b=>rayBox({...b,h:b.h.map((h,i)=>h+.125*Math.abs(b.axis[i][1])+halfWidth*Math.abs(b.axis[i][2]))},start,dir)!==Infinity))continue;
  bridgeCandidates.push({id:"Twin_Bridge_Candidate",zone:3,position:obj(deck.c),size:obj([len,.25,halfWidth*2]),start:obj([x1,16.5,z]),end:obj([x2,16.5,z]),score:Math.abs(z-28)+len*.1});
 }
 bridgeCandidates.sort((a,b)=>a.score-b.score);const bridge=bridgeCandidates[0]??null;
 // Existing falls from 1c; audit endpoints against actual terrain cap proximity
 // (top horizontal surfaces only). Sky fall intentionally may have no basin.
 const falls=[
 ["Lotus_Waterfall",1,[9.5,-4,-12.9],[3.2,7.2,.32]],
 ["Cascade_01",2,[-29,-5.85,-10],[3.6,5.3,.32]],
 ["Cascade_02",2,[-31,-12.5,-19],[3.6,8,.32]],
 ["Cascade_03",2,[-28,-17.8,-28],[2.8,2.6,.32]],
 ["Twin_Waterfall",3,[32,9.6,26.6],[1.8,13.4,.32]]
 ];
 function endpoints(c,s){
  const rows=[];
  for(const sign of [1,-1]){
   const y=c[1]+sign*s[1]/2,near=meshes.filter(m=>Math.abs(m.position[1]-y)<=.4&&[-.4,0,.4].every(f=>inside(m,c[0]+f*s[0],c[2])));
   rows.push({y,matchingCaps:near.map(m=>m.name)});
  }
  return rows;
 }
 const waterfallReview=falls.map(([id,zone,c,s])=>{
  const [source,landing]=endpoints(c,s);
  // sample centerline against terrain surfaces; count internal intersections
  const p=[c[0],c[1]+s[1]/2-.05,c[2]],d=[0,-s[1]+.1,0],hit=hitTerrain(p,d);
  return {id,zone,source,landing,centerlineFirstTerrain:hit?.id??null,status:source.matchingCaps.length&&landing.matchingCaps.length&&!hit?"endpoint-estimate":"hold"};
 });
 const cameraDefs=[...layout.anchors,{id:"Overview_DIAGNOSTIC_147m",target:{x:16.38749,y:-1.987649,z:11.441556},distance:147,fov:34}];
 const p=layout.pitch*rad,y=layout.yaw*rad,f=[Math.sin(y)*Math.cos(p),-Math.sin(p),Math.cos(y)*Math.cos(p)],r=[Math.cos(y),0,-Math.sin(y)],u=[Math.sin(y)*Math.sin(p),Math.cos(p),Math.cos(y)*Math.sin(p)];
 const blockers=[...parts,...plotSolids,...falls.map(([id,zone,c,s])=>box(id,c,s)),box("Twin_Bridge_PROXY",[32,16.3,28],[4.5,.6,2.6]),...Array.from({length:4},(_,i)=>box("DistantMountains_"+i,[-55+i*23,0,85+i*12],[24,22+i*4,28]))];
 const cameraAudit=[];
 for(const cam of cameraDefs)for(const aspect of [16/9,19.5/9,20/9]){
  const origin=sub(a(cam.target),mul(f,cam.distance)),k=Math.tan(cam.fov*rad/2),rows=[];
  for(const plot of layout.plots){
   const ang=plot.yaw*rad,c=Math.cos(ang),s=Math.sin(ang),occluders={};let inFrame=0,visible=0;
   for(const i of [-.4,-.2,0,.2,.4])for(const j of [-.4,-.2,0,.2,.4]){
    const x=i*plot.size.x,z=j*plot.size.z,pt=add(a(plot.position),[x*c+z*s,.61,-x*s+z*c]),d=sub(pt,origin),depth=dot(d,f);
    if(depth<layout.nearClip||depth>layout.farClip||Math.abs(dot(d,r))>depth*k*aspect||Math.abs(dot(d,u))>depth*k)continue;
    inFrame++;const t=hitTerrain(origin,d),b=blockers.filter(b=>b.id!==plot.id).map(b=>({id:b.id,t:rayBox(b,origin,d,.99999)})).filter(b=>b.t!==Infinity).sort((a,b)=>a.t-b.t)[0];
    const first=t&&(!b||t.t<b.t)?t:b;
    if(!first)visible++;else occluders[first.id]=(occluders[first.id]??0)+1;
   }
   rows.push({id:plot.id,samples:25,inFrame,visible,occluders});
  }
  cameraAudit.push({camera:cam.id,aspect,plots:rows,fullyVisible:rows.filter(r=>r.visible===25).length,fullyInFrame:rows.filter(r=>r.inFrame===25).length,zeroVisible:rows.filter(r=>r.visible===0).map(r=>r.id)});
 }
 return {version:1,support,bridge:{status:bridge?"candidate-only":"hold",candidates:bridgeCandidates.length,selected:bridge},waterfallReview,cameraAudit,scope:"CPU ray tests against actual Phase1b mesh triangles and conservative oriented boxes for 1c proxies, 25 points per plot top, no own rim, disabled cloud excluded; exact opaque mesh/camera approximation, not Unity visibility. No actual landmark contact surface, full swept bridge/terrain intersection, waterfall volume, navigation or gameplay approval."};
}

import {readFileSync,writeFileSync} from "node:fs";
const root="Assets/Dravio/Environment/WorldDiorama/",read=n=>JSON.parse(readFileSync(root+n,"utf8")),out=process.argv[2];
if(!out)throw Error("Usage: node audit_world_diorama_phase1d.mjs <new-report>");
writeFileSync(out,JSON.stringify(build(read("Phase1Layout.json"),read("Phase1bTerrain.json"),read("Phase1cSilhouettes.json")),null,2)+"\n",{flag:"wx"});
